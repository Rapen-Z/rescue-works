#!/usr/bin/env python3
"""Check that the models and UI sprites in the project are still the ones the V0.1 art kit delivered.

Usage:
  python3 -I tools/kit_vs_project.py <repo_root> [--out evidence/T01/model_comparison.json]

Three things are compared without Unity:
- every kit GLB on disk against the SHA-256 recorded on the day the kit was received
  (evidence/logs/artkit_hashes.json) and against the copy inside the hand-off archive
  (handoff/RescueWorks_ArtKit_v0.1.zip);
- the triangle count read from each GLB against the asset manifest and the first validation
  (evidence/logs/glb_validation.json);
- every kit UI PNG against the copy imported into the Unity project.
The in-engine half (imported mesh assets against their GLB sources) is the EditMode test
ImportedPrefabs_MatchSourceTriangleCounts; its result is quoted from the latest XML.
The exit code is non-zero when anything differs.
"""
import argparse
import hashlib
import json
import os
import struct
import sys
import xml.etree.ElementTree as ET


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as fh:
        for chunk in iter(lambda: fh.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def glb_triangles(path):
    with open(path, "rb") as fh:
        magic, version, _length = struct.unpack("<III", fh.read(12))
        if magic != 0x46546C67 or version != 2:
            raise ValueError("not a GLB 2 file: " + path)
        chunk_len, chunk_type = struct.unpack("<II", fh.read(8))
        if chunk_type != 0x4E4F534A:
            raise ValueError("first chunk is not JSON: " + path)
        doc = json.loads(fh.read(chunk_len).decode("utf-8"))
    accessors = doc["accessors"]
    total = 0
    for mesh in doc.get("meshes", []):
        for prim in mesh.get("primitives", []):
            if "indices" in prim:
                total += accessors[prim["indices"]]["count"] // 3
            else:
                total += accessors[prim["attributes"]["POSITION"]]["count"] // 3
    return total, len(doc.get("meshes", [])), len(doc.get("materials", [])), len(doc.get("nodes", []))


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("root")
    ap.add_argument("--out", required=True)
    ap.add_argument("--editmode-xml", default="evidence/tests/editmode-12.xml")
    args = ap.parse_args(argv)
    root = args.root
    kit_dir = os.path.join(root, "artkit_v0.1/RescueWorks_ArtKit")
    recorded = {f["file"]: f for f in json.load(open(os.path.join(root, "evidence/logs/artkit_hashes.json")))["files"]}
    validated = {m["file"]: m for m in json.load(open(os.path.join(root, "evidence/logs/glb_validation.json")))["models"]}
    manifest = json.load(open(os.path.join(root, "unity/RescueWorks/Assets/RescueWorks/ASSET_MANIFEST.json")))["assets"]
    by_source = {os.path.basename(a["source"]): a for a in manifest}

    import zipfile
    handoff = zipfile.ZipFile(os.path.join(root, "handoff/RescueWorks_ArtKit_v0.1.zip"))
    in_zip = {}
    for name in handoff.namelist():
        base = os.path.basename(name)
        if base:
            in_zip[base] = hashlib.sha256(handoff.read(name)).hexdigest()

    models = []
    ok = True
    for name in sorted(n for n in os.listdir(os.path.join(kit_dir, "models")) if n.endswith(".glb")):
        path = os.path.join(kit_dir, "models", name)
        digest = sha256(path)
        tris, meshes, materials, nodes = glb_triangles(path)
        entry = by_source.get(name)
        row = {
            "file": name, "sha256Now": digest,
            "unchangedSinceReceived": recorded.get(name, {}).get("sha256") == digest,
            "sameAsHandoffArchive": in_zip.get(name) == digest,
            "trianglesGlb": tris, "trianglesManifest": entry["triangles"] if entry else None,
            "trianglesFirstValidation": validated.get(name, {}).get("triangles"),
            "meshes": meshes, "materials": materials, "nodes": nodes,
            "prefab": entry["prefab"] if entry else None,
            "prefabExists": bool(entry) and os.path.exists(os.path.join(root, "unity/RescueWorks", entry["prefab"])),
            "manifestStatus": entry["status"] if entry else None,
        }
        row["ok"] = (row["unchangedSinceReceived"] and row["sameAsHandoffArchive"] and row["prefabExists"]
                     and row["trianglesGlb"] == row["trianglesManifest"] == row["trianglesFirstValidation"])
        ok = ok and row["ok"]
        models.append(row)

    sprites = []
    ui_dir = os.path.join(root, "unity/RescueWorks/Assets/RescueWorks/Art/UI")
    for name in sorted(n for n in os.listdir(os.path.join(kit_dir, "ui")) if n.endswith(".png")):
        kit_hash = sha256(os.path.join(kit_dir, "ui", name))
        imported = os.path.join(ui_dir, name)
        row = {"file": name, "kitSha256": kit_hash, "imported": os.path.exists(imported),
               "sameBytes": os.path.exists(imported) and sha256(imported) == kit_hash}
        ok = ok and row["sameBytes"]
        sprites.append(row)

    test = {"name": "ImportedPrefabs_MatchSourceTriangleCounts", "result": None}
    xml_path = os.path.join(root, args.editmode_xml)
    if os.path.exists(xml_path):
        for case in ET.parse(xml_path).getroot().iter("test-case"):
            if case.get("name") == test["name"]:
                test["result"] = case.get("result")
        test["evidence"] = args.editmode_xml
    ok = ok and test["result"] == "Passed"

    result = {
        "what": "V0.1 art kit against the project: the models in the game are still the delivered ones, nothing was replaced or reduced",
        "kitArchive": "handoff/RescueWorks_ArtKit_v0.1.zip", "kitArchiveSha256": sha256(os.path.join(root, "handoff/RescueWorks_ArtKit_v0.1.zip")),
        "models": models, "uiSprites": sprites, "engineTest": test,
        "totals": {"models": len(models), "triangles": sum(m["trianglesGlb"] for m in models), "uiSprites": len(sprites)},
        "ok": ok,
    }
    out = os.path.join(root, args.out)
    if not os.path.isdir(os.path.dirname(out)):
        os.makedirs(os.path.dirname(out))
    json.dump(result, open(out, "w"), indent=1)
    print("%d models, %d triangles, %d UI sprites; unchanged and matching: %s -> %s"
          % (len(models), result["totals"]["triangles"], len(sprites), "YES" if ok else "NO", args.out))
    for m in models:
        if not m["ok"]:
            print("  DIFFERS:", m["file"])
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
