# iterations — superseded test results

XML files of earlier runs, kept for traceability. Conclusions cite only the folder above.

- 2026-12-18, while the retry fix, the HUD bars and the hint order were being put in: `editmode-5` … `editmode-11`, `playmode-7` … `playmode-14`, `vehicle-1`.
- 2026-12-26, while the winch work of task T03 was being put in: `playmode-17_t03.xml`, `lazy_t03.xml` (several runs, deleted after the final run). The first stall model of that day throttled the reference rescues to 0.25 m/s; its numbers are quoted in `evidence/T03/README.md`. Final results: `../playmode-17.xml`.
- 2026-12-26, while the driving work of task T02 was being put in: `t02_third.xml` (9 of 11 passed: the tight-turn test summed a wrapped heading, the rollover test hit the anti-roll kick of D-PHYS-2; the earlier runs of that day were overwritten). Final results: `../playmode-18.xml`, `../editmode-19.xml`; the kick without its fix: `../red_teleport_kick_no_fix.xml`.
- 2026-12-18, final results for the baseline build before the road flicker fix (D-RENDER-1): `editmode-12.xml` (12 / 12) and `playmode-15.xml` (17 passed + 1 ignored of 18). Superseded on 2026-12-19 by `editmode-13.xml` and `playmode-16.xml` (19 passed + 1 ignored of 20).
