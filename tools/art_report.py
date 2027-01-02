#!/usr/bin/env python3
"""Poly count and material report of the imported art (task T06).
Usage:
  python3 -I tools/art_report.py <unity_project_dir> <out_json> [<out_md>]
Reads the in-project asset index (Assets/RescueWorks/ASSET_MANIFEST.json, written by the Editor's
AssetManifestWriter) and the S2 pack index, and writes per-model triangles, meshes, materials,
colliders and source pack, plus the totals. Nothing is executed from the assets.
"""
import json
import os
import sys


def main(argv):
    if len(argv) < 3:
        print(__doc__)
        return 2
    project, out_json = argv[0], argv[1]
    out_md = argv[2] if len(argv) > 2 else None
    with open(os.path.join(project, "Assets", "RescueWorks", "ASSET_MANIFEST.json"), "r", encoding="utf-8") as fh:
        manifest = json.load(fh)
    rows = []
    for a in manifest["assets"]:
        rows.append({
            "id": a["id"], "pack": a.get("sourcePack", "S1 art kit v0.1"), "source": a["source"], "sha256": a.get("sha256", ""),
            "triangles": a["triangles"], "meshes": a["meshes"], "materials": a["materials"],
            "colliders": a.get("colliders", []), "namedNodes": [n["name"] for n in a.get("namedNodes", [])],
            "status": a["status"], "prefab": a["prefab"],
        })
    rows.sort(key=lambda r: (r["pack"], r["id"]))
    totals = {}
    for r in rows:
        t = totals.setdefault(r["pack"], {"models": 0, "triangles": 0})
        t["models"] += 1
        t["triangles"] += r["triangles"]
    report = {
        "generated": "tools/art_report.py", "assets": len(rows), "sprites": len(manifest["sprites"]),
        "totalsByPack": totals, "totalTriangles": sum(r["triangles"] for r in rows),
        "coordinateSystem": manifest.get("coordinateSystem"), "models": rows,
    }
    os.makedirs(os.path.dirname(out_json) or ".", exist_ok=True)
    with open(out_json, "w", encoding="utf-8") as fh:
        json.dump(report, fh, indent=1, ensure_ascii=False)
    print("%-28s %-16s %7s %6s %4s  %s" % ("model", "pack", "tris", "mesh", "mat", "colliders"))
    for r in rows:
        print("%-28s %-16s %7d %6d %4d  %s" % (r["id"], r["pack"], r["triangles"], r["meshes"], r["materials"], ",".join(r["colliders"])))
    print("totals: %s  all: %d triangles in %d models, %d sprites" % (json.dumps(totals), report["totalTriangles"], len(rows), len(manifest["sprites"])))
    if out_md:
        with open(out_md, "w", encoding="utf-8") as fh:
            fh.write("| model | pack | triangles | meshes | materials | colliders | source pack SHA-256 (first 16) |\n|---|---|---:|---:|---:|---|---|\n")
            for r in rows:
                fh.write("| `%s` | %s | %d | %d | %d | %s | `%s` |\n" % (
                    r["id"], r["pack"], r["triangles"], r["meshes"], r["materials"], ", ".join(r["colliders"]) or "none", r["sha256"][:16]))
            fh.write("\nTotals: %s; **%d triangles in %d models**, %d UI sprites.\n" % (
                "; ".join("%s %d models / %d triangles" % (k, v["models"], v["triangles"]) for k, v in sorted(totals.items())),
                report["totalTriangles"], len(rows), len(manifest["sprites"])))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
