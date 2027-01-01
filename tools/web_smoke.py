#!/usr/bin/env python3
"""Drive a Web build in a separate headless Chrome and keep what happened as evidence.

Usage:
  python3 -I tools/web_smoke.py <url> --out <dir> [--scenario l01|failures|load] [--chrome <path>]

The browser is the installed Chrome started headless with its own temporary profile
(so a running Chrome is untouched). It is driven through the DevTools protocol over a
pipe: real key and mouse events, screenshots, the console (including the browser's own
WebGL messages, which page scripts never see), load timings and frame rate.

The scenario "l01" plays the first level the way a player would:
  load -> drive forward and back (W/S) -> Build mode (B) and a real mouse: click the
  winch and the tow hook, plant an anchor, try one under the truck, try a third (budget),
  clip a pulley, route a line through it, undo, delete -> the two scripted solutions
  (F8/F9) with E held to the end and with E released at the safe zone, three rescues each,
  a retry after every one -> ten retries in a row -> the lazy line from the spawn with E
  held: overload warning and cut-out -> the 907x510 minimum size -> frame-rate and
  transfer numbers.
The scenario "failures" is the failure and the retry, ten times over (task T05): the truck is
driven from its start pose down the debris ramp and over the edge of the bench until the
mission is lost (TruckFell), then R is pressed and the mission has to be running again on the
start pose. It steers by the telemetry, so it adds "&telemetry=0.25" to the URL itself.
It needs the build's self-test mode: add "?autotest=1" to the URL so the game prints a
telemetry line every second, reports its connection points on screen while in Build mode
and accepts F8/F9. The scripted rigs only replace the mouse clicks of the rigging; the
driving, winching, retrying and the mouse rigging are ordinary input events.

Everything lands in <out>: summary.json (checks with measured values), console.jsonl,
chrome_stderr.log and JPEG screenshots. The exit code is non-zero when a check fails.
"""
import argparse
import base64
import json
import math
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
    "3": ("Digit3", 51), "4": ("Digit4", 52), "5": ("Digit5", 53),
    " ": ("Space", 32), "Escape": ("Escape", 27), "Tab": ("Tab", 9),
    "ArrowUp": ("ArrowUp", 38), "ArrowDown": ("ArrowDown", 40),
    "ArrowLeft": ("ArrowLeft", 37), "ArrowRight": ("ArrowRight", 39),
    "F8": ("F8", 119), "F9": ("F9", 120),
}

