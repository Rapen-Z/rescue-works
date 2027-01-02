#!/usr/bin/env python3
"""Independent GLB validator for the Rescue Works art kit (stdlib only).

Parses the glTF 2.0 binary container directly and reports, per file:
header sanity, node hierarchy, named functional nodes, mesh/primitive counts,
triangle counts, accessors min/max bounds, materials and whether any texture
images are embedded. Optionally cross-checks against assets_manifest.json.

Usage:
  python3 -I tools/validate_glb.py <artkit_dir> [--json out.json] [--compare]

Two manifest shapes are understood: the V0.1 kit's (an object with "assets", bounds in
bounds_min_m / bounds_max_m, named_nodes as a list) and the S2 stage pack's (a list of entries
with bounds_m [[min], [max]], nodes as an object, and sha256, which is checked against the file).

The script never executes or imports anything from the asset directory.
"""
import hashlib
import json
import os
import struct
import sys

GLTF_MAGIC = 0x46546C67
NODE_ORDER = [
    "wheel_FL", "wheel_FR", "wheel_RL", "wheel_RR", "steer_FL", "steer_FR",
    "winch_drum", "winch_exit", "tow_front", "tow_rear", "camera_target",
    "sheave", "attach",
]


def read_glb(path):
    with open(path, "rb") as fh:
        data = fh.read()
    magic, version, length = struct.unpack_from("<III", data, 0)
    out = {"file": os.path.basename(path), "bytes": len(data)}
    out["magic_ok"] = magic == GLTF_MAGIC
    out["version"] = version
    out["length_ok"] = length == len(data)
    if not out["magic_ok"]:
        return out
    offset = 12
    js = None
    bin_len = 0
    while offset < len(data):
        clen, ctype = struct.unpack_from("<II", data, offset)
        offset += 8
        if ctype == 0x4E4F534A:
            js = json.loads(data[offset:offset + clen].decode("utf-8"))
        elif ctype == 0x004E4942:
            bin_len = clen
        offset += clen
    out["json_chunk"] = js is not None
    out["bin_chunk_bytes"] = bin_len
    return out, js


def analyse(path, wanted_nodes=()):
    """Wanted nodes: names reported in named_nodes on top of the V0.1 list (the S2 manifest's node names)."""
    res = read_glb(path)
    if "magic_ok" in res and not res["magic_ok"]:
        return res
    out, js = res
    nodes = js.get("nodes", [])
    meshes = js.get("meshes", [])
    mats = js.get("materials", [])
    accs = js.get("accessors", [])
    out["nodes"] = len(nodes)
    out["meshes"] = len(meshes)
    out["materials"] = len(mats)
    out["textures"] = len(js.get("textures", []))
    out["images"] = len(js.get("images", []))
    out["skins"] = len(js.get("skins", []))
    out["animations"] = len(js.get("animations", []))

    parent = {}
    for i, n in enumerate(nodes):
        for c in n.get("children", []):
            parent[c] = i

    def local_matrix(i):
        """Column-major 4x4 local matrix of node i (matrix or TRS; rotation
        assumed axis-aligned for TRS bounds, which the kit does not use)."""
        n = nodes[i]
        if "matrix" in n:
            return list(n["matrix"])
        m = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]
        t = n.get("translation", [0, 0, 0])
        s = n.get("scale", [1, 1, 1])
        m[0], m[5], m[10] = s[0], s[1], s[2]
        m[12], m[13], m[14] = t[0], t[1], t[2]
        return m

    def mat_mul(a, b):
        """a * b for column-major matrices (result applies b first)."""
        r = [0.0] * 16
        for col in range(4):
            for row in range(4):
                r[col * 4 + row] = sum(a[k * 4 + row] * b[col * 4 + k] for k in range(4))
        return r

    def world_matrix(i):
        chain = []
        j = i
        while j is not None:
            chain.append(j)
            j = parent.get(j)
        m = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]
        for k in reversed(chain):
            m = mat_mul(m, local_matrix(k))
        return m

    def apply(m, p):
        x, y, z = p
        return (
            m[0] * x + m[4] * y + m[8] * z + m[12],
            m[1] * x + m[5] * y + m[9] * z + m[13],
            m[2] * x + m[6] * y + m[10] * z + m[14],
        )

    tris = 0
    for m in meshes:
        for p in m.get("primitives", []):
            if "indices" in p:
                tris += accs[p["indices"]]["count"] // 3
            elif "attributes" in p and "POSITION" in p["attributes"]:
                tris += accs[p["attributes"]["POSITION"]]["count"] // 3
    out["triangles"] = tris
    out["primitives"] = sum(len(m.get("primitives", [])) for m in meshes)

    # world-space bounds: accumulate POSITION accessor min/max of every mesh
    # transformed by its node chain (translation only; rotations/scales are
    # assumed identity on ancestors, verified below via the matrix report).
    lo = [1e9, 1e9, 1e9]
    hi = [-1e9, -1e9, -1e9]
    nonidentity = []
    for i, n in enumerate(nodes):
        if "mesh" not in n:
            continue
        wm = world_matrix(i)
        # a node is a "pure translation" if its own local matrix has an
        # identity 3x3 part; otherwise (rotation/scale/shear) report it
        lm = local_matrix(i)
        if [lm[0], lm[1], lm[2], lm[4], lm[5], lm[6], lm[8], lm[9], lm[10]] != [1, 0, 0, 0, 1, 0, 0, 0, 1]:
            nonidentity.append(n.get("name", str(i)))
        for p in meshes[n["mesh"]].get("primitives", []):
            pos = p["attributes"].get("POSITION")
            if pos is None:
                continue
            a = accs[pos]
            mn, mx = a.get("min"), a.get("max")
            if not mn or not mx:
                continue
            for cx in (mn[0], mx[0]):
                for cy in (mn[1], mx[1]):
                    for cz in (mn[2], mx[2]):
                        w = apply(wm, (cx, cy, cz))
                        for d in range(3):
                            lo[d] = min(lo[d], w[d])
                            hi[d] = max(hi[d], w[d])
    out["bounds_min"] = [round(v, 3) for v in lo] if lo[0] < 1e8 else None
    out["bounds_max"] = [round(v, 3) for v in hi] if hi[0] > -1e8 else None
    out["mesh_nodes_with_rotation_or_scale"] = nonidentity
    out["material_names"] = [m.get("name", "?") for m in mats]
    out["double_sided_materials"] = [m.get("name", "?") for m in mats if m.get("doubleSided")]

    named = {}
    report = set(NODE_ORDER) | set(wanted_nodes)
    for i, n in enumerate(nodes):
        nm = n.get("name")
        if nm in report:
            chain = []
            j = i
            while j is not None:
                chain.append(nodes[j].get("name"))
                j = parent.get(j)
            lm = local_matrix(i)
            wm = world_matrix(i)
            root = nodes[0].get("name") if nodes else None
            named[nm] = {
                "parent": nodes[parent[i]].get("name") if i in parent else "world",
                # position relative to the asset root node (below the glTF scene root)
                "local_position": [round(v, 4) for v in lm[12:15]],
                "world_position": [round(v, 4) for v in wm[12:15]],
                "stored_as": "matrix" if "matrix" in n else "trs",
                "has_mesh": "mesh" in n,
                "children": [nodes[c].get("name") for c in n.get("children", [])],
            }
    out["named_nodes"] = named
    return out


