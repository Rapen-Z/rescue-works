#!/usr/bin/env python3
"""Copy the S2 stage pack's art into the Unity project and record provenance (task T06).

- GLB models -> <project>/Assets/RescueWorks/Art/Models/
- UI PNGs    -> <project>/Assets/RescueWorks/Art/UI/
- index      -> <project>/Assets/RescueWorks/Art/Source/s2_assets_index.json
                (JsonUtility form of the pack's assets_manifest.json: id, file, sha256, triangles)
- SHA-256 of every file -> <repo>/evidence/<task>/s2_art_hashes.json

The pack folder is only read. Existing files with a different hash are reported and left alone.
Nothing from the pack is executed; the manifest is parsed as data.

Usage:
  python3 -I tools/prepare_s2_art.py <pack_art_dir> <unity_project_dir> <repo_root> [--task T06]
"""
import hashlib
import json
import os
import shutil
import sys


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as fh:
        for chunk in iter(lambda: fh.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def copy_checked(src, dst, records, label):
    digest = sha256(src)
    state = "copied"
    if os.path.exists(dst):
        state = "unchanged" if sha256(dst) == digest else "DIFFERS (left in place, not overwritten)"
    if state == "copied":
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copy2(src, dst)
    records.append({"source": label, "file": os.path.basename(dst), "sha256": digest,
                    "bytes": os.path.getsize(src), "state": state})
    return state


def main(argv):
    if len(argv) < 4:
        print(__doc__)
        return 2
    art, project, repo = argv[0], argv[1], argv[2]
    task = argv[argv.index("--task") + 1] if "--task" in argv else "T06"
    dst_art = os.path.join(project, "Assets", "RescueWorks", "Art")
    records = []
    problems = 0
    with open(os.path.join(art, "assets_manifest.json"), "r", encoding="utf-8") as fh:
        manifest = json.load(fh)
    if not isinstance(manifest, list):
        print("unexpected manifest shape: %s" % type(manifest).__name__)
        return 1
    by_file = {a["file"]: a for a in manifest}
    # the pack's own hashes are checked against the files before anything is copied
    for a in manifest:
        path = os.path.join(art, a["file"])
        if not os.path.exists(path):
            print("MISSING in pack: %s" % a["file"])
            problems += 1
        elif a.get("sha256") and sha256(path) != a["sha256"]:
            print("PACK HASH MISMATCH: %s" % a["file"])
            problems += 1
    if problems:
        return 1
    entries = []
    for rel, a in sorted(by_file.items()):
        src = os.path.join(art, rel)
        dst = os.path.join(dst_art, "Models" if rel.startswith("models/") else "UI", os.path.basename(rel))
        state = copy_checked(src, dst, records, "S2 stage pack art/" + rel)
        if state.startswith("DIFFERS"):
            # the task card says to keep the better asset that is already in the project
            print("%s: pack file differs from the project's; the project's is kept" % rel)
        entries.append({"id": a["id"], "file": "Assets/RescueWorks/Art/%s/%s" % ("Models" if rel.startswith("models/") else "UI", os.path.basename(rel)),
                        "source": "RescueWorks_Stage_Packs_All/S2/art/" + rel, "sha256": a.get("sha256", ""),
                        "triangles": a.get("triangles", 0), "bytes": os.path.getsize(src)})
    for name in sorted(os.listdir(os.path.join(art, "ui"))) if os.path.isdir(os.path.join(art, "ui")) else []:
        if not name.endswith(".png") or any(os.path.basename(e["file"]) == name for e in entries):
            continue
        src = os.path.join(art, "ui", name)
        dst = os.path.join(dst_art, "UI", name)
        state = copy_checked(src, dst, records, "S2 stage pack art/ui/" + name)
        if state.startswith("DIFFERS"):
            print("ui/%s: pack file differs from the project's; the project's is kept" % name)
        entries.append({"id": os.path.splitext(name)[0], "file": "Assets/RescueWorks/Art/UI/" + name,
                        "source": "RescueWorks_Stage_Packs_All/S2/art/ui/" + name, "sha256": sha256(src),
                        "triangles": 0, "bytes": os.path.getsize(src)})
    os.makedirs(os.path.join(dst_art, "Source"), exist_ok=True)
    with open(os.path.join(dst_art, "Source", "s2_assets_index.json"), "w", encoding="utf-8") as fh:
        json.dump({"entries": entries}, fh, indent=2)
    out = os.path.join(repo, "evidence", task, "s2_art_hashes.json")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    with open(out, "w", encoding="utf-8") as fh:
        json.dump({"generated": "tools/prepare_s2_art.py", "pack": "RescueWorks_Stage_Packs_All/S2/art", "files": records}, fh, indent=1)
    for r in records:
        print("%-44s %s %s" % (r["file"], r["state"], r["sha256"][:16]))
    print("files=%d problems=%d -> %s" % (len(records), problems, out))
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
