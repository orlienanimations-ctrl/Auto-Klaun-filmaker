#!/usr/bin/env python3
"""
Unity 6 compile check for POLYGON MOVIE WORLD.

Compiles the PMW assemblies the way the Unity editor does, against the REAL assemblies of a Unity 6 editor
installation and the REAL source of the packages bundled with that editor (Input System, uGUI, Test Framework,
NUnit). asmdef rules (references, includePlatforms, defineConstraints, versionDefines) are evaluated like
Unity's EditorCompilation (versionDefines are applied before defineConstraints are checked).

Two passes:
  editor  – UNITY_EDITOR defines, UnityEditor references, test assemblies included
  player  – Windows standalone player defines, no UnityEditor, editor-only assemblies skipped

Usage: python3 unity6check.py <unity-editor-root> <project-assets-dir> <work-dir> [--no-ugui]
  --no-ugui   compile the Input System without its uGUI integration (UNITY_INPUT_SYSTEM_ENABLE_UI off).
              Needed where the uGUI package itself depends on engine-internal assemblies outside Editor/Data/Managed
              (seen with 6000.6). PMW does not use the Input System's uGUI classes.
  <unity-editor-root>  folder that contains Editor/Data (e.g. "C:/Program Files/Unity/Hub/Editor/6000.0.86f1")
This does not replace running the project in Unity: it proves API/compile compatibility, not runtime behaviour.
"""
import glob, json, os, re, shutil, subprocess, sys, tarfile

EDITOR_ROOT, PROJECT_ASSETS, WORK = (os.path.abspath(a) for a in sys.argv[1:4])
NO_UGUI = "--no-ugui" in sys.argv
# Windows/Linux: <root>/Editor/Data · macOS: <root>/Unity.app/Contents (or the .app itself)
if os.path.isdir(os.path.join(EDITOR_ROOT, "Unity.app", "Contents")): DATA = os.path.join(EDITOR_ROOT, "Unity.app", "Contents")
elif EDITOR_ROOT.endswith(".app"): DATA = os.path.join(EDITOR_ROOT, "Contents")
else: DATA = os.path.join(EDITOR_ROOT, "Editor", "Data")
MANAGED = os.path.join(DATA, "Managed", "UnityEngine")
PKGMGR = os.path.join(DATA, "Resources", "PackageManager")

# ---------------------------------------------------------------------------------------------- versions
def unity_version():
    # ivy.xml / modules.json are not always present; the UnityEditor.CoreModule.xml does not carry it either.
    m = re.search(r"(6000\.\d+\.\d+[abfp]\d+)", sys.argv[1])
    if m: return m.group(1)
    raise SystemExit("Cannot infer Unity version from path; include it, e.g. .../6000.0.86f1")

UNITY = unity_version()

def parse_unity(v):
    m = re.match(r"(\d+)\.(\d+)(?:\.(\d+))?(?:([abfpx])(\d+))?", v)
    major, minor, patch = int(m.group(1)), int(m.group(2)), int(m.group(3) or 0)
    kind = {"a": 0, "b": 1, "f": 2, "p": 3, "x": 0}.get(m.group(4) or "a", 0)
    return (major, minor, patch, kind, int(m.group(5) or 0))

def parse_sem(v):
    m = re.match(r"(\d+)(?:\.(\d+))?(?:\.(\d+))?(?:-(.+))?", v.strip())
    return (int(m.group(1)), int(m.group(2) or 0), int(m.group(3) or 0), 0 if m.group(4) else 1)

def satisfies(expr, version, parse):
    expr = expr.strip()
    v = parse(version)
    if expr and expr[0] in "[(":
        lo_inc, hi_inc = expr[0] == "[", expr[-1] == "]"
        parts = [p.strip() for p in expr[1:-1].split(",")]
        if len(parts) == 1:  # [x] exact
            return v == parse(parts[0])
        lo, hi = parts
        ok = True
        if lo: ok &= v >= parse(lo) if lo_inc else v > parse(lo)
        if hi: ok &= v <= parse(hi) if hi_inc else v < parse(hi)
        return ok
    return v >= parse(expr)

# ---------------------------------------------------------------------------------------------- packages
PKG_DIR = os.path.join(WORK, "packages")

