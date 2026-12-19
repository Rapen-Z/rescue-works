"""Encode a recorded frame sequence into an MP4 with Blender (run inside Blender, not plain Python).

  /Applications/Blender.app/Contents/MacOS/Blender -b --python tools/encode_recording.py -- \
      <take_dir> <out.mp4> [--fps 30] [--crf HIGH]

<take_dir> is the output folder of tools/web_record.py: frames/fNNNNNN.jpg plus frames.json with
the timestamp of every frame. Chrome hands out frames at an uneven pace, so the take is resampled
to a constant frame rate first (for every output instant the source frame with the nearest
timestamp is linked into <take_dir>/cfr/), then Blender's video sequencer encodes that sequence
as H.264. Colour management is set to pass the frames through unchanged.

Blender is used because the machine has no ffmpeg; Blender ships one.
"""
import json
import os
import shutil
import sys

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if len(argv) < 2:
    sys.exit("usage: blender -b --python encode_recording.py -- <take_dir> <out.mp4> [--fps N] [--crf HIGH]")
take_dir, out_path = argv[0], argv[1]
fps = 30
crf = "HIGH"
if "--fps" in argv:
    fps = int(argv[argv.index("--fps") + 1])
if "--crf" in argv:
    crf = argv[argv.index("--crf") + 1]

info = json.load(open(os.path.join(take_dir, "frames.json")))
frames = [f for f in info["frames"] if f.get("t") is not None]
if len(frames) < 2:
    sys.exit("no frames recorded")
t0 = frames[0]["t"]
stamps = [f["t"] for f in frames]

# ---- constant frame rate ------------------------------------------------------------------
cfr_dir = os.path.join(take_dir, "cfr")
if os.path.isdir(cfr_dir):
    shutil.rmtree(cfr_dir)
os.makedirs(cfr_dir)
count = int((stamps[-1] - t0) * fps) + 1
links = []
src = 0
for k in range(count):
    t = t0 + k / float(fps)
    while src + 1 < len(stamps) and abs(stamps[src + 1] - t) <= abs(stamps[src] - t):
        src += 1
    name = "c%05d.jpg" % k
    os.link(os.path.join(take_dir, "frames", frames[src]["file"]), os.path.join(cfr_dir, name))
    links.append(name)

# ---- encode with the video sequencer -----------------------------------------------------
import bpy  # noqa: E402

scene = bpy.context.scene
scene.render.resolution_x = info["width"]
scene.render.resolution_y = info["height"]
scene.render.resolution_percentage = 100
scene.render.fps = fps
scene.render.fps_base = 1.0
scene.frame_start = 1
scene.frame_end = count
# the frames are what the player saw: no tone mapping, no sRGB conversion surprises
for _name, _value in (("view_transform", "Standard"), ("look", "None")):
    try:
        setattr(scene.view_settings, _name, _value)
    except TypeError:
        pass                          # not offered in this Blender build: the default is used
scene.view_settings.exposure = 0.0
scene.view_settings.gamma = 1.0
scene.render.use_sequencer = True
scene.render.use_compositing = False
scene.render.use_border = False
scene.render.film_transparent = False
editor = scene.sequence_editor_create()
strips = getattr(editor, "strips", None)
if strips is None:
    strips = editor.sequences          # Blender before 4.4
strip = strips.new_image(name="take", filepath=os.path.join(cfr_dir, links[0]), channel=1, frame_start=1)
for name in links[1:]:
    strip.elements.append(name)
# Blender 5: the media type has to be "video" before the video formats can be chosen
scene.render.image_settings.media_type = "VIDEO"
scene.render.image_settings.file_format = "FFMPEG"
ffmpeg = scene.render.ffmpeg
ffmpeg.format = "MPEG4"
ffmpeg.codec = "H264"
ffmpeg.constant_rate_factor = crf
ffmpeg.ffmpeg_preset = "GOOD"
ffmpeg.gopsize = fps
ffmpeg.audio_codec = "NONE"
out_dir = os.path.dirname(os.path.abspath(out_path))
out_base = os.path.join(out_dir, "_rw_encode_")
scene.render.filepath = out_base
bpy.ops.render.render(animation=True)

produced = [n for n in os.listdir(out_dir) if n.startswith("_rw_encode_") and n.endswith(".mp4")]
if len(produced) != 1:
    sys.exit("expected one encoded file, found: %r" % produced)
final = os.path.join(out_dir, produced[0])
if os.path.exists(out_path):
    os.remove(out_path)
os.rename(final, out_path)
shutil.rmtree(cfr_dir, ignore_errors=True)
with open(os.path.join(take_dir, "encode.json"), "w") as fh:
    json.dump({"output": out_path, "fps": fps, "frames": count, "seconds": round(count / float(fps), 2),
               "width": info["width"], "height": info["height"], "codec": "H.264 in MP4 (Blender %s)" % bpy.app.version_string,
               "constantRateFactor": crf, "sourceFrames": len(frames)}, fh, indent=1)
print("ENCODED %s: %d frames at %d fps (%.2f s), %d bytes" % (out_path, count, fps, count / float(fps), os.path.getsize(out_path)))
