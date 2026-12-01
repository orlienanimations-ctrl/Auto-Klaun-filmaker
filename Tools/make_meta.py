#!/usr/bin/env python3
"""
Creates Unity .meta files for everything under Assets/_Project (and Assets/StreamingAssets) with STABLE GUIDs
(derived from the asset path). Stable GUIDs mean: the folder copy, the .unitypackage and every future update use
the same GUIDs, so scene components and assets keep their script references when PMW is updated.
Existing .meta files are never changed.
"""
import hashlib, os, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TARGETS = ["Assets/_Project"]

def guid(path):
    return hashlib.md5(("PMW-stable-guid:" + path.replace("\\", "/")).encode()).hexdigest()

def meta_for(path, is_dir):
    g = guid(path)
    if is_dir:
        return f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    ext = os.path.splitext(path)[1].lower()
    if ext == ".cs":
        return (f"fileFormatVersion: 2\nguid: {g}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n"
                "  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    if ext == ".asmdef":
        return f"fileFormatVersion: 2\nguid: {g}\nAssemblyDefinitionImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext in (".md", ".txt", ".json"):
        return f"fileFormatVersion: 2\nguid: {g}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    return f"fileFormatVersion: 2\nguid: {g}\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"

def hidden(name):
    return name.startswith(".") or name.endswith("~")

created = 0
for t in TARGETS:
    base = os.path.join(ROOT, t)
    if not os.path.isdir(base): continue
    entries = [(t, True)]
    for dirpath, dirnames, filenames in os.walk(base):
        dirnames[:] = [d for d in dirnames if not hidden(d)]
        rel = os.path.relpath(dirpath, ROOT).replace("\\", "/")
        for d in dirnames: entries.append((rel + "/" + d, True))
        for f in filenames:
            if hidden(f) or f.endswith(".meta"): continue
            entries.append((rel + "/" + f, False))
    for path, is_dir in entries:
        mp = os.path.join(ROOT, path + ".meta")
        if os.path.exists(mp): continue
        open(mp, "w", newline="\n").write(meta_for(path, is_dir))
        created += 1
# "Assets" itself has no meta. Remove metas whose asset vanished.
removed = 0
for t in TARGETS:
    base = os.path.join(ROOT, t)
    for dirpath, _, filenames in os.walk(base):
        for f in filenames:
            if f.endswith(".meta") and not os.path.exists(os.path.join(dirpath, f[:-5])):
                os.remove(os.path.join(dirpath, f)); removed += 1
print(f"meta files created: {created}, removed stale: {removed}")
