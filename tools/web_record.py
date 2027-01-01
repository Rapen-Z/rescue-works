#!/usr/bin/env python3
"""Record the Web build being played: every frame Chrome draws, with its timestamp.

Usage:
  python3 -I tools/web_record.py <url> --out <dir> [--width 1280 --height 720] [--chrome <path]]

Drives a separate headless Chrome through the DevTools protocol exactly like web_smoke.py,
asks the page for a screencast (Page.startScreencast) before it navigates, and plays the first
level with real key and mouse events, in one take:

  cold start (the loading screen is part of the recording)
  -> driving on the road: forward, brake, reverse, steering left and right, a reverse turn
  -> failure: the truck is driven through the broken guardrail and straight down the debris ramp into the
     stranded car, which is knocked off the bench (the truck goes over the edge with it), then retry (R)
  -> Build mode (B) and the line rigged with a real mouse: click the winch, click the tow hook
  -> scripted solution 1 (self-test key F8), winch with E held to the end, result panel, retry
  -> scripted solution 2 (F9), winch, result panel, retry.

The scripted rigs only replace the mouse clicks of the rigging; the driving, winching, retrying
and the mouse rigging are ordinary input events. Steering through the gap is closed loop on the
game's telemetry, so the URL carries a telemetry period of 0.25 s.

Output in <out>: frames/fNNNNNN.jpg (one per frame Chrome produced), frames.json (timestamps,
frame size, the moment each step started, the game's telemetry rows and an analysis of the drive),
telemetry.jsonl and console.jsonl. Nothing is encoded here; use tools/encode_recording.py
(Blender) to turn the take into an MP4, so a take can be re-encoded at another size or frame
rate without recording again.
It needs the self-test mode: the URL has to carry "?autotest=1".
"""
import argparse
import base64
import json
import math
import os
import queue
import re
import shutil
import sys
import tempfile
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import web_smoke  # noqa: E402

ROAD_SPEED_LIMIT_KMH = 56.0     # the truck's limit is 15 m/s; a little above it is tolerated on a slope


class RecordingChrome(web_smoke.Chrome):
    """web_smoke.Chrome that writes screencast frames to disk as they arrive.

    Frames must be acknowledged from the main thread: the reader thread that dispatches events
    cannot wait for the answer to its own request, so it only queues the acknowledgements.
    """

    def __init__(self, path, profile, width, height, stderr_log, frame_dir):
        self.frame_dir = frame_dir
        self.acks = queue.Queue()
        self.frames = []
        super().__init__(path, profile, width, height, stderr_log)

    def _dispatch(self, msg):
        if msg.get("method") == "Page.screencastFrame":
            params = msg["params"]
            index = len(self.frames)
            name = "f%06d.jpg" % index
            with open(os.path.join(self.frame_dir, name), "wb") as fh:
                fh.write(base64.b64decode(params["data"]))
            self.frames.append({"i": index, "t": params.get("metadata", {}).get("timestamp"), "file": name})
            self.acks.put(params["sessionId"])
            return
        super()._dispatch(msg)


