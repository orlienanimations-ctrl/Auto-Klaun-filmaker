#!/usr/bin/env python3
"""Splits C# files so that every top-level type listed in PLAN lives in its own file (Unity requires
MonoBehaviour / ScriptableObject classes to be in a file with the same name). Pure move: code is unchanged."""
import os, re, sys

ROOT = sys.argv[1]  # Assets/_Project

# source file -> {target file: [type names]}; types not listed stay in the source file
PLAN = {
    "Scripts/World/Environment.cs": {
        "EnvironmentSettings.cs": ["EnvironmentSettings", "EnvironmentState"],
        "EnvironmentController.cs": ["EnvironmentController"],
    },
    "Scripts/World/Props.cs": {
        "PropDefinition.cs": ["PropDefinition"],
        "PropCatalog.cs": ["PropCatalog"],
        "PlacedProp.cs": ["PlacedProp", "PlacedPropData"],
        "PropService.cs": ["PropService", "WorldStateData"],
    },
    "Scripts/Actors/Definitions.cs": {
        "CharacterDefinition.cs": ["CharacterDefinition"],
        "VehicleDefinition.cs": ["VehicleDefinition"],
        "ActorCatalog.cs": ["ActorCatalog"],
    },
    "Scripts/Media/AudioLibrary.cs": {
        "AudioService.cs": ["AudioService"],
    },
    "Scripts/Film/DirectorTools.cs": {
        "FlyCamera.cs": ["FlyCamera"],
    },
    "Scripts/Gameplay/PlayerControl.cs": {
        "PlayerDrivers.cs": ["PlayerCharacterDriver", "PlayerVehicleDriver"],
        "ThirdPersonCamera.cs": ["ThirdPersonCamera"],
    },
    "Scripts/Gameplay/PlayerController.cs": {
        "Interactable.cs": ["Interactable"],
    },
    "Scripts/Gameplay/Missions.cs": {
        "MissionDefinition.cs": ["ObjectiveType", "Objective", "MissionDefinition", "GameProgressData"],
        "MissionMarker.cs": ["MissionMarker"],
        "MissionService.cs": ["MissionService"],
        "ExtrasSpawner.cs": ["ExtrasSpawner"],
    },
    "Scripts/App/AppController.cs": {
        "MenuOrbitCamera.cs": ["MenuOrbitCamera"],
    },
}

DECL = re.compile(r"^\s*(?:\[[^\]]*\]\s*)*(?:public|internal|static|sealed|abstract|partial|\s)*\s*(class|struct|enum|interface)\s+(\w+)")

def split(path):
    src = open(path, encoding="utf-8").read()
    lines = src.split("\n")
    # header = everything before the namespace line
    ns_idx = next(i for i, l in enumerate(lines) if l.startswith("namespace "))
    header = "\n".join(lines[:ns_idx]).rstrip() + "\n\n"
    ns_line = lines[ns_idx]
    assert lines[ns_idx + 1].strip() == "{"
    body = lines[ns_idx + 2:]
    # drop the namespace's closing brace (last non-empty line)
    while body and body[-1].strip() == "": body.pop()
    assert body[-1].strip() == "}", path
    body = body[:-1]

    # split body into top-level chunks (leading comments/attributes belong to the following type)
    chunks, cur, depth, name = [], [], 0, None
    for line in body:
        if depth == 0 and name is None:
            m = DECL.match(line)
            if m: name = m.group(2)
        cur.append(line)
        depth += line.count("{") - line.count("}")
        if name is not None and depth == 0 and ("}" in line or line.rstrip().endswith(";")):
            chunks.append((name, cur)); cur, name = [], None
    rest = [l for l in cur if l.strip()]
    assert not rest, f"unparsed tail in {path}: {rest[:3]}"
    return header, ns_line, chunks

def write(path, header, ns_line, chunk_list):
    text = header + ns_line + "\n{\n"
    parts = []
    for _, lines in chunk_list:
        while lines and lines[0].strip() == "": lines = lines[1:]
        parts.append("\n".join(lines).rstrip())
    text += "\n\n".join(parts) + "\n}\n"
    open(path, "w", encoding="utf-8").write(text)

for rel, targets in PLAN.items():
    path = os.path.join(ROOT, rel)
    header, ns_line, chunks = split(path)
    names = [n for n, _ in chunks]
    moved = set()
    for target, types in targets.items():
        sel = [c for c in chunks if c[0] in types]
        missing = set(types) - {n for n, _ in sel}
        assert not missing, f"{rel}: types not found {missing} (have {names})"
        write(os.path.join(os.path.dirname(path), target), header, ns_line, sel)
        moved |= set(types)
    remaining = [c for c in chunks if c[0] not in moved]
    if remaining:
        write(path, header, ns_line, remaining)
        print(f"{rel}: kept {[n for n, _ in remaining]}, moved {sorted(moved)}")
    else:
        os.remove(path)
        print(f"{rel}: fully split into {list(targets)}")
