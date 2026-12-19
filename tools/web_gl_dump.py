#!/usr/bin/env python3
"""List the WebGL programs a Web build's player draws with, as seen from the browser.

Usage:
  python3 -I tools/web_gl_dump.py <probe page url> [--wait 6] [--json <file>] [--shot <file.png>]

The page has to be the probe copy made by tools/web_probe/make_probe.py (it carries the
observer script). The table answers, per linked GPU program that drew at least once:
how many draw calls and triangles, into which framebuffer (the default one, or one backed
by named textures such as the shadow map), and what its shadow/depth samplers were bound
to on its first draw. That is how to tell whether a pass is skipped by the engine, rejected
by the browser, or drawn with the wrong texture.

Needs tools/web_smoke.py (same folder) for the headless Chrome plumbing.
"""
import argparse
import base64
import json
import os
import shutil
import sys
import tempfile
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import web_smoke  # noqa: E402

DUMP_JS = """(function () {
  var s = window.__glStats;
  if (!s) return JSON.stringify({ error: "no probe statistics on this page" });
  function marks(x) { return x ? x.markers : []; }
  return JSON.stringify({
    frames: s.frames, draws: s.draws, tris: Math.round(s.tris), glErrors: s.glErrors,
    programs: s.programs.map(function (p) {
      return { id: p.id, draws: p.draws, tris: Math.round(p.tris), lines: p.lines, link: p.link,
        targets: p.targets || null, samplers: p.samplers || null,
        vs: marks(p.vs), fs: marks(p.fs), fsLen: p.fs ? p.fs.len : 0, vsLen: p.vs ? p.vs.len : 0,
        fbStatus: p.fbStatus || null, overrideCompare: s.overrideCompare || null, uniforms: p.uniforms || null, uniformLog: p.uniformLog || null, invalidates: s.invalidates || null, noInvalidate: !!s.noInvalidate,
        stage: s.stageSamples.filter(function (e) { return e.prog === p.id; }).slice(-2)
      };
    }),
    glLog: window.__glLog ? window.__glLog.log : null,
    invalidates: s.invalidates || [], noInvalidate: !!s.noInvalidate
  });
})()"""

# markers that name a pass
NAMES = [
    ("hlslcc_zcmp_MainLightShadowmapTexture", "mainShadowReceiver"),
    ("hlslcc_zcmp_AdditionalLightsShadowmapTexture", "additionalShadowReceiver"),
    ("_ShadowBias", "shadowCaster"),
    ("_ShadowmapTexture", "screenSpaceShadows"),
    ("_CameraDepthTexture", "readsCameraDepth"),
    ("_MainLightPosition", "forwardLit"),
]


class Args(object):
    pass


