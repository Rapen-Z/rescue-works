#!/usr/bin/env python3
"""Extract a Unity .unitypackage into a Unity project (headless, deterministic).

A .unitypackage is a gzipped tar with one directory per asset GUID holding
`asset`, `asset.meta`, `pathname` (the destination under Assets/). This does what
AssetDatabase.ImportPackage does, without an Editor: files are written to their
recorded paths and imported on the next Editor launch. Existing files are not
overwritten unless --force is given.

Usage:
  python3 -I tools/import_unitypackage.py <package.unitypackage> <project_dir> [--force]
"""
import os
import shutil
import sys
import tarfile


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    package, project = argv[0], os.path.abspath(argv[1])
    force = "--force" in argv[2:]
    assets_root = os.path.join(project, "Assets")
    if not os.path.isdir(assets_root):
        print("not a Unity project (no Assets/): %s" % project, file=sys.stderr)
        return 2
    written = skipped = 0
    with tarfile.open(package, "r:gz") as tar:
        members = {}
        for m in tar.getmembers():
            parts = [p for p in m.name.split("/") if p and p != "."]
            if len(parts) == 2 and m.isfile():
                members.setdefault(parts[0], {})[parts[1]] = m
        for guid, files in sorted(members.items()):
            if "pathname" not in files or "asset" not in files:
                continue
            path = tar.extractfile(files["pathname"]).read().decode("utf-8").strip().lstrip("./")
            if not path.startswith("Assets/") or ".." in path.split("/"):
                print("skip suspicious path for %s: %r" % (guid, path), file=sys.stderr)
                continue
            dest = os.path.join(project, path)
            real = os.path.realpath(dest)
            if not real.startswith(os.path.realpath(assets_root) + os.sep):
                print("skip path outside Assets/: %r" % path, file=sys.stderr)
                continue
            if os.path.exists(dest) and not force:
                skipped += 1
                continue
            meta_bytes = b""
            if "asset.meta" in files:
                with tar.extractfile(files["asset.meta"]) as src:
                    meta_bytes = src.read()
            if b"folderAsset: yes" in meta_bytes:
                # a folder: only the folder and its .meta exist
                os.makedirs(dest, exist_ok=True)
                if not os.path.exists(dest + ".meta"):
                    with open(dest + ".meta", "wb") as out:
                        out.write(meta_bytes)
                written += 1
                continue
            os.makedirs(os.path.dirname(dest), exist_ok=True)
            with tar.extractfile(files["asset"]) as src, open(dest, "wb") as out:
                shutil.copyfileobj(src, out)
            if meta_bytes:
                with open(dest + ".meta", "wb") as out:
                    out.write(meta_bytes)
            written += 1
    print("import_unitypackage: wrote %d asset(s), skipped %d existing -> %s" % (written, skipped, assets_root))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
