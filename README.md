# Rescue Works: Build, Drive & Recover

《极限工程救援》 — a single-player 3D physics rescue sandbox for the browser (CrazyGames first; a paid Steam edition later). You drive a recovery truck, place anchors and pulleys, rig a winch line and pull stranded vehicles back to safety. *No road? Build one. No way? Make one.*

Repository: <https://github.com/Rapen-Z/rescue-works> (public; baseline = tag `t00-baseline`). This repository is the whole project: Unity project, level data, art sources, tools, tests, evidence and documents. The Web build is delivered next to it as a ZIP with a SHA-256 record (see `release/`).

**Current stage: S1 complete, G1 accepted by the owner on 2027-01-01 (their one piece of feedback is handled)** — the first level *Cliff Edge Rescue* (one truck, one stranded car, winch + anchors + pulleys + layable ramps, two verified rescue solutions) now runs on the reworked physics: hill starts, a winch that stalls at its rated pull and lets go on overload, a retry that leaves nothing pulling, ramps the player lays. After the G1 feedback: placed anchors and pulleys are solid to vehicles, the reference rig's anchor stands on the verge clear of the towed car's lane, the recovered car's parking brake goes on once it is in the safe zone, and a retry stops the wheels that were turning. The build of 2027-01-01 was self-checked in the browser (52/52, ten real failures and retries 24/24) and recorded; the owner played the 2026-12-26 build, not this one. See [PROJECT_STATUS.md](PROJECT_STATUS.md) for what passed, what failed and what was not tested, [CURRENT_STATE_AUDIT.md](CURRENT_STATE_AUDIT.md) for the full feature / defect audit, and [BASELINE.md](BASELINE.md) for the inventory.

## Requirements

| Tool | Version used | Where |
|---|---|---|
| Unity (with the WebGL Build Support module) | 6000.3.30f1 LTS | `/Applications/Unity/Hub/Editor/6000.3.30f1/` |
| Google Chrome (headless browser tests) | 158 | `/Applications/Google Chrome.app` |
| Python | 3.9+ (standard library only) | `python3` |
| Blender (art production from V0.2 on; not needed to build or play) | 5.2.5 LTS | `/Applications/Blender.app` |

Unity packages: URP 17.3.0, uGUI 2.0 + TextMeshPro, Test Framework 1.6.0. No other third-party runtime dependency.

## Run the game

Build and serve it over HTTP, then open the printed address in Chrome:

```sh
tools/unity_headless.sh build-web -executeMethod RescueWorks.Editor.BuildCommands.BuildWebRelease
python3 -I tools/serve_web.py release/web --port 8765
# → http://127.0.0.1:8765/
```

A full build takes 2–4 minutes (IL2CPP); later builds about a minute. The build report lands in `evidence/logs/build_web_<timestamp>.json`. To play the delivered ZIP instead: unpack it into an empty folder and serve that folder the same way (the files are Brotli-compressed; opening `index.html` directly or using `python -m http.server` does not work).

Controls: **W/S** drive and reverse, **A/D** steer, **Space** brake, **B** build mode, **1–5** tool (5 = ramp, right-click turns it), left click place, right-drag orbit, **E** winch in, **Q** pay out, **R** retry (vehicles back to their start; placed anchors and pulleys stay; the line stays when it still reaches), **Z** / **Ctrl+Y** undo, **Esc** cancel, **P** pause. Touch controls appear on touch devices.

The build has a self-test mode for automated checks: add `?autotest=1` to the URL and the game prints a telemetry line every second; **F8** / **F9** apply the two scripted rescue solutions.

## Tests

```sh
# Unity unit and integration tests (EditMode, then PlayMode)
tools/unity_headless.sh tests-editmode --no-quit -runTests -testPlatform EditMode -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/editmode.xml"
tools/unity_headless.sh tests-playmode --no-quit -runTests -testPlatform PlayMode -testFilter "RescueWorks.Tests" -testResults "$PWD/evidence/tests/playmode.xml"

# Browser smoke test: plays the real build in headless Chrome with real key and mouse events (52 checks),
# then drives the truck off the cliff and retries ten times (24 checks)
python3 -I tools/serve_web.py release/web --port 8765 &
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --out evidence/web_smoke/<date>_s1
python3 -I tools/web_smoke.py "http://127.0.0.1:8765/?autotest=1" --scenario failures --out evidence/web_smoke/<date>_l01_failures
python3 -I tools/web_art_shots.py "http://127.0.0.1:8765/index.html" --out evidence/<task>/art/<when>/web --build release/web   # the art baseline poses + frame times

# Browser console of a running build (no page scripts involved)
tools/web_console.sh http://127.0.0.1:8765/ 20 evidence/logs/web_console.log
```

