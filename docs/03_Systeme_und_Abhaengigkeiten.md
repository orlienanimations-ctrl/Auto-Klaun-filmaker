# 03 – Systeme und Abhängigkeiten

## Abhängigkeitsgraph (Assemblies)

```mermaid
graph TD
    Core[PMW.Core]
    World[PMW.World] --> Core
    Audio[PMW.Audio] --> Core
    Actors[PMW.Actors] --> World
    Actors --> Core
    Recording[PMW.Recording] --> Actors
    Recording --> Core
    Gameplay[PMW.Gameplay] --> Recording
    Gameplay --> Actors
    Gameplay --> World
    Film[PMW.Film] --> Recording
    Film --> Actors
    Film --> World
    Film --> Capture
    Capture[PMW.Capture] --> Core
    UI[PMW.UI] --> Gameplay
    UI --> Film
    UI --> Audio
    App[PMW.App] --> UI
    App --> Gameplay
    App --> Film
    App --> Audio
```

**Verboten:** `Gameplay ↔ Film`, jede Abhängigkeit nach oben, Core → irgendetwas.

## Systemübersicht

| # | System | Modul | Aufgabe | Hängt ab von | Priorität |
|---|---|---|---|---|---|
| 1 | **Bootstrap / Composition Root** | App | Startet App, registriert Services, lädt Szenen | alle | MUSS |
| 2 | **Service-Registry** | Core | Interface → Instanz, kein Singleton-Wildwuchs | – | MUSS |
| 3 | **EventBus** | Core | Typisierte Events zwischen Modulen | – | MUSS |
| 4 | **AppStateMachine (Modi)** | App | Boot/Menü/Play/Director/Playback/Export | 1,2,3,5,9 | MUSS |
| 5 | **SceneLoader** | Core | Additives Laden/Entladen mit Ladebildschirm | 2 | MUSS |
| 6 | **SaveSystem / Production** | Core (+Modelle in Modulen) | Projektdatei laden/speichern, Versionierung | 2 | MUSS |
| 7 | **Clock / Zeitsteuerung** | Core | Tick (30 Hz), Pause, Zeitlupe, Scrubbing | – | MUSS |
| 8 | **Input** | Core (Service) + Assets | Action Maps je Modus | 2 | MUSS |
| 9 | **World / Location** | World | Location-Definition, Spawnpunkte, NavMesh | Core | MUSS |
| 10 | **Environment** | World | Tageszeit, Licht, Wetter, Post-Volume | 9 | SOLL |
| 11 | **Actor-Framework** | Actors | `Actor`, `ActorId`, `ActorRegistry`, `IActorDriver` | 9 | MUSS |
| 12 | **Character Controller & Animation** | Actors | Bewegung, Animator-Parameter, Emotes | 11 | MUSS |
| 13 | **AI Driver** | Actors | NavMesh-Laufwege, Statisten | 11, 9 | SOLL |
| 14 | **TakeRecorder** | Recording | Tick-basierte Aufnahme aller Actors | 7, 11 | MUSS |
| 15 | **TakePlayback / PlaybackDriver** | Recording | Abspielen, Scrubben, Interpolation | 14 | MUSS |
| 16 | **Take-Serialisierung** | Recording | Binärformat, versioniert | 6, 14 | MUSS |
| 17 | **Player Controller & Kamera** | Gameplay | Spielfigur, Third-Person-Cam (Cinemachine) | 11, 12, 8 | MUSS |
| 18 | **Interaktion** | Gameplay | Objekte benutzen, Türen, Fahrzeuge [ANNAHME] | 11 | SOLL |
| 19 | **Missionen / Ziele** | Gameplay | Einfaches Ziel-Framework (SO-basiert) | 3, 18 | SOLL |
| 20 | **Filmkameras** | Film | Platzierbare Cinemachine-Kameras, Linsen, Fokus | 11 | MUSS |
| 21 | **Director Fly-Cam & Selektion** | Film | Frei fliegen, Objekte wählen/verschieben | 8 | MUSS |
| 22 | **Sequencer (Shots & Schnitt)** | Film | Shot-Liste, In/Out, Schnitte, Vorschau | 15, 20 | MUSS |
| 23 | **Set-Dressing** | Film | Props platzieren aus Katalog | 9, 21 | SOLL |
| 24 | **Auto-Director** | Film | Automatische Kamerawahl nach Regeln | 20, 22 | SOLL |
| 25 | **Capture / Export** | Capture | Bildsequenz/Video, Screenshot, Fixed-Timestep | 7 | MUSS |
| 26 | **Audio** | Audio | Mixer, Musik, SFX, Dialog-Clips auf Spur | 3 | SOLL |
| 27 | **UI-Framework** | UI | Screen-Stack, Theme, Wiederverwendbare Controls | 2, 3 | MUSS |
| 28 | **Screens** | UI | Hauptmenü, HUD, Regie-UI, Export-Dialog, Einstellungen | 27 + Module | MUSS |
| 29 | **Editor-Tools** | Editor | Validatoren, ID-Generator, Recorder-Shortcut | alle | KANN |

MUSS = ohne das gibt es kein Produkt · SOLL = Ziel der 14 Tage · KANN = nur bei Puffer

## Schlüssel-Schnittstellen (Verträge, die zuerst gebaut werden)

```csharp
namespace PMW.Core {
    public interface IService { }
    public static class Services { T Get<T>(); void Register<T>(T s); }
    public interface IEventBus { void Publish<T>(T e) where T : struct;
                                 IDisposable Subscribe<T>(Action<T> h) where T : struct; }
    public interface IClock { int Tick { get; } float TickDelta { get; } float TimeScale { get; set; }
                              bool Paused { get; set; } event Action<int> OnTick; }
}
namespace PMW.Actors {
    public readonly struct ActorId { public readonly string Value; }
    public interface IActorDriver { void Attach(Actor a); void Detach(); void Tick(float dt); }
    public interface IActorRegistry { IReadOnlyList<Actor> All { get; } Actor Get(ActorId id); }
}
namespace PMW.Recording {
    public interface IRecordable { ActorId Id { get; } void Capture(FrameWriter w); void Apply(FrameReader r, float t); }
    public interface ITakeRecorder { bool IsRecording { get; } void Start(IEnumerable<ActorId> who); Take Stop(); }
}
namespace PMW.Capture {
    public interface ICaptureService { void Begin(CaptureRequest r); void Stop(); bool IsCapturing { get; } }
}
```

## Externe Unity-Pakete

| Paket | ID | Genutzt von |
|---|---|---|
| Universal RP | `com.unity.render-pipelines.universal` | World, Film, Capture |
| Input System | `com.unity.inputsystem` | Core, Gameplay, Film, UI |
| Cinemachine 3 | `com.unity.cinemachine` | Gameplay, Film |
| AI Navigation | `com.unity.ai.navigation` | World, Actors |
| Timeline | `com.unity.timeline` | Film (nur feste Cutscenes) |
| Recorder | `com.unity.recorder` | Editor |
| Test Framework | `com.unity.test-framework` | Tests |
| Addressables (optional) | `com.unity.addressables` | später |
