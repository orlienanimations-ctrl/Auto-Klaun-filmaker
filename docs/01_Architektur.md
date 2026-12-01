# 01 – Technische Projektarchitektur (Unity 6)

> Status: v0.1 · Grundlage für die Umsetzung. Mit **[ANNAHME]** markierte Punkte müssen bestätigt werden (siehe `05_Benoetigte_Infos.md`).

## 1. Leitprinzip: Ein Projekt, ein Weltmodell, zwei Perspektiven

POLYGON MOVIE WORLD ist **kein Spiel mit angehängtem Filmtool**, sondern ein gemeinsames System:

```
               ┌──────────────────────── EINE WELT ─────────────────────────┐
               │  Locations · Props · Licht · Wetter · Tageszeit · Audio    │
               │  Actors (Figuren, Fahrzeuge, Kameras) mit stabiler ID      │
               └──────────────▲───────────────────────────▲─────────────────┘
                              │                           │
          SPIELMODUS          │                           │      REGIEMODUS
  Spieler steuert Actors ─────┤      RECORDING-SYSTEM     ├───── Kameras, Shots, Schnitt,
  Missionen, Interaktion      └──────► "Takes" ◄──────────┘      Set-Bau, Auto-Regie, Export
```

Drei Regeln, die alles zusammenhalten:

1. **Alles Bewegliche ist ein `Actor`.** Ein Actor wird von genau einem austauschbaren **Driver** gesteuert:
   `PlayerDriver` (Eingabe) · `AIDriver` (NavMesh/Verhalten) · `PlaybackDriver` (abgespielter Take).
   Dadurch ist ein Charakter im Spiel und im Film *dasselbe Objekt* – nur die Steuerquelle wechselt.
2. **Alles Gespielte ist aufnehmbar.** Das Recording-System zeichnet Actor-Zustände tick-basiert als `Take` auf.
   Spielszenen werden so direkt zu Filmmaterial; im Regiemodus werden Takes geschnitten, überlagert und neu gefilmt.
3. **Ein gemeinsames Datenmodell.** Eine `Production` (Projektdatei) enthält Welt-Zustand, Besetzung, Takes, Shots und
   Spielfortschritt. Spiel- und Filmmodus lesen und schreiben dasselbe Modell – es gibt keine getrennten Speicherstände.

Modi wechseln **ohne Neuladen der Welt** (die Welt-Szene bleibt geladen, nur Driver, Kamera-Rig, Input-Map und UI wechseln).

## 2. Technologie-Stack

| Bereich | Wahl | Begründung |
|---|---|---|
| Engine | **Unity 6 LTS (6000.0.x)** | Vorgabe |
| Rendering | **URP** (Universal 3D) | Low-Poly-Stil, Performance, Post-Processing via Volumes |
| Assets | **Synty POLYGON** [ANNAHME] | Name „Polygon“, einheitlicher Low-Poly-Look |
| Input | **Input System** (Action Maps: `Player`, `Director`, `Camera`, `UI`) | Map-Wechsel pro Modus |
| Kameras | **Cinemachine 3** | Gameplay-Follow-Cam *und* Filmkameras im selben System |
| KI-Navigation | **AI Navigation** (NavMeshSurface) | NPCs, Statisten |
| UI | **UI Toolkit** (Runtime), uGUI nur für World-Space-Marker | Datengetriebene Editor-artige Oberflächen (Timeline, Inspector) |
| Sequencer | **Eigener Runtime-Sequencer** | Unity Timeline ist zur Laufzeit nicht editierbar → eigene Shot-Spur, Timeline nur für vorgefertigte Cutscenes |
| Export Editor | **Unity Recorder** | Hohe Qualität, schnell verfügbar |
| Export Build | **Eigener FrameCapture + FFmpeg** [ANNAHME] | Recorder läuft nur im Editor |
| Speicherung | JSON (Metadaten) + Binärdateien (Take-Streams) | Lesbar, versionierbar, kompakt |
| Assets laden | Direkte Referenzen + **Addressables** ab Tag 9 optional | Für 14 Tage bewusst einfach |
| Versionierung | Git + **Git LFS** | Große Binär-Assets |

## 3. Schichtenmodell (Assemblies)

Jeder Code-Bereich ist eine eigene Assembly (`.asmdef`). Abhängigkeiten zeigen **nur nach unten**.
Gameplay und Film kennen sich **nicht** – sie teilen sich Welt, Actors und Recording.

```
Ebene 5   PMW.App            Composition Root: Bootstrap, Modus-Wechsel, verdrahtet alles
Ebene 4   PMW.UI             Menüs, HUD, Regie-Oberfläche (liest Gameplay- und Film-Modelle)
Ebene 3   PMW.Gameplay  │  PMW.Film  ──► PMW.Capture
Ebene 2   PMW.Recording
Ebene 1   PMW.Actors  ──► PMW.World      PMW.Audio
Ebene 0   PMW.Core       (keine Abhängigkeit zu irgendeinem PMW-Modul)
Editor    PMW.Editor     Tools, Validatoren, Recorder-Anbindung (nur Editor)
Tests     PMW.Tests.EditMode / PMW.Tests.PlayMode
```