class Recording(web_smoke.Smoke):
    def __init__(self, args):
        web_smoke.Smoke.__init__(self, args)
        self.profile = None
        self.marks = []
        self.t0 = None
        self.rows = []            # every telemetry row of the take, with its wall-clock time
        self.mission_lines = []   # the game's end-of-mission console lines, in order
        self.failure = None
        self.ramps = 0
        self.failure_tries = 0

    def start(self):
        self.profile = tempfile.mkdtemp(prefix="rw_record_")
        frame_dir = os.path.join(self.out, "frames")
        if not os.path.isdir(frame_dir):
            os.makedirs(frame_dir)
        self.chrome = RecordingChrome(self.args.chrome, self.profile, self.width, self.height,
                                      os.path.join(self.out, "chrome_stderr.log"), frame_dir)
        targets = self.chrome.call("Target.getTargets")["targetInfos"]
        page = next(t for t in targets if t.get("type") == "page")
        self.sid = self.chrome.call("Target.attachToTarget", {"targetId": page["targetId"], "flatten": True})["sessionId"]
        for domain in ("Page.enable", "Runtime.enable", "Log.enable"):
            self.chrome.call(domain, session=self.sid)
        self.viewport(self.width, self.height)
        self.chrome.call("Emulation.setFocusEmulationEnabled", {"enabled": True}, session=self.sid)

    def stop(self):
        if self.profile and os.path.isdir(self.profile):
            shutil.rmtree(self.profile, ignore_errors=True)

    # ---- recording helpers ---------------------------------------------------------
    def pump(self, seconds):
        """Wait while acknowledging frames, so the screencast keeps flowing."""
        end = time.time() + seconds
        while True:
            self.ack()
            self.collect()
            left = end - time.time()
            if left <= 0:
                break
            time.sleep(min(0.01, left))

    def ack(self):
        while True:
            try:
                self.chrome.call("Page.screencastFrameAck", {"sessionId": self.chrome.acks.get_nowait()},
                                 session=self.sid, timeout=10)
            except queue.Empty:
                return

    def collect(self):
        """Console entries that arrived since the last look. The telemetry rows among them are stamped with
        the take's clock and kept, and the game's end-of-mission lines are counted. Everything that waits
        for the game looks at what this returns: pumping the screencast drains the console, so a waiter
        that read the console itself would find it empty."""
        entries = self.fresh()
        for d in self.telemetry(entries):
            d["wall"] = round(time.time() - self.t0, 3) if self.t0 else None
            self.rows.append(d)
        for e in entries:
            if "[Game] mission " in e["text"]:
                self.mission_lines.append(e)
        return entries

    def mark(self, label):
        self.collect()
        self.marks.append({"label": label, "t": round(time.time() - self.t0, 3) if self.t0 else None,
                           "frame": len(self.chrome.frames)})

    def hold(self, key, seconds):
        self.key_down(key)
        self.pump(seconds)
        self.key_up(key)

    def tap(self, key):
        self.key_down(key)
        self.pump(0.08)
        self.key_up(key)

    def wait_pick(self, timeout):
        """Connection points on screen as the game reports them in Build mode (None if it does not)."""
        end = time.time() + timeout
        while time.time() < end:
            for e in self.collect():
                points = self.pick_points(e["text"])
                if points:
                    return points
            self.ack()
            time.sleep(0.1)
        return None

    def wait_mission_end_logged(self, timeout):
        """The game's end-of-mission line within `timeout` (None if the mission does not end)."""
        return self.wait_mission_end_line(len(self.mission_lines), timeout)

    def wait_mission_end_line(self, seen, timeout):
        end = time.time() + timeout
        while time.time() < end:
            self.pump(0.05)
            if len(self.mission_lines) > seen:
                return self.mission_lines[-1]
        return None

    def wait_mission_end(self, release_at_zone, timeout):
        """Hold E until the mission ends; let go as soon as the car's centre is in the safe zone when asked."""
        began = time.time()
        began_wall = round(began - self.t0, 3) if self.t0 else None
        end, released, shot = None, None, False
        seen = len(self.mission_lines)
        self.key_down("e")
        while time.time() - began < timeout and end is None:
            if len(self.mission_lines) > seen:
                end = self.mission_lines[-1]
            if not shot and time.time() - began > 8.0:
                self.mark("winching: the car is coming up the debris ramp")
                shot = True
            self.pump(0.05)
            if release_at_zone and released is None and any(d["winch"] == "Attached" and d["tension"] > 0.2 for d in self.rows if d["wall"] >= began_wall):
                self.key_up("e")
                released = round(time.time() - began, 2)
                self.mark("E released: the car is in the safe zone")
        if released is None:
            self.key_up("e")
        return end, released

    # ---- closed-loop driving on the telemetry -----------------------------------------
    def drive_to(self, tx, tz, timeout, stop_within=1.0, limit_kmh=None, stuck_after=None, steer_below_kmh=None):
        """Hold W and steer toward a world point by the telemetry's heading (dead band of 8 degrees).
        Returns the last telemetry row, the game's end-of-mission line if the mission ended on the way
        (None otherwise) and whether it gave up because the truck stopped moving. The route parameters
        are those of web_smoke's failures scenario (drive_towards), which this take follows:
        limit_kmh: hold the brake whenever the truck is faster than that and let it off 5 km/h below.
        stuck_after: give up after this many seconds below 1.5 km/h (on its side, or against something).
        steer_below_kmh: steer only while slower than that (a fast descent is driven straight).
        Pumping the screencast drains the console, so the telemetry is read from collect(), not fresh()."""
        began = time.time()
        steering, braking, crawling, last, ended, stuck = None, False, 0.0, None, None, False
        seen = len(self.mission_lines)
        self.key_down("w")
        try:
            while time.time() - began < timeout:
                self.pump(0.02)
                if len(self.mission_lines) > seen:
                    ended = self.mission_lines[-1]
                    break
                if self.rows:
                    last = self.rows[-1]
                if last:
                    if math.hypot(tx - last["tx"], tz - last["tz"]) < stop_within:
                        break
                    # the game reports the heading as atan2(forward.x, forward.z): 0 = +Z, 90 = +X
                    err = (math.degrees(math.atan2(tx - last["tx"], tz - last["tz"])) - last["yaw"] + 540.0) % 360.0 - 180.0
                    if steer_below_kmh is not None and last["speed"] > steer_below_kmh:
                        err = 0.0
                    want = "d" if err > 8.0 else ("a" if err < -8.0 else None)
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
        finally:
            if steering:
                self.key_up(steering)
            if braking:
                self.key_up(" ")
            self.key_up("w")
        return last, ended, stuck

    def turn_to_heading(self, heading_deg, timeout, limit_kmh=None, stuck_after=None, stop_when=None, dead_band_deg=6.0):
        """Hold W and steer until the telemetry's heading is `heading_deg` (0 = +Z, 90 = +X), then hold it
        there, until `stop_when` holds for a telemetry row (or the timeout). Same parameters as drive_to."""
        began = time.time()
        steering, braking, crawling, last, ended, stuck = None, False, 0.0, None, None, False
        seen = len(self.mission_lines)
        self.key_down("w")
        try:
            while time.time() - began < timeout:
                self.pump(0.02)
                if len(self.mission_lines) > seen:
                    ended = self.mission_lines[-1]
                    break
                if self.rows:
                    last = self.rows[-1]
                if last:
                    if stop_when and stop_when(last):
                        break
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
        finally:
            if steering:
                self.key_up(steering)
            if braking:
                self.key_up(" ")
            self.key_up("w")
        return last, ended, stuck

    def brake_to(self, kmh, timeout=5.0):
        """Hold Space until the truck is slower than `kmh`."""
        began = time.time()
        self.key_down(" ")
        try:
            while time.time() - began < timeout:
                self.pump(0.05)
                if self.rows and self.rows[-1]["speed"] <= kmh:
                    break
        finally:
            self.key_up(" ")

    # ---- the take --------------------------------------------------------------------
    def take(self):
        self.t0 = time.time()
        self.mark("cold start: the page is navigated")
        self.chrome.loaded_at = None
        mark = len(self.chrome.console)
        self.nav_at = time.time()
        self.chrome.call("Page.navigate", {"url": self.args.url}, session=self.sid)
        deadline = time.time() + self.args.load_timeout
        state = {}
        while time.time() < deadline:
            self.pump(0.05)
            state = json.loads(self.evaluate(web_smoke.READY_JS))
            if state.get("done"):
                break
            if state.get("warning"):
                raise RuntimeError("page reports a start-up error: " + state["warning"])
        self.timings["unityReadyMs"] = round((time.time() - self.nav_at) * 1000)
        self.seen = mark
        self.mark("loaded: the level is playable")
        self.pump(2.5)

        # driving on the road (task T02): forward, brake, reverse, steering both ways, a reverse turn
        self.mark("driving: forward (W)")
        self.hold("w", 2.6)
        self.mark("driving: brake (Space)")
        self.hold(" ", 1.4)
        self.mark("driving: reverse (S)")
        self.hold("s", 1.8)
        self.pump(0.6)
        self.mark("driving: steer left (W + A), then right (W + D)")
        self.key_down("w")
        self.pump(0.8)
        self.key_down("a")
        self.pump(1.3)
        self.key_up("a")
        self.key_down("d")
        self.pump(2.6)
        self.key_up("d")
        self.pump(0.8)
        self.key_up("w")
        self.pump(0.4)
        self.mark("driving: reverse turn (S + A)")
        self.key_down("s")
        self.pump(0.6)
        self.key_down("a")
        self.pump(1.6)
        self.key_up("a")
        self.key_up("s")
        self.hold(" ", 1.2)
        self.mark("driving: stopped")

        # failure: through the broken guardrail and straight down the debris ramp into the stranded car,
        # which is knocked off the bench it stands on (and the truck goes on over the edge with it). The
        # road's shoulder itself is too steep to drive off (the truck grounds on its edge), so this is the
        # way down. The mission is lost when a body falls below the fail line (y < -18 m; the valley floor
        # is at -24 m): TargetFell when the car goes first, TruckFell when only the truck does; then the
        # player retries (T05).
        # The route is web_smoke.py's failures scenario (lose_the_mission): up the left side of the road at
        # 16 km/h, a right turn held on the heading so that it ends pointing straight down the ramp, then
        # neither brake nor steering. A turn steered at a point on the ramp top left the truck pointing
        # 20-25 degrees up-slope, and it drifted to the ramp's +Z edge or stalled on the scree past the
        # bench in about half of the drives. A drive that does not end in the loss is taken again from the
        # start pose (R), at most three times; every try is marked.
        self.mark("failure: driving up to the broken guardrail (from the start pose)")
        self.tap("r")
        self.pump(2.0)
        last, ended, stuck, tries = None, None, False, 0
        for attempt in range(1, 4):
            tries = attempt
            last, ended, stuck = self.drive_to(-2.5, -6.0, 12, limit_kmh=16.0, stuck_after=4.0)
            if not ended and not stuck:
                self.brake_to(9)
                last, ended, stuck = self.turn_to_heading(90.0, 10, limit_kmh=12.0, stuck_after=4.0,
                                                          stop_when=lambda d: d["tx"] > 6.3, dead_band_deg=6.0)
            if not ended and not stuck:
                if attempt == 1:
                    self.mark("failure: down the debris ramp, into the stranded car")
                last, ended, stuck = self.drive_to(46.0, 2.6, 25, stuck_after=4.0, steer_below_kmh=22.0)
            if ended or not stuck:
                break
            where = (" (x=%.1f y=%.1f z=%.1f)" % (last["tx"], last["ty"], last["tz"])) if last else ""
            self.mark("failure run %d: the truck stopped on the way down%s - retry (R)" % (attempt, where))
            self.tap("r")
            self.pump(2.5)
        self.failure_tries = tries
        # the truck may be lost anywhere on the way down, so the whole run counts
        self.failure = ended if ended else self.wait_mission_end_logged(12)
        off = self.rows[-1] if self.rows else None
        self.mark("failure: the truck is off the road (y=%s, %s)" % (("%.2f" % off["ty"]) if off else "?", off["state"] if off else "?"))
        self.pump(3.0)
        self.mark("retry after the failure (R)")
        self.tap("r")
        self.pump(3.0)

        # Build mode and a real mouse: click the winch, click the tow hook (task T04, defect D-TEST-1)
        self.mark("build mode (B)")
        self.tap("b")
        self.pump(1.5)
        pick = self.wait_pick(3.0)
        rigged = None
        if pick:
            self.mark("mouse: click the winch on the back of the truck")
            self.mouse_click(*pick["winch"])
            self.pump(1.0)
            self.mark("mouse: click the car's tow hook - line connected")
            self.mouse_click(*pick["target:rear"])
            self.pump(2.5)
            self.collect()
            rigged = self.rows[-1]["line"] if self.rows else None
            # the ramp tool (task T04): the preview follows the mouse, a click lays the ramp, undo takes it back
            self.mark("ramp tool (5): the preview follows the mouse")
            self.tap("5")
            self.pump(1.0)
            pick = self.wait_pick(3.0)
            self.ramps = 0
            if pick and "spot:ramp" in pick:
                self.mouse_hover(*pick["spot:ramp"])
                self.pump(1.6)
                self.mark("mouse: click - the ramp is laid")
                self.mouse_click(*pick["spot:ramp"])
                self.pump(1.6)
                self.collect()
                self.ramps = self.rows[-1]["ramps"] if self.rows else 0
                self.mouse_hover(*pick["truck"])
                self.pump(1.6)
                self.mark("mouse: under the truck the preview is refused")
                self.pump(1.0)
                self.mark("undo (Z)")
                self.tap("z")
                self.pump(1.2)
        self.mark("back to driving (B)")
        self.tap("b")
        self.pump(1.2)

        results = []
        for key, name in (("F8", "solution 1: direct pull"), ("F9", "solution 2: anchor and pulley")):
            self.mark("rig " + name + " (self-test key " + key + ")")
            self.tap(key)
            self.pump(2.0)
            self.collect()
            before = self.rows[-1] if self.rows else None
            self.mark("winch in (hold E to the end)")
            end, released = self.wait_mission_end(False, self.args.winch_timeout)
            self.collect()
            last = self.rows[-1] if self.rows else None
            results.append({"solution": name, "missionEnd": end["text"].strip() if end else None, "eReleasedAfterS": released,
                            "lineWhenRigged": before["line"] if before else None,
                            "winchStateAtEnd": last["winch"] if last else None,
                            # from the game's result line: the telemetry's stars are still 0 on the last line before it
                            "stars": int(m.group(1)) if end and (m := re.search(r"stars=(\d)", end["text"])) else None,
                            })
            self.pump(1.0)
            self.mark("result panel")
            self.pump(3.5)
            self.mark("retry (R)")
            self.tap("r")
            self.pump(3.5)
        self.mark("end of the take")
        self.pump(0.5)
        for e in self.chrome.console_since(0):
            if "[Platform] gameplayStart" in e["text"]:
                self.timings["gameplayStartMs"] = round((e["at"] - self.nav_at) * 1000)
                break
        return results, state, rigged