def manifest_entries(manifest):
    """(entries, reference scene entry) for either manifest shape."""
    if isinstance(manifest, list):
        return manifest, None
    return manifest.get("assets", []), manifest.get("reference_scene", {})


def compare_manifest(out, manifest, path=None):
    entries, ref = manifest_entries(manifest)
    entry = None
    for a in entries:
        if a.get("id") == os.path.splitext(out["file"])[0]:
            entry = a
            break
    if entry is None and ref and os.path.basename(ref.get("file", "")) == out["file"]:
        entry = ref
    if entry is None:
        return {"in_manifest": False}
    diffs = []
    if isinstance(manifest, list):
        # the S2 shape: bounds_m = [[min], [max]], nodes = {name: {parent, local_position_m}}, sha256
        bm = entry.get("bounds_m")
        if bm and len(bm) == 2 and out.get("bounds_min"):
            for which, actual in ((0, out["bounds_min"]), (1, out["bounds_max"])):
                for d in range(3):
                    if abs(bm[which][d] - actual[d]) > 0.02:
                        diffs.append("bounds_m[%d][%d] manifest=%s actual=%s" % (which, d, bm[which][d], actual[d]))
        for nm, spec in (entry.get("nodes") or {}).items():
            if nm not in out.get("named_nodes", {}):
                diffs.append("node missing in file: %s" % nm)
                continue
            have = out["named_nodes"][nm]
            if have["parent"] != spec.get("parent"):
                diffs.append("%s parent manifest=%s actual=%s" % (nm, spec.get("parent"), have["parent"]))
            for d in range(3):
                if abs(have["local_position"][d] - spec["local_position_m"][d]) > 0.005:
                    diffs.append("%s local_position[%d] manifest=%s actual=%s" % (nm, d, spec["local_position_m"][d], have["local_position"][d]))
        if entry.get("sha256") and path:
            actual = hashlib.sha256(open(path, "rb").read()).hexdigest()
            if actual != entry["sha256"]:
                diffs.append("sha256 manifest=%s actual=%s" % (entry["sha256"][:16], actual[:16]))
        return {"in_manifest": True, "shape": "list", "diffs": diffs}
    if entry.get("triangles") != out.get("triangles"):
        diffs.append("triangles manifest=%s actual=%s" % (entry.get("triangles"), out.get("triangles")))
    if entry.get("bytes") != out.get("bytes"):
        diffs.append("bytes manifest=%s actual=%s" % (entry.get("bytes"), out.get("bytes")))
    mb = entry.get("bounds_min_m")
    mxb = entry.get("bounds_max_m")
    if mb and out.get("bounds_min"):
        for d in range(3):
            if abs(mb[d] - out["bounds_min"][d]) > 0.02:
                diffs.append("bounds_min[%d] manifest=%s actual=%s" % (d, mb[d], out["bounds_min"][d]))
    if mxb and out.get("bounds_max"):
        for d in range(3):
            if abs(mxb[d] - out["bounds_max"][d]) > 0.02:
                diffs.append("bounds_max[%d] manifest=%s actual=%s" % (d, mxb[d], out["bounds_max"][d]))
    want = [n["name"] for n in entry.get("named_nodes", [])]
    have = set(out.get("named_nodes", {}).keys())
    missing = [w for w in want if w not in have and w in NODE_ORDER]
    if missing:
        diffs.append("named nodes missing: %s" % missing)
    for n in entry.get("named_nodes", []):
        nm = n["name"]
        if nm in have:
            lp = out["named_nodes"][nm]["local_position"]
            for d in range(3):
                if abs(lp[d] - n["local_position_m"][d]) > 0.005:
                    diffs.append("%s local_position[%d] manifest=%s actual=%s" % (nm, d, n["local_position_m"][d], lp[d]))
            if out["named_nodes"][nm]["parent"] != n.get("parent"):
                diffs.append("%s parent manifest=%s actual=%s" % (nm, n.get("parent"), out["named_nodes"][nm]["parent"]))
    return {"in_manifest": True, "diffs": diffs}


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    root = argv[1]
    json_out = None
    do_compare = "--compare" in argv
    if "--json" in argv:
        json_out = argv[argv.index("--json") + 1]
    models = sorted(f for f in os.listdir(os.path.join(root, "models")) if f.endswith(".glb"))
    manifest = None
    mpath = os.path.join(root, "assets_manifest.json")
    if do_compare and os.path.exists(mpath):
        with open(mpath, "r", encoding="utf-8") as fh:
            manifest = json.load(fh)
    results = []
    total_tris = 0
    entries, _ = manifest_entries(manifest) if manifest else ([], None)
    for f in models:
        path = os.path.join(root, "models", f)
        entry = next((a for a in entries if a.get("file", "").endswith("/" + f)), None)
        wanted = list((entry or {}).get("nodes", {}).keys()) if entry else []
        out = analyse(path, wanted)
        if do_compare and manifest and out.get("magic_ok"):
            out["manifest_check"] = compare_manifest(out, manifest, path)
        total_tris += out.get("triangles", 0)
        results.append(out)
    print("%-44s %9s %6s %6s %4s %4s  %-22s %-22s" % ("file", "bytes", "tris", "nodes", "mesh", "mat", "min", "max"))
    for r in results:
        if not r.get("magic_ok"):
            print("%-44s INVALID GLB" % r["file"])
            continue
        print("%-44s %9d %6d %6d %4d %4d  %-22s %-22s" % (
            r["file"], r["bytes"], r["triangles"], r["nodes"], r["meshes"], r["materials"],
            str(r.get("bounds_min")), str(r.get("bounds_max"))))
        for nm in NODE_ORDER:
            if nm in r.get("named_nodes", {}):
                nn = r["named_nodes"][nm]
                print("      node %-13s parent=%-24s pos=%-24s mesh=%s children=%s" % (
                    nm, nn["parent"], nn["local_position"], nn["has_mesh"], nn["children"]))
        if r.get("textures") or r.get("images"):
            print("      textures=%d images=%d" % (r["textures"], r["images"]))
        if r.get("mesh_nodes_with_rotation_or_scale"):
            print("      mesh nodes with rotation/scale: %d" % len(r["mesh_nodes_with_rotation_or_scale"]))
        mc = r.get("manifest_check")
        if mc is not None:
            if not mc.get("in_manifest"):
                print("      manifest: NOT LISTED")
            elif mc.get("diffs"):
                print("      manifest DIFFS: %s" % mc["diffs"])
            else:
                print("      manifest: matches (tris/bytes/bounds/named nodes%s)" % ("/sha256" if mc.get("shape") == "list" else ""))
    print("files=%d total_triangles=%d" % (len(results), total_tris))
    if json_out:
        with open(json_out, "w", encoding="utf-8") as fh:
            json.dump({"generated": "tools/validate_glb.py", "models": results,
                       "total_triangles": total_tris}, fh, indent=2)
        print("wrote %s" % json_out)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
