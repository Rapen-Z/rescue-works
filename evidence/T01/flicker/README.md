# D-RENDER-1 — the road flickered every frame

Reported by the owner while playing the build of 2026-12-18 at the G0 acceptance ("路面渲染一直在闪"). Found and fixed on 2026-12-19.

## What happened

The level lays 16 kit road tiles (`rw_road_segment_8m`, top face at the tile's own height) on the flat shelf of the terrain, which is at that same height (y = 0). Two coplanar surfaces: every pixel of road showed whichever of the two won the depth comparison. With everything frozen (result panel, time scale 0) the picture is perfectly stable; as soon as the camera moves by a fraction of a pixel the comparison flips and whole areas of road jump between the tile's dark asphalt and the terrain's grey.

## How it was measured

`tools/frame_flicker.py` (run inside Blender for numpy and the JPEG decoder) compares consecutive frames of a recording.

| Measurement | Build of 2026-12-18 | Build of 2026-12-19 |
|---|---|---|
| Camera still (frames 30–170 of the take, HUD excluded): mean change per pixel between frames, 0–255 | 1.33 | 0.05 |
| The same, the road cells of the 16×9 grid | 4.4 – 11.7 | 0.0 – 0.2 |
| Everything frozen (result panel up, frames 2100–2230) | 0.00 | not re-measured |
| Unity test, camera moved by 0.4 mm: pixels that changed by more than 14/255 | 79,264 of 921,600 (8.60 %) | 385 (0.04 %) |
| Unity test: terrain seen under the tiles, below their top face | 0.000 m | 0.040 m in the middle, 0.013 m at the edges |

Folders: `static/` (old build, camera still), `static_after/` (new build, same window and exclusions), `result_panel_frozen/` (old build, frozen scene), `crops/` (road edge and guardrail posts, old and new, enlarged 4×). Each has `grid.txt` with the per-cell numbers and `diff.png` / `range.png` showing where the picture changes (amplified ×8; black = no change).

## The fix

Only the mesh the camera sees is lowered under the tiles (`TerrainBuilder.ShelfDip`: 4 cm under the middle of the road, 1 cm at the tile's edge, back to full height over the next metre, so the guardrail posts at 3.35 m stand 6.5 mm above the terrain they see, under half a pixel at play distance). The collision mesh keeps the real height, so the wheels rest on the tiles' visible surface; no prop and no kit model moved.

Regression tests (PlayMode): `Rendering_TerrainSeenUnderTheRoadTilesSitsBelowTheirTopFace`, `Rendering_RoadDoesNotChangeWhenTheCameraMovesByAFractionOfAPixel`. Red on the unfixed code: `evidence/tests/red_road_flicker_no_fix.xml`; green: `evidence/tests/playmode-16.xml`.
