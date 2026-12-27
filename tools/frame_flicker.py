"""Find where the picture changes between consecutive frames although nothing should move.

  /Applications/Blender.app/Contents/MacOS/Blender -b --python tools/frame_flicker.py -- \
      <frames_dir> <first> <last> <out_dir> [--exclude x0,y0,x1,y1 ...]

<frames_dir> holds the JPEG frames written by tools/web_record.py (fNNNNNN.jpg). For frames
first..last the script computes, per pixel, the mean absolute difference to the previous frame
and the range (max - min) over the window, both in 8-bit units. Blender is used only because
its Python has numpy and a JPEG decoder; the machine has neither in the system Python.

Output in <out_dir>: diff.png and range.png (amplified x8, grey = no change), grid.txt with
the mean difference for a 16x9 grid of cells, and for the three cells that change most a
side-by-side crop of two consecutive frames at 4x (crop_N.png). --exclude takes top-left
based pixel rectangles (the HUD) that are left out of the ranking.
"""
import os
import struct
import sys
import zlib

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if len(argv) < 4:
    sys.exit(__doc__)
frame_dir, first, last, out_dir = argv[0], int(argv[1]), int(argv[2]), argv[3]
exclude = []
if "--exclude" in argv:
    for item in argv[argv.index("--exclude") + 1:]:
        exclude.append([int(v) for v in item.split(",")])
if not os.path.isdir(out_dir):
    os.makedirs(out_dir)

import bpy  # noqa: E402
import numpy as np  # noqa: E402


def load(index):
    path = os.path.join(frame_dir, "f%06d.jpg" % index)
    img = bpy.data.images.load(path, check_existing=False)
    img.colorspace_settings.name = "Non-Color"      # raw 8-bit values scaled to 0..1
    w, h = img.size
    buf = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    return buf.reshape(h, w, 4)[::-1, :, :3]        # Blender starts at the bottom-left row


def save_png(name, rgb):
    h, w, _ = rgb.shape
    raw = b"".join(b"\x00" + (np.clip(rgb[y] * 255.0 + 0.5, 0, 255).astype(np.uint8)).tobytes() for y in range(h))

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
    open(os.path.join(out_dir, name), "wb").write(png + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b""))


frames = [load(i) for i in range(first, last + 1)]
stack = np.stack(frames)
h, w = frames[0].shape[:2]
diff = np.abs(np.diff(stack, axis=0)).mean(axis=3)            # (n-1, h, w)
mean_diff = diff.mean(axis=0)
lo, hi = stack.min(axis=0), stack.max(axis=0)
pix_range = (hi - lo).mean(axis=2)
mask = np.ones((h, w), dtype=bool)
for x0, y0, x1, y1 in exclude:
    mask[y0:y1, x0:x1] = False

gain = 8.0
save_png("diff.png", np.clip(mean_diff[..., None] * gain, 0, 1).repeat(3, axis=2))
save_png("range.png", np.clip(pix_range[..., None] * gain, 0, 1).repeat(3, axis=2))

cols, rows = 16, 9
cw, ch = w // cols, h // rows
cells = []
lines = ["mean |frame - previous| per cell, 8-bit units; window frames %d..%d" % (first, last),
         "whole frame (mask): %.2f   whole frame without mask: %.2f" % (mean_diff[mask].mean() * 255, mean_diff.mean() * 255)]
for r in range(rows):
    row = []
    for c in range(cols):
        cell = mean_diff[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw]
        m = mask[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw]
        value = float(cell[m].mean()) * 255 if m.any() else -1.0
        row.append(value)
        cells.append((value, r, c))
    lines.append(" ".join("%5.1f" % v for v in row))
open(os.path.join(out_dir, "grid.txt"), "w").write("\n".join(lines) + "\n")
print("\n".join(lines))

# the frames that differ most overall, and the three cells that flicker most
worst = int(np.argmax([float(d[mask].mean()) for d in diff]))
print("largest change between frames %d and %d" % (first + worst, first + worst + 1))
order = sorted(cells, reverse=True)[:3]
for n, (value, r, c) in enumerate(order):
    y0, y1 = max(0, r * ch - ch // 2), min(h, (r + 1) * ch + ch // 2)
    x0, x1 = max(0, c * cw - cw // 2), min(w, (c + 1) * cw + cw // 2)
    a = frames[worst][y0:y1, x0:x1]
    b = frames[worst + 1][y0:y1, x0:x1]
    pair = np.concatenate([a, np.ones((a.shape[0], 4, 3), dtype=np.float32), b], axis=1)
    big = pair.repeat(4, axis=0).repeat(4, axis=1)
    save_png("crop_%d.png" % n, big)
    print("crop_%d.png: cell row %d col %d, pixels x %d..%d y %d..%d, mean diff %.1f" % (n, r, c, x0, x1, y0, y1, value))
