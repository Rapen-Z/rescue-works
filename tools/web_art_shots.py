#!/usr/bin/env python3
"""The art baseline in a browser build: the fixed camera poses of ArtShots, as screenshots and frame times.
Usage:
  python3 -I tools/web_art_shots.py <url> --out <dir> [--width 1920 --height 1080] [--dwell 6]
        [--chrome <path>] [--fps-poses 02_site_orbit,04_road_shadow] [--build <dir>]
Starts a headless Chrome like web_smoke.py, loads the page with "?autotest=1&artshots=1", and takes one
screenshot (JPEG, quality 92) after every "[AutoTest] artshot i/n name=..." line the game prints: the
game steps through the same poses the Editor test renders (see ArtShots.cs), so a browser picture and
an Editor picture come from the same camera. With --build it also hashes the served build's files.
Per pose it writes: mean frame interval, frames per second and the worst frame interval over a
requestAnimationFrame sample of (dwell - 2.5) seconds at that pose (the same measure the performance
report uses), plus the game's own fps figure from its telemetry. Output in <out>: <pose>.jpg,
console.jsonl and summary.json.
"""
import argparse
import hashlib
import json
import os
import re
import shutil
import sys
import tempfile
import time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import web_smoke  # noqa: E402

ARTSHOT = re.compile(r"\[AutoTest\] artshot (?P<i>\d+)/(?P<n>\d+) name=(?P<name>[\w]+)(?P<last> last=1)?")
SHOT_QUALITY = 92


class Args:
    def __init__(self, a):
        self.chrome = a.chrome
        self.out = a.out
        self.width = a.width
        self.height = a.height
        self.load_timeout = 120


def hash_build(directory):
    """Every file of the served build (recursively), so the summary names the exact build it looked at."""
    files = []
    for base, _, names in os.walk(directory):
        for name in names:
            if name == ".DS_Store":
                continue
            path = os.path.join(base, name)
            rel = os.path.relpath(path, directory)
            files.append({"name": rel, "bytes": os.path.getsize(path), "sha256": hashlib.sha256(open(path, "rb").read()).hexdigest()})
    return sorted(files, key=lambda f: f["name"])


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("url")
    ap.add_argument("--out", required=True)
    ap.add_argument("--width", type=int, default=1920)
    ap.add_argument("--height", type=int, default=1080)
    ap.add_argument("--dwell", type=float, default=6.0, help="seconds the game holds each pose")
    ap.add_argument("--chrome", default=web_smoke.DEFAULT_CHROME)
    ap.add_argument("--fps-poses", default="02_site_orbit,04_road_shadow", help="poses at which frame time is sampled")
    ap.add_argument("--build", default=None, help="the served build's directory: its files are hashed into the summary")
    a = ap.parse_args(argv)
    os.makedirs(a.out, exist_ok=True)
    smoke = web_smoke.Smoke(Args(a))
    smoke.profile = tempfile.mkdtemp(prefix="rw_art_chrome.")
    fps_poses = set(p.strip() for p in a.fps_poses.split(",") if p.strip())
    poses = []
    sample_ms = max(1000, int((a.dwell - 2.5) * 1000))
    try:
        smoke.start()
        url = a.url + ("&" if "?" in a.url else "?") + "autotest=1&artshots=1&telemetry=0.5&shotdwell=%g" % a.dwell
        state = smoke.load(url)
        print("loaded: %s in %s ms; canvas %s" % (url, smoke.timings.get("unityReadyMs"), state.get("canvas")), flush=True)
        deadline = time.time() + 120          # six poses at the default dwell take under a minute
        all_entries = []                      # console entries with their time, for the telemetry per pose
        while time.time() < deadline:
            entries = smoke.fresh()
            all_entries.extend(entries)
            for e in entries:
                m = ARTSHOT.search(e["text"])
                if not m:
                    continue
                pose = m.group("name")
                smoke.wait(1.5)                     # the pose is applied in the frame the line is printed
                entry = {"name": pose, "index": int(m.group("i")), "total": int(m.group("n")), "consoleAt": round(e["at"] - smoke.nav_at, 2)}
                if pose in fps_poses:
                    entry["frames"] = json.loads(smoke.evaluate(web_smoke.FPS_JS % sample_ms, await_promise=True, timeout=30 + sample_ms / 1000))
                    entry["frames"]["sampleMs"] = sample_ms
                path = smoke.shot(pose)
                entry["file"] = os.path.basename(path)
                entry["bytes"] = os.path.getsize(path)
                poses.append(entry)
                print("shot %d/%d %s%s" % (entry["index"], entry["total"], pose,
                                           ("  fps %.1f, mean %.1f ms, worst %d ms" % (entry["frames"]["fps"], entry["frames"]["ms"] / entry["frames"]["frames"], entry["frames"]["worstGapMs"])) if "frames" in entry else ""), flush=True)
                if m.group("last"):
                    deadline = 0
                    break
            else:
                time.sleep(0.1)
                continue
            break
        smoke.wait(2)
        all_entries.extend(smoke.fresh())
        console = smoke.console_report()
        with open(os.path.join(a.out, "console.jsonl"), "w", encoding="utf-8") as fh:
            for e in console["entries"]:
                fh.write(json.dumps(e, ensure_ascii=False) + "\n")
        # the game's own fps figure per pose: the telemetry rows between two artshot lines
        lines = [e for e in all_entries if "[AutoTest] artshot" in e["text"]]
        rows = web_smoke.Smoke.telemetry(all_entries)
        for k, pose in enumerate(poses):
            start = lines[k]["at"]
            end = lines[k + 1]["at"] if k + 1 < len(lines) else float("inf")
            fps = [r["fps"] for r in rows if start <= r["at"] < end]
            pose["gameFps"] = {"min": round(min(fps), 1), "max": round(max(fps), 1), "rows": len(fps)} if fps else None
        summary = {
            "url": url, "when": time.strftime("%Y-%m-%d %H:%M:%S %z"), "viewport": [a.width, a.height],
            "timingsMs": smoke.timings, "readyState": state, "poses": poses, "chrome": a.chrome,
            "build": hash_build(a.build) if a.build else None,
            "console": console["counts"],
        }
        with open(os.path.join(a.out, "summary.json"), "w", encoding="utf-8") as fh:
            json.dump(summary, fh, indent=1, ensure_ascii=False)
        print("summary: %d poses -> %s" % (len(poses), os.path.join(a.out, "summary.json")), flush=True)
        return 0 if poses else 1
    finally:
        if smoke.chrome is not None:
            smoke.chrome.close()
        shutil.rmtree(smoke.profile, ignore_errors=True)


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
