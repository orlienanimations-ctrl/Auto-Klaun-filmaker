# 2 · Module: Dateien, Zuweisungen, Einstellungen

Alle Skripte liegen unter `Assets/_Project/` und werden **nicht verschoben**. Die Ordnerstruktur legt die
Assemblies fest.

## Abhängigkeiten

```
PMW.App  (Bootstrap, Modi, Produktion, gesamte UI)
 ├── PMW.Gameplay ──┬── PMW.Life (Bedürfnisse, Aktivitäten, Smart Objects, NPC-KI)
 │                  │        └──────────────┐
 │                  └── PMW.Recording ◄── PMW.Film ── PMW.Media (Audio, Export)
 │                         └── PMW.Actors (inkl. Navigation) ── PMW.World ── PMW.Core (Services, Events, Input, Kamera-Rig)
PMW.EditorTools (nur Editor)     PMW.Installer (nur Editor, ohne Abhängigkeiten)
```

Gameplay und Film kennen sich **nicht**. Sie teilen sich Welt, Actors, Aufnahmen und die `EventBus`-Events.
Dadurch bleibt alles ein System: Eine Spielszene ist sofort Filmmaterial, und Missionen können Film-Aktionen
verlangen, z. B. „3 Einstellungen schneiden“.

**Ein Grundsatz gilt überall:** Jede Figur und jedes Fahrzeug ist ein `Actor` mit austauschbarer Steuerung
(Spieler, KI, Aufnahme-Wiedergabe oder eingefroren). Spiel- und Regiemodus wechseln nur die Steuerung, die Welt wird
nie neu geladen.

---

## PMW.Core · `Scripts/Core/`
| Datei | Inhalt |
|---|---|
| `Services.cs` | Service-Registry |
| `EventBus.cs` | Typisierte Events |
| `Events.cs` | Alle modulübergreifenden Events + `AppMode` |
| `PMWInput.cs` | Alle Aktionen (Input System), umbelegbar, Speichern/Laden der Belegung |
| `PMWRebinder.cs` | Interaktives Umbelegen mit Konfliktprüfung |
| `CameraRig.cs` | Einzige Autorität über die Main Camera; Quellen mit Priorität |
| `FileIO.cs`, `PMWLog.cs` | Speicherpfade, atomares Schreiben, Ids |

**Zuweisen:** nichts.
**Einstellen:** Mausempfindlichkeit und Invert-Y gibt es im Spiel unter *Einstellungen*.

## PMW.World · `Scripts/World/`
Dateien: `WorldRoot.cs`, `SpawnPoint.cs`, `NavArea.cs`, `EnvironmentController.cs`, `EnvironmentSettings.cs`,
`PropDefinition.cs`, `PropCatalog.cs`, `PlacedProp.cs`, `PropService.cs`.

| Komponente | Wo | Zuweisen |
|---|---|---|
| `WorldRoot` | `[PMW_World]` in der Map-Szene (vom Wizard angelegt) | optional *Menu Orbit Center* (Hintergrund des Hauptmenüs), *Kill Height* (Standard −200) |
| `SpawnPoint` | beliebig viele; einer mit *Is Player Start* | – |
| `NavArea` | Bereiche für Statisten | *Size*, danach **NavMesh backen** (Inspector-Knopf) |
| `EnvironmentController` | auf `[PMW_World]` | *Sun* (automatisch), *Looks* (Objekte mit Volume), *Weathers* (Partikel), *Hours Per Minute* (0 = Zeit steht) |
| `EnvironmentSettings` (Asset) | `Data/Settings/` | Sonnenfarbe/-intensität über den Tag; optional Ambient-/Nebelsteuerung |
| `PropDefinition`, `PropCatalog` | `Data/Props/` (vom Wizard) | *Required Unlock* = Freischalt-Id aus einer Mission (leer = immer verfügbar) |

## PMW.Actors · `Scripts/Actors/`
| Datei | Inhalt |
|---|---|
| `Actor.cs` | Actor, Registry, Driver-Schnittstelle, Idle/Frozen/Playback-Driver |
| `CharacterDefinition.cs`, `VehicleDefinition.cs`, `ActorCatalog.cs` | Definitionen (ScriptableObjects) und Katalog |
| `ActorFactory.cs` | Baut Figuren und Fahrzeuge zur Laufzeit komplett zusammen, **du musst keine Prefabs bauen** |
| `CharacterMotor.cs`, `CharacterAnimatorBridge.cs` | Bewegung und Animator-Parameter |
| `CharacterNavigator.cs` | Wegfindung + Ausweichen (NavMeshAgent steuert, CharacterController bewegt), Blockade-Erkennung |
| `ActivityAnim.cs` | Animationsarten für Aktivitäten |
| `AIWanderDriver.cs` | Ersatz-Verhalten ohne Leben-System (Spaziergang) |
| `VehicleController.cs` | Arcade-Fahrphysik (ohne WheelCollider), Ein- und Aussteigen |

**Zuweisen pro `CharacterDefinition`:**
- *Model Prefab* (Synty-Charakter)
- optional *Display Name*, Geschwindigkeiten, *Required Unlock*

