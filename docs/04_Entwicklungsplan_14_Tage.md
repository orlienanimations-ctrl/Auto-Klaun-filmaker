# 04 – Entwicklungsplan: 14 Tage

**Arbeitsweise:** Ich schreibe Code, Szenen-Setups und Anleitungen ins Repo; du öffnest das Projekt in Unity 6,
testest und schickst mir Konsolenfehler, Screenshots oder kurze Videos. Jeder Tag endet mit einem
**testbaren Ergebnis** und einem Commit. Ein Unity-Editor läuft in meiner Umgebung nicht – Kompilieren und Testen
passiert bei dir.

## Meilensteine

| Tag | Meilenstein | Abnahmekriterium |
|---|---|---|
| 4 | **M1 – Spielbare Welt** | Figur läuft durch eine POLYGON-Location, NPCs bewegen sich, Moduswechsel Play↔Director funktioniert |
| 8 | **M2 – Vom Spiel zum Film** | Spielszene aufnehmen → im Regiemodus mit 2+ Kameras schneiden → Vorschau abspielen |
| 11 | **M3 – Fertiger Film-Export** | Geschnittener Film wird als Video exportiert; Production speicher- und ladbar |
| 14 | **M4 – Release Candidate** | Windows-Build [ANNAHME] ohne Blocker-Bugs, Hauptmenü bis Export durchspielbar |

## Tagesplan

### Woche 1 – Fundament & Spiel

**Tag 1 – Projekt-Setup**
- Unity-6-Projekt (Universal 3D) ins Repo, Pakete installieren, Git LFS aktiv
- Ordnerstruktur + Assemblies (dieses Repo), Synty-Pakete importieren
- URP-Qualitätsstufen, Farbraum Linear, Input-System aktiv
- ✅ Projekt öffnet fehlerfrei, leere `_Boot`-Szene startet

**Tag 2 – Core**
- `Services`, `EventBus`, `Clock` (30-Hz-Tick), `SceneLoader`, `AppStateMachine` mit leeren Modi
- `PMW.inputactions` mit Maps `Player`, `Director`, `Camera`, `UI`
- Edit-Mode-Tests für EventBus und Clock
- ✅ Boot → MainMenu (Platzhalter) → Welt laden → Modus per Taste wechseln (Konsolen-Log)

**Tag 3 – Welt & Actors**
- Erste Location aus POLYGON-Assets (eine Straße/ein Set), NavMesh backen
- `Actor`, `ActorId`, `ActorRegistry`, `IActorDriver`, `CharacterDefinition`
- Character Controller + Animator (Laufen, Rennen, Springen, Idle, 3–5 Emotes)
- ✅ Figur in der Welt steuerbar mit Third-Person-Kamera

**Tag 4 – Gameplay-Basis → M1**
- `AIDriver` (Statisten mit Laufwegen), Interaktionssystem (Benutzen-Taste, Highlight)
- Minimales Ziel-/Missionssystem (1 Beispielmission) [Umfang hängt vom Konzept ab]
- Moduswechsel Play↔Director tauscht Kamera-Rig und Input-Map
- ✅ **M1**

**Tag 5 – Recording I**
- `TakeRecorder`, Tracks (Transform, Animator-Parameter, Events), Ringpuffer
- Binärformat + Versionsheader, Edit-Mode-Tests (Schreiben→Lesen identisch)
- ✅ Spielszene aufnehmen, Take-Datei liegt auf der Platte

**Tag 6 – Recording II / Playback**
- `PlaybackDriver` mit Interpolation, Scrubbing, Pause/Zeitlupe
- **Layering:** Take A abspielen und gleichzeitig Figur B aufnehmen
- ✅ Zwei Figuren nacheinander von einer Person gespielt, laufen synchron ab

**Tag 7 – Regiemodus I: Kameras**
- Fly-Cam, Selektion von Actors/Props, Filmkamera platzieren (Cinemachine)
- Linsen-Presets (18/35/50/85 mm), Fokus/DoF, Kamera folgt/schaut auf Actor
- ✅ Mehrere Kameras in der Szene, Vorschau-Fenster pro Kamera

### Woche 2 – Film, Export, Release

**Tag 8 – Regiemodus II: Sequencer → M2**
- `Sequence`/`Shot`-Modell, Shot-Spur, Schnitte, In/Out-Punkte, Übergänge (Schnitt, Blende)
- `SequencePlayer` spielt Takes + Kameraschnitte gemeinsam ab
- ✅ **M2**

**Tag 9 – Set & Atmosphäre**
- Prop-Katalog (SO) und Platzieren/Drehen/Löschen zur Laufzeit
- Tageszeit, Lichtstimmung, Wetter-Presets, Film-Looks (Volume-Profile)
- ✅ Szene im Regiemodus umgestaltet und gespeichert

**Tag 10 – Auto-Regie & Audio**
- `AutoDirector`: Regeln (Sprecher→Close-up, Bewegung→Totale, Mindest-Shotlänge)
- Audio-Mixer, Musikspur, SFX-Events aus Takes, Dialog-Clips auf Zeitachse
- ✅ Knopfdruck erzeugt automatisch geschnittenen Film aus einem Take

**Tag 11 – Export & Speichern → M3**
- Capture mit festem Timestep (unabhängig von Echtzeit), 1080p/30 & 60 fps
- Editor: Unity Recorder; Build: Bildsequenz + FFmpeg → MP4 [falls bestätigt]
- `Production` komplett speichern/laden (Welt, Cast, Takes, Sequenz, Fortschritt)
- ✅ **M3**

**Tag 12 – UI-Durchgang**
- Hauptmenü, Production-Browser, HUD, Regie-Oberfläche (Bibliothek, Inspector, Timeline), Export-Dialog, Einstellungen
- ✅ Kompletter Ablauf ohne Debug-Tasten bedienbar

**Tag 13 – Polish & Performance**
- Profiling (CPU/GPU/GC), LODs/Occlusion, Post-Processing-Feinschliff, Bugfixes
- ✅ Ziel-FPS auf Ziel-Hardware erreicht

**Tag 14 – Build & Release Candidate → M4**
- Build-Pipeline, Smoke-Test des Builds, bekannte Bugs dokumentieren, Kurzanleitung
- ✅ **M4**

## Risiken & Kürzungsplan

| Risiko | Gegenmaßnahme |
|---|---|
| Konzeptumfang > 14 Tage | MUSS-Systeme zuerst; SOLL/KANN werden bei Verzug gestrichen (Reihenfolge: Missionen → Auto-Regie → Wetter) |
| Video-Export im Build (FFmpeg, Lizenz) | Fallback: PNG-Sequenz-Export + Editor-Recorder |
| Animationen passen nicht zu Synty-Rigs | Humanoid-Retargeting früh an Tag 3 prüfen |
| Feedback-Schleife (ich kann Unity nicht ausführen) | Kleine Commits, Tests ohne Editor (Edit-Mode-Logik), schnelle Konsolen-Logs von dir |
| Große Assets sprengen Git/LFS-Kontingent | Gekaufte Pakete ggf. nicht ins Repo, sondern lokal importieren (siehe Setup) |
