# POLYGON MOVIE WORLD

Spiel und Filmstudio in **einem** Unity-6-Projekt. Du spielst in der offenen Welt, nimmst auf und wechselst per
Tab in den Regiemodus. Dort setzt du Kameras, schneidest, nimmst weitere Rollen als Ebenen auf, gestaltest Set und
Licht und exportierst den Film als MP4. Missionen verbinden Spiel und Film.

## Lieferumfang

```
Assets/_Project/
├─ Scripts/
│  ├─ Core/       Services, EventBus, Events, umbelegbare Steuerung (Input System), Kamera-Rig
│  ├─ World/      WorldRoot, SpawnPoint, NavArea, Tageszeit/Looks/Wetter, Props, Objektzustände, Innenräume
│  ├─ Actors/     Actor + Driver, Factory, Motor, Navigation (Ausweichen, Blockaden), Animator-Brücke, Fahrzeuge
│  ├─ Recording/  Takes, Recorder, Poser, Binärformat, Bibliothek
│  ├─ Life/       Bedürfnisse, Aktivitäten, Tagesabläufe, Smart Objects, NPC-Entscheidungen, Gespräche,
│  │              Interaktions-Bausteine + Vorlagen (Tür, Kühlschrank, Stift & Zettel, Streicheln)
│  ├─ Gameplay/   Spieler, Interaktionsmenü, Charakterwechsel, 3rd-Person-Kamera, Fahrzeuge, Missionen
│  ├─ Film/       Filmkameras, Sequenz/Schnitt, Player, Auto-Regie, Flugkamera, Auswahl-Werkzeuge
│  ├─ Media/      Audio-Bibliothek, Offline-Mixdown, WAV, Frame-Export + ffmpeg
│  └─ App/        Auto-Bootstrap, Modi, Produktion (Speichern/Laden), komplette UI, Admin-Konsole + Befehle
├─ Editor/        Control Center, Content Manager (Drag & Drop), Interaktions-Editor, Raumbaukasten,
│                 Setup Wizard, Welt-Werkzeuge, Animator-Generator, Validator, Installer
└─ Tests/         EditMode (45) + PlayMode (5)
Release/          PMW_Testversion_v0.5.unitypackage
Tools/Unity6Check/  Kompatibilitätsprüfung gegen echte Unity-6-Installationen (läuft außerhalb von Unity)
```

Es gibt **eine** Paketabhängigkeit: das Input System, das in Unity-6-Vorlagen bereits enthalten ist.
Du musst keine Prefabs, Canvas, Input-Assets oder Boot-Szenen anlegen.

## Start

**Erster Test (empfohlen):** [docs/TESTVERSION.md](docs/TESTVERSION.md)
1. Projektkopie anlegen.
2. `Release/PMW_Testversion_v0.5.unitypackage` importieren.
3. **PMW → Control Center → Automatische Einrichtung** (oder PMW → Komplett-Einrichtung).
4. **PMW → Test → Testszene erstellen**.
5. Play.

Details: [docs/1_INSTALLATION.md](docs/1_INSTALLATION.md).

## Unity-6-Status

Kompiliert fehlerfrei und ohne Warnungen gegen **Unity 6000.0 LTS, 6000.3 LTS, 6000.4 und 6000.6**: echte
Engine-Assemblies und der Original-Quellcode des Input Systems, jeweils als Editor- und als Player-Build.
28 von 45 EditMode-Tests wurden außerhalb von Unity ausgeführt (alle bestanden). **In Unity selbst ist noch nichts getestet**, siehe
[Funktionsstatus](docs/7_FUNKTIONSSTATUS.md).

## Anleitungen

| | |
|---|---|
| [1 Installation](docs/1_INSTALLATION.md) | Vollständige Referenz: was wohin, welches Skript an welches Objekt, Inspector-Felder, Map |
| [2 Module](docs/2_MODULE.md) | Pro Modul: Dateien, Zuweisungen, Einstellungen |
| [3 Prüfschritte](docs/3_PRUEFSCHRITTE.md) | Test Runner + 16-Punkte-Abnahme |
| [4 Export](docs/4_EXPORT.md) | MP4-Export mit ffmpeg |
| [5 Plan 14 Tage](docs/5_PLAN_14_TAGE.md) | Rückwärtsplan zum integrierten Ergebnis |
| [6 Benötigt](docs/6_BENOETIGT.md) | Offene Infos |
| [7 Funktionsstatus](docs/7_FUNKTIONSSTATUS.md) | Alle Funktionen: kompiliert / ausgeführt / in Unity getestet |
| [8 Unity-6-Kompatibilität](docs/8_UNITY6_KOMPATIBILITAET.md) | Prüfbericht 6.0 / 6.3 / 6.4 / 6.6 + echtes Input System |
| [9 Konfiguration](docs/9_KONFIGURATION.md) | Alle Einstellungen (NPC-Verhalten, Bedürfnisse, Reichweiten, Tagesabläufe …) |
| [10 Bedienungsanleitung v0.5](docs/10_BEDIENUNGSANLEITUNG_v05.md) | Control Center, Content Manager, Interaktions-Editor, Objektzustände, Tiere, Innenräume, Admin-Konsole |
| [Testversion](docs/TESTVERSION.md) | Erster Import in eine Projektkopie + Funktionstest T1–T24 |
| [DATEILISTE](docs/DATEILISTE.md) | Alle Dateien mit Prüfsummen |

## Steuerung (Kurzfassung)

| Modus | Tasten |
|---|---|
| **Spiel** | WASD · Maus · Shift · Leertaste · **E** Interaktionsmenü · **C/X** Figur wechseln · N Bedürfnisse · 1–4 Emotes · **R** Aufnahme · **Tab** Regie · **F2** Admin-Konsole · **F3** Befehle · Esc Menü |
| **Regie** | RMB + Maus schauen · WASD/Q/E fliegen · Klick wählen · G greifen · R + Maus drehen · Entf/⌫ löschen · Leertaste Play · K Schnitt · Strg/Cmd+S speichern · **Tab** Spiel |

Alle Tasten sind im Spiel änderbar: Esc → Einstellungen → Tastenbelegung.