**Zuweisen pro `VehicleDefinition`:** *Model Prefab*. Bei Bedarf anpassen:
- *Driver Seat* und *Exit Point* (lokale Positionen)
- *Max Speed*, *Grip*, *Camera Distance*

Fahrzeugmodelle müssen mit +Z nach vorne zeigen, das ist bei Synty Standard.

**Animator-Parameter** (vom Wizard erzeugt, nur bei einem eigenen Controller relevant):
`Speed` (float), `Grounded` (bool), `VerticalSpeed` (float), `Jump` (trigger), `Emote` (int), `EmoteTrigger` (trigger),
`Seated` (bool).

## PMW.Recording · `Scripts/Recording/`
| Datei | Inhalt |
|---|---|
| `Take.cs` | Frames (Position, Rotation, Animator-Zustand, Speed, Sichtbarkeit, Sitzen), Events |
| `TakeRecorder.cs` | Aufnahme mit 30 Hz (*PMWSettings → Recording Sample Rate*), max. 600 s |
| `ActorPoser.cs` | Zustand lesen/anwenden, gemeinsam genutzt von Aufnahme, Wiedergabe und Snapshots |
| `TakeSerializer.cs` | Binärformat `.take` (versioniert) |
| `TakeLibrary.cs` | Takes der Produktion; spawnt fehlende Actors beim Laden |

**Zuweisen:** nichts.

## PMW.Life · `Scripts/Life/` (neu in v0.4)
| Datei | Inhalt |
|---|---|
| `NeedDefinition.cs`, `ActivityDefinition.cs`, `DailyRoutine.cs`, `SmartObjectRules.cs`, `LifeSettings.cs` | Datenassets (Inspector) |
| `LifeDefaults.cs` | Standardinhalte (6 Bedürfnisse, 12 Aktivitäten, Tagesablauf, 10 Regeln) |
| `CharacterLife.cs` | Bedürfniswerte einer Figur (automatisch an jeder Figur) |
| `SmartObject.cs`, `SmartObjectSlot.cs`, `SmartObjectBuilder.cs` | Interaktionsobjekte, Plätze, automatische Platzerzeugung |
| `IInteractionBehaviour.cs`, `DoorBehaviour.cs` | Erweiterungspunkt für Objektlogik, Tür |
| `UtilityPlanner.cs` | Bewertungsfunktion (rein rechnerisch, getestet) |
| `ActivityRunner.cs` | Hinlaufen → Ausrichten → Ausführen → Aufstehen (für Spieler und NPC gleich) |
| `LifeAIDriver.cs` | NPC-Treiber (Entscheiden, Ausführen, Umplanen, Gespräche) |
| `ActivityDriver.cs` | Spieler-Treiber für eine gewählte Aktivität |
| `LifeSystem.cs` | Laufzeitdienst (Verfall, Auto-Tagging, Optionen, Gespräche) |

**Zuweisen:** nichts. LifeSettings wird vom Wizard angelegt und in PMWSettings → Life eingetragen.
Details: [9_KONFIGURATION.md](9_KONFIGURATION.md).

## PMW.Gameplay · `Scripts/Gameplay/`
Dateien: `PlayerController.cs`, `PlayerDrivers.cs`, `ThirdPersonCamera.cs`, `Interactable.cs`, `MissionDefinition.cs`,
`MissionMarker.cs`, `MissionService.cs`, `ExtrasSpawner.cs`.

| Komponente | Zuweisen / Einstellen |
|---|---|
| `PlayerController`, `ThirdPersonCamera` | automatisch erzeugt |
| `Interactable` | an beliebige Map-Objekte hängen: *Id*, *Prompt*, *Radius*, *On Interact* (UnityEvent, z. B. Tür-Animation) |
| `MissionMarker` | *Id* (in Missionen referenziert), *Radius* |
| `MissionDefinition` (Asset, *Create → PMW → Mission*) | Ziele in Reihenfolge, *Unlocks*, *Next*. In **PMWSettings → Missions** eintragen (die erste startet automatisch) |

**Zieltypen** und was in *Target Id* bzw. *Value* gehört:

| Typ | Target Id / Value |
|---|---|
| ReachMarker | Marker-Id |
| Interact | Interactable-Id |
| EnterVehicle | Fahrzeug-Definition-Id oder leer |
| Emote | 1–4 oder leer |
| RecordTake | *Value* = Mindestsekunden |
| CreateShots | *Value* = Anzahl |
| ExportMovie | – |

## PMW.Film · `Scripts/Film/`
| Datei | Inhalt |
|---|---|
| `FilmCamera.cs` | Platzierbare Kameras: Brennweite, Folgen, Blickziel, Handkamera, Kamerafahrt |
| `Sequence.cs` | Schnittdaten: Take-Clips, Shots (Schnitt/Blende, Fahrt), Audio-Cues |
| `SequencePlayer.cs` | Spielt alles ab, für Vorschau, Ebenen-Aufnahme und Export gleich |
| `AutoDirector.cs` | Automatische Regie (Totale / Halbnah / Nah, Dialog → Nahaufnahme des Sprechers) |
| `FlyCamera.cs` | Flugkamera der Regie |
| `DirectorTools.cs` | Auswahl, Verschieben, Drehen, Löschen |

