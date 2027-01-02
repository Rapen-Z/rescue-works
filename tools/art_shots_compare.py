"""Compare same-camera screenshots: Editor renders against browser captures of the same poses.

  /Applications/Blender.app/Contents/MacOS/Blender -b --python tools/art_shots_compare.py -- \
      <dir_a> <dir_b> <out.json> [--only name_prefix ...] [--diff-dir <dir>]

Every JPEG that exists in both directories under the same name is compared with its twin:
the mean absolute difference over RGB (8-bit units), the share of pixels whose luminance
differs by more than 8/255, the bounding box of those pixels, a 6x4 grid of the mean
difference, and the average colour of the patches below (11x11 pixels, top-left based
coordinates of the 1920x1080 art shots; pose 04_road_shadow puts road and grass under them).
With --diff-dir every pair also gets <name>.diff.png: the difference amplified x8 (grey = none).
Blender is used only because its Python has numpy and a JPEG decoder; the machine has neither
in the system Python (same as tools/frame_flicker.py).
"""
import json
import os
import struct
import sys
import zlib

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if len(argv) < 3:
    sys.exit(__doc__)
dir_a, dir_b, out_json = argv[0], argv[1], argv[2]
only = argv[argv.index("--only") + 1:] if "--only" in argv else None
diff_dir = argv[argv.index("--diff-dir") + 1] if "--diff-dir" in argv else None
if diff_dir and not os.path.isdir(diff_dir):
    os.makedirs(diff_dir)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

PATCHES = {
    "road far right": (1500, 700), "road lower right": (1300, 760), "road left of truck": (400, 620),
    "hood": (900, 380), "grass": (1300, 960), "truck shadow": (800, 600), "cab door": (1050, 380),
    "crate": (1280, 650), "tree": (200, 800), "verge far": (1200, 400),
}
LUMA = np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)


def load(path):
    img = bpy.data.images.load(path, check_existing=False)
    img.colorspace_settings.name = "Non-Color"      # raw 8-bit values scaled to 0..1
    w, h = img.size
    buf = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    return np.clip(buf.reshape(h, w, 4)[::-1, :, :3] * 255.0 + 0.5, 0, 255).astype(np.uint8)   # bottom row first in Blender


def patch(rgb, x, y, r=5):
    h, w, _ = rgb.shape
    x0, x1 = max(0, x - r), min(w, x + r + 1)
    y0, y1 = max(0, y - r), min(h, y + r + 1)
    return [int(v) for v in rgb[y0:y1, x0:x1].reshape(-1, 3).mean(axis=0).round()]


def save_png(path, rgb):
    """rgb: uint8 array (h, w, 3), top row first (same writer as tools/frame_flicker.py)."""
    h, w, _ = rgb.shape
    raw = b"".join(b"\x00" + rgb[y].tobytes() for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
    open(path, "wb").write(png + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b""))


names = sorted(n for n in os.listdir(dir_a) if n.lower().endswith(".jpg")
               and os.path.exists(os.path.join(dir_b, n))
               and (only is None or n.startswith(tuple(only))))
results = []
for name in names:
    a = load(os.path.join(dir_a, name))
    b = load(os.path.join(dir_b, name))
    entry = {"file": name, "size_a": list(a.shape[1::-1]), "size_b": list(b.shape[1::-1])}
    if a.shape != b.shape:
        entry["error"] = "sizes differ"
        results.append(entry)
        print("%-24s sizes differ %s / %s" % (name, entry["size_a"], entry["size_b"]))
        continue
    diff = np.abs(a.astype(np.int16) - b.astype(np.int16))
    luma = (diff * LUMA).sum(axis=2)
    changed = luma > 8
    ys, xs = np.nonzero(changed)
    if diff_dir:
        save_png(os.path.join(diff_dir, name[:-4] + ".diff.png"), np.clip(diff * 8, 0, 255).astype(np.uint8))
    entry.update({
        "mean_abs_diff": round(float(diff.mean()), 3),
        "changed_pct": round(float(changed.mean()) * 100.0, 3),
        "max_luma_diff": int(luma.max()),
        "bbox": [int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())] if len(xs) else None,
        "patches": {k: {"a": patch(a, x, y), "b": patch(b, x, y)} for k, (x, y) in PATCHES.items()},
    })
    grid = []
    h, w = changed.shape
    for r in range(4):
        row = []
        for c in range(6):
            cell = diff[r * h // 4:(r + 1) * h // 4, c * w // 6:(c + 1) * w // 6]
            row.append(round(float(cell.mean()), 2))
        grid.append(row)
    entry["grid_6x4_mean_abs_diff"] = grid
    results.append(entry)
    print("%-24s mean|diff| %.3f  changed(>8) %.3f%%  max luma diff %d  bbox %s" % (
        name, entry["mean_abs_diff"], entry["changed_pct"], entry["max_luma_diff"], entry["bbox"]))
    for k, v in entry["patches"].items():
        print("     %-18s a=(%d,%d,%d) b=(%d,%d,%d)" % ((k,) + tuple(v["a"]) + tuple(v["b"])))

json.dump({"dir_a": dir_a, "dir_b": dir_b, "patch_radius_px": 5,
           "changed_means_luma_diff_over": 8, "images": results},
          open(out_json, "w"), indent=1)
print("written", out_json)
