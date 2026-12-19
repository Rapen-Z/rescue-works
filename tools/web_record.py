#!/usr/bin/env python3
"""Record the Web build being played: every frame Chrome draws, with its timestamp.

Usage:
  python3 -I tools/web_record.py <url> --out <dir> [--width 1280 --height 720] [--chrome <path>]

Drives a separate headless Chrome through the DevTools protocol exactly like web_smoke.py,
asks the page for a screencast (Page.startScreencast) and plays the first level with real key
events: driving, build mode on and off, the two reference rigs, winching with E released once
the car has reached the safe zone (what the HUD asks for), the result panel and a retry after
each rescue. The rigs are applied with the build's self-test keys F8/F9, which go through the
same API a player's clicks use; the driving, winching and retry are ordinary key events.

Output in <out>: frames/fNNNNNN.jpg (one per frame Chrome produced), frames.json (timestamps,
frame size and the moment each step started) and console.jsonl. Nothing is encoded here; use
tools/encode_recording.py (Blender) to turn the take into an MP4, so a take can be re-encoded
at another size or frame rate without recording again.
It needs the self-test mode: the URL has to carry "?autotest=1".
"""
import argparse
import base64
import json
import os
import queue
import shutil
import sys
import tempfile
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import web_smoke  # noqa: E402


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

    def mark(self, label):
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

    def telemetry(self, entries):
        return web_smoke.Smoke.telemetry(entries)

    def wait_mission_end(self, release_at_zone, timeout):
        """Hold E until the mission ends; let go as soon as the car's centre is in the safe zone."""
        began = time.time()
        end = None
        released = None
        seen = self.seen
        self.key_down("e")
        while time.time() < began + timeout and end is None:
            entries = self.chrome.console_since(seen)
            seen += len(entries)
            for e in entries:
                if "[Game] mission " in e["text"]:
                    end = e
            if release_at_zone and released is None:
                if any(web_smoke.in_safe_zone(d) for d in self.telemetry(entries)):
                    self.key_up("e")
                    released = round(time.time() - began, 2)
                    self.mark("E released: the car is in the safe zone")
            self.pump(0.05)
        if released is None:
            self.key_up("e")
        return end, released

    # ---- the take --------------------------------------------------------------------
    def take(self):
        self.t0 = time.time()
        self.mark("loaded: start of the level")
        self.pump(3.0)
        self.mark("drive forward (W)")
        self.hold("w", 2.5)
        self.pump(0.8)
        self.mark("reverse (S)")
        self.hold("s", 2.0)
        self.pump(1.0)
        self.mark("build mode on (B)")
        self.tap("b")
        self.pump(3.0)
        self.mark("build mode off (B)")
        self.tap("b")
        self.pump(1.0)

        results = []
        for key, name in (("F8", "solution 1: direct pull"), ("F9", "solution 2: anchor and pulley")):
            self.mark("rig " + name + " (self-test key " + key + ")")
            self.tap(key)
            self.pump(2.0)
            self.mark("winch in (hold E)")
            self.fresh()
            end, released = self.wait_mission_end(True, self.args.winch_timeout)
            results.append({"solution": name, "missionEnd": end["text"].strip() if end else None, "eReleasedAfterS": released})
            self.pump(1.0)
            self.mark("result panel")
            self.pump(3.0)
            self.mark("retry (R)")
            self.tap("r")
            self.pump(3.5)
        self.mark("end of the take")
        self.pump(0.5)
        return results


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("url")
    ap.add_argument("--out", required=True)
    ap.add_argument("--width", type=int, default=1280)
    ap.add_argument("--height", type=int, default=720)
    ap.add_argument("--chrome", default=web_smoke.DEFAULT_CHROME)
    ap.add_argument("--load-timeout", type=int, default=120)
    ap.add_argument("--winch-timeout", type=int, default=90)
    ap.add_argument("--quality", type=int, default=85, help="JPEG quality of the captured frames")
    ap.add_argument("--every-nth-frame", type=int, default=1)
    args = ap.parse_args(argv)
    if "autotest=1" not in args.url:
        sys.exit("the recording needs the self-test mode: add ?autotest=1 to the URL")
    if not os.path.isdir(args.out):
        os.makedirs(args.out)
    rec = Recording(args)
    code = 1
    try:
        rec.start()
        rec.load(args.url)
        rec.chrome.call("Page.startScreencast", {"format": "jpeg", "quality": args.quality, "maxWidth": args.width,
                                                 "maxHeight": args.height, "everyNthFrame": args.every_nth_frame},
                       session=rec.sid)
        results = rec.take()
        rec.chrome.call("Page.stopScreencast", session=rec.sid)
        frames = rec.chrome.frames
        stamps = [f["t"] for f in frames if f["t"] is not None]
        summary = {
            "url": args.url, "when": time.strftime("%Y-%m-%d %H:%M:%S"), "width": args.width, "height": args.height,
            "frameCount": len(frames), "frames": frames,
            "seconds": (round(stamps[-1] - stamps[0], 2) if len(stamps) > 1 else 0),
            "averageFps": (round((len(stamps) - 1) / (stamps[-1] - stamps[0]), 1) if len(stamps) > 1 and stamps[-1] > stamps[0] else None),
            "results": results, "marks": rec.marks,
            "console": [{k: v for k, v in e.items() if k != "at"} for e in rec.chrome.console_since(0)],
        }
        json.dump(summary, open(os.path.join(args.out, "frames.json"), "w"), indent=1)
        print("recorded %d frames over %.1f s (%.1f fps average) -> %s" % (len(frames), summary["seconds"], summary["averageFps"] or 0, args.out))
        for r in results:
            print("  %s: %s (E released after %s s)" % (r["solution"], r["missionEnd"], r["eReleasedAfterS"]))
        code = 0 if all(r["missionEnd"] and "Won" in r["missionEnd"] for r in results) else 2
    finally:
        if rec.chrome is not None:
            rec.chrome.close()
        rec.stop()
    return code


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
