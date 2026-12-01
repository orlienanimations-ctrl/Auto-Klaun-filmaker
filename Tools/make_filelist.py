#!/usr/bin/env python3
"""Writes docs/DATEILISTE.md: every delivered file with size, line count and SHA-256 (completeness check)."""
import hashlib, os, subprocess
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
files = subprocess.check_output(["git", "ls-files", "--cached", "--others", "--exclude-standard"], cwd=root, text=True).split()
files = sorted(set(f for f in files if os.path.isfile(os.path.join(root, f)) and not f.startswith("docs/DATEILISTE.md") and not f.endswith(".gitkeep")))
rows, total = [], 0
for f in files:
    data = open(os.path.join(root, f), "rb").read()
    lines = data.count(b"\n")
    if f.endswith(".cs"): total += lines
    rows.append(f"| `{f}` | {len(data)} | {lines} | `{hashlib.sha256(data).hexdigest()[:16]}` |")
cs = sum(1 for f in files if f.endswith(".cs"))
asm = sum(1 for f in files if f.endswith(".asmdef"))
out = ["# Dateiliste", "",
       f"{len(files)} Dateien · {cs} C#-Dateien ({total} Zeilen) · {asm} Assembly-Definitionen.", "",
       "Die `.meta`-Dateien mit festen GUIDs liegen im Repository und im Paket bei, sind hier aber nicht einzeln aufgeführt.", "",
       "Prüfsumme = die ersten 16 Zeichen von SHA-256. Kontrolle unter Windows: `certutil -hashfile <Datei> SHA256`.", "",
       "| Datei | Bytes | Zeilen | SHA-256 (Anfang) |", "|---|---|---|---|"] + rows
open(os.path.join(root, "docs", "DATEILISTE.md"), "w").write("\n".join(out) + "\n")
print(f"{len(files)} files, {cs} .cs, {total} lines")