Kommunikation quer zwischen Modulen ausschließlich über:
- **`EventBus`** (Core) – typisierte, struct-basierte Events (z. B. `ModeChangedEvent`, `TakeRecordedEvent`)
- **`Services`** (Core) – registrierte Interfaces (`ISaveService`, `IClock`, `IActorRegistry` …)
- **gemeinsame Daten** (`Production`, `Take`, `ActorId`)

## 4. Laufzeit-Struktur & Szenen

```
_Boot.unity          (Build-Index 0, bleibt immer geladen)
 └─ [App] Bootstrap → registriert Services, lädt MainMenu
MainMenu.unity       (additiv, wird beim Start einer Production entladen)
World_<Name>.unity   (additiv, die eigentliche Welt; Licht, NavMesh, Set)
Mode_Play.unity      (additiv: Spieler-Rig, HUD)           ┐ genau eine
Mode_Director.unity  (additiv: Regie-Rig, Regie-UI)        ┘ ist aktiv
```

### Modus-Zustandsmaschine (`AppStateMachine`, PMW.App)

```
Boot ─► MainMenu ─► Loading ─► Play ◄──────► Director ─► Export
                                 ▲              │
                                 └── Playback ◄─┘   (Vorschau des geschnittenen Films)
```

Ein Modus ist ein `IAppMode` mit `Enter()`, `Exit()`, `Tick()`. Beim Wechsel:
1. Actors erhalten neue Driver (z. B. Spielfigur: `PlayerDriver` → `PlaybackDriver`)
2. Input-Action-Map wird umgeschaltet
3. Kamera-Rig (Cinemachine-Priorität) wechselt
4. UI-Panel wechselt
5. `ModeChangedEvent` wird gesendet

## 5. Zentrale Datenmodelle

```csharp
Production                  // eine Projektdatei = ein Film + Spielstand
 ├─ meta (name, version, created, worldId)
 ├─ WorldState              // platzierte Props, Licht, Tageszeit, Wetter
 ├─ Cast: List<ActorEntry>  // ActorId → Definition (Charakter, Outfit, Name)
 ├─ Takes: List<TakeRef>    // Verweise auf binäre Take-Dateien
 ├─ Sequence                // Shot-Liste: (Kamera, Take-Set, In/Out, Übergang)
 └─ GameProgress            // Missionen, Freischaltungen [ANNAHME: Spiel schaltet Film-Inhalte frei]

Take                        // eine Aufnahme
 ├─ id, duration, tickRate (30 Hz)
 └─ Tracks: TransformTrack, AnimatorTrack, EventTrack (Dialog, Sounds, Interaktionen) je ActorId
```

Ablage: `Application.persistentDataPath/Productions/<name>/production.json` + `takes/*.take`.
Alle Formate tragen eine **Versionsnummer** für spätere Migration.

## 6. Kernabläufe

**Spielen → Film:** Spieler spielt im Spielmodus, drückt Aufnahme → `TakeRecorder` zeichnet alle Actors auf
→ Wechsel in Regiemodus → Take erscheint in der Bibliothek → Kameras platzieren → Shots schneiden → exportieren.

**Mehrspur-Aufnahme (Layering):** Take A (Figur 1) läuft als Playback, während der Spieler Figur 2 live steuert und
Take B aufnimmt. So spielt eine Person alle Rollen einer Szene.

**Auto-Regie [ANNAHME: „Auto“ im Projektnamen]:** Regelbasierter `AutoDirector` wählt aus platzierten oder
automatisch erzeugten Kameras (Totale, Over-Shoulder, Close-up) passend zu Events im Take (wer spricht, wer bewegt sich).

## 7. Qualitäts- & Technikregeln

- Namespace = Assembly: `PMW.Core`, `PMW.Film` …
- Keine `FindObjectOfType`-Suchen zur Laufzeit; Zugriff über `Services` / Registry.
- Keine Singletons außer dem Composition Root; Services sind Interfaces.
- Gameplay-Logik ist **deterministisch tick-basiert** dort, wo sie aufgenommen wird.
- Konfiguration in **ScriptableObjects** (`*Definition`, `*Settings`) – keine Magic Numbers.
- Jede Definition hat eine stabile `string id` (für Speicherdateien, nie Asset-Namen speichern).
- Edit-Mode-Tests für Recording/Serialisierung (am fehleranfälligsten), Play-Mode-Smoke-Test für Moduswechsel.
- Ziel: 60 FPS im Spiel auf Ziel-Hardware, Export unabhängig von Echtzeit (Fixed-Timestep-Capture).
