#!/usr/bin/env python3
"""Collect a recorded take into the evidence folder: one JSON summary plus a set of stills.

Usage:
  python3 -I tools/recording_summary.py <take_dir> <mp4> --out evidence/T01/recording.json \
      --stills evidence/T01/recording_stills [--build <zip> --build-sha256 <hash>]

<take_dir> is the output of tools/web_record.py (frames.json) after tools/encode_recording.py
ran on it (encode.json); <mp4> is the encoded video. The summary records how the take was made,
what it shows, the mission results, the moment each step started, and the video's size and
SHA-256. The stills are the frames a few seconds after each marked step, copied next to the
summary so the take can be read without the video. Paths in the output are relative to the
repository root; nothing outside it is written.
"""
import argparse
import hashlib
import json
import os
import re
import shutil
import sys
import time

# (file name, mark label to look for, which occurrence, seconds after that mark)
STILLS = [
    ("00_start.jpg", "loaded: the level is playable", 0, 1.5),
    ("01_driving_forward.jpg", "driving: forward (W)", 0, 1.8),
    ("02_driving_steer.jpg", "driving: steer left", 0, 1.6),
    ("03_failure_down_the_ramp.jpg", "failure: down the debris ramp", 0, 2.6),
    ("04_failure_lost.jpg", "failure: the truck is off the road", 0, 1.2),
    ("05_after_retry.jpg", "retry after the failure", 0, 1.6),
    ("06_build_mode_line_by_mouse.jpg", "mouse: click the car's tow hook", 0, 1.2),
    ("07_ramp_preview.jpg", "ramp tool (5)", 0, 2.3),
    ("08_ramp_laid.jpg", "mouse: click - the ramp is laid", 0, 1.0),
    ("09_solution1_rigged.jpg", "rig solution 1", 0, 1.1),
    ("10_winching.jpg", "winch in (hold E", 0, 8.4),
    ("11_result_solution1.jpg", "result panel", 0, 1.0),
    ("12_solution2_rigged.jpg", "rig solution 2", 0, 1.1),
    ("13_winching_pulley.jpg", "winch in (hold E", 1, 7.0),
    ("14_result_solution2.jpg", "result panel", 1, 1.0),
    ("15_after_retry_kept_rig.jpg", "retry (R)", 1, 1.6),
]


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as fh:
        for chunk in iter(lambda: fh.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def rel(path, root):
    return os.path.relpath(os.path.abspath(path), os.path.abspath(root)).replace(os.sep, "/")


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("take_dir")
    ap.add_argument("mp4")
    ap.add_argument("--out", required=True)
    ap.add_argument("--stills", required=True)
    ap.add_argument("--build", help="the Web build ZIP that was recorded")
    ap.add_argument("--build-sha256")
    args = ap.parse_args(argv)

    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    take = json.load(open(os.path.join(args.take_dir, "frames.json")))
    encode = json.load(open(os.path.join(args.take_dir, "encode.json")))
    frames = [f for f in take["frames"] if f.get("t") is not None]
    marks = take["marks"]
    for r in take["results"]:
        # the stars come from the game's result line: takes written before this rule stored the telemetry's
        # value, which is still 0 on the last line before the result
        found = re.search(r"stars=(\d)", r.get("missionEnd") or "")
        if found:
            r["stars"] = int(found.group(1))
    fps = take["averageFps"] or 60.0
    stills = []
    if not os.path.isdir(args.stills):
        os.makedirs(args.stills)
    for name, label, occurrence, after in STILLS:
        hits = [m for m in marks if label in m["label"]]
        if len(hits) <= occurrence:
            continue
        mark = hits[occurrence]
        # marks carry the index of the next frame, so the still is taken by frame count: frame timestamps and
        # mark times come from different clocks
        index = min(len(frames) - 1, mark["frame"] + int(round(after * fps)))
        frame = frames[index]
        shutil.copyfile(os.path.join(args.take_dir, "frames", frame["file"]), os.path.join(args.stills, name))
        stills.append({"file": os.path.basename(args.stills.rstrip("/")) + "/" + name,
                       "takeSecond": round(mark["t"] + after, 2), "sourceFrame": frame["i"], "afterMark": mark["label"]})

    console_file = os.path.join(args.take_dir, "console.jsonl")
    console_lines = sum(1 for _ in open(console_file, encoding="utf-8")) if os.path.exists(console_file) else 0
    summary = {
        "what": "Recording of the delivered Web build being played in headless Chrome at 1280x720, served from localhost with tools/serve_web.py",
        "when": take.get("when"),
        "url": take["url"],
        "build": {"zip": rel(args.build, root) if args.build else None, "sha256": args.build_sha256},
        "how": ["python3 -I tools/web_record.py \"" + take["url"] + "\" --out <take_dir>   (Page.startScreencast, one JPEG per frame Chrome produced, real key events)",
                "Blender -b --python tools/encode_recording.py -- <take_dir> <out.mp4> --fps 30          (nearest-frame resampling to 30 fps, H.264 in MP4)",
                "python3 -I tools/recording_summary.py <take_dir> <out.mp4> --out " + args.out + " --stills " + args.stills],
        "capturedFrames": take["frameCount"],
        "capturedSeconds": take["seconds"],
        "captureFps": take["averageFps"],
        "video": {
            "file": rel(args.mp4, root), "bytes": os.path.getsize(args.mp4), "sha256": sha256(args.mp4),
            "frames": encode["frames"], "fps": encode["fps"], "seconds": encode["seconds"], "width": encode["width"],
            "height": encode["height"], "codec": encode["codec"],
            "note": "kept outside Git next to the project; upload as a Release asset only with the owner's confirmation",
        },
        "whatTheTakeShows": ["%6.1f s  %s" % (m["t"], m["label"]) for m in marks],
        "results": take["results"],
        "mouseRiggedLine": take.get("mouseRiggedLine"),
        "analysis": take.get("analysis"),
        "marks": marks,
        "stills": stills,
        "consoleLines": console_lines,
    }
    out = os.path.join(root, args.out)
    if not os.path.isdir(os.path.dirname(out)):
        os.makedirs(os.path.dirname(out))
    json.dump(summary, open(out, "w"), indent=1)
    print("summary -> %s: %d frames captured, video %d bytes, %d stills" % (args.out, take["frameCount"], summary["video"]["bytes"], len(stills)))
    for r in take["results"]:
        print("  %s: %s (E released after %s s)" % (r["solution"], (r["missionEnd"] or "").strip(), r["eReleasedAfterS"]))
    return 0 if all(r["missionEnd"] and "Won" in r["missionEnd"] for r in take["results"]) else 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
