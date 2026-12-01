# POLYGON MOVIE WORLD

Spiel und Filmstudio in **einem** Unity-6-Projekt. Du spielst in der offenen Welt, nimmst auf und wechselst per
Tab in den Regiemodus. Dort setzt du Kameras, schneidest, nimmst weitere Rollen als Ebenen auf, gestaltest Set und
Licht und exportierst den Film als MP4. Missionen verbinden Spiel und Film.

## Lieferumfang

```
Assets/_Project/
├─ Scripts/
│  ├─ Core/       Services, EventBus, Events, Input (im Code), Kamera-Rig
│  ├─ World/      WorldRoot, SpawnPoint, NavArea (NavMesh ohne Zusatzpaket), Tageszeit/Looks/Wetter, Props
│  ├─ Actors/     Actor + Driver, Factory, Charakter-Motor, Animator-Brücke, KI-Statisten, Fahrzeuge
│  ├─ Recording/  Takes, Recorder, Poser, Binärformat, Bibliothek
│  ├─ Gameplay/   Spieler, 3rd-Person-Kamera, Interaktion, Fahrzeuge, Missionen, Statisten
│  ├─ Film/       Filmkameras, Sequenz/Schnitt, Player, Auto-Regie, Flugkamera, Auswahl-Werkzeuge
│  ├─ Media/      Audio-Bibliothek, Offline-Mixdown, WAV, Frame-Export + ffmpeg
│  └─ App/        Auto-Bootstrap, Modi, Produktion (Speichern/Laden), komplette UI
├─ Editor/        Setup Wizard, Welt-Werkzeuge, Content-Import, Animator-Generator, Validator, Installer
└─ Tests/         EditMode (25) + PlayMode (2)
```

Es gibt **eine** Paketabhängigkeit: das Input System, das in Unity-6-Vorlagen bereits enthalten ist.
Du musst keine Prefabs, Canvas, Input-Assets oder Boot-Szenen anlegen.

## Start

1. `Assets/_Project/` in dein Unity-6-Projekt kopieren.
2. **PMW → Setup Wizard** Schritt für Schritt ausführen.
3. Map-Szene öffnen → Wizard Schritt 7 → **Play**.

## Anleitungen

| | |
|---|---|
| [1 Integration](docs/1_INTEGRATION.md) | Installation in dein Projekt mit San-Andreas-Map + Synty |
| [2 Module](docs/2_MODULE.md) | Pro Modul: Dateien, Zuweisungen, Einstellungen |
| [3 Prüfschritte](docs/3_PRUEFSCHRITTE.md) | Test Runner + 16-Punkte-Abnahme |
| [4 Export](docs/4_EXPORT.md) | MP4-Export mit ffmpeg |
| [5 Plan 14 Tage](docs/5_PLAN_14_TAGE.md) | Rückwärtsplan zum integrierten Ergebnis |
| [6 Benötigt](docs/6_BENOETIGT.md) | Offene Infos |

## Steuerung (Kurzfassung)

| Modus | Tasten |
|---|---|
| **Spiel** | WASD · Maus · Shift · Leertaste · F benutzen/einsteigen · 1–4 Emotes · **R** Aufnahme · **Tab** Regie · Esc Menü |
| **Regie** | RMB + Maus schauen · WASD/Q/E fliegen · Klick wählen · G greifen · R + Maus drehen · Entf löschen · Leertaste Play · K Schnitt · Strg+S speichern · **Tab** Spiel |
