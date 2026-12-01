# Unity6Check – Kompatibilitätsprüfung außerhalb von Unity

Diese Werkzeuge gehören **nicht** in `Assets/`. Sie laufen mit Python und dem .NET SDK und prüfen den PMW-Code gegen
eine echte Unity-6-Installation.

| Datei | Zweck |
|---|---|
| `unity6check.py` | Kompiliert alle PMW-Assemblies wie der Unity-Editor: echte Engine-Module, Original-Quellcode der mitgelieferten Pakete (Input System, uGUI, Test Framework), asmdef-Regeln inkl. Version Defines und Define Constraints, Editor- und Player-Durchlauf. Prüft außerdem die Unity-Dateinamensregel. |
| `run_logic_tests.py` + `LogicTestRunner/` | Führt die EditMode-Tests ohne Unity-Editor aus. Tests, die die native Laufzeit brauchen, werden als SKIP gemeldet. |
| `split_types.py` | Hilfsskript, mit dem Sammeldateien nach Unity-Regel aufgeteilt wurden (einmalig verwendet, zur Nachvollziehbarkeit beigelegt). |

## Voraussetzungen
- Python 3.9 oder neuer
- .NET SDK 8 (`dotnet --version`)
- Eine Unity-6-Editor-Installation. Der Pfad muss die Version enthalten, z. B.
  `C:/Program Files/Unity/Hub/Editor/6000.0.86f1`.

## Aufruf

```bash
python Tools/Unity6Check/unity6check.py "C:/Program Files/Unity/Hub/Editor/6000.0.86f1" Assets/_Project C:/Temp/pmwcheck
```

```bash
python Tools/Unity6Check/run_logic_tests.py "C:/Program Files/Unity/Hub/Editor/6000.0.86f1" C:/Temp/pmwcheck
```

Bei Unity 6000.6+ zusätzlich `--no-ugui` an den ersten Befehl anhängen (Begründung im Kopf von
`unity6check.py`).

**Rückgabewert:** `0`, wenn alle PMW-Assemblies in beiden Durchläufen fehlerfrei kompilieren und die
Dateinamensregel erfüllt ist.

## Wichtig
Eine erfolgreiche Prüfung beweist, dass alle APIs existieren und korrekt aufgerufen werden. Sie beweist **nicht**,
dass sich das Spiel in Unity richtig verhält. Dafür gibt es den Test Runner und die Abnahme in
`docs/3_PRUEFSCHRITTE.md`.
