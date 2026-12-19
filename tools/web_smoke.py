#!/usr/bin/env python3
"""Drive a Web build in a separate headless Chrome and keep what happened as evidence.

Usage:
  python3 -I tools/web_smoke.py <url> --out <dir> [--scenario l01] [--chrome <path>]

The browser is the installed Chrome started headless with its own temporary profile
(so a running Chrome is untouched). It is driven through the DevTools protocol over a
pipe: real key and mouse events, screenshots, the console (including the browser's own
WebGL messages, which page scripts never see), load timings and frame rate.

The scenario "l01" plays the first level the way a player would:
  load -> drive forward and back (W/S) -> build mode (B) -> scripted solution 1 (F8)
  -> winch (hold E) until the mission ends -> retry (R) -> scripted solution 2 (F9)
  -> winch again -> retry -> solution 1 once more, this time releasing E as soon as the
  car's centre is in the safe zone (what the HUD asks for) -> the 907x510 minimum size
  -> frame-rate and transfer numbers.
It needs the build's self-test mode: add "?autotest=1" to the URL so the game prints a
telemetry line every second and accepts F8/F9.

Everything lands in <out>: summary.json (checks with measured values), console.jsonl,
chrome_stderr.log and the PNG screenshots. The exit code is non-zero when a check fails.
"""
import argparse
import base64
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import threading
import time

DEFAULT_CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"

# key -> (code, Windows virtual key code). The virtual code is what the legacy input path reads.
KEYS = {
    "w": ("KeyW", 87), "a": ("KeyA", 65), "s": ("KeyS", 83), "d": ("KeyD", 68),
    "b": ("KeyB", 66), "e": ("KeyE", 69), "q": ("KeyQ", 81), "r": ("KeyR", 82),
    "p": ("KeyP", 80), "z": ("KeyZ", 90), "1": ("Digit1", 49), "2": ("Digit2", 50),
    "3": ("Digit3", 51), "4": ("Digit4", 52),
    " ": ("Space", 32), "Escape": ("Escape", 27), "Tab": ("Tab", 9),
    "ArrowUp": ("ArrowUp", 38), "ArrowDown": ("ArrowDown", 40),
    "ArrowLeft": ("ArrowLeft", 37), "ArrowRight": ("ArrowRight", 39),
    "F8": ("F8", 119), "F9": ("F9", 120),
}

TELEMETRY = re.compile(
    r"\[AutoTest\] t=(?P<t>[\d.]+) state=(?P<state>\w+) mode=(?P<mode>\w+) paused=(?P<paused>\w+) "
    r"truck=\((?P<tx>-?[\d.]+),(?P<ty>-?[\d.]+),(?P<tz>-?[\d.]+)\) speed=(?P<speed>[\d.]+)km/h "
    r"car=\((?P<cx>-?[\d.]+),(?P<cy>-?[\d.]+),(?P<cz>-?[\d.]+)\) line=(?P<line>\w+) "
    r"tension=(?P<tension>[\d.]+)kN tools=(?P<tools>\d+) stars=(?P<stars>\d+) resets=(?P<resets>\d+) "
    r"resetMs=(?P<resetMs>[\d.]+) fps=(?P<fps>[\d.]+)")

READY_JS = """(function () {
  var l = document.querySelector('#unity-loading');
  var c = document.querySelector('canvas');
  return JSON.stringify({
    done: !!(l && /(^| )done( |$)/.test(l.className)),
    progress: (document.querySelector('#unity-progress-text') || {}).textContent || '',
    canvas: c ? [c.width, c.height, c.clientWidth, c.clientHeight] : null,
    inner: [window.innerWidth, window.innerHeight],
    dpr: window.devicePixelRatio,
    title: document.title,
    warning: (document.querySelector('#unity-warning') || {}).textContent || ''
  });
})()"""