def analyze(rows, marks):
    """What the telemetry says about the drive (task T02: no lasting clipping, jitter or runaway speed)."""
    def between(a, b):
        ta = next((m["t"] for m in marks if m["label"].startswith(a)), None)
        tb = next((m["t"] for m in marks if m["label"].startswith(b)), None)
        if ta is None or tb is None:
            return []
        return [r for r in rows if r["wall"] is not None and ta <= r["wall"] <= tb]

    out = {"rows": len(rows), "periodS": None}
    road = between("driving: forward", "failure: driving up")
    if len(road) > 2:
        speeds = [r["speed"] for r in road]
        heights = [r["ty"] for r in road]
        jumps, spins, worst = [], [], 0.0
        for a, b in zip(road, road[1:]):
            dt = b["wall"] - a["wall"]
            step = math.hypot(b["tx"] - a["tx"], b["tz"] - a["tz"])
            # a row may move as far as its speed allows in the time between rows (the faster of the two:
            # a row sampled after a brake reads low), plus the sampling slop
            jumps.append(step - max(a["speed"], b["speed"]) / 3.6 * max(dt, 0.05) - 0.15)
            spins.append(abs((b["yaw"] - a["yaw"] + 540.0) % 360.0 - 180.0))
            worst = max(worst, dt)
        periods = [b["wall"] - a["wall"] for a, b in zip(road, road[1:])]
        out["road"] = {
            "rows": len(road), "seconds": round(road[-1]["wall"] - road[0]["wall"], 2),
            "topSpeedKmh": round(max(speeds), 1),
            "truckHeightMinM": round(min(heights), 3), "truckHeightMaxM": round(max(heights), 3),
            "largestStepBeyondSpeedM": round(max(jumps), 3),
            "largestHeadingStepDeg": round(max(spins), 1),
            "telemetryPeriodMinS": round(min(periods), 3), "telemetryPeriodMaxS": round(max(periods), 3),
            "longestStallS": round(worst, 3),
            "fpsMin": round(min(r["fps"] for r in road)), "fpsMax": round(max(r["fps"] for r in road)),
            "truckXYawRangeDeg": [round(min(r["yaw"] for r in road), 1), round(max(r["yaw"] for r in road), 1)],
            "distanceM": round(sum(math.hypot(b["tx"] - a["tx"], b["tz"] - a["tz"]) for a, b in zip(road, road[1:])), 2),
            "hiddenOccludersMax": max(r.get("hidden", 0) for r in road),
        }
        out["checks"] = {
            "speedWithinLimit": max(speeds) <= ROAD_SPEED_LIMIT_KMH,
            "truckStaysOnTheRoadSurface": min(heights) > -0.35 and max(heights) < 0.6,
            "noJumpsBeyondTheSpeed": max(jumps) < 0.5,
            "telemetryKeptFlowing": worst < 1.0,
        }
    off = [m for m in marks if m["label"].startswith("failure: the truck is off the road")]
    retry = [m for m in marks if m["label"].startswith("retry after the failure")]
    if off and retry:
        down = [r for r in rows if r["wall"] is not None and off[0]["t"] - 1.0 <= r["wall"] <= off[0]["t"] + 2.0]
        back = [r for r in rows if r["wall"] is not None and retry[0]["t"] <= r["wall"] <= retry[0]["t"] + 3.0]
        if down and back:
            out["failure"] = {"truckWhenOffTheRoad": [round(down[-1]["tx"], 2), round(down[-1]["ty"], 2), round(down[-1]["tz"], 2)],
                              "lowestTruckY": round(min(r["ty"] for r in down), 2),
                              "truckAfterRetry": [round(back[-1]["tx"], 2), round(back[-1]["ty"], 2), round(back[-1]["tz"], 2)],
                              "resetsAfterRetry": back[-1]["resets"], "stateAfterRetry": back[-1]["state"]}
            out.setdefault("checks", {})["truckLeftTheRoad"] = min(r["ty"] for r in down) < -0.5
            out["checks"]["retryPutTheTruckBackOnTheRoad"] = abs(back[-1]["ty"]) < 0.2 and back[-1]["state"] == "Running"
    winch = [r for r in rows if r["line"] == "on" and r["tension"] > 0.5]
    if winch:
        out["winch"] = {"loadedRows": len(winch), "peakTensionKN": round(max(r["tension"] for r in winch), 1),
                        "stallRows": sum(1 for r in rows if r["stall"] == 1),
                        "overloadRows": sum(1 for r in rows if r["winch"] == "Overload"),
                        "cutouts": max(r["cutouts"] for r in rows),
                        "retractingRows": sum(1 for r in rows if r["winch"] == "Retracting"),
                        "attachedRowsWhileTaut": sum(1 for r in rows if r["winch"] == "Attached" and r["tension"] > 0.5)}
        out.setdefault("checks", {})["noOverloadDuringTheReferenceRescues"] = out["winch"]["overloadRows"] == 0
    return out


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("url")
    ap.add_argument("--out", required=True)
    ap.add_argument("--width", type=int, default=1280)
    ap.add_argument("--height", type=int, default=720)
    ap.add_argument("--chrome", default=web_smoke.DEFAULT_CHROME)
    ap.add_argument("--load-timeout", type=int, default=120)
    ap.add_argument("--winch-timeout", type=int, default=120)
    ap.add_argument("--quality", type=int, default=85, help="JPEG quality of the captured frames")
    ap.add_argument("--every-nth-frame", type=int, default=1)
    args = ap.parse_args(argv)
    if "autotest=1" not in args.url:
        sys.exit("the recording needs the self-test mode: add ?autotest=1 to the URL")
    if "telemetry=" not in args.url:
        args.url += ("&" if "?" in args.url else "?") + "telemetry=0.25"
    if not os.path.isdir(args.out):
        os.makedirs(args.out)
    rec = Recording(args)
    code = 1
    try:
        rec.start()
        rec.chrome.call("Page.startScreencast", {"format": "jpeg", "quality": args.quality, "maxWidth": args.width,
                                                 "maxHeight": args.height, "everyNthFrame": args.every_nth_frame},
                       session=rec.sid)
        results, ready, rigged = rec.take()
        rec.chrome.call("Page.stopScreencast", session=rec.sid)
        frames = rec.chrome.frames
        stamps = [f["t"] for f in frames if f["t"] is not None]
        analysis = analyze(rec.rows, rec.marks)
        analysis["checks"]["mouseRiggedTheLine"] = rigged == "on"
        analysis["rampsLaidByMouse"] = getattr(rec, "ramps", 0)
        analysis["checks"]["mouseLaidARamp"] = analysis["rampsLaidByMouse"] >= 1
        analysis["failureLine"] = rec.failure["text"].strip() if getattr(rec, "failure", None) else None
        analysis["failureTries"] = getattr(rec, "failure_tries", 0)
        analysis["checks"]["missionWasLostByAFall"] = bool(analysis["failureLine"]) and "Lost" in analysis["failureLine"] and "Fell" in analysis["failureLine"]
        analysis["checks"]["bothRescuesWon"] = bool(results) and all(r["missionEnd"] and "Won" in r["missionEnd"] for r in results)
        summary = {
            "url": args.url, "when": time.strftime("%Y-%m-%d %H:%M:%S"), "width": args.width, "height": args.height,
            "frameCount": len(frames), "frames": frames,
            "seconds": (round(stamps[-1] - stamps[0], 2) if len(stamps) > 1 else 0),
            "averageFps": (round((len(stamps) - 1) / (stamps[-1] - stamps[0]), 1) if len(stamps) > 1 and stamps[-1] > stamps[0] else None),
            "timingsMs": rec.timings, "readyState": ready,
            "results": results, "mouseRiggedLine": rigged, "marks": rec.marks, "analysis": analysis,
            "telemetryRows": len(rec.rows),
        }
        json.dump(summary, open(os.path.join(args.out, "frames.json"), "w"), indent=1)
        with open(os.path.join(args.out, "telemetry.jsonl"), "w", encoding="utf-8") as fh:
            for r in rec.rows:
                fh.write(json.dumps(r) + "\n")
        with open(os.path.join(args.out, "console.jsonl"), "w", encoding="utf-8") as fh:
            for e in rec.chrome.console_since(0):
                fh.write(json.dumps({k: v for k, v in e.items() if k != "at"}) + "\n")
        print("recorded %d frames over %.1f s (%.1f fps average) -> %s; loaded in %s ms (gameplayStart %s ms)"
              % (len(frames), summary["seconds"], summary["averageFps"] or 0, args.out, rec.timings.get("unityReadyMs"), rec.timings.get("gameplayStartMs")))
        for r in results:
            print("  %s: %s" % (r["solution"], r["missionEnd"]))
        print("  mouse-rigged line: %s; failure: %s; analysis checks: %s" % (rigged, analysis.get("failureLine"), json.dumps(analysis.get("checks"))))
        if "road" in analysis:
            print("  drive on the road: %s" % json.dumps(analysis["road"]))
        code = 0 if all(analysis["checks"].values()) else 2
    finally:
        if rec.chrome is not None:
            rec.chrome.close()
        rec.stop()
    return code


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