def main(argv):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("url")
    ap.add_argument("--wait", type=float, default=6.0, help="seconds to let the game run before dumping")
    ap.add_argument("--drive", type=float, default=0.0, help="hold W for this many seconds before dumping")
    ap.add_argument("--width", type=int, default=1280)
    ap.add_argument("--height", type=int, default=720)
    ap.add_argument("--chrome", default=web_smoke.DEFAULT_CHROME)
    ap.add_argument("--load-timeout", type=int, default=120)
    ap.add_argument("--json", default="")
    ap.add_argument("--shot", default="")
    ap.add_argument("--gl-log", action="store_true", help="print the shadow pass's GL call log (needs #gllog on the page)")
    ap.add_argument("--only", default="", help="print only this program id (0 = shadow caster, 1 = Lit)")
    ap.add_argument("--eval", default="", help="evaluate a JS expression in the page and print the result")
    args = ap.parse_args(argv)

    a = Args()
    a.chrome, a.width, a.height, a.load_timeout = args.chrome, args.width, args.height, args.load_timeout
    a.out = tempfile.mkdtemp(prefix="rw_gl_dump.")
    smoke = web_smoke.Smoke(a)
    smoke.profile = tempfile.mkdtemp(prefix="rw_gl_dump_chrome.")
    try:
        smoke.start()
        smoke.chrome.call("Emulation.setCPUThrottlingRate", {"rate": 1}, session=smoke.sid) if False else None
        smoke.load(args.url)
        if args.drive > 0:
            smoke.key_down("w")
            time.sleep(args.drive)
            smoke.key_up("w")
        time.sleep(args.wait)
        if args.eval:
            print("eval: " + json.dumps(json.loads(smoke.evaluate(args.eval)), indent=1)[:6000])
        stats = json.loads(smoke.evaluate(DUMP_JS))
        if args.shot:
            with open(args.shot, "wb") as fh:
                fh.write(base64.b64decode(smoke.chrome.call("Page.captureScreenshot", {"format": "png"}, session=smoke.sid)["data"]))
        errs = [e for e in smoke.fresh() if e["kind"] in ("exception", "browser.error")]
    finally:
        halted = [e for e in smoke.fresh() if e["kind"] in ("exception", "browser.error", "console.error")]
        smoke.chrome.close()
        for e in halted[-8:]:
            print("page/console error: " + e["text"][:400].replace("\n", " | "), file=sys.stderr)
        shutil.rmtree(smoke.profile, ignore_errors=True)
        shutil.rmtree(a.out, ignore_errors=True)

    if "error" in stats:
        print(stats["error"], file=sys.stderr)
        return 2
    print("compare override: %s" % stats.get("overrideCompare"))
    gl_log = stats.get("glLog") or []
    shadow_tex = None
    for line in gl_log:
        if line.startswith("--- viewport") and "depth att: tex" in line:
            shadow_tex = line.split("depth att: ")[1].split("(")[0]
            break
    if args.gl_log:
        print("shadow texture: %s; %d logged calls" % (shadow_tex, len(gl_log)))
        for i, line in enumerate(gl_log):
            head = line.split(" [fbo")[0]
            hit = (shadow_tex and shadow_tex + "(" in head) or ("bindTexture(3553," + str(shadow_tex) + ")") in head
            if hit:
                print("    gl| #%d %s  // next: %s" % (i, line[:150], " | ".join(x.split(" [fbo")[0][:40] for x in gl_log[i + 1:i + 4])))
    inv = stats.get("invalidates") or []
    if inv:
        per_frame = len(inv) / max(1, stats["frames"])
        print("invalidateFramebuffer calls: %d (%.1f per frame); noInvalidate=%s" % (len(inv), per_frame, stats.get("noInvalidate")))
        atts = {}
        for e in inv:
            k = (e["tgt"][:70], tuple(e["att"]))
            atts[k] = atts.get(k, 0) + 1
        for (tgt, att), n in sorted(atts.items(), key=lambda kv: -kv[1])[:12]:
            print("    inv| x%d  %s  attachments=%s" % (n, tgt, [hex(a) for a in att]))
    for line in gl_log[:int(os.environ.get("RW_GL_HEAD", "0"))]:
        print("    gl| " + line[:170])
    print("frames %d, draw calls %d, triangles %d, GL errors caught by the page %d"
          % (stats["frames"], stats["draws"], stats["tris"], len(stats["glErrors"])))
    print("%-4s %-9s %-9s %-7s  %s" % ("id", "draws", "tris", "linked", "targets (draw calls)"))
    rows = [p for p in stats["programs"] if p["draws"] > 0 and (not args.only or p["id"] == int(args.only))]
    rows.sort(key=lambda p: -p["draws"])
    if not args.gl_log:
        stats["glLog"] = None
    for p in rows:
        roles = [label for marker, label in NAMES if marker in p["fs"] or marker in p["vs"]]
        targets = ", ".join("%s x%d" % kv for kv in sorted((p["targets"] or {}).items(), key=lambda kv: -kv[1]))
        print("%-4d %-9d %-9d %-7s  %s" % (p["id"], p["draws"], p["tris"], p["link"], targets))
        print("       roles: %s | vs %d chars, fs %d chars" % (", ".join(roles) or "-", p["vsLen"], p["fsLen"]))
        for smp in p["samplers"] or []:
            print("       sampler %s" % smp)
        for st in p.get("stage") or []:
            extra = st.get("extra")
            if extra:
                print("       state at frame %s: %s" % (st.get("frame"), json.dumps(extra)))
        if p.get("fbStatus"):
            print("       framebuffer status: %s" % ({36053: "COMPLETE", 36054: "INCOMPLETE_ATTACHMENT", 36055: "MISSING_ATTACHMENT", 36057: "INCOMPLETE_DIMENSIONS", 36061: "UNSUPPORTED"}.get(p["fbStatus"], p["fbStatus"])))
        GL = {"512": "NEVER", "513": "LESS", "514": "EQUAL", "515": "LEQUAL", "516": "GREATER", "517": "NOTEQUAL", "518": "GEQUAL", "519": "ALWAYS"}
        for uname, uval in (p.get("uniforms") or {}).items():
            print("       uniform %-48s %s" % (uname, uval))
        for sample in (p.get("uniformLog") or [])[1:]:
            for uname, uval in (sample.get("u") or {}).items():
                if "WorldToShadow" in uname or "ShadowParams" in uname or "unity_MatrixVP" in uname:
                    print("       uniform@frame %-5d %-60s %s" % (sample["frame"], uname[:60], uval))
        for st in p.get("stage") or []:
            print("       state at frame %s: viewport %s, %s, depthFunc %s, depthWrite %s, colourMask %s"
                  % (st.get("frame"), st.get("vp"), st.get("fb"), GL.get(str(st.get("depthFunc")), st.get("depthFunc")),
                     st.get("depthMask"), st.get("colorMask")))
    unused = [p["id"] for p in stats["programs"] if p["draws"] == 0]
    print("linked programs that never drew: %s" % (unused or "none"))
    for e in errs:
        print("browser error: " + e["text"][:300])
    if args.json:
        with open(args.json, "w", encoding="utf-8") as fh:
            json.dump(stats, fh, indent=1)
        print("raw statistics written to " + args.json)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