STATE_JS = """(function () {
  var gl = null;
  try {
    var c = document.createElement('canvas');
    gl = c.getContext('webgl2');
  } catch (e) { gl = null; }
  var renderer = '', vendor = '';
  if (gl) {
    var ext = gl.getExtension('WEBGL_debug_renderer_info');
    if (ext) {
      renderer = gl.getParameter(ext.UNMASKED_RENDERER_WEBGL);
      vendor = gl.getParameter(ext.UNMASKED_VENDOR_WEBGL);
    }
    var lose = gl.getExtension('WEBGL_lose_context');
    if (lose) lose.loseContext();
  }
  var mem = window.performance && performance.memory ? {
    usedJSHeapSize: performance.memory.usedJSHeapSize,
    totalJSHeapSize: performance.memory.totalJSHeapSize,
    jsHeapSizeLimit: performance.memory.jsHeapSizeLimit
  } : null;
  var resources = performance.getEntriesByType('resource').map(function (r) {
    return { name: r.name.replace(location.origin, ''), transfer: r.transferSize, decoded: r.decodedBodySize, ms: Math.round(r.duration) };
  });
  var nav = performance.getEntriesByType('navigation')[0];
  return JSON.stringify({
    renderer: renderer, vendor: vendor, memory: mem, resources: resources,
    transferTotal: resources.reduce(function (a, r) { return a + (r.transfer || 0); }, 0),
    decodedTotal: resources.reduce(function (a, r) { return a + (r.decoded || 0); }, 0),
    domContentLoadedMs: nav ? Math.round(nav.domContentLoadedEventEnd) : null,
    visibility: document.visibilityState, hidden: document.hidden, hasFocus: document.hasFocus(),
    hardwareConcurrency: navigator.hardwareConcurrency,
    canvas: (function () { var c = document.querySelector('canvas'); return c ? [c.width, c.height, c.clientWidth, c.clientHeight] : null; })(),
    inner: [window.innerWidth, window.innerHeight], dpr: window.devicePixelRatio
  });
})()"""

FPS_JS = """new Promise(function (resolve) {
  var frames = 0, worst = 0, last = performance.now(), start = last;
  function tick() {
    var now = performance.now();
    var gap = now - last;
    if (frames > 0 && gap > worst) worst = gap;
    last = now;
    frames++;
    if (now - start < %d) requestAnimationFrame(tick);
    else resolve(JSON.stringify({ frames: frames - 1, ms: Math.round(now - start), worstGapMs: Math.round(worst),
      fps: (frames - 1) / ((now - start) / 1000) }));
  }
  requestAnimationFrame(tick);
})"""


