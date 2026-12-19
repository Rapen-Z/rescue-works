#!/usr/bin/env python3
"""Build a probe copy of a Web build: same files, plus a console recorder.

Usage: make_probe.py <release_dir> <out_dir>

The probe index.html is the release index.html with one extra <script> in <head>
(probe.js, which records console output into window.__probeLog). Build/ and
TemplateData/ are symlinked, so the bytes under test are the released ones.
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))


def main():
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    release, out = (os.path.abspath(p) for p in sys.argv[1:3])
    with open(os.path.join(release, "index.html"), encoding="utf-8") as f:
        html = f.read()
    if "</head>" not in html:
        sys.exit("index.html has no </head>")
    os.makedirs(out, exist_ok=True)
    for name in ("Build", "TemplateData", "StreamingAssets"):
        src = os.path.join(release, name)
        if not os.path.isdir(src):
            continue
        dst = os.path.join(out, name)
        if os.path.islink(dst):
            os.unlink(dst)
        if not os.path.exists(dst):
            os.symlink(src, dst)
    with open(os.path.join(HERE, "probe.js"), encoding="utf-8") as f:
        probe = f.read()
    # inline so the probe page is a single self-contained file next to the build
    html = html.replace("</head>", "  <script>\n" + probe + "  </script>\n  </head>", 1)
    html = re.sub(r"<title>.*?</title>", "<title>PROBE | " + re.search(r"<title>(.*?)</title>", html).group(1) + "</title>", html, count=1)
    with open(os.path.join(out, "index.html"), "w", encoding="utf-8") as f:
        f.write(html)
    print("probe site written to", out)


if __name__ == "__main__":
    main()