def unpack_packages():
    shutil.rmtree(PKG_DIR, ignore_errors=True)
    os.makedirs(PKG_DIR)
    pkgs = {}
    for tgz in glob.glob(os.path.join(PKGMGR, "Editor", "com.unity.inputsystem-*.tgz")):
        name = os.path.basename(tgz)[:-4]
        dst = os.path.join(PKG_DIR, name)
        with tarfile.open(tgz) as t: t.extractall(dst, filter="data") if hasattr(tarfile, "data_filter") else t.extractall(dst)
        pkgs["com.unity.inputsystem"] = os.path.join(dst, "package")
    for name in (("com.unity.ugui",) if not NO_UGUI else ()) + ("com.unity.test-framework", "com.unity.ext.nunit"):
        p = os.path.join(PKGMGR, "BuiltInPackages", name)
        if os.path.isdir(p): pkgs[name] = p
    versions = {"Unity": (UNITY, "unity")}
    for name, path in pkgs.items():
        versions[name] = (json.load(open(os.path.join(path, "package.json")))["version"], "pkg")
    for mod in glob.glob(os.path.join(PKGMGR, "BuiltInPackages", "com.unity.modules.*")):
        if os.path.isdir(mod): versions[os.path.basename(mod)] = ("1.0.0", "pkg")
    return pkgs, versions

# ---------------------------------------------------------------------------------------------- asmdefs
def ignored_dir(path):
    return any(part.endswith("~") or (part.startswith(".") and part not in (".", "..")) for part in path.replace("\\", "/").split("/"))

def collect_asmdefs(root, skip_tests_folder):
    out = []
    for p in glob.glob(os.path.join(root, "**", "*.asmdef"), recursive=True):
        rel = os.path.relpath(p, root)
        if ignored_dir(os.path.dirname(rel)): continue
        if skip_tests_folder and rel.replace("\\", "/").split("/")[0] == "Tests": continue
        out.append(p)
    return out

def load_asmdefs(paths, origin):
    res = {}
    for p in paths:
        d = json.load(open(p, encoding="utf-8-sig"))
        d["_dir"] = os.path.dirname(p)
        d["_path"] = p
        d["_origin"] = origin
        res[d["name"]] = d
    return res

def sources_for(asm, all_dirs):
    folder = asm["_dir"]
    files = []
    for f in glob.glob(os.path.join(folder, "**", "*.cs"), recursive=True):
        if ignored_dir(os.path.relpath(os.path.dirname(f), folder)): continue
        owner = max((d for d in all_dirs if f.startswith(d + os.sep)), key=len)
        if owner == folder: files.append(f)
    return sorted(files)

# ---------------------------------------------------------------------------------------------- defines
def unity_defines(editor):
    major, minor, patch, _, _ = parse_unity(UNITY)
    d = [f"UNITY_{major}_{minor}_{patch}", f"UNITY_{major}_{minor}", f"UNITY_{major}"]
    for v in ["5_3", "5_4", "5_5", "5_6", "2017_1", "2017_2", "2017_3", "2017_4", "2018_1", "2018_2", "2018_3", "2018_4",
              "2019_1", "2019_2", "2019_3", "2019_4", "2020_1", "2020_2", "2020_3", "2021_1", "2021_2", "2021_3",
              "2022_1", "2022_2", "2022_3", "2023_1", "2023_2", "2023_3"]:
        d.append(f"UNITY_{v}_OR_NEWER")
    for m in range(0, minor + 1): d.append(f"UNITY_6000_{m}_OR_NEWER")
    d += ["PLATFORM_ARCH_64", "UNITY_64", "UNITY_INCLUDE_TESTS", "ENABLE_AUDIO", "ENABLE_CLOTH", "ENABLE_PHYSICS",
          "ENABLE_DIRECTOR", "ENABLE_TERRAIN", "ENABLE_UNITYEVENTS", "ENABLE_VR", "ENABLE_AR", "ENABLE_WEBCAM",
          "ENABLE_UNITYWEBREQUEST", "ENABLE_VIDEO", "ENABLE_PROFILER", "ENABLE_MONO", "NET_STANDARD_2_0", "NET_STANDARD",
          "NET_STANDARD_2_1", "NETSTANDARD", "NETSTANDARD2_1", "PLATFORM_STANDALONE", "PLATFORM_STANDALONE_WIN",
          "UNITY_STANDALONE_WIN", "UNITY_STANDALONE", "ENABLE_INPUT_SYSTEM", "UNITY_ASSERTIONS", "CSHARP_7_OR_LATER",
          "CSHARP_7_3_OR_NEWER", "TEXTCORE_1_0_OR_NEWER", "ENABLE_CUSTOM_RENDER_TEXTURE", "ENABLE_SPRITES", "ENABLE_TILEMAP"]
    if editor: d += ["UNITY_EDITOR", "UNITY_EDITOR_64", "UNITY_EDITOR_WIN", "DEBUG", "TRACE"]
    return d

def version_defines(asm, versions):
    out = []
    for vd in asm.get("versionDefines", []):
        name = vd["name"]
        if name not in versions: continue
        ver, kind = versions[name]
        expr = vd.get("expression", "")
        if not expr or satisfies(expr, ver, parse_unity if kind == "unity" else parse_sem):
            out.append(vd["define"])
    return out

def constraint_ok(constraint, defines):
    for alt in constraint.split("||"):
        alt = alt.strip()
        if alt.startswith("!"):
            if alt[1:] not in defines: return True
        elif alt in defines: return True
    return False