class Chrome:
    """One headless Chrome speaking the DevTools protocol over file descriptors 3 and 4."""

    def __init__(self, path, profile, width, height, stderr_log):
        # Chrome reads DevTools commands from fd 3 and writes its answers to fd 4.
        # The pipe ends are moved onto those numbers here in the parent and simply inherited:
        # a preexec_fn that dup2()s them in the child loses them to the interpreter's own
        # error pipe, which also lives on fd 3 there.
        first_read, first_write = os.pipe()
        second_read, second_write = os.pipe()
        displaced = {}

        def put(fd, target):
            if fd == target:
                return
            try:
                os.fstat(target)
                displaced[target] = os.dup(target)   # something else sat there: keep it reachable
            except OSError:
                pass
            os.dup2(fd, target)
            os.close(fd)

        put(first_read, 3)
        put(second_write, 4)
        self.write_fd = displaced.get(first_write, first_write)
        self.read_fd = displaced.get(second_read, second_read)
        args = [path, "--headless=new", "--remote-debugging-pipe", "--user-data-dir=" + profile,
                "--no-first-run", "--no-default-browser-check", "--enable-logging=stderr", "--v=0",
                "--hide-scrollbars", "--mute-audio", "--autoplay-policy=no-user-gesture-required",
                "--enable-precise-memory-info", "--window-size=%d,%d" % (width, height), "about:blank"]
        self.stderr = open(stderr_log, "w", encoding="utf-8")
        self.proc = subprocess.Popen(args, pass_fds=(3, 4), stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL,
                                     stderr=self.stderr)
        os.close(3)
        os.close(4)
        self.buffer = b""
        self.next_id = 0
        self.pending = {}
        self.closed = False
        self.events = []
        self.console = []
        self.loaded_at = None
        self.lock = threading.Lock()
        self.wake = threading.Condition(self.lock)
        threading.Thread(target=self._read_loop, daemon=True).start()

    def _read_loop(self):
        while True:
            try:
                chunk = os.read(self.read_fd, 1 << 16)
            except OSError:
                break
            if not chunk:
                break
            self.buffer += chunk
            while True:
                cut = self.buffer.find(b"\0")
                if cut < 0:
                    break
                raw, self.buffer = self.buffer[:cut], self.buffer[cut + 1:]
                try:
                    msg = json.loads(raw.decode("utf-8"))
                except ValueError:
                    continue
                self._dispatch(msg)
        with self.wake:
            self.closed = True
            self.wake.notify_all()

    def _dispatch(self, msg):
        now = time.time()
        with self.wake:
            if "id" in msg:
                if msg["id"] in self.pending:
                    self.pending[msg["id"]] = msg
                    self.wake.notify_all()
                return
            self.events.append((now, msg))
            method = msg.get("method", "")
            params = msg.get("params", {})
            entry = None
            if method == "Runtime.consoleAPICalled":
                text = " ".join(a.get("description") if "description" in a else json.dumps(a.get("value"))
                                for a in params.get("args", []))
                entry = {"kind": "console." + params.get("type", "log"), "text": text}
            elif method == "Runtime.exceptionThrown":
                details = params.get("exceptionDetails", {})
                text = details.get("text", "") + " " + str(details.get("exception", {}).get("description", ""))
                entry = {"kind": "exception", "text": text.strip()}
            elif method == "Log.entryAdded":
                e = params.get("entry", {})
                entry = {"kind": "browser." + e.get("level", "info"), "text": e.get("text", ""), "source": e.get("source", "")}
            elif method == "Page.loadEventFired":
                if self.loaded_at is None:
                    self.loaded_at = now
            if entry is not None:
                entry["at"] = now
                self.console.append(entry)

    def call(self, method, params=None, session=None, timeout=60):
        with self.wake:
            self.next_id += 1
            mid = self.next_id
            self.pending[mid] = None
            closed = self.closed
        if closed:
            raise RuntimeError("Chrome closed the pipe before " + method)
        wire = {"id": mid, "method": method, "params": params or {}}
        if session:
            wire["sessionId"] = session
        os.write(self.write_fd, json.dumps(wire).encode("utf-8") + b"\0")
        deadline = time.time() + timeout
        with self.wake:
            while self.pending[mid] is None:
                left = deadline - time.time()
                if self.closed or left <= 0:
                    self.pending.pop(mid, None)
                    raise RuntimeError("no answer to %s within %ds" % (method, timeout))
                self.wake.wait(left)
            answer = self.pending.pop(mid)
        if "error" in answer:
            raise RuntimeError("%s failed: %s" % (method, json.dumps(answer["error"])))
        return answer.get("result", {})

    def console_since(self, index):
        with self.wake:
            return list(self.console[index:])

    def close(self):
        try:
            self.call("Browser.close", timeout=5)
        except Exception:
            pass
        try:
            self.proc.wait(timeout=5)
        except Exception:
            self.proc.kill()
        for fd in (self.write_fd, self.read_fd):
            try:
                os.close(fd)
            except OSError:
                pass
        self.stderr.close()


