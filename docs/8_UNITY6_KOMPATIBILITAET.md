# 8 · Unity-6-Kompatibilitätsbericht

Stand: 2026-12-01 · Code-Stand: v0.5 (inkl. Control Center, Interaktions-Bausteine, Objektzustände, Admin-Konsole, Tiere, Innenräume)

## Was geprüft wurde und wie

Grundlage sind die **originalen Unity-Editor-Installationen** aus den öffentlichen `unityci/editor`-Docker-Images
(Linux-Editor, dieselben verwalteten Assemblies wie der Windows-Editor) und die **mit dem jeweiligen Editor
ausgelieferten Paketquellen**. Nachgebildete Schnittstellen kamen nicht zum Einsatz.

| Unity | Input System (Original-Quellcode) | uGUI | Test Framework | NUnit |
|---|---|---|---|---|
| 6000.0.86f1 (6.0 LTS) | 1.20.0 | 2.0.0 | 1.6.0 | 2.0.5 |
| 6000.3.29f1 (6.3 LTS) | 1.20.1 | 2.0.0 | 1.6.0 | 2.0.5 |
| 6000.4.11f1 (6.4) | 1.19.0 | 2.0.0 | 1.6.0 | 2.0.5 |
| 6000.6.11f1 (6.6) | 1.20.1 | – ¹ | 1.8.0 | 2.1.0 |

¹ Bei 6.6 benötigt das uGUI-Paket selbst eine interne Engine-Bibliothek, die nicht in `Editor/Data/Managed` liegt.
Deshalb wurde dort das Input System ohne seine uGUI-Integration kompiliert. PMW verwendet keine uGUI-Klassen des
Input Systems.

**Ablauf je Version** (Werkzeug: `Tools/Unity6Check/unity6check.py`):
1. Das Input System, uGUI und das Test Framework werden aus dem Original-Quellcode des Editors kompiliert, mit
   denselben asmdef-Regeln.
2. Die asmdef-Auswertung folgt Unitys Regeln, die direkt im Unity-Editor-Code nachgelesen wurden
   (`EditorCompilation.GetTargetAssemblyDefines`, `CustomScriptAssembly.IsCompatibleWith`):
   - Version Defines werden vor den Define Constraints ausgewertet.
   - `includePlatforms`, Test-Assemblies und Referenzen nach Namen werden wie in Unity behandelt.
3. **Editor-Durchlauf:** alle 13 PMW-Assemblies mit `UNITY_EDITOR`, den UnityEditor-Modulen und den Tests.
4. **Player-Durchlauf:** die 9 Laufzeit-Assemblies mit Windows-Standalone-Defines, ohne UnityEditor. Damit ist
   sichergestellt, dass kein Editor-Code in den Build gerät.
5. Alle Compiler-Warnungen werden ausgewertet, insbesondere `CS0618` und `CS0619` (veraltete bzw. entfernte
   Unity-APIs).
6. **Unity-Dateinamensregel:** Jede `MonoBehaviour`-, `ScriptableObject`- und `EditorWindow`-Klasse muss in einer
   gleichnamigen Datei liegen. Der Compiler meldet das nicht, in Unity gehen sonst aber Skriptreferenzen verloren.
7. **Gegenprobe:** Eine absichtlich fehlerhafte Testdatei mit veralteter API und falschem Bezeichner wurde korrekt
   als Fehler bzw. Warnung erkannt.

## Ergebnis

| Unity | Editor (13 Assemblies) | Player (9 Assemblies) | Warnungen | Dateinamensregel |
|---|---|---|---|---|
| 6000.0.86f1 | ✅ 0 Fehler | ✅ 0 Fehler | 0 | ✅ |
| 6000.3.29f1 | ✅ 0 Fehler | ✅ 0 Fehler | 0 | ✅ |
| 6000.4.11f1 | ✅ 0 Fehler | ✅ 0 Fehler | 0 | ✅ |
| 6000.6.11f1 | ✅ 0 Fehler | ✅ 0 Fehler | 0 | ✅ |

## Dabei gefundene und behobene Probleme

| # | Problem | Betroffen | Behebung |
|---|---|---|---|
| 1 | **13 Klassen** (z. B. `CharacterDefinition`, `EnvironmentController`, `MissionMarker`, `ThirdPersonCamera`) lagen in Sammeldateien. In Unity hätten Assets und Szenen-Komponenten ihre Skriptreferenz verloren | alle Unity-Versionen | Dateien rein mechanisch aufgeteilt (`Tools/Unity6Check/split_types.py`), Code unverändert |
| 2 | `Object.GetInstanceID()` ist ab **6.6 ein Kompilierfehler** (CS0619) | 6.6 | eigener Zähler für Ersatz-Ids; NavMesh-Dateiname über `PMWId` |
| 3 | `FindObjectsByType(FindObjectsSortMode)` und `FindFirstObjectByType` sind ab 6.6 veraltet | 6.6 | ab 6.4 `FindObjectsByType<T>()` (die Überladung gibt es erst ab 6.4, in 6.3 geprüft), `FindAnyObjectByType` |
| 4 | Test-Assemblies hätten ohne installiertes Test Framework Kompilierfehler erzeugt | Projekte ohne Test Framework | Version Define `PMW_TESTFRAMEWORK` als Bedingung |

