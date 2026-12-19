#!/usr/bin/env python3
"""Look up C# API member names in the Unity Editor's shipped XML documentation.

Unity 6000.3 keeps the reference docs at
  <Unity.app>/Contents/Resources/Scripting/Managed/{UnityEngine,UnityEditor}/*.xml
so member/type names can be verified offline instead of from memory.

Usage:
  python3 -I tools/unity_api.py <managed_dir> <regex> [<regex> ...]
Example:
  python3 -I tools/unity_api.py "$UD" 'P:UnityEngine.RenderSettings\.ambient' 'WebGL\.useWasm2023'
"""
import glob
import os
import re
import sys


def main(argv):
    if len(argv) < 3:
        print(__doc__)
        return 2
    managed, patterns = argv[0], [re.compile(p) for p in argv[1:]]
    files = sorted(glob.glob(os.path.join(managed, "*", "*.xml")))
    names = {}
    for path in files:
        try:
            with open(path, "r", encoding="utf-8", errors="replace") as fh:
                for line in fh:
                    m = re.search(r'name="([TFPME]):([^"]+)"', line)
                    if m:
                        names.setdefault(m.group(2), os.path.basename(path))
        except OSError:
            continue
    for pat in patterns:
        hits = sorted(n for n in names if pat.search(n))
        print("== /%s/  (%d hits)" % (pat.pattern, len(hits)))
        for n in hits[:80]:
            print("   ", n, "  <", names[n], ">")
        if len(hits) > 80:
            print("    ... %d more" % (len(hits) - 80))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
