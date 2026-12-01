#!/usr/bin/env python3
"""
Builds Release/PMW_Testversion_<version>.unitypackage from Assets/_Project (scripts, asmdefs, folders + .meta).
Import in Unity: Assets → Import Package → Custom Package … Format: tar.gz with <guid>/asset, asset.meta, pathname.
"""
import io, os, re, sys, tarfile, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
VERSION = sys.argv[1] if len(sys.argv) > 1 else "dev"
OUT = os.path.join(ROOT, "Release", f"PMW_Testversion_{VERSION}.unitypackage")

def guid_of(meta_path):
    m = re.search(r"^guid:\s*([0-9a-f]{32})", open(meta_path).read(), re.M)
    if not m: raise SystemExit("no guid in " + meta_path)
    return m.group(1)

def add_bytes(tar, name, data, mtime):
    info = tarfile.TarInfo(name)
    info.size = len(data)
    info.mtime = mtime
    tar.addfile(info, io.BytesIO(data))

os.makedirs(os.path.dirname(OUT), exist_ok=True)
mtime = int(time.time())
count = 0
with tarfile.open(OUT, "w:gz") as tar:
    for dirpath, dirnames, filenames in os.walk(os.path.join(ROOT, "Assets", "_Project")):
        dirnames[:] = sorted(d for d in dirnames if not d.startswith("."))
        items = [(dirpath, True)] + [(os.path.join(dirpath, f), False) for f in sorted(filenames)
                                     if not f.startswith(".") and not f.endswith(".meta")]
        for path, is_dir in items:
            rel = os.path.relpath(path, ROOT).replace("\\", "/")
            meta = path + ".meta"
            if not os.path.exists(meta): raise SystemExit("missing meta (run Tools/make_meta.py): " + rel)
            g = guid_of(meta)
            add_bytes(tar, f"{g}/pathname", rel.encode(), mtime)
            add_bytes(tar, f"{g}/asset.meta", open(meta, "rb").read(), mtime)
            if not is_dir: add_bytes(tar, f"{g}/asset", open(path, "rb").read(), mtime)
            count += 1
print(f"{OUT}: {count} assets, {os.path.getsize(OUT)} bytes")