Latest results (2027-01-01): EditMode 21 / 21 passed, PlayMode 37 passed + 1 ignored (open defect D-SHADOW-1), browser smoke 52 / 52 passed, failure-and-retry scenario 24 / 24 passed. Details and the manual test matrix: [docs/TEST_PLAN.md](docs/TEST_PLAN.md).

## Layout

| Path | Content |
|---|---|
| `unity/RescueWorks/` | Unity project. `Assets/RescueWorks/` holds scripts (`Scripts/Runtime`, `Scripts/Editor`), tests, art (`Art/`), level data (`Resources/Levels/*.json`) and the asset index (`ASSET_MANIFEST.json`). |
| `art_source/` | Editable art sources (the V0.1 kit's generator scripts; Blender files from V0.2 on). |
| `artkit_v0.1/RescueWorks_ArtKit/` | The hand-off art kit as received (GLB models, UI PNGs, docs, physics shapes). |
| `handoff/`, `RescueWorks_Developer_Handoff.zip` | The production brief, art roadmap and the kit archive the project started from. |
| `游戏规划/` | The continuation manual added on 2026-12-15: 24 task cards (T00–T23), stage gates G0–G6, status template, per-stage packs. Not edited by the agent. |
| `docs/` | Design, market, technical, test, performance and release documents. |
| `tools/` | Build wrapper, local web server, browser smoke test, browser recording (`web_record.py` + `encode_recording.py`), the art baseline in a browser (`web_art_shots.py`), GLB validator, kit preparation (V0.1 `prepare_artkit.py`, S2 `prepare_s2_art.py`), kit-versus-project comparison, the poly count / material report (`art_report.py`), and the Editor-versus-browser comparison of the art shots (`art_shots_compare.py`, run through Blender). |
| `release/` | The tested Web build (`web/`, not versioned) and its ZIP with SHA-256. |
| `evidence/` | Test results, build reports, browser smoke output, screenshots, logs. |

Root documents: [BASELINE](BASELINE.md) · [CURRENT_STATE_AUDIT](CURRENT_STATE_AUDIT.md) · [PROJECT_STATUS](PROJECT_STATUS.md) · [TASK_LOG](TASK_LOG.md) · [DECISIONS](DECISIONS.md) · [CHANGELOG](CHANGELOG.md). Design documents: [GAME_DESIGN](docs/GAME_DESIGN.md) · [MARKET_RESEARCH](docs/MARKET_RESEARCH.md) · [COMPETITOR_ANALYSIS](docs/COMPETITOR_ANALYSIS.md) · [CRAZYGAMES_REQUIREMENTS](docs/CRAZYGAMES_REQUIREMENTS.md) · [STEAM_RELEASE_PLAN](docs/STEAM_RELEASE_PLAN.md) · [ART_BIBLE](docs/ART_BIBLE.md) · [ASSET_LICENSES](docs/ASSET_LICENSES.md) · [TECH_ARCHITECTURE](docs/TECH_ARCHITECTURE.md) · [PHYSICS_DESIGN](docs/PHYSICS_DESIGN.md) · [LEVEL_DESIGN](docs/LEVEL_DESIGN.md) · [RETENTION_DESIGN](docs/RETENTION_DESIGN.md) · [TEST_PLAN](docs/TEST_PLAN.md) · [PERFORMANCE_REPORT](docs/PERFORMANCE_REPORT.md)

## License

No licence is granted: the owner keeps all rights to this project's code, levels, art and documents. The repository is public so that the work can be reviewed; it is not open source. Third-party components keep their own licences (Unity packages under the Unity Companion License, the TextMeshPro font under the SIL Open Font License) — see [docs/ASSET_LICENSES.md](docs/ASSET_LICENSES.md). `游戏规划/` contains the owner's planning material and is not edited by the agent.

## Conventions

- Engine version, tool versions and every decision with its reason are recorded in [DECISIONS.md](DECISIONS.md).
- Nothing is called done without a measurement: each document separates **passed**, **failed** and **not tested**.
- Work follows the task cards in `游戏规划/RescueWorks_Continuation_Plan/tasks/` (one card per run, commit messages `Txx: …`, work on `work/…` branches, evidence in `evidence/Txx/`).
- No paid service, public deployment or store submission happens without the owner's approval; pushes go only to the repository the owner authorised.
