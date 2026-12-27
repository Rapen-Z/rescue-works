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
import shutil
import sys
import time

# (file name, mark label to look for, which occurrence, seconds after that mark)
STILLS = [
    ("00_start.jpg", "loaded: start of the level", 0, 1.0),
    ("01_driving_forward.jpg", "drive forward (W)", 0, 1.8),
    ("02_build_mode.jpg", "build mode on (B)", 0, 1.7),
    ("03_solution1_rigged.jpg", "rig solution 1", 0, 1.1),
    ("04_winching.jpg", "winch in (hold E)", 0, 8.4),
    ("05_result_solution1.jpg", "result panel", 0, 1.0),
    ("06_after_retry_kept_line.jpg", "retry (R)", 0, 1.6),
    ("07_solution2_rigged.jpg", "rig solution 2", 0, 1.1),
    ("08_winching_pulley.jpg", "winch in (hold E)", 1, 7.0),
    ("09_result_solution2.jpg", "result panel", 1, 1.0),
    ("10_after_retry_line_disconnected.jpg", "retry (R)", 1, 1.6),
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

    console = take.get("console", [])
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
        "whatTheTakeShows": ["0-13 s  driving forward and back, build mode opened and closed",
                             "13-41 s rig of solution 1 (self-test key F8, same API as the player's clicks), winching with E, E released when the car is in the safe zone, result panel, retry",
                             "41-73 s rig of solution 2 (anchor + pulley, F9), winching, result panel, retry (the line is disconnected and the HUD says why)"],
        "results": take["results"],
        "marks": marks,
        "stills": stills,
        "consoleLines": len(console),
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