class Smoke:
    def __init__(self, args):
        self.args = args
        self.out = args.out
        self.chrome = None
        self.sid = None
        self.width = args.width
        self.height = args.height
        self.seen = 0            # console entries already looked at
        self.nav_at = None       # wall time of Page.navigate
        self.checks = []
        self.shots = []
        self.timings = {}
        self.notes = {}

    # ---- browser plumbing -------------------------------------------------------
    def start(self):
        self.chrome = Chrome(self.args.chrome, self.profile, self.width, self.height, os.path.join(self.out, "chrome_stderr.log"))
        targets = self.chrome.call("Target.getTargets")["targetInfos"]
        page = next(t for t in targets if t.get("type") == "page")
        self.sid = self.chrome.call("Target.attachToTarget", {"targetId": page["targetId"], "flatten": True})["sessionId"]
        for domain in ("Page.enable", "Runtime.enable", "Log.enable", "Performance.enable"):
            self.chrome.call(domain, session=self.sid)
        self.viewport(self.width, self.height)
        # the headless page has no window: without this it is treated as unfocused
        self.chrome.call("Emulation.setFocusEmulationEnabled", {"enabled": True}, session=self.sid)

    def viewport(self, width, height):
        self.width, self.height = width, height
        self.chrome.call("Emulation.setDeviceMetricsOverride",
                         {"width": width, "height": height, "deviceScaleFactor": 1, "mobile": False}, session=self.sid)

    def evaluate(self, expression, await_promise=False, timeout=60):
        res = self.chrome.call("Runtime.evaluate", {"expression": expression, "returnByValue": True,
                                                    "awaitPromise": await_promise}, session=self.sid, timeout=timeout)
        if "exceptionDetails" in res:
            raise RuntimeError("page script failed: " + json.dumps(res["exceptionDetails"])[:400])
        return res.get("result", {}).get("value")

    def load(self, url):
        self.chrome.loaded_at = None
        mark = len(self.chrome.console)
        self.nav_at = time.time()
        self.chrome.call("Page.navigate", {"url": url}, session=self.sid)
        deadline = time.time() + 30
        while self.chrome.loaded_at is None and time.time() < deadline:
            time.sleep(0.05)
        if self.chrome.loaded_at is not None:
            self.timings["loadEventMs"] = round((self.chrome.loaded_at - self.nav_at) * 1000)
        deadline = time.time() + self.args.load_timeout
        state = {}
        while time.time() < deadline:
            state = json.loads(self.evaluate(READY_JS))
            if state.get("done"):
                break
            if state.get("warning"):
                raise RuntimeError("page reports a start-up error: " + state["warning"])
            time.sleep(0.25)
        self.timings["unityReadyMs"] = round((time.time() - self.nav_at) * 1000)
        if not state.get("done"):
            raise RuntimeError("the game did not finish loading within %ds (last: %s)" % (self.args.load_timeout, state))
        for e in self.chrome.console[mark:]:
            if "[Platform] gameplayStart" in e["text"]:
                self.timings["gameplayStartMs"] = round((e["at"] - self.nav_at) * 1000)
                break
        self.ready_state = state
        self.seen = mark
        return state

    def key_down(self, key, modifiers=0):
        code, vk = KEYS[key]
        params = {"type": "keyDown", "key": key, "code": code, "windowsVirtualKeyCode": vk,
                  "nativeVirtualKeyCode": vk, "modifiers": modifiers, "location": 0}
        if len(key) == 1:
            params["text"] = key
        self.chrome.call("Input.dispatchKeyEvent", params, session=self.sid)

    def key_up(self, key):
        code, vk = KEYS[key]
        self.chrome.call("Input.dispatchKeyEvent", {"type": "keyUp", "key": key, "code": code, "windowsVirtualKeyCode": vk,
                                                    "nativeVirtualKeyCode": vk, "location": 0}, session=self.sid)

    def tap(self, key):
        self.key_down(key)
        time.sleep(0.08)
        self.key_up(key)

    def click(self, fx, fy, button="left"):
        x, y = fx * self.width, fy * self.height
        for kind in ("mouseMoved", "mousePressed", "mouseReleased"):
            params = {"type": kind, "x": x, "y": y, "button": button if kind != "mouseMoved" else "none"}
            if kind != "mouseMoved":
                params["clickCount"] = 1
                params["buttons"] = 1 if button == "left" else 2
            self.chrome.call("Input.dispatchMouseEvent", params, session=self.sid)
            time.sleep(0.05)

    def shot(self, name):
        data = self.chrome.call("Page.captureScreenshot", {"format": "png"}, session=self.sid, timeout=60)["data"]
        path = os.path.join(self.out, name + ".png")
        with open(path, "wb") as fh:
            fh.write(base64.b64decode(data))
        self.shots.append(os.path.basename(path))
        return path

    def wait(self, seconds):
        time.sleep(seconds)

    # ---- console helpers ---------------------------------------------------------
    def fresh(self):
        """Console entries that arrived since the previous call."""
        entries = self.chrome.console_since(self.seen)
        self.seen += len(entries)
        for e in entries:
            e["tRel"] = round(e["at"] - self.nav_at, 3) if self.nav_at else None
        return entries

    @staticmethod
    def telemetry(entries):
        out = []
        for e in entries:
            m = TELEMETRY.search(e["text"])
            if m:
                d = m.groupdict()
                d["at"] = e["at"]
                d["t"] = float(d["t"])
                for k in ("tx", "ty", "tz", "cx", "cy", "cz", "speed", "tension", "resetMs", "fps"):
                    d[k] = float(d[k])
                for k in ("tools", "stars", "resets"):
                    d[k] = int(d[k])
                out.append(d)
        return out

    def wait_for_text(self, pattern, timeout):
        deadline = time.time() + timeout
        collected = []
        while time.time() < deadline:
            entries = self.fresh()
            collected.extend(entries)
            for e in entries:
                if pattern in e["text"]:
                    return e, collected
            time.sleep(0.1)
        return None, collected

    def check(self, name, ok, detail):
        self.checks.append({"name": name, "ok": bool(ok), "detail": detail})
        print("[%s] %s: %s" % ("PASS" if ok else "FAIL", name, detail), flush=True)

    # ---- scenario ------------------------------------------------------------------
    def scenario_l01(self):
        c = self.chrome
        self.wait(2.0)
        first = self.telemetry(self.fresh())
        self.shot("01_start_%dx%d" % (self.width, self.height))
        self.check("level loads and reports telemetry", bool(first),
                   (("%d telemetry line(s); state=%s mode=%s" % (len(first), first[-1]["state"], first[-1]["mode"])) if first
                    else "no [AutoTest] line within 2 s of the game being ready (is ?autotest=1 in the URL?)"))
        if not first:
            return
        start = first[-1]

        # drive forward
        self.key_down("w")
        self.wait(1.4)
        self.shot("02_driving_forward")
        self.wait(1.1)
        self.key_up("w")
        self.wait(1.2)
        after = self.telemetry(self.fresh())
        moved = dist(start, after[-1], "t") if after else 0.0
        top = max([d["speed"] for d in after] or [0.0])
        self.check("truck drives forward on W", moved > 1.0 and top > 3.0,
                   "moved %.2f m in 2.5 s, top speed %.1f km/h, fps %s" % (moved, top, fps_range(after)))
        drive_fps = [d["fps"] for d in after]

        # reverse
        self.key_down("s")
        self.wait(2.0)
        self.key_up("s")
        self.wait(1.2)
        back = self.telemetry(self.fresh())
        returned = dist(after[-1], back[-1], "t") if back else 0.0
        self.check("truck reverses on S", returned > 0.5, "moved %.2f m in 2 s" % returned)

        # build mode
        self.tap("b")
        self.wait(1.2)
        build = self.telemetry(self.fresh())
        self.shot("03_build_mode")
        self.check("B opens Build mode", bool(build) and build[-1]["mode"] == "Build",
                   "mode=%s" % (build[-1]["mode"] if build else "?"))
        self.tap("b")
        self.wait(1.2)
        drive_again = self.telemetry(self.fresh())
        self.check("B closes Build mode", bool(drive_again) and drive_again[-1]["mode"] == "Drive",
                   "mode=%s" % (drive_again[-1]["mode"] if drive_again else "?"))

        for index, key in ((0, "F8"), (1, "F9")):
            label = "solution %d" % (index + 1)
            self.tap(key)
            self.wait(1.3)
            rigged = self.telemetry(self.fresh())
            applied = [e for e in self.chrome.console_since(0) if "[AutoTest] scripted solution %d" % (index + 1) in e["text"]]
            line_on = bool(rigged) and rigged[-1]["line"] == "on"
            self.check(label + " rigs a winch line", line_on and applied and "applied=True" in applied[-1]["text"],
                       "line=%s, %s" % (rigged[-1]["line"] if rigged else "?", applied[-1]["text"] if applied else "no apply log"))
            if index == 0:
                self.shot("04_solution1_rigged")
            else:
                self.shot("07_solution2_rigged")
            # winch in until the mission leaves the running state
            car_before = rigged[-1] if rigged else start
            began = time.time()
            deadline = began + self.args.winch_timeout
            end, during, mid_shot = None, [], index != 0
            peak = 0.0
            self.key_down("e")
            while time.time() < deadline:
                found, more = self.wait_for_text("[Game] mission ", 0.5)
                during.extend(more)
                if found is not None:
                    end = found
                    break
                if not mid_shot and time.time() - began > 6.0:
                    self.shot("05_winching")
                    mid_shot = True
            self.key_up("e")
            seconds = time.time() - began
            telem = self.telemetry(during)
            winch_fps = telem
            peak = max([d["tension"] for d in telem] or [0.0])
            car_moved = dist(car_before, telem[-1], "c") if telem else 0.0
            won = end is not None and "Won" in end["text"]
            self.check(label + " completes the rescue with E held", won and peak > 1.0 and car_moved > 3.0,
                       "%s; %.1f s of winching, peak tension %.1f kN, car moved %.1f m, fps %s"
                       % (end["text"] if end else "mission did not end within %ds" % self.args.winch_timeout,
                          seconds, peak, car_moved, fps_range(telem)))
            in_zone = [d["t"] for d in telem if in_safe_zone(d)]
            self.notes["winch%d" % (index + 1)] = {"seconds": round(seconds, 1), "peakTensionKN": round(peak, 1),
                                                   "carMovedM": round(car_moved, 1), "fps": fps_range(telem),
                                                   "missionEnd": end["text"] if end else None,
                                                   # How the pull went: the car's pose when the line was rigged (the level's
                                                   # start pose is x=20.5, y=-9.9), the seconds at the 12 kN clamp, and how
                                                   # long the car needed after its centre first entered the safe zone.
                                                   "carAtRig": [car_before["cx"], car_before["cy"], car_before["cz"]] if rigged else None,
                                                   "loadedSeconds": sum(1 for d in telem if d["tension"] > 0.5),
                                                   "atClampSeconds": sum(1 for d in telem if d["tension"] >= 11.9),
                                                   "tFirstInZone": in_zone[0] if in_zone else None,
                                                   "tLastTelemetry": telem[-1]["t"] if telem else None}
            self.wait(1.0)
            self.shot("06_result_solution%d" % (index + 1))
            self.fresh()
            # retry
            self.tap("r")
            self.wait(1.6)
            retried = self.telemetry(self.fresh())
            self.check("retry after " + label + " restarts the mission", bool(retried) and retried[-1]["state"] == "Running" and retried[-1]["resets"] > 0,
                       "state=%s resets=%d lastReset=%sms" % (retried[-1]["state"] if retried else "?", retried[-1]["resets"] if retried else -1,
                                                              retried[-1]["resetMs"] if retried else "?"))
            # The gear stays. The rope wound in during the attempt must be paid back out: in the
            # 2026-12-12 build it stayed taut at the 12 kN limit and dragged the reset car up the cliff
            # while nobody touched a key (7 m before the next solution was even rigged). A line that no
            # longer fits the rope from the truck's spawn is disconnected instead - anchor_pulley needs
            # 41 m of the 40 m rope there - and the game has to say so.
            idle_tension = max([d["tension"] for d in retried] or [-1.0])
            car_off = dist(start, retried[-1], "c") if retried else -1.0
            expect_line = "on" if index == 0 else "none"
            removed = [e for e in self.chrome.console_since(0) if "[Game] retry: line removed" in e["text"]]
            quiet = bool(retried) and retried[-1]["line"] == expect_line and idle_tension < 0.1 and car_off < 0.5
            if index == 1:
                quiet = quiet and bool(removed) and "Not enough cable" in removed[-1]["text"] and retried[-1]["tools"] == 2
                self.shot("07b_after_retry_solution2")
            self.check("nothing pulls after retrying " + label, quiet,
                       "line=%s (expected %s), idle tension max %.1f kN over %d telemetry line(s), car %.2f m from its start pose%s"
                       % (retried[-1]["line"] if retried else "?", expect_line, idle_tension, len(retried), car_off,
                          ("; " + removed[-1]["text"].strip()) if removed else ""))
            self.notes["retry%d" % (index + 1)] = {"line": retried[-1]["line"] if retried else None, "idleTensionKN": idle_tension,
                                                   "carOffStartM": round(car_off, 2), "toolsKept": retried[-1]["tools"] if retried else None,
                                                   "notice": removed[-1]["text"].strip() if removed else None}

        # The two passes above hold E until the mission ends, like a player who never lets go. This
        # pass does what the HUD says once the car has arrived: release E and let it settle.
        self.tap("F8")
        self.wait(1.3)
        self.fresh()
        began = time.time()
        deadline = began + self.args.winch_timeout
        end, during, released = None, [], None
        self.key_down("e")
        while time.time() < deadline:
            found, more = self.wait_for_text("[Game] mission ", 0.5)
            during.extend(more)
            if found is not None:
                end = found
                break
            if released is None and any(in_safe_zone(d) for d in self.telemetry(more)):
                self.key_up("e")
                released = time.time() - began
        if released is None:
            self.key_up("e")
        self.wait(0.8)
        self.shot("07c_solution1_released_at_zone")
        telem = self.telemetry(during)
        self.check("solution 1 with E released at the safe zone earns three stars",
                   end is not None and "Won" in end["text"] and "stars=3" in end["text"],
                   "%s; E released %s after the winch started, peak tension %.1f kN, fps %s"
                   % (end["text"] if end else "mission did not end within %ds" % self.args.winch_timeout,
                      ("%.1f s" % released) if released is not None else "never (the car centre was not seen in the zone)",
                      max([d["tension"] for d in telem] or [0.0]), fps_range(telem)))
        self.notes["winch3"] = {"missionEnd": end["text"] if end else None, "releasedAfterS": round(released, 1) if released is not None else None,
                                "atClampSeconds": sum(1 for d in telem if d["tension"] >= 11.9),
                                "tFirstInZone": next((d["t"] for d in telem if in_safe_zone(d)), None)}

        # the smallest size CrazyGames designs for
        self.viewport(907, 510)
        self.wait(1.5)
        small = json.loads(self.evaluate(READY_JS))
        self.shot("08_gameplay_907x510")
        canvas = small.get("canvas") or [0, 0, 0, 0]
        self.check("canvas fills the 907x510 viewport", canvas[2] == 907 and canvas[3] == 510,
                   "canvas css %sx%s, render %sx%s, inner %s" % (canvas[2], canvas[3], canvas[0], canvas[1], small.get("inner")))
        self.notes["fpsAt907x510"] = json.loads(self.evaluate(FPS_JS % 3000, await_promise=True, timeout=30))

        self.viewport(self.args.width, self.args.height)
        self.wait(1.5)
        large = json.loads(self.evaluate(READY_JS))
        self.shot("09_gameplay_%dx%d" % (self.width, self.height))
        self.notes["fpsAt%dx%d" % (self.width, self.height)] = json.loads(self.evaluate(FPS_JS % 3000, await_promise=True, timeout=30))
        canvas = large.get("canvas") or [0, 0, 0, 0]
        self.check("canvas fills the %dx%d viewport" % (self.width, self.height),
                   canvas[2] == self.width and canvas[3] == self.height,
                   "canvas css %sx%s, render %sx%s" % (canvas[2], canvas[3], canvas[0], canvas[1]))
        self.notes["driveFps"] = fps_range(drive_fps)
        self.notes["winchFps"] = fps_range(winch_fps)

        state = json.loads(self.evaluate(STATE_JS))
        self.notes["renderer"] = state.get("renderer")
        self.notes["vendor"] = state.get("vendor")
        self.notes["memory"] = state.get("memory")
        self.notes["transfer"] = {"requests": len(state.get("resources", [])), "transferBytes": state.get("transferTotal"),
                                  "decodedBytes": state.get("decodedTotal"), "domContentLoadedMs": state.get("domContentLoadedMs")}
        self.notes["resources"] = state.get("resources")
        self.notes["page"] = {"visibility": state.get("visibility"), "hasFocus": state.get("hasFocus"), "dpr": state.get("dpr"),
                              "hardwareConcurrency": state.get("hardwareConcurrency")}
        self.check("no start-up error banner", not state.get("warning"), state.get("warning") or "none")

    def console_report(self):
        everything = self.chrome.console_since(0)
        gl = [e for e in everything if "GL_INVALID" in e["text"] or "Mismatch between texture" in e["text"] or "WebGL: INVALID" in e["text"]]
        # Unity probes render-target formats while it creates the context; those six INVALID_ENUM
        # lines are the engine's own and appear in an empty project too. They are listed apart.
        probing = [e for e in gl if "getInternalformatParameter" in e["text"]]
        other = [e for e in gl if e not in probing]
        bad = [e for e in everything if e["kind"] in ("exception", "browser.error") or e["kind"] == "console.error"]
        known = [e for e in bad if "is not supported on this GPU" in e["text"] or "ERROR: Shader" in e["text"]
                 or "getInternalformatParameter" in e["text"]]
        serious = [e for e in bad if e not in known]
        self.check("no rejected WebGL draw calls", not other,
                   "%d WebGL error(s)%s" % (len(other), (": " + other[0]["text"][:160]) if other else ""))
        self.check("no uncaught exceptions or console errors", not serious,
                   "%d serious message(s)%s" % (len(serious), (": " + serious[0]["text"][:200]) if serious else ""))
        return {
            "entries": [{k: v for k, v in e.items() if k != "at"} for e in everything],
            "counts": {"all": len(everything), "webglErrors": len(other), "engineFormatProbes": len(probing),
                       "knownShaderNotices": len(known), "serious": len(serious)},
        }

    def run(self):
        os.makedirs(self.out, exist_ok=True)
        self.profile = tempfile.mkdtemp(prefix="rw_smoke_chrome.")
        try:
            self.start()
            url = self.args.url
            if self.args.scenario == "l01" and "autotest=1" not in url:
                url += ("&" if "?" in url else "?") + "autotest=1"
            console = None
            try:
                state = self.load(url)
                print("loaded: %s in %s ms (load event %s ms, gameplayStart %s ms); canvas %s"
                      % (url, self.timings.get("unityReadyMs"), self.timings.get("loadEventMs"), self.timings.get("gameplayStartMs"), state.get("canvas")), flush=True)
                if self.args.scenario == "l01":
                    self.scenario_l01()
                elif self.args.scenario == "load":
                    self.wait(3)
                    self.shot("loaded_%dx%d" % (self.width, self.height))
                console = self.console_report()
            except Exception as e:
                self.check("run finished", False, "aborted: %s" % e)
                console = self.console_report()
            with open(os.path.join(self.out, "console.jsonl"), "w", encoding="utf-8") as fh:
                for e in console["entries"]:
                    fh.write(json.dumps(e, ensure_ascii=False) + "\n")
            summary = {
                "url": url, "scenario": self.args.scenario, "when": time.strftime("%Y-%m-%d %H:%M:%S %z"),
                "viewport": [self.args.width, self.args.height], "timingsMs": self.timings,
                "checks": self.checks, "passed": sum(1 for c in self.checks if c["ok"]), "failed": sum(1 for c in self.checks if not c["ok"]),
                "console": console["counts"] if console else None, "screenshots": self.shots, "notes": self.notes,
                "readyState": getattr(self, "ready_state", None), "chrome": self.args.chrome,
            }
            with open(os.path.join(self.out, "summary.json"), "w", encoding="utf-8") as fh:
                json.dump(summary, fh, indent=1, ensure_ascii=False)
            print("summary: %d passed, %d failed -> %s" % (summary["passed"], summary["failed"], os.path.join(self.out, "summary.json")), flush=True)
            return 1 if summary["failed"] else 0
        finally:
            if self.chrome is not None:
                self.chrome.close()
            shutil.rmtree(self.profile, ignore_errors=True)