# ---------------------------------------------------------------------------------------------- build
UNITY_SERIALIZED_BASES = {"MonoBehaviour", "ScriptableObject", "EditorWindow", "StateMachineBehaviour"}

def check_file_names(root):
    """Unity rule: a MonoBehaviour / ScriptableObject / EditorWindow class must live in a .cs file of the same name,
    otherwise scene components and assets lose their script reference. Not detectable by the C# compiler."""
    problems = []
    for f in glob.glob(os.path.join(root, "**", "*.cs"), recursive=True):
        text = open(f, encoding="utf-8").read()
        stem = os.path.splitext(os.path.basename(f))[0]
        for m in re.finditer(r"\bclass\s+(\w+)\s*:\s*([\w\.]+)", text):
            name, base = m.group(1), m.group(2).split(".")[-1]
            if base in UNITY_SERIALIZED_BASES and name != stem:
                problems.append(f"{os.path.relpath(f, root)}: '{name}' derives from {base} but the file is not named {name}.cs")
    return problems

def main():
    fn_problems = check_file_names(PROJECT_ASSETS)
    print("Unity file-name rule (MonoBehaviour/ScriptableObject/EditorWindow): " + ("OK" if not fn_problems else f"{len(fn_problems)} PROBLEMS"))
    for p in fn_problems: print("  " + p)
    pkgs, versions = unpack_packages()
    asms = {}
    asms.update(load_asmdefs(collect_asmdefs(pkgs["com.unity.inputsystem"], True), "package"))
    if "com.unity.ugui" in pkgs: asms.update(load_asmdefs(collect_asmdefs(pkgs["com.unity.ugui"], True), "package"))
    asms.update(load_asmdefs(collect_asmdefs(pkgs["com.unity.test-framework"], True), "package"))
    asms.update(load_asmdefs(collect_asmdefs(PROJECT_ASSETS, False), "project"))
    nunit = glob.glob(os.path.join(pkgs["com.unity.ext.nunit"], "**", "nunit.framework.dll"), recursive=True)
    nunit = nunit[0]
    all_dirs = [a["_dir"] for a in asms.values()]

    print(f"Unity {UNITY}  |  " + ", ".join(f"{k} {v[0]}" for k, v in sorted(versions.items())
                                              if not k.startswith("com.unity.modules")))
    exit_code = 1 if fn_problems else 0
    report = {"file_name_rule": fn_problems, "unity": UNITY, "packages": {k: v[0] for k, v in versions.items() if not k.startswith("com.unity.modules")}, "passes": {}}

    for mode in ("editor", "player"):
        editor = mode == "editor"
        base = unity_defines(editor)
        # 1. Which assemblies take part (includePlatforms + defineConstraints, evaluated like Unity).
        active, excluded = {}, {}
        for name, a in asms.items():
            plats = a.get("includePlatforms", [])
            if not editor and plats == ["Editor"]: excluded[name] = "Editor-only"; continue
            if not editor and plats and "WindowsStandalone64" not in plats: excluded[name] = "platform"; continue
            defs = base + version_defines(a, versions)
            cons = a.get("defineConstraints", [])
            if not editor and "UNITY_INCLUDE_TESTS" in cons: excluded[name] = "tests (player)"; continue
            bad = [c for c in cons if not constraint_ok(c, defs)]
            if bad: excluded[name] = "defineConstraints " + ",".join(bad); continue
            active[name] = defs

        # 2. Reference integrity for PMW assemblies.
        problems = []
        for name in active:
            a = asms[name]
            if a["_origin"] != "project": continue
            for r in a.get("references", []):
                if r.startswith("GUID:"): problems.append(f"{name}: GUID reference {r} (use names)")
                elif r not in asms: problems.append(f"{name}: reference '{r}' does not exist in the project")
                elif r not in active: problems.append(f"{name}: reference '{r}' is excluded in {mode} ({excluded.get(r)})")
        # cycles
        def visit(n, stack):
            if n in stack: problems.append("cycle: " + " -> ".join(stack + [n])); return
            for r in asms[n].get("references", []):
                if r in active: visit(r, stack + [n])
        for n in active:
            if asms[n]["_origin"] == "project": visit(n, [])

        # 3. Write csproj files.
        out = os.path.join(WORK, mode)
        shutil.rmtree(out, ignore_errors=True)
        os.makedirs(out)
        # Like Unity: reference the split module assemblies, never the monolithic UnityEngine.dll / UnityEditor.dll.
        modules = [p for p in glob.glob(os.path.join(MANAGED, "*.dll")) if os.path.basename(p) not in ("UnityEngine.dll", "UnityEditor.dll")]
        engine = [p for p in modules if os.path.basename(p).startswith("UnityEngine.")]
        editor_dlls = [p for p in modules if os.path.basename(p).startswith("UnityEditor.")] if editor else []
        for name, defs in active.items():
            a = asms[name]
            refs = list(engine) + list(editor_dlls)
            if "nunit.framework.dll" in a.get("precompiledReferences", []) or name in ("UnityEngine.TestRunner", "UnityEditor.TestRunner"):
                refs.append(nunit)
            # Unity resolves the Input System's reference "Unity.ugui" to the uGUI runtime assembly of the
            # com.unity.ugui package (UnityEngine.UI); mirror that so the package compiles with its UI support.
            alias = {"Unity.ugui": ["UnityEngine.UI", "UnityEditor.UI"]}
            proj_refs = [x for r in a.get("references", []) for x in alias.get(r, [r])]
            proj_refs = [r for r in dict.fromkeys(proj_refs) if r in active]
            srcs = sources_for(a, all_dirs)
            pdir = os.path.join(out, name)
            os.makedirs(pdir)
            items = "\n".join(f'    <Compile Include="{s}" />' for s in srcs)
            rs = "\n".join(f'    <Reference Include="{os.path.splitext(os.path.basename(r))[0]}"><HintPath>{r}</HintPath><Private>false</Private></Reference>' for r in dict.fromkeys(refs))
            prs = "\n".join(f'    <ProjectReference Include="../{p}/{p}.csproj" />' for p in proj_refs)
            open(os.path.join(pdir, name + ".csproj"), "w").write(f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <AssemblyName>{name}</AssemblyName>
    <LangVersion>9.0</LangVersion>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <DefineConstants>{';'.join(dict.fromkeys(defs))}</DefineConstants>
    <AllowUnsafeBlocks>{str(a.get('allowUnsafeCode', False)).lower()}</AllowUnsafeBlocks>
    <Nullable>disable</Nullable>
    <GenerateDocumentationFile>false</GenerateDocumentationFile>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <ProduceReferenceAssembly>false</ProduceReferenceAssembly>
    <NoWarn>CS1591;CS1701;CS1702;NU1701</NoWarn>
  </PropertyGroup>
  <ItemGroup>
{items}
  </ItemGroup>
  <ItemGroup>
{rs}
  </ItemGroup>
  <ItemGroup>
{prs}
  </ItemGroup>
</Project>
""")
        # 4. Build all PMW assemblies (dependencies are built through ProjectReferences).
        targets = [n for n in active if asms[n]["_origin"] == "project"]
        results = {}
        pkg_diag = set()
        for n in sorted(targets):
            r = subprocess.run(["dotnet", "build", os.path.join(out, n, n + ".csproj"), "-nologo", "-v", "q", "-clp:NoSummary",
                                "-p:WarningLevel=4"], capture_output=True, text=True)
            diag = set()
            for line in (r.stdout + r.stderr).splitlines():
                if " error " in line and not re.search(r"\.cs\(\d+,\d+\)", line):
                    pkg_diag.add("[build] " + line.split(" [")[0].strip())
                m = re.search(r"(\S+\.cs)\((\d+),(\d+)\): (error|warning) (CS\d+): (.*?)(?: \[.*)?$", line)
                if not m: continue
                f = m.group(1)
                if PROJECT_ASSETS in f:
                    diag.add(f"{m.group(4)} {m.group(5)} {os.path.relpath(f, PROJECT_ASSETS)}({m.group(2)}): {m.group(6)}")
                elif m.group(4) == "error":
                    pkg_diag.add(f"[package] {m.group(5)} {os.path.basename(f)}: {m.group(6)}")
            results[n] = (r.returncode == 0, sorted(diag))

        print(f"\n=== {mode.upper()} pass ({len(targets)} PMW assemblies) ===")
        for n, why in sorted(excluded.items()):
            if asms[n]["_origin"] == "project": print(f"  skipped {n}: {why}")
        for p in problems: print("  REFERENCE PROBLEM: " + p); exit_code = 1
        for d in sorted(pkg_diag): print("  " + d)
        for n, (ok, diag) in sorted(results.items()):
            errs = [x for x in diag if x.startswith("error")]
            warns = [x for x in diag if x.startswith("warning")]
            print(f"  {'OK  ' if ok else 'FAIL'} {n}  ({len(errs)} errors, {len(warns)} warnings)")
            for x in diag: print("        " + x)
            if not ok: exit_code = 1
        report["passes"][mode] = {
            "assemblies": {n: {"ok": ok, "diagnostics": d} for n, (ok, d) in results.items()},
            "skipped": {n: w for n, w in excluded.items() if asms[n]["_origin"] == "project"},
            "reference_problems": problems,
        }
    json.dump(report, open(os.path.join(WORK, f"report_{UNITY}.json"), "w"), indent=2)
    sys.exit(exit_code)

if __name__ == "__main__":
    main()
