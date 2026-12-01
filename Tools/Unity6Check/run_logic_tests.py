#!/usr/bin/env python3
"""
Runs the PMW EditMode tests OUTSIDE Unity (plain .NET 8) against the assemblies produced by unity6check.py.
Tests that need the native Unity runtime (JsonUtility, Quaternion math, ScriptableObject.CreateInstance …)
are reported as SKIP – they must run in the Unity Test Runner.

Usage: python3 run_logic_tests.py <unity-editor-root> <work-dir-of-unity6check>
"""
import glob, os, subprocess, sys

editor, work = (os.path.abspath(a) for a in sys.argv[1:3])
here = os.path.dirname(os.path.abspath(__file__))
runner = os.path.join(here, "LogicTestRunner")
data = os.path.join(editor, "Unity.app", "Contents") if os.path.isdir(os.path.join(editor, "Unity.app", "Contents")) else os.path.join(editor, "Editor", "Data")
bins = glob.glob(os.path.join(work, "editor", "PMW.Tests.EditMode", "bin", "**", "PMW.Tests.EditMode.dll"), recursive=True)
if not bins: sys.exit("Run unity6check.py first (editor pass must succeed).")
bindir = os.path.dirname(bins[0])
nunit = glob.glob(os.path.join(data, "Resources", "PackageManager", "BuiltInPackages",
                               "com.unity.ext.nunit", "**", "nunit.framework.dll"), recursive=True)[0]
modules = glob.glob(os.path.join(data, "Managed", "UnityEngine", "UnityEngine.*Module.dll"))
refs = glob.glob(os.path.join(bindir, "*.dll")) + [nunit] + modules
items = "".join(f'<Reference Include="{os.path.basename(r)[:-4]}"><HintPath>{r}</HintPath></Reference>' for r in dict.fromkeys(refs))
open(os.path.join(runner, "LogicTestRunner.csproj"), "w").write(
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>'
    '<NoWarn>NU1701</NoWarn><Nullable>disable</Nullable></PropertyGroup><ItemGroup>' + items + '</ItemGroup></Project>')
sys.exit(subprocess.call(["dotnet", "run", "-v", "q", "--project", runner]))
