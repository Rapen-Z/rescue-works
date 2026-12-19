#!/usr/bin/env python3
"""Copy the V0.1 art kit into the Unity project and record provenance.

- GLB models   -> <project>/Assets/RescueWorks/Art/Models/
- UI PNGs      -> <project>/Assets/RescueWorks/Art/UI/
- physics data -> <project>/Assets/RescueWorks/Art/Source/kit_physics.json
                  (JsonUtility-friendly array form of physics_shapes.json)
- SHA-256 of every copied file -> <repo>/evidence/logs/artkit_hashes.json

The original kit folder is never modified. Existing files with a different
hash are reported (never silently overwritten).

Usage:
  python3 -I tools/prepare_artkit.py <artkit_dir> <unity_project_dir> <repo_root>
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
        if sha256(dst) == digest:
            state = "unchanged"
        else:
            state = "DIFFERS (left in place, not overwritten)"
    if state == "copied":
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copy2(src, dst)
    records.append({"source": label, "file": os.path.basename(dst), "sha256": digest,
                    "bytes": os.path.getsize(src), "state": state})
    return state


def main(argv):
    if len(argv) != 4:
        print(__doc__)
        return 2
    kit, project, repo = argv[1], argv[2], argv[3]
    models_src = os.path.join(kit, "models")
    ui_src = os.path.join(kit, "ui")
    art = os.path.join(project, "Assets", "RescueWorks", "Art")
    records = []

    problems = 0
    for name in sorted(os.listdir(models_src)):
        if name.endswith(".glb"):
            st = copy_checked(os.path.join(models_src, name), os.path.join(art, "Models", name),
                              records, "artkit_v0.1/models")
            problems += st.startswith("DIFFERS")
    for name in sorted(os.listdir(ui_src)):
        if name.endswith(".png"):
            st = copy_checked(os.path.join(ui_src, name), os.path.join(art, "UI", name),
                              records, "artkit_v0.1/ui")
            problems += st.startswith("DIFFERS")

    # physics_shapes.json is keyed by asset id; JsonUtility needs an array.
    with open(os.path.join(kit, "physics_shapes.json"), "r", encoding="utf-8") as fh:
        shapes = json.load(fh)
    entries = []
    for asset_id in sorted(shapes.keys()):
        s = shapes[asset_id]
        colliders = []
        for c in s.get("colliders", []):
            colliders.append({
                "type": c.get("type", "box"),
                "center": c.get("center", [0, 0, 0]),
                "size": c.get("size", [0, 0, 0]),
                "radius": float(c.get("radius", 0)),
                "height": float(c.get("height", 0)),
            })
        entries.append({
            "id": asset_id,
            "colliders": colliders,
            "hasMass": "mass_kg" in s,
            "massKg": float(s.get("mass_kg", 0)),
            "wheelRadius": float(s.get("wheel_radius", 0)),
            "wheelWidth": float(s.get("wheel_width", 0)),
        })
    src_dir = os.path.join(art, "Source")
    os.makedirs(src_dir, exist_ok=True)
    with open(os.path.join(src_dir, "kit_physics.json"), "w", encoding="utf-8") as fh:
        json.dump({"entries": entries}, fh, indent=1)
    for extra in ("assets_manifest.json",):
        copy_checked(os.path.join(kit, extra), os.path.join(src_dir, "kit_" + extra), records,
                     "artkit_v0.1/" + extra)
    kit_hash = sha256(os.path.join(kit, "physics_shapes.json"))

    out = os.path.join(repo, "evidence", "logs", "artkit_hashes.json")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    with open(out, "w", encoding="utf-8") as fh:
        json.dump({"kit": "RescueWorks_ArtKit_v0.1", "files": records,
                   "physics_shapes_sha256": kit_hash}, fh, indent=1)
    copied = sum(1 for r in records if r["state"] == "copied")
    same = sum(1 for r in records if r["state"] == "unchanged")
    print("art kit -> %s: copied=%d unchanged=%d differs=%d (records: %s)"
          % (art, copied, same, problems, os.path.relpath(out, repo)))
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