def dist(a, b, prefix):
    return ((a[prefix + "x"] - b[prefix + "x"]) ** 2 + (a[prefix + "z"] - b[prefix + "z"]) ** 2) ** 0.5


# L01 safe zone from the level data: centre (0.5, 0, 0), size 7.4 x 2 x 12, no yaw. The mission itself
# judges the four wheel contacts; this is only for the notes on when the car's centre arrives.
ZONE_CENTRE = (0.5, 0.0, 0.0)
ZONE_HALF = (3.7, 1.0, 6.0)


def in_safe_zone(row):
    return all(abs(row["c" + axis] - c) <= h for axis, c, h in zip("xyz", ZONE_CENTRE, ZONE_HALF))


def fps_range(rows):
    """Game-side frames per second of telemetry rows (or a plain list of numbers) as "min-max"."""
    values = [d["fps"] if isinstance(d, dict) else d for d in rows if d]
    if not values:
        return "n/a"
    return "%.0f-%.0f" % (min(values), max(values))



def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("url")
    ap.add_argument("--out", required=True)
    ap.add_argument("--scenario", default="l01", choices=["l01", "load"])
    ap.add_argument("--width", type=int, default=1920)
    ap.add_argument("--height", type=int, default=1080)
    ap.add_argument("--chrome", default=DEFAULT_CHROME)
    ap.add_argument("--load-timeout", type=int, default=120)
    ap.add_argument("--winch-timeout", type=int, default=75)
    args = ap.parse_args(argv)
    if not os.path.exists(args.chrome):
        print("Chrome not found at " + args.chrome, file=sys.stderr)
        return 2
    return Smoke(args).run()


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