TELEMETRY = re.compile(
    r"\[AutoTest\] t=(?P<t>[\d.]+) state=(?P<state>\w+) mode=(?P<mode>\w+) paused=(?P<paused>\w+) "
    r"truck=\((?P<tx>-?[\d.]+),(?P<ty>-?[\d.]+),(?P<tz>-?[\d.]+)\) yaw=(?P<yaw>-?[\d.]+) speed=(?P<speed>[\d.]+)km/h "
    r"car=\((?P<cx>-?[\d.]+),(?P<cy>-?[\d.]+),(?P<cz>-?[\d.]+)\) line=(?P<line>\w+) "
    r"tension=(?P<tension>[\d.]+)kN winch=(?P<winch>\w+) stall=(?P<stall>\d) spool=(?P<spool>[\d.]+) "
    r"cutouts=(?P<cutouts>\d+) tools=(?P<tools>\d+) ramps=(?P<ramps>\d+) rampYaw=(?P<rampYaw>-?[\d.]+) ghost=(?P<ghost>\d+) "
    r"stars=(?P<stars>\d+) resets=(?P<resets>\d+) "
    r"resetMs=(?P<resetMs>[\d.]+) fps=(?P<fps>[\d.]+) hidden=(?P<hidden>\d+)")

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

    SHOT_QUALITY = 88

    def shot(self, name):
        # JPEG since 2026-12-26: a PNG of the 1920x1080 page is about 1 MB, and a run keeps over thirty
        data = self.chrome.call("Page.captureScreenshot", {"format": "jpeg", "quality": self.SHOT_QUALITY}, session=self.sid, timeout=60)["data"]
        path = os.path.join(self.out, name + ".jpg")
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
                for k in ("tx", "ty", "tz", "cx", "cy", "cz", "yaw", "speed", "tension", "spool", "resetMs", "fps", "rampYaw"):
                    d[k] = float(d[k])
                for k in ("tools", "stars", "resets", "stall", "cutouts", "hidden", "ramps", "ghost"):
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

    # ---- self-test helpers ---------------------------------------------------------
    PICK = re.compile(r"\[AutoTest\] pick W=(?P<w>\d+) H=(?P<h>\d+) (?P<points>.*)")

    @staticmethod
    def pick_points(text):
        """The connection points of one pick line as {name: (x, y)} in Unity pixels, or None."""
        m = Smoke.PICK.search(text)
        if not m:
            return None
        # the console hands the line over as a JSON string: quotes and a trailing \n included
        return {name: (int(x), int(y)) for name, x, y in re.findall(r"(\S+?)=(-?\d+),(-?\d+)", m.group("points"))}

    def wait_telemetry(self, predicate, timeout):
        """Telemetry rows seen until one satisfies `predicate`: that row (or None) and every row seen."""
        deadline = time.time() + timeout
        rows = []
        while True:
            rows.extend(self.telemetry(self.fresh()))
            for d in rows:
                if predicate(d):
                    return d, rows
            if time.time() >= deadline:
                return None, rows
            time.sleep(0.1)

    def wait_pick(self, timeout):
        """Connection points on screen (Unity pixels) as the self-test reports them in Build mode."""
        deadline = time.time() + timeout
        while True:
            for e in self.fresh():
                points = self.pick_points(e["text"])
                if points:
                    return points
            if time.time() >= deadline:
                return None
            time.sleep(0.1)

    CANVAS_JS = """(function () {
  var c = document.querySelector('canvas');
  if (!c) return 'null';
  var r = c.getBoundingClientRect();
  return JSON.stringify([r.left, r.top, r.width, r.height, c.width, c.height]);
})()"""

    def page_point(self, sx, sy):
        """Unity screen pixels (origin bottom-left) to page CSS pixels (origin top-left)."""
        left, top, css_w, css_h, w, h = json.loads(self.evaluate(self.CANVAS_JS))
        return left + sx * css_w / w, top + (h - sy) * css_h / h

    def mouse_click(self, sx, sy):
        """A real mouse move and left click at a Unity screen position."""
        x, y = self.page_point(sx, sy)
        self.chrome.call("Input.dispatchMouseEvent", {"type": "mouseMoved", "x": x, "y": y, "button": "none"}, session=self.sid)
        time.sleep(0.25)
        for kind in ("mousePressed", "mouseReleased"):
            self.chrome.call("Input.dispatchMouseEvent", {"type": kind, "x": x, "y": y, "button": "left", "clickCount": 1, "buttons": 1},
                             session=self.sid)
            time.sleep(0.12)
        return x, y

    def mouse_hover(self, sx, sy):
        """A real mouse move to a Unity screen position: the game shows its preview there."""
        x, y = self.page_point(sx, sy)
        self.chrome.call("Input.dispatchMouseEvent", {"type": "mouseMoved", "x": x, "y": y, "button": "none"}, session=self.sid)
        return x, y

    def mouse_right_click(self, sx, sy):
        """A right click without dragging at a Unity screen position."""
        x, y = self.page_point(sx, sy)
        self.chrome.call("Input.dispatchMouseEvent", {"type": "mouseMoved", "x": x, "y": y, "button": "none"}, session=self.sid)
        time.sleep(0.15)
        for kind, buttons in (("mousePressed", 2), ("mouseReleased", 0)):
            self.chrome.call("Input.dispatchMouseEvent", {"type": kind, "x": x, "y": y, "button": "right", "buttons": buttons, "clickCount": 1}, session=self.sid)
            time.sleep(0.08)
        return x, y

    def ghost_state(self, settle=1.2):
        """(ghost, ramps, tools, rampYaw) as the telemetry reports them after the pointer has rested."""
        self.wait(settle)
        rows = self.telemetry(self.fresh())
        row = rows[-1] if rows else None
        return (row["ghost"], row["ramps"], row["tools"], row["rampYaw"]) if row else (None, None, None, None)

    def winch_until_end(self, release_at_zone, timeout, mid_shot=None):
        """Hold E until the mission ends, letting go at the safe zone when asked.

        Returns the game's end-of-mission log line (or None), the telemetry rows of the pull, the
        seconds after which E was released (None when it never was) and how long the pull lasted.
        """
        began = time.time()
        end, released, collected, shot = None, None, [], False
        self.key_down("e")
        while time.time() < began + timeout and end is None:
            entries = self.fresh()
            collected.extend(entries)
            for e in entries:
                if "[Game] mission " in e["text"]:
                    end = e
            if mid_shot and not shot and time.time() - began > 7.0:
                self.shot(mid_shot)
                shot = True
            # "release E when the car has arrived": since task T03 the winch stops pulling by itself
            # while E is held once all four wheels are in the zone, which is when the HUD says so. The
            # state Attached while E is held is exactly that moment (the car's centre enters the zone
            # earlier; a player who lets go then leaves the car's tail outside and wins nothing).
            # The tension reads 0.0 kN by then (measured: Retracting at 2.1 kN, the next line Attached
            # at 0.0 kN while the car rolls on), so the state decides, once the line has carried a load.
            if release_at_zone and released is None and any(d["tension"] > 0.5 for d in self.telemetry(collected)) \
                    and any(d["winch"] == "Attached" for d in self.telemetry(entries)):
                self.key_up("e")
                released = round(time.time() - began, 1)
            time.sleep(0.05)
        if released is None:
            self.key_up("e")
        return end, self.telemetry(collected), released, round(time.time() - began, 1)

    # ---- scenario ------------------------------------------------------------------
    def scenario_l01(self):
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
        # the telemetry comes once a second, so the distance is taken between the line before the key
        # went down and the last line 1.2 s after it came up (the truck coasts on in between)
        moved = dist(start, after[-1], "t") if after else 0.0
        top = max([d["speed"] for d in after] or [0.0])
        self.check("truck drives forward on W", moved > 1.0 and top > 3.0,
                   "moved %.2f m between the telemetry line before W went down and the last line 1.2 s after it came up (W held 2.5 s), top speed %.1f km/h, fps %s"
                   % (moved, top, fps_range(after)))
        drive_fps = [d["fps"] for d in after]

        # reverse
        self.key_down("s")
        self.wait(2.0)
        self.key_up("s")
        self.wait(1.2)
        back = self.telemetry(self.fresh())
        returned = dist(after[-1], back[-1], "t") if back else 0.0
        self.check("truck reverses on S", returned > 0.5,
                   "moved %.2f m between the last line before S went down and the last line 1.2 s after it came up (S held 2 s)" % returned)

        # retry: both vehicles back on their start poses, the damage counters clean. The scripted rigs
        # and the spots the mouse clicks below are laid out for the start poses.
        self.tap("r")
        row, _ = self.wait_telemetry(lambda d: d["resets"] > 0, 3.0)
        home = dist(row, start, "t") if row else -1.0
        self.check("R after driving puts the truck back on its start pose", bool(row) and row["state"] == "Running" and home < 0.3,
                   "state=%s resets=%d, truck %.2f m from its start pose, reset %.2f ms" % (row["state"] if row else "?", row["resets"] if row else -1, home, row["resetMs"] if row else -1))

        # ---- rigging with a real mouse (task T04, defect D-TEST-1) --------------------
        self.tap("b")
        self.wait(1.2)
        build = self.telemetry(self.fresh())
        self.check("B opens Build mode", bool(build) and build[-1]["mode"] == "Build",
                   "mode=%s" % (build[-1]["mode"] if build else "?"))
        pick = self.wait_pick(3.0)
        self.check("Build mode reports its connection points on screen", bool(pick) and "winch" in pick and "target:rear" in pick and "spot:anchor" in pick,
                   "%d point(s)%s" % (len(pick or {}), (": " + ", ".join("%s=%d,%d" % (k, v[0], v[1]) for k, v in sorted(pick.items())[:6])) if pick else ""))
        if not pick:
            self.tap("b")
            return
        self.mouse_click(*pick["winch"])
        self.wait(0.5)
        self.shot("03a_mouse_on_the_winch")
        self.mouse_click(*pick["target:rear"])
        self.wait(1.4)
        row = self.telemetry(self.fresh())[-1]
        self.shot("03b_mouse_line_connected")
        self.check("real mouse: click the winch, then the tow hook - line connected", row["line"] == "on" and row["tools"] == 0 and row["winch"] == "Attached",
                   "line=%s tools=%d winch=%s (mouse at winch %d,%d and tow hook %d,%d in Unity pixels)"
                   % (row["line"], row["tools"], row["winch"], pick["winch"][0], pick["winch"][1], pick["target:rear"][0], pick["target:rear"][1]))

        # anchor tool: plant one on the verge past the safe zone (where the level's own rig puts it),
        # refuse one on the truck, refuse a third (two in the truck)
        self.tap("2")
        self.wait(1.2)
        pick = self.wait_pick(3.0)
        self.mouse_click(*pick["spot:anchor"])
        self.wait(1.4)
        row = self.telemetry(self.fresh())[-1]
        self.shot("03c_mouse_anchor_planted")
        self.check("real mouse: an anchor planted on the verge past the safe zone", row["tools"] == 1, "tools=%d" % row["tools"])
        self.mouse_click(*pick["truck"])
        self.wait(1.4)
        row = self.telemetry(self.fresh())[-1]
        self.check("real mouse: an anchor under the truck is refused", row["tools"] == 1, "tools=%d after clicking the truck" % row["tools"])
        self.mouse_click(*pick["spot:road"])
        self.wait(1.4)
        row = self.telemetry(self.fresh())[-1]
        two = row["tools"]
        self.mouse_click(*pick["spot:road2"])
        self.wait(1.4)
        row = self.telemetry(self.fresh())[-1]
        self.check("real mouse: no third anchor (two in the truck)", two == 2 and row["tools"] == 2, "tools=%d after two, %d after a third click" % (two, row["tools"]))

        # pulley tool: clip one onto the first anchor, route the line through it with the mouse
        self.tap("3")
        self.wait(1.2)
        pick = self.wait_pick(3.0)
        self.mouse_click(*pick["anchor0:attach"])
        self.wait(1.4)
        row = self.telemetry(self.fresh())[-1]
        self.shot("03d_mouse_pulley_clipped")
        self.check("real mouse: a pulley clipped onto the anchor", row["tools"] == 3, "tools=%d" % row["tools"])
        self.tap("1")
        self.wait(0.6)
        pick = self.wait_pick(3.0)
        for name in ("winch", "pulley0:sheave", "target:rear"):
            self.mouse_click(*pick[name])
            self.wait(0.5)
        self.wait(1.4)
        row = self.telemetry(self.fresh())[-1]
        self.shot("03e_mouse_line_through_pulley")
        self.check("real mouse: line routed winch -> pulley -> tow hook", row["line"] == "on" and row["tools"] == 3, "line=%s tools=%d" % (row["line"], row["tools"]))

        # undo takes the pulley back out, the line with it; the delete tool takes the anchor
        self.tap("z")
        self.wait(1.4)
        row = self.telemetry(self.fresh())[-1]
        self.check("undo removes the pulley and the line through it", row["tools"] == 2 and row["line"] == "none",
                   "tools=%d line=%s" % (row["tools"], row["line"]))
        self.tap("4")
        self.wait(0.6)
        pick = self.wait_pick(3.0)
        self.mouse_click(*pick["anchor0:attach"])
        self.wait(1.4)
        row = self.telemetry(self.fresh())[-1]
        self.shot("03f_mouse_anchor_deleted")
        self.check("delete tool: clicking the anchor removes it", row["tools"] == 1, "tools=%d" % row["tools"])
        # ---- the ramp tool: preview, refusals, the right-click turn, undo, the remove tool (task T04) ----
        # ghost in the telemetry: 0 none, 1 a valid preview, 2 an invalid one. Every spot is pointed at
        # with a real mouse; what the preview says and what the click does have to agree.
        self.tap("5")
        self.wait(1.0)
        pick = self.wait_pick(3.0)
        if not (pick and "spot:ramp" in pick and "spot:steep" in pick):
            self.check("ramp tool: Build mode reports the ramp spots", False, "points seen: %s" % ", ".join(sorted(pick or {})))
        else:
            anchor_left = row["tools"]
            self.mouse_hover(*pick["spot:ramp"])
            ghost, ramps, tools, _ = self.ghost_state()
            self.shot("03g_ramp_preview_valid")
            self.check("real mouse: pointing at flat road shows a valid ramp preview", ghost == 1 and ramps == 0,
                       "ghost=%s ramps=%s" % (ghost, ramps))
            self.mouse_click(*pick["spot:ramp"])
            ghost, ramps, tools, yaw = self.ghost_state()
            self.shot("03h_ramp_laid")
            self.check("real mouse: the click lays the ramp", ramps == 1 and tools == anchor_left + 1 and yaw == 0,
                       "ramps=%s tools=%s (anchor %s + ramp) rampYaw=%s" % (ramps, tools, anchor_left, yaw))
            for name, why in (("truck", "under the truck"), ("spot:steep", "on the steep shoulder"), ("spot:ramp", "on the first ramp")):
                self.mouse_hover(*pick[name])
                ghost, ramps, tools, _ = self.ghost_state()
                self.shot("03i_ramp_refused_" + name.replace(":", "_"))
                self.mouse_click(*pick[name])
                ghost2, ramps2, tools2, _ = self.ghost_state()
                self.check("real mouse: a ramp %s is refused (preview and click agree)" % why, ghost == 2 and ghost2 == 2 and ramps2 == 1 and tools2 == tools,
                           "ghost=%s before, %s after the click; ramps=%s tools=%s" % (ghost, ghost2, ramps2, tools2))
            self.mouse_hover(*pick["spot:ramp2"])
            self.mouse_right_click(*pick["spot:ramp2"])
            ghost, ramps, tools, yaw = self.ghost_state()
            self.check("real mouse: a right click turns the ramp preview by 15 degrees", ghost == 1 and abs(yaw - 15.0) < 0.01, "ghost=%s rampYaw=%s" % (ghost, yaw))
            self.shot("03j_ramp_turned")
            self.mouse_click(*pick["spot:ramp2"])
            ghost, ramps, tools, yaw = self.ghost_state()
            self.check("real mouse: a second ramp, turned 15 degrees, is laid beside the first", ramps == 2 and tools == anchor_left + 2, "ramps=%s tools=%s" % (ramps, tools))
            self.mouse_hover(*pick["spot:ramp3"])
            ghost, ramps, tools, _ = self.ghost_state()
            self.mouse_click(*pick["spot:ramp3"])
            ghost2, ramps2, tools2, _ = self.ghost_state()
            self.check("real mouse: no third ramp (two on the truck)", ghost == 2 and ghost2 == 2 and ramps2 == 2, "ghost=%s/%s ramps=%s" % (ghost, ghost2, ramps2))
            self.tap("z")
            ghost, ramps, tools, _ = self.ghost_state()
            self.check("undo takes the last ramp away", ramps == 1 and tools == anchor_left + 1, "ramps=%s tools=%s" % (ramps, tools))
            self.tap("4")
            self.wait(0.6)
            self.mouse_click(*pick["spot:ramp"])
            ghost, ramps, tools, _ = self.ghost_state()
            self.shot("03k_ramp_deleted")
            self.check("delete tool: clicking the ramp removes it", ramps == 0 and tools == anchor_left, "ramps=%s tools=%s" % (ramps, tools))
        self.tap("b")
        self.wait(1.2)
        drive_again = self.telemetry(self.fresh())[-1]
        self.check("B closes Build mode", drive_again["mode"] == "Drive", "mode=%s" % drive_again["mode"])

        # ---- the two reference solutions, three rescues each (task T05) ----------------
        # Four passes hold E until the mission ends, like a player who never lets go: since task T03
        # the winch stops pulling by itself once the car is in the safe zone, so this has to be worth
        # three stars. Two passes do what the HUD says once the car has arrived: release E.
        passes = []
        for number, index in enumerate((0, 1, 0, 1)):
            passes.append((index, "F8" if index == 0 else "F9", False, "04_winch%d_held" % (number + 1)))
        for index in (0, 1):
            passes.append((index, "F8" if index == 0 else "F9", True, "07_winch_released%d" % (index + 1)))
        wins = [0, 0]
        for index, key, release_at_zone, shot_name in passes:
            label = "solution %d" % (index + 1)
            how = "E released at the safe zone" if release_at_zone else "E held to the end"
            self.tap(key)
            self.wait(1.3)
            rigged = self.telemetry(self.fresh())
            applied = [e for e in self.chrome.console_since(0) if "[AutoTest] scripted solution %d" % (index + 1) in e["text"]]
            line_on = bool(rigged) and rigged[-1]["line"] == "on"
            self.check("%s (%s) rigs a winch line" % (label, how), line_on and applied and "applied=True" in applied[-1]["text"],
                       "line=%s, %s" % (rigged[-1]["line"] if rigged else "?", applied[-1]["text"] if applied else "no apply log"))
            car_before = rigged[-1] if rigged else start
            resets_before = rigged[-1]["resets"] if rigged else 0
            end, telem, released, seconds = self.winch_until_end(release_at_zone, self.args.winch_timeout, mid_shot=shot_name)
            peak = max([d["tension"] for d in telem] or [0.0])
            car_moved = dist(car_before, telem[-1], "c") if telem else 0.0
            won = end is not None and "Won" in end["text"]
            stars = int(re.search(r"stars=(\d)", end["text"]).group(1)) if end else -1
            # a pass described as "released" must have let go of E: it never passes with E still down
            let_go = released is not None
            ok = won and stars == 3 and peak > 1.0 and car_moved > 3.0 and (not release_at_zone or let_go)
            if ok:
                wins[index] += 1
            self.check("%s with %s completes the rescue with three stars" % (label, how), ok,
                       "%s; %.1f s of winching%s, peak tension %.1f kN, car moved %.1f m, fps %s"
                       % (end["text"].split(" solution=")[0] if end else "mission did not end within %ds" % self.args.winch_timeout,
                          seconds, (" (E released after %.1f s; the mission ended %.1f s later)" % (released, seconds - released)) if let_go else
                          (" (E was NOT released)" if release_at_zone else ""),
                          peak, car_moved, fps_range(telem)))
            in_zone = [d["t"] for d in telem if in_safe_zone(d)]
            self.notes.setdefault("rescues", []).append({
                "solution": label, "eReleased": release_at_zone, "releasedAfterS": released, "seconds": round(seconds, 1), "stars": stars,
                "peakTensionKN": round(peak, 1), "carMovedM": round(car_moved, 1), "fps": fps_range(telem),
                "missionEnd": end["text"].strip() if end else None,
                "loadedSeconds": sum(1 for d in telem if d["tension"] > 0.5),
                "atRatedPullSeconds": sum(1 for d in telem if d["tension"] >= 11.9),
                "stallSeconds": sum(1 for d in telem if d["stall"] == 1),
                "minSpoolM": min([d["spool"] for d in telem] or [0.0]),
                "tFirstInZone": in_zone[0] if in_zone else None, "tLastTelemetry": telem[-1]["t"] if telem else None})
            self.wait(1.0)
            self.shot(shot_name.replace("winch", "result") + "_panel")
            self.fresh()

            # retry. The gear stays. The rope wound in during the attempt is paid back out so nothing
            # pulls: in the 2026-12-12 build it stayed taut at the 12 kN limit and dragged the reset car
            # up the cliff while nobody touched a key. Both reference lines fit the rope from the
            # truck's spawn since task T03 (42 m; anchor_pulley needs 41 m), so both are kept.
            self.tap("r")
            row, retried = self.wait_telemetry(lambda d: d["resets"] > resets_before, 3.0)
            self.wait(1.0)
            retried.extend(self.telemetry(self.fresh()))
            idle_tension = max([d["tension"] for d in retried] or [-1.0])
            car_off = dist(start, retried[-1], "c") if retried else -1.0
            expect_tools = 2 if index == 1 else 0
            quiet = bool(row) and row["state"] == "Running" and retried[-1]["line"] == "on" and retried[-1]["tools"] == expect_tools \
                and idle_tension < 0.1 and car_off < 0.5
            self.check("retry after %s (%s): mission running again, rig kept, nothing pulling" % (label, how), quiet,
                       "state=%s resets=%d lastReset=%sms; line=%s tools=%d; idle tension max %.1f kN over %d telemetry line(s), car %.2f m from its start pose"
                       % (row["state"] if row else "?", row["resets"] if row else -1, row["resetMs"] if row else "?",
                          retried[-1]["line"] if retried else "?", retried[-1]["tools"] if retried else -1, idle_tension, len(retried), car_off))
            self.notes.setdefault("retries", []).append({
                "solution": label, "eReleased": release_at_zone, "line": retried[-1]["line"] if retried else None, "toolsKept": retried[-1]["tools"] if retried else None,
                "idleTensionKN": idle_tension, "carOffStartM": round(car_off, 2), "resetMs": row["resetMs"] if row else None})
            if index == 1 and release_at_zone:
                self.shot("07b_after_retry_solution2")
        self.check("each reference solution rescued the car three times", wins == [3, 3], "solution 1: %d, solution 2: %d" % tuple(wins))

        # ---- ten retries in a row (task T05) -------------------------------------------
        row, _ = self.wait_telemetry(lambda d: True, 2.5)
        resets_before = row["resets"] if row else 0
        slowest, missed = 0.0, 0
        for i in range(10):
            self.tap("r")
            row, _ = self.wait_telemetry(lambda d, n=resets_before + i + 1: d["resets"] == n, 3.0)
            if row is None or row["state"] != "Running":
                missed += 1
            elif row["resetMs"] > slowest:
                slowest = row["resetMs"]
        self.check("ten retries in a row: the mission is running again after each", missed == 0,
                   "resets %d -> %d, slowest reset %.2f ms (design: within 1 s), %d missed" % (resets_before, resets_before + 10, slowest, missed))
        self.notes["tenRetries"] = {"from": resets_before, "slowestResetMs": slowest, "missed": missed}

        # ---- overload on the lazy line from the spawn (task T03) ------------------------
        # A line straight from the truck's spawn drags the car into the guard rail below the road.
        # Holding E there is the overload case: stall at the rated pull, warning, then the cut-out.
        self.tap("b")
        self.wait(1.2)
        self.tap("1")          # the line tool: the remove tool was the last one picked
        self.wait(0.6)
        pick = self.wait_pick(3.0)
        if pick:
            self.mouse_click(*pick["winch"])
            self.wait(0.5)
            self.mouse_click(*pick["target:rear"])
            self.wait(1.4)
            lazy = self.telemetry(self.fresh())[-1]
            self.check("lazy line from the spawn rigged with the mouse", lazy["line"] == "on", "line=%s winch=%s" % (lazy["line"], lazy["winch"]))
            self.tap("b")
            self.wait(1.2)
            began = time.time()
            seen_rows, warned, shot, cut = [], False, False, None
            self.key_down("e")
            while time.time() - began < 45:
                rows = self.telemetry(self.fresh())
                seen_rows.extend(rows)
                # the overload warning (OVERLOAD n.n s on the tension meter): the winch's state says so.
                # The stall flag alone comes and goes while the car scrapes along (measured: first at 15 s,
                # the real jam at 33 s), so it is not what the screenshot shows.
                if not warned and any(d["winch"] == "Overload" for d in rows):
                    warned = True
                    self.wait(0.4)
                    self.shot("10_overload_warning")
                if any(d["line"] == "none" for d in rows):
                    cut = time.time() - began
                    break
                if not shot and time.time() - began > 8:
                    self.shot("10_overload_pull")
                    shot = True
                time.sleep(0.1)
            self.key_up("e")
            self.wait(0.8)
            self.shot("11_after_the_cutout")
            stalled = [d for d in seen_rows if d["stall"] == 1]
            overload = [d for d in seen_rows if d["winch"] == "Overload"]
            last = next((d for d in reversed(seen_rows) if d["line"] == "none"), None) or (seen_rows[-1] if seen_rows else None)
            self.check("lazy line: the winch stalls at the rated pull, warns and then lets go of the line",
                       cut is not None and warned and bool(overload) and last is not None and last["cutouts"] >= 1,
                       "%s; stalled from t=%s s, overload warning from t=%s s, line released %s s after E was pressed; peak %.1f kN; cut-outs %d"
                       % ("the line was released" if cut is not None else "the line was NOT released within 45 s",
                          ("%.0f" % stalled[0]["t"]) if stalled else "never", ("%.0f" % overload[0]["t"]) if overload else "never",
                          ("%.1f" % cut) if cut is not None else "-", max([d["tension"] for d in seen_rows] or [0.0]), last["cutouts"] if last else -1))
            self.notes["overload"] = {"releasedAfterS": round(cut, 1) if cut is not None else None,
                                      "stallFromT": stalled[0]["t"] if stalled else None, "warningFromT": overload[0]["t"] if overload else None,
                                      "peakTensionKN": max([d["tension"] for d in seen_rows] or [0.0]),
                                      "rows": len(seen_rows)}
        else:
            self.check("lazy line: the winch stalls at the rated pull, warns and then lets go of the line", False, "no connection points reported in Build mode")
            self.tap("b")
            self.wait(1.0)

        # the smallest size CrazyGames designs for
        self.viewport(907, 510)
        self.wait(1.5)
        small = json.loads(self.evaluate(READY_JS))
        self.shot("08_gameplay_907x510")
        canvas = small.get("canvas") or [0, 0, 0, 0]
        self.check("canvas fills the 907x510 viewport", canvas[2] == 907 and canvas[3] == 510,
                   "canvas css %sx%s, render %sx%s, inner %s" % (canvas[2], canvas[3], canvas[0], canvas[1], small.get("inner")))
        self.notes["fpsAt907x510"] = json.loads(self.evaluate(FPS_JS % 3000, await_promise=True, timeout=30))

        self.viewport(self.args.width, self.height)
        self.wait(1.5)
        large = json.loads(self.evaluate(READY_JS))
        self.shot("09_gameplay_%dx%d" % (self.width, self.height))
        self.notes["fpsAt%dx%d" % (self.width, self.height)] = json.loads(self.evaluate(FPS_JS % 3000, await_promise=True, timeout=30))
        canvas = large.get("canvas") or [0, 0, 0, 0]
        self.check("canvas fills the %dx%d viewport" % (self.width, self.height),
                   canvas[2] == self.width and canvas[3] == self.height,
                   "canvas css %sx%s, render %sx%s" % (canvas[2], canvas[3], canvas[0], canvas[1]))
        self.notes["driveFps"] = fps_range(drive_fps)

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

    # ---- scenario "failures": the mission lost and retried, ten times over (task T05) -------------
    def drive_towards(self, tx, tz, timeout, stop_within=1.0, limit_kmh=None, stuck_after=None, steer_below_kmh=None,
                      stop_when=None, dead_band_deg=8.0):
        """Hold W and steer toward a world point by the telemetry's heading (dead band of 8 degrees).
        Returns the last telemetry row, the game's end-of-mission line if the mission ended on the way
        (None otherwise) and whether it gave up because the truck stopped moving.
        limit_kmh: hold the brake whenever the truck is faster than that and let it off 5 km/h below.
        stuck_after: give up after this many seconds below 1.5 km/h (on its side, or against something).
        steer_below_kmh: steer only while slower than that (a fast descent is driven straight: full lock at
        45 km/h rolls the truck over, measured in the first trials of the failure route).
        stop_when: also stop as soon as this holds for the telemetry row (a position to pass, while the
        steering aims at a point farther on - the heading is then set by the far point, not by the place
        where the leg ends).
        dead_band_deg: heading error inside which the wheel is held straight.
        Steering by telemetry needs it four times a second (&telemetry=0.25). The recorder
        (web_record.Recording.drive_to) runs the same loop on its own clock."""
        began = time.time()
        steering, last, ended, braking, crawling, stuck = None, None, None, False, 0.0, False
        self.key_down("w")
        try:
            while time.time() - began < timeout:
                entries = self.fresh()
                rows = self.telemetry(entries)
                if rows:
                    last = rows[-1]
                for e in entries:
                    if "[Game] mission " in e["text"]:
                        ended = e["text"].strip()
                if ended or (last and (math.hypot(tx - last["tx"], tz - last["tz"]) < stop_within or (stop_when and stop_when(last)))):
                    break
                if last:
                    # the game reports the heading as atan2(forward.x, forward.z): 0 = +Z, 90 = +X
                    err = (math.degrees(math.atan2(tx - last["tx"], tz - last["tz"])) - last["yaw"] + 540.0) % 360.0 - 180.0
                    if steer_below_kmh is not None and last["speed"] > steer_below_kmh:
                        err = 0.0
                    want = "d" if err > dead_band_deg else ("a" if err < -dead_band_deg else None)
                    if want != steering:
                        if steering:
                            self.key_up(steering)
                        if want:
                            self.key_down(want)
                        steering = want
                    if limit_kmh is not None:
                        hold = last["speed"] > limit_kmh if not braking else last["speed"] > limit_kmh - 5.0
                        if hold != braking:
                            (self.key_down if hold else self.key_up)(" ")
                            braking = hold
                    if stuck_after is not None:
                        crawling = crawling + 0.02 if last["speed"] < 1.5 else 0.0
                        if time.time() - began > 3.0 and crawling >= stuck_after:
                            stuck = True
                            break
                time.sleep(0.02)
        finally:
            if steering:
                self.key_up(steering)
            if braking:
                self.key_up(" ")
            self.key_up("w")
        return last, ended, stuck

    def brake_below(self, kmh, timeout=5.0):
        """Hold Space until the telemetry reports the truck slower than `kmh`. Returns the last row."""
        began, last = time.time(), None
        self.key_down(" ")
        try:
            while time.time() - began < timeout:
                time.sleep(0.05)
                rows = self.telemetry(self.fresh())
                if rows:
                    last = rows[-1]
                    if last["speed"] <= kmh:
                        break
        finally:
            self.key_up(" ")
        return last

    def turn_to_heading(self, heading_deg, timeout, limit_kmh=None, stuck_after=None, stop_when=None, dead_band_deg=6.0):
        """Hold W and steer until the telemetry's heading is `heading_deg` (0 = +Z, 90 = +X), then hold it
        there, until `stop_when` holds for a telemetry row (or the timeout). The speed limit and the stuck
        rule are those of drive_towards. Returns the last row, the game's end-of-mission line if the mission
        ended on the way (None otherwise) and whether the truck stopped moving."""
        began = time.time()
        steering, last, ended, braking, crawling, stuck = None, None, None, False, 0.0, False
        self.key_down("w")
        try:
            while time.time() - began < timeout:
                entries = self.fresh()
                rows = self.telemetry(entries)
                if rows:
                    last = rows[-1]
                for e in entries:
                    if "[Game] mission " in e["text"]:
                        ended = e["text"].strip()
                if ended or (last and stop_when and stop_when(last)):
                    break
                if last:
                    err = (heading_deg - last["yaw"] + 540.0) % 360.0 - 180.0
                    want = "d" if err > dead_band_deg else ("a" if err < -dead_band_deg else None)
                    if want != steering:
                        if steering:
                            self.key_up(steering)
                        if want:
                            self.key_down(want)
                        steering = want
                    if limit_kmh is not None:
                        hold = last["speed"] > limit_kmh if not braking else last["speed"] > limit_kmh - 5.0
                        if hold != braking:
                            (self.key_down if hold else self.key_up)(" ")
                            braking = hold
                    if stuck_after is not None:
                        crawling = crawling + 0.02 if last["speed"] < 1.5 else 0.0
                        if time.time() - began > 3.0 and crawling >= stuck_after:
                            stuck = True
                            break
                time.sleep(0.02)
        finally:
            if steering:
                self.key_up(steering)
            if braking:
                self.key_up(" ")
            self.key_up("w")
        return last, ended, stuck

    def back_to_start(self, resets_before):
        """Press R and wait for the telemetry row of the reset (None if the game does not report one)."""
        self.tap("r")
        row, _ = self.wait_telemetry(lambda d, n=resets_before: d["resets"] > n, 3.0)
        self.wait(0.6)
        return row

    def lose_the_mission(self):
        """Drive the truck from its start pose off the cliff. Returns the game's end-of-mission line if the
        mission was lost (None otherwise), the seconds it took and why it stopped otherwise.

        The road's shoulder is too steep to drive off (the truck grounds on its edge), so the way down is
        the broken guardrail and the debris ramp (35 degrees), onto the scree bench the stranded car stands
        on, past the car on its +Z side and on over the edge of the bench. The mission is lost when the
        truck falls below the level's fail line (y < -18 m for L01; the valley floor is at -24 m).
        What the first trials showed, and what this does about it:
        - the gap in the guard rail is z -4..4 at x 3.35; the truck has to cross it square on, so the
          road part is taken at a set speed and the right turn is held on the heading (straight down
          the ramp) instead of being steered at a point: aimed at (21, 3.4) 3 of 8 runs caught the
          rail's end, and steered at (8, 1.2) on the ramp top the truck pointed 20-25 degrees
          up-slope and drifted 4-5 m to +Z down the ramp (8 of 17 drives on 2027-01-01 ended hung up
          on the ramp's edge or stalled on the scree past the bench);
        - braking on the ramp turns the truck around (it slid to a heading of 180 degrees once), so from
          the top of the ramp on there is neither brake nor steering: steered at 45 km/h it ended on its
          side on the bench in 1 of 3 runs, and driven straight it went over the edge in 4 of 4.
        The truck comes down the middle of the ramp: it shoves the stranded car off the bench on its
        way (the mission is then lost as TargetFell), scrapes past it or - on a line to +Z - passes it,
        and goes on over the edge of the bench (TruckFell). Both are losses by a fall."""
        began = time.time()
        stopped = "the mission was still running"
        last, lost, stuck = self.drive_towards(-2.5, -6.0, 12, limit_kmh=16.0, stuck_after=4.0)   # up the left side of the road
        if not lost and not stuck:
            self.brake_below(9)
            # a right turn held on the heading (90 = +X), not steered at a point on the ramp: it ends
            # pointing straight down the ramp. Steered at a point on the ramp top (8, 1.2), the truck
            # ended pointing 20-25 degrees up-slope - the line from the gap to that point - and drifted
            # 4-5 m to +Z on the way down (2027-01-01: 8 of 17 drives ended hung up on the ramp's +Z
            # edge or stalled on the scree past the bench).
            last, lost, stuck = self.turn_to_heading(90.0, 10, limit_kmh=12.0, stuck_after=4.0,
                                                     stop_when=lambda d: d["tx"] > 6.3, dead_band_deg=6.0)
            stopped = "stuck before the top of the ramp"
        if not lost and not stuck:
            last, lost, stuck = self.drive_towards(46.0, 2.6, 25, stuck_after=4.0, steer_below_kmh=22.0)
            stopped = "stuck on the way down"
        if not lost and not stuck:
            # it has left the bench by now; the run down to the fail line takes a moment
            line, _ = self.wait_for_text("[Game] mission ", 12.0)
            lost = line["text"].strip() if line else None
        if lost:
            stopped = None
        elif last:
            stopped += " (truck at x=%.1f y=%.1f z=%.1f, %.0f km/h)" % (last["tx"], last["ty"], last["tz"], last["speed"])
        return lost, round(time.time() - began, 1), stopped

    def scenario_failures(self):
        """Lose the mission and retry, as many times as --failures says (ten by default).

        Every run starts from the start pose, so it is the same drive every time. A run that does not end
        in the loss (the truck stuck, or still rolling after 12 s) is retried from the start pose; the
        attempts are recorded with the outcome, and a cycle only passes when the mission was lost by a fall."""
        self.wait(2.0)
        first = self.telemetry(self.fresh())
        self.check("level loads and reports telemetry", bool(first),
                   (("%d telemetry line(s); state=%s mode=%s" % (len(first), first[-1]["state"], first[-1]["mode"])) if first
                    else "no [AutoTest] line within 2 s of the game being ready (is ?autotest=1 in the URL?)"))
        if not first:
            return
        start = first[-1]
        total = self.args.failures
        outcomes = []
        for i in range(1, total + 1):
            row, _ = self.wait_telemetry(lambda d: True, 2.0)
            resets = (row or start)["resets"]
            attempts = []
            lost, after = None, []
            for attempt in range(1, 5):
                # from the start pose (the first cycle starts there; the reset makes every cycle the same)
                row = self.back_to_start(resets)
                resets = row["resets"] if row else resets
                lost, seconds, stopped = self.lose_the_mission()
                attempts.append({"attempt": attempt, "seconds": seconds, "lost": lost, "stopped": stopped})
                if lost:
                    break
            # the first telemetry row after the loss: the state the game has gone to and where the truck is
            row, rows = self.wait_telemetry(lambda d: d["state"] != "Running", 3.0)
            fell = next((d for d in rows if d["state"] != "Running"), None)
            reason = re.search(r"fail=(\w+)", lost or "")
            kind = reason.group(1) if reason else None
            # the mission is lost when a body falls below the fail line: the truck's, or the stranded car's
            # when the truck shoves it off the bench on its way down
            below = {"TruckFell": "ty", "TargetFell": "cy"}.get(kind)
            ok = bool(lost) and "Lost" in lost and below is not None and fell is not None and fell[below] < -18.0
            self.wait(1.0)          # the result panel
            if i == 1 or i == total:
                self.shot("F%02d_failure_panel" % i)
            final = attempts[-1]
            detail = "%s; %s, the %s is at y = %s m in the first line after the loss (fail line -18 m), %d attempt%s, %.1f s in the last one" % (
                lost or "the mission was NOT lost", kind or "no reason in the line",
                "truck" if below == "ty" else "stranded car", ("%.2f" % fell[below]) if (fell and below) else "?",
                len(attempts), "" if len(attempts) == 1 else "s", final["seconds"])
            if not lost:
                detail += " (%s)" % (final["stopped"] or "?")
            self.check("failure %d of %d: the truck driven off the cliff ends the mission" % (i, total), ok, detail)
            # the retry: the mission running again, the truck on its start pose, nobody touching a key
            resets = (row or {"resets": resets})["resets"]
            row = self.back_to_start(resets)
            self.wait_telemetry(lambda d: True, 1.5)
            home = dist(row, start, "t") if row else -1.0
            car_home = dist(row, start, "c") if row else -1.0
            back = bool(row) and row["state"] == "Running" and home < 0.3 and car_home < 0.5
            self.check("retry %d of %d: R puts both vehicles back on their start poses and the mission running" % (i, total), back,
                       "state=%s resets=%s, truck %.2f m and car %.2f m from their start poses, reset %s ms"
                       % (row["state"] if row else "?", row["resets"] if row else "?", home, car_home, row["resetMs"] if row else "?"))
            if i == 1:
                self.shot("F%02d_after_retry" % i)
            outcomes.append({"failure": i, "ok": ok, "retryOk": back, "attempts": attempts, "line": lost, "kind": kind,
                             "truckY": fell["ty"] if fell else None, "carY": fell["cy"] if fell else None,
                             "resetMs": row["resetMs"] if row else None, "truckOffStartM": round(home, 2),
                             "carOffStartM": round(car_home, 2)})
        self.notes["failures"] = outcomes
        self.check("%d failures and %d retries in a row" % (total, total),
                   all(o["ok"] and o["retryOk"] for o in outcomes),
                   "%d of %d cycles ended in the mission being lost by a fall (%s); %d of %d retries put the mission back on its start pose; "
                   "%d attempt(s) in total, slowest reset %s ms"
                   % (sum(1 for o in outcomes if o["ok"]), total,
                      ", ".join("%s %d" % (k, sum(1 for o in outcomes if o["kind"] == k)) for k in ("TruckFell", "TargetFell")),
                      sum(1 for o in outcomes if o["retryOk"]), total,
                      sum(len(o["attempts"]) for o in outcomes), "%.2f" % max([o["resetMs"] or 0.0 for o in outcomes])))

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
            if self.args.scenario in ("l01", "failures") and "autotest=1" not in url:
                url += ("&" if "?" in url else "?") + "autotest=1"
            if self.args.scenario == "failures" and "telemetry=" not in url:
                url += "&telemetry=0.25"        # it steers by the telemetry: four lines a second
            console = None
            try:
                state = self.load(url)
                print("loaded: %s in %s ms (load event %s ms, gameplayStart %s ms); canvas %s"
                      % (url, self.timings.get("unityReadyMs"), self.timings.get("loadEventMs"), self.timings.get("gameplayStartMs"), state.get("canvas")), flush=True)
                if self.args.scenario == "l01":
                    self.scenario_l01()
                elif self.args.scenario == "failures":
                    self.scenario_failures()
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
    ap.add_argument("--scenario", default="l01", choices=["l01", "failures", "load"])
    ap.add_argument("--failures", type=int, default=10, help="scenario 'failures': how many times to lose the mission and retry")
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