| 5 | v0.4: Ein EditorWindow (`SmartObjectWindow`) lag in einer Sammeldatei | alle | eigene Datei (von der Dateinamensprüfung gefunden) |
| 6 | v0.4: Wenn das Erzeugen der Input-Aktionen einmal scheitert, blieb das Input-System halb initialisiert | alle | Neuaufbau wird wiederholt (von einem Test gefunden) |
| 7 | v0.5: Control Center und Validator nutzten `FindObjectsByType(FindObjectsSortMode)` – Warnung CS0618 ab 6.4 | 6.4, 6.6 | über den versionsabhängigen Helfer `WorldRoot.FindAll<T>()` |
| 8 | v0.5: Ein unbenutztes Feld in der Admin-Konsole erzeugte CS0649 | alle | entfernt |

Keine dieser Stellen hätte die frühere Prüfung gegen Unity 2021.3 gefunden.

Neu in v0.5 gegen die echten Assemblies geprüft: `[SerializeReference]`-Listen mit `SerializedProperty.managedReferenceValue`,
`ReorderableList`, `TypeCache.GetTypesDerivedFrom`, `DragAndDrop` (Project-Fenster und Hierarchy), `PrefabUtility.InstantiatePrefab`
/ `SaveAsPrefabAsset`, `Editor.CreateEditor` und `NavMeshBuilder` für zur Laufzeit geladene Innenräume.

Die neuen v0.4-APIs wurden ebenfalls gegen die echten Assemblies geprüft, u. a. Input-System-Rebinding
(`PerformInteractiveRebinding`, `Save/LoadBindingOverridesAsJson`, `OneModifier`-Composites), `NavMeshAgent` mit
`updatePosition = false` und das Erzeugen von Animator-Zuständen.

## Abhängigkeiten der 12 Assemblies (geprüft)

| Assembly | Referenzen | Plattform | Bedingung |
|---|---|---|---|
| PMW.Core | Unity.InputSystem | alle | Input System ≥ 1.7 |
| PMW.World | Core | alle | ″ |
| PMW.Actors | Core, World | alle | ″ |
| PMW.Recording | Core, Actors | alle | ″ |
| PMW.Life | Core, World, Actors | alle | ″ |
| PMW.Media | Core | alle | ″ |
| PMW.Gameplay | Core, World, Actors, Life, Unity.InputSystem | alle | ″ |
| PMW.Film | Core, World, Actors, Recording, Media, Unity.InputSystem | alle | ″ |
| PMW.App | alle oben + Unity.InputSystem | alle | ″ |
| PMW.EditorTools | alle Laufzeit-Assemblies | Editor | ″ |
| PMW.Installer | – | Editor | keine (kompiliert immer) |
| PMW.Tests.EditMode | alle Laufzeit + TestRunner (Engine + Editor) | Editor | Tests + Input System + Test Framework |
| PMW.Tests.PlayMode | alle Laufzeit + UnityEngine.TestRunner | alle | ″ |

Die Prüfung hat ergeben: **keine fehlenden Referenzen, keine GUID-Referenzen, keine Zyklen.** Gameplay und Film
referenzieren sich nicht gegenseitig, und es gibt keine Abhängigkeit nach oben.

## Grenzen dieser Prüfung (ehrlich)

- **Kompilierung ist nicht Laufzeit.** Bewiesen ist, dass alle verwendeten Unity- und Input-System-APIs in den
  genannten Versionen existieren und so aufrufbar sind. Ob sich das Spiel in Unity wie beabsichtigt verhält, ist
  damit nicht bewiesen. Das zeigen erst die Tests und die Abnahme in Unity.
- Es gab **keinen laufenden Unity-Editor**. Für den Batch-Betrieb wäre eine Lizenzaktivierung nötig. Asset-Import,
  Szenen-Serialisierung, Shader und Physik wurden nicht ausgeführt.
- Die Unity-Define-Liste ist nachgebaut. Die versionsrelevanten Symbole (`UNITY_6000_x_OR_NEWER`, `UNITY_EDITOR`,
  `ENABLE_INPUT_SYSTEM`, Version Defines) entsprechen Unity, plattformspezifische Nebensymbole können abweichen.
  PMW verwendet keine solchen Symbole.

## Selbst prüfen (deine exakte Unity-Version)

Voraussetzungen: Python 3.9+ und .NET SDK 8 (macOS: `brew install python dotnet@8`). Auf dem Mac erkennt das Werkzeug das `Unity.app`-Layout selbst.

```bash
python3 Tools/Unity6Check/unity6check.py /Applications/Unity/Hub/Editor/6000.0.86f1 Assets/_Project /tmp/pmwcheck
```

```bash
python3 Tools/Unity6Check/run_logic_tests.py /Applications/Unity/Hub/Editor/6000.0.86f1 /tmp/pmwcheck
```

Der Editor-Pfad muss die Versionsnummer enthalten, so wie bei der Standardinstallation über den Unity Hub.