**Zuweisen:** nichts, das läuft komplett zur Laufzeit.

## PMW.Media · `Scripts/Media/`
| Datei | Zuweisen / Einstellen |
|---|---|
| `AudioLibrary.cs` | Einträge vom Wizard; *Category*, *Volume*; *Subtitle* ist optional |
| `AudioService.cs` | Musik, Einzelsounds, Cue-Vorschau |
| `AudioMixdown.cs` | Offline-Tonmischung für den Export |
| `CaptureService.cs` | Export Frame für Frame + ffmpeg. *PMWSettings → Ffmpeg Path* ist optional |

## PMW.App · `Scripts/App/`
| Datei | Inhalt |
|---|---|
| `AppController.cs` | Startet automatisch, Modus-Zustandsmaschine, Aufnahme-/Export-Ablauf |
| `MenuOrbitCamera.cs` | Kamerafahrt über die Map im Hauptmenü |
| `Production.cs` | Produktionsdatei: Spiel- und Filmstand in **einer** `production.json` + `takes/*.take` |
| `PMWSettings.cs` | zentrale Konfiguration (Resources) |
| `UI/PMWUI*.cs` | gesamte Oberfläche (IMGUI): keine Canvas, keine Prefabs, keine Fonts nötig |

**PMWSettings, die du anpassen kannst:**

| Gruppe | Felder |
|---|---|
| Spieler | *Default Player* |
| Statisten | *Extras Count*, *Extras Radius*, *Extras Pool* |
| Inhalt | *Missions*, *Menu Music Id* |
| Regie | *Auto Direct New Takes*: Auto-Regie nach jedem Take |
| Export | *Export*-Werte, *Ffmpeg Path* |

## PMW.EditorTools · `Editor/`
| Menü | Funktion |
|---|---|
| PMW → Komplett-Einrichtung (1 Klick) | Synty-Erkennung, Import, Animator, Szene, Collider, NavMesh, Prüfung |
| PMW → Setup Wizard | alles in einem Fenster, Schritt für Schritt |
| PMW → World → … | Szene vorbereiten, Collider, Spawn, Marker, Nav Areas, Looks, Build Settings |
| PMW → Content → … | Charaktere, Fahrzeuge, Requisiten, Audio aus der Projekt-Auswahl (Ordner oder Assets) |
| PMW → Projekt prüfen | Validator mit Ausgabe in der Konsole |
| PMW → Installer → … | Input System und Input Handling |

> **Regel:** Jede `MonoBehaviour`-/`ScriptableObject`-Klasse liegt in einer gleichnamigen Datei (Unity-Pflicht,
> geprüft durch `Tools/Unity6Check/unity6check.py`). Dateien nicht umbenennen.

## Neu in v0.5 (Überblick je Modul)

Bedienung: [10_BEDIENUNGSANLEITUNG_v05.md](10_BEDIENUNGSANLEITUNG_v05.md). Keine neue Assembly; die Abhängigkeiten sind unverändert, nur `PMW.Recording` referenziert jetzt zusätzlich `PMW.World` (für Objektzustände).

| Modul | Neue Dateien | Zweck |
|---|---|---|
| Core | `PMWCommands.cs` | Erweiterbare Befehlszeile (`Register`, `Execute`, `help`) |
| World | `ObjectState`, `StateVisual`, `StateText`, `StateVisibility`, `InteriorDefinition`, `BuildingEntrance`, `InteriorExit`, `InteriorService`, `ModularKit`, `RoomBuilder` | Objektzustände und ihre sichtbare Wirkung; Innenräume und Raumbaukasten |
| Actors | `AnimalDefinition`, `CharacterAppearance`, `StateAttach` | Tiere als eigene Darstellerart; Zubehör an Knochen; Gegenstand in der Hand |
| Recording / Film | (geändert) `TakeRecorder`, `Take`, `SequencePlayer` | Zustände aufnehmen und an der Zeitposition wiederherstellen |
| Life | `InteractionDefinition`, `InteractionStep`, `InteractionSteps`, `InteractionRunner`, `InteractionTemplates` | Bausteinsystem (20 Bausteine), gemeinsamer Ablauf für Spieler und NPCs, Vorlagen |
| Gameplay | (geändert) `PlayerController`, `PlayerDrivers` | Betreten/Verlassen, Interaktionen im E-Menü, Fahrzeuge ab-/aufschließen, Streicheln, Flugmodus |
| App | `AdminCommands`, `UI/PMWUI.Admin` | Admin-Konsole (F2), 22 Befehle (F3), Charakter-Editor |
| EditorTools | `ControlCenterWindow`, `InteractionEditorWindow`, `InteractionAssets` | Control Center mit Content Manager, Interaktions-Editor, Vorlagen anlegen/zuweisen |
