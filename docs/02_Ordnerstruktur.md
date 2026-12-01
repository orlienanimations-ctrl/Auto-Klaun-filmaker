# 02 – Ordner- und Dateistruktur

Alle eigenen Inhalte liegen unter `Assets/_Project/` (Unterstrich → steht oben, sauber getrennt von Fremd-Assets).
Gekaufte Pakete (Synty usw.) bleiben in ihren eigenen Ordnern und werden **nicht verändert** – Anpassungen als
Prefab-Varianten oder Material-Kopien in `_Project`.

```
Auto-Klaun-filmaker/
├─ Assets/
│  ├─ _Project/
│  │  ├─ Art/
│  │  │  ├─ Animations/        Animator Controller, eigene Clips, Avatar Masks
│  │  │  ├─ Materials/         Eigene/angepasste Materialien (Synty-Kopien)
│  │  │  ├─ Models/            Eigene Modelle
│  │  │  ├─ Shaders/           Shader Graphs
│  │  │  ├─ Textures/
│  │  │  └─ VFX/
│  │  ├─ Audio/
│  │  │  ├─ Mixers/            PMW.mixer (Master, Music, SFX, Dialog, UI)
│  │  │  ├─ Music/
│  │  │  └─ SFX/
│  │  ├─ Data/                 ScriptableObject-INSTANZEN (Inhalte, keine Skripte)
│  │  │  ├─ Actors/            CharacterDefinition_*.asset
│  │  │  ├─ Cameras/           LensPreset_*, ShotPreset_*
│  │  │  ├─ Gameplay/          MissionDefinition_*
│  │  │  ├─ Locations/         LocationDefinition_*
│  │  │  ├─ Props/             PropDefinition_*, PropCatalog
│  │  │  └─ Settings/          AppSettings, RecordingSettings, CaptureSettings
│  │  ├─ Input/                PMW.inputactions
│  │  ├─ Prefabs/
│  │  │  ├─ Actors/            Charaktere, Fahrzeuge
│  │  │  ├─ Cameras/           FilmCamera, PlayerCameraRig, DirectorFlyCam
│  │  │  ├─ Lighting/
│  │  │  ├─ Props/
│  │  │  ├─ Systems/           [App], [Services] usw.
│  │  │  └─ UI/
│  │  ├─ Rendering/            URP-Assets, Renderer, Volume-Profile (Play, Film-Looks)
│  │  ├─ Scenes/
│  │  │  ├─ _Boot.unity
│  │  │  ├─ MainMenu.unity
│  │  │  ├─ Modes/             Mode_Play.unity, Mode_Director.unity
│  │  │  ├─ Worlds/            World_<Name>.unity
│  │  │  └─ Sandbox/           Testszenen (nicht im Build)
│  │  ├─ Scripts/              Ein Unterordner = eine Assembly
│  │  │  ├─ Core/        PMW.Core.asmdef
│  │  │  ├─ World/       PMW.World.asmdef
│  │  │  ├─ Actors/      PMW.Actors.asmdef
│  │  │  ├─ Recording/   PMW.Recording.asmdef
│  │  │  ├─ Gameplay/    PMW.Gameplay.asmdef
│  │  │  ├─ Film/        PMW.Film.asmdef
│  │  │  ├─ Capture/     PMW.Capture.asmdef
│  │  │  ├─ Audio/       PMW.Audio.asmdef
│  │  │  ├─ UI/          PMW.UI.asmdef
│  │  │  └─ App/         PMW.App.asmdef
│  │  ├─ Editor/               PMW.Editor.asmdef (Tools, Validatoren, Menüeinträge)
│  │  ├─ UI/
│  │  │  ├─ Fonts/
│  │  │  ├─ Icons/
│  │  │  ├─ PanelSettings/
│  │  │  ├─ USS/               Theme + Komponenten-Styles
│  │  │  └─ UXML/              Screens: MainMenu, HUD, Director, Export …
│  │  └─ Tests/
│  │     ├─ EditMode/          PMW.Tests.EditMode.asmdef
│  │     └─ PlayMode/          PMW.Tests.PlayMode.asmdef
│  ├─ StreamingAssets/
│  │  └─ ffmpeg/               Nur falls Video-Export im Build nötig (nicht im Git, siehe Setup)
│  └─ <Synty-/Fremdpakete>/    Unverändert, wie importiert
├─ Packages/                   manifest.json (von Unity verwaltet)
├─ ProjectSettings/            (von Unity verwaltet, wird versioniert)
├─ docs/                       Diese Dokumentation
├─ .gitattributes              Git-LFS-Regeln
└─ .gitignore                  Unity-Standard
```

## Innerer Aufbau eines Skript-Moduls (Beispiel `Film/`)

```
Scripts/Film/
├─ PMW.Film.asmdef
├─ Cameras/          FilmCamera, CameraRigService, LensPreset (SO)
├─ Sequencing/       Sequence, Shot, SequencePlayer
├─ Direction/        AutoDirector, DirectorRules (SO)
├─ Set/              SetDresser, Selection, Gizmos
└─ FilmModule.cs     Registriert die Services dieses Moduls
```

## Namenskonventionen

| Element | Muster | Beispiel |
|---|---|---|
| Namespace | `PMW.<Modul>` | `PMW.Recording` |
| ScriptableObject-Typ | `*Definition` (Inhalte) / `*Settings` (Konfiguration) | `CharacterDefinition` |
| SO-Asset | `<Typ>_<Name>` | `CharacterDefinition_Clown.asset` |
| Prefab | `PF_<Kategorie>_<Name>` | `PF_Actor_Clown` |
| Material | `M_<Name>` | `M_Asphalt` |
| Szene | `World_<Name>`, `Mode_<Name>` | `World_Downtown` |
| Interface | `I<Name>` | `IActorDriver` |
| Events | `<Was>Event` (struct) | `TakeRecordedEvent` |
| Private Felder | `_camelCase`, serialisiert mit `[SerializeField]` | `_tickRate` |
