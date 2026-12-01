using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.Film;
using PMW.Gameplay;
using PMW.Life;
using PMW.Media;
using PMW.Recording;
using PMW.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PMW.App
{
    /// <summary>
    /// Composition root and mode state machine. Created automatically in every scene that contains a WorldRoot.
    /// Game mode and Director mode run on the same world, actors and production – only drivers, camera source,
    /// input and UI change.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class AppController : MonoBehaviour
    {
        // ---- Bootstrap ----------------------------------------------------------------------

        static string s_PendingProduction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_PendingProduction = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryCreate();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode mode) => TryCreate();

        static void TryCreate()
        {
            if (WorldRoot.FindFirst<AppController>() != null) return;
            if (WorldRoot.FindFirst<WorldRoot>() == null) return; // not a PMW scene
            new GameObject("[PMW]").AddComponent<AppController>();
        }

        // ---- State --------------------------------------------------------------------------

        public PMWSettings Settings { get; private set; }
        public AppMode Mode { get; private set; } = AppMode.Boot;
        public ProductionData Production { get; private set; }
        public bool HasProduction => Production != null;
        public bool LayeredRecording { get; private set; }
        public List<string> SetupProblems { get; } = new List<string>();

        public WorldRoot World { get; private set; }
        public CameraRig Rig { get; private set; }
        public EnvironmentController Environment { get; private set; }
        public PropService Props { get; private set; }
        public TakeLibrary Takes { get; private set; }
        public TakeRecorder Recorder { get; private set; }
        public SequencePlayer Sequence { get; private set; }
        public FilmCameraService FilmCameras { get; private set; }
        public FlyCamera Fly { get; private set; }
        public DirectorTools Tools { get; private set; }
        public ThirdPersonCamera PlayerCamera { get; private set; }
        public PlayerController Player { get; private set; }
        public LifeSystem Life { get; private set; }
        public InteriorService Interiors { get; private set; }
        /// <summary>Actors created via Admin Console / commands (for "alle entfernen").</summary>
        public readonly List<string> AdminSpawned = new List<string>();
        public MissionService Missions { get; private set; }
        public AudioService Audio { get; private set; }
        public CaptureService Capture { get; private set; }
        MenuOrbitCamera _menuCam;

        readonly Dictionary<string, (ActorFrame frame, string vehicleId)> _liveSnapshot = new Dictionary<string, (ActorFrame, string)>();
        float _layerStart;
        string _layerActorId;
        readonly SubscriptionBag _subs = new SubscriptionBag();

        public static AppController Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            Services.Register(this);
            Settings = PMWSettings.Load();
            PMWInput.EnsureBuilt();
            World = WorldRoot.FindFirst<WorldRoot>();
            Validate();

            ActorFactory.DefaultCharacterController = Settings.CharacterController;
            ActorFactory.Catalog = Settings.Actors != null ? Settings.Actors : ScriptableObject.CreateInstance<ActorCatalog>();

            // Camera
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 3000f);
            Rig = cam.GetComponent<CameraRig>();
            if (Rig == null) Rig = cam.gameObject.AddComponent<CameraRig>();

            // World services
            Environment = WorldRoot.FindFirst<EnvironmentController>();
            if (Environment == null) Environment = gameObject.AddComponent<EnvironmentController>();
            if (Environment.Settings == null) Environment.Settings = Settings.Environment;
            Props = new PropService(Settings.Props);
            Services.Register(Props);

            // Recording + film
            Takes = new TakeLibrary();
            Services.Register(Takes);
            Recorder = gameObject.AddComponent<TakeRecorder>();
            Recorder.SampleRate = Settings.RecordingSampleRate;
            FilmCameras = new FilmCameraService();
            Services.Register(FilmCameras);
            Sequence = gameObject.AddComponent<SequencePlayer>();
            Sequence.Library = Takes;
            Sequence.Cameras = FilmCameras;
            Fly = gameObject.AddComponent<FlyCamera>();
            Tools = gameObject.AddComponent<DirectorTools>();
            Tools.DeleteRequested += OnDeleteRequested;

            // Gameplay
            PlayerCamera = gameObject.AddComponent<ThirdPersonCamera>();
            Player = gameObject.AddComponent<PlayerController>();
            Player.Init(PlayerCamera);
            Missions = new MissionService(Settings.Missions);
            Missions.PlayerActorId = () => Player.Character != null ? Player.Character.Id : null;
            Services.Register(Missions);

            // Life simulation (needs, activities, smart objects) – shared by game and film
            Life = gameObject.AddComponent<LifeSystem>();
            Life.Init(Settings.Life);
            Props.Spawned += Life.TagPlacedProp;
            Player.AutonomousDriver = a => Life.CreateDriver();
            Player.SwitchFilter = a => Settings.SwitchIncludesExtras || !IsExtra(a);
            _subs.Add(EventBus.Subscribe<ControlledCharacterChangedEvent>(e =>
            {
                if (Production != null && Mode == AppMode.Play && !LayeredRecording) Production.PlayerActorId = e.ActorId;
            }));

            // Media
            Audio = gameObject.AddComponent<AudioService>();
            Audio.Library = Settings.Audio;
            Capture = gameObject.AddComponent<CaptureService>();
            Capture.FfmpegPathOverride = Settings.FfmpegPath;

            Interiors = new InteriorService(Settings.Interiors);
            Services.Register(Interiors);
            AdminCommands.Register(this);

            _menuCam = gameObject.AddComponent<MenuOrbitCamera>();
            _menuCam.World = World;

            gameObject.AddComponent<PMWUI>();

            _subs.Add(EventBus.Subscribe<UnlockedEvent>(e => Notify.Show("Freigeschaltet: " + e.UnlockId)));
        }

        void Start()
        {
            Life.AutoTagScene();
            if (!string.IsNullOrEmpty(s_PendingProduction))
            {
                var name = s_PendingProduction;
                s_PendingProduction = null;
                LoadProduction(name);
            }
            else EnterMainMenu();
        }

        void OnDestroy()
        {
            _subs.Dispose();
            Missions?.Dispose();
            Services.Unregister(this);
            if (Instance == this) Instance = null;
        }

        void Validate()
        {
            SetupProblems.Clear();
            if (Resources.Load<PMWSettings>(PMWSettings.ResourcePath) == null) SetupProblems.Add("Resources/PMWSettings fehlt (PMW > Setup Wizard).");
            if (Settings.Actors == null || Settings.Actors.Characters.Count == 0) SetupProblems.Add("Keine Charaktere im Actor Catalog.");
            if (Settings.DefaultPlayer == null) SetupProblems.Add("Keine Standard-Spielfigur gesetzt.");
            if (Settings.CharacterController == null) SetupProblems.Add("Kein Animator Controller – Figuren bleiben in T-Pose.");
            if (World != null && World.FindPlayerSpawn() == null) SetupProblems.Add("Kein Spawn Point in der Welt.");
            if (WorldRoot.FindAll<NavArea>().Count == 0) SetupProblems.Add("Keine Nav Area – NPCs können nicht navigieren (PMW > World > Nav Area).");
            if (Settings.Life == null) SetupProblems.Add("Keine Leben-Einstellungen – es werden die eingebauten Standardwerte benutzt (Setup Wizard → Leben).");
            foreach (var p in SetupProblems) PMWLog.Warn(p);
        }

        // ---- Update / global shortcuts --------------------------------------------------------

        void Update()
        {
            switch (Mode)
            {
                case AppMode.Play:
                    if (PMWInput.Pressed(PMWInput.Record)) ToggleRecording();
                    if (PMWInput.Pressed(PMWInput.ToggleDirector))
                    {
                        if (LayeredRecording) StopLayeredRecording();
                        else EnterDirector();
                    }
                    break;
                case AppMode.Director:
                    if (PMWInput.Pressed(PMWInput.ToggleDirector)) EnterPlay();
                    break;
            }
        }

        // ---- Modes ----------------------------------------------------------------------------

        void SetMode(AppMode m)
        {
            var from = Mode;
            Mode = m;
            // Time and needs only run while playing; film work happens in a frozen world.
            Life.Running = m == AppMode.Play;
            Environment.HoursPerMinute = m == AppMode.Play ? Life.Settings.HoursPerRealMinute : 0f;
            EventBus.Publish(new ModeChangedEvent { From = from, To = m });
        }

        public void EnterMainMenu()
        {
            if (Recorder.IsRecording) Recorder.Cancel();
            LayeredRecording = false;
            Sequence.Pause();
            Sequence.CameraOnAir = false;
            Player.Active = false;
            Player.ReleaseControl();
            PlayerCamera.Active = false;
            Fly.Active = false;
            Tools.Active = false;
            Tools.ClearSelection();
            FilmCameras.SetGizmosVisible(false);
            _menuCam.Active = true;
            PMWInput.SetCursorLocked(false);
            if (Settings != null && !string.IsNullOrEmpty(Settings.MenuMusicId)) Audio.PlayMusic(Settings.MenuMusicId);
            SetMode(AppMode.MainMenu);
        }

        public void EnterPlay() => EnterPlay(true);

        void EnterPlay(bool restoreSnapshot)
        {
            if (!HasProduction) return;
            Audio.StopMusic();
            Sequence.Pause();
            Sequence.CameraOnAir = false;
            Tools.Active = false;
            Tools.ClearSelection();
            Fly.Active = false;
            _menuCam.Active = false;
            FilmCameras.SetGizmosVisible(false);

            if (restoreSnapshot) RestoreLiveSnapshot();

            foreach (var a in ActorRegistry.All)
            {
                if (a == null) continue;
                if (a.IsLiving && a.CurrentVehicle == null) a.SetDriver(Life.CreateDriver());
                else a.SetDriver(null);
            }

            var player = ActorRegistry.Get(Production.PlayerActorId);
            if (player == null) player = SpawnPlayer();
            Player.Possess(player);
            Player.Active = true;
            PlayerCamera.Active = true;
            PMWInput.SetCursorLocked(true);
            SetMode(AppMode.Play);
        }

        public void EnterDirector()
        {
            if (!HasProduction) return;
            if (Recorder.IsRecording) StopRecording();
            if (Mode == AppMode.Play) TakeLiveSnapshot();
            Player.Active = false;
            Player.ReleaseControl();
            PlayerCamera.Active = false;
            _menuCam.Active = false;
            foreach (var a in ActorRegistry.All) if (a != null) a.SetDriver(FrozenDriver.Instance);

            Sequence.EnsureActorsExist();
            Sequence.Seek(Sequence.Time);
            Fly.SetPose(Rig.CurrentPose.Position, Rig.CurrentPose.Rotation);
            Fly.Active = true;
            Tools.Active = true;
            FilmCameras.SetGizmosVisible(true);
            PMWInput.SetCursorLocked(false);
            SetMode(AppMode.Director);
        }

        void TakeLiveSnapshot()
        {
            _liveSnapshot.Clear();
            foreach (var a in ActorRegistry.All)
            {
                if (a == null) continue;
                string veh = a.CurrentVehicle != null ? a.CurrentVehicle.GetComponent<Actor>().Id : null;
                _liveSnapshot[a.Id] = (ActorPoser.Capture(a, 0f), veh);
            }
        }

        void RestoreLiveSnapshot()
        {
            if (_liveSnapshot.Count == 0) return;
            foreach (var kv in _liveSnapshot)
            {
                var a = ActorRegistry.Get(kv.Key);
                if (a == null) continue;
                a.SetDriver(FrozenDriver.Instance);
                ActorPoser.Apply(a, kv.Value.frame);
            }
            foreach (var kv in _liveSnapshot)
            {
                if (string.IsNullOrEmpty(kv.Value.vehicleId)) continue;
                var c = ActorRegistry.Get(kv.Key);
                var v = ActorRegistry.Get(kv.Value.vehicleId);
                if (c != null && v != null && v.Vehicle != null && v.Vehicle.Occupant == null) v.Vehicle.Enter(c);
            }
            foreach (var a in ActorRegistry.All) if (a != null && a.Animator != null) a.Animator.speed = 1f;
            _liveSnapshot.Clear();
        }

        // ---- Recording ------------------------------------------------------------------------

        public void ToggleRecording()
        {
            if (Recorder.IsRecording) StopRecording();
            else StartRecording();
        }

        public void StartRecording()
        {
            if (Mode != AppMode.Play || Recorder.IsRecording) return;
            Recorder.StartRecording("Take " + (Production.Sequence.Clips.Count + 1));
            Notify.Show("REC – Aufnahme läuft  [R] stoppen", 2f);
        }

        public void StopRecording()
        {
            if (!Recorder.IsRecording) return;
            if (LayeredRecording) { StopLayeredRecording(); return; }
            var take = Recorder.StopRecording();
            if (take == null) return;
            Takes.Add(take);
            float start = Production.Sequence.Duration;
            Sequence.AddTake(take, start);
            if (Settings.AutoDirectNewTakes) AutoDirectRange(start);
            Notify.Show($"Take gespeichert ({take.Duration:0.0}s). [Tab] Regiemodus", 4f);
            SaveProduction(silent: true);
        }

        /// <summary>Record one more character while the existing sequence plays (one person plays every role).</summary>
        public void StartLayeredRecording(Actor actor)
        {
            if (Mode != AppMode.Director || actor == null || actor.Kind != ActorKind.Character) return;
            _layerStart = Sequence.Time;
            _layerActorId = actor.Id;
            var inSequence = Sequence.ActorsInSequence();
            Sequence.ExcludedActors.Clear();
            Sequence.ExcludedActors.Add(actor.Id);

            EnterPlay(false);
            foreach (var a in ActorRegistry.All)
                if (a != null && inSequence.Contains(a.Id) && a.Id != actor.Id) a.SetDriver(PlaybackDriver.Instance);
            Player.Possess(actor);
            // Characters that are not part of the film stay still, so the new layer is not disturbed.
            foreach (var a in ActorRegistry.All)
                if (a != null && a != actor && a.Kind == ActorKind.Character && !inSequence.Contains(a.Id)) a.SetDriver(FrozenDriver.Instance);
            LayeredRecording = true;
            Sequence.AudioPreview = true;
            Sequence.Seek(_layerStart);
            Sequence.Play();
            Recorder.StartRecording("Ebene " + actor.Label,
                a => a.Id == _layerActorId || (a.Kind == ActorKind.Vehicle && !inSequence.Contains(a.Id) && !IsExtra(a)),
                layered: true);
            Notify.Show($"REC – Ebenen-Aufnahme: {actor.Label}  [R] oder [Tab] stoppen", 3f);
        }

        void StopLayeredRecording()
        {
            var take = Recorder.StopRecording();
            LayeredRecording = false;
            Sequence.Pause();
            Sequence.ExcludedActors.Clear();
            if (take != null)
            {
                Takes.Add(take);
                Sequence.AddTake(take, _layerStart);
                Notify.Show($"Ebene gespeichert ({take.Duration:0.0}s).", 3f);
            }
            _liveSnapshot.Clear();
            EnterDirector();
            Sequence.Seek(_layerStart);
            SaveProduction(silent: true);
        }

        public void AutoDirectAll()
        {
            int n = AutoDirector.Direct(Production.Sequence, Takes, FilmCameras);
            Notify.Show($"Auto-Regie: {n} Einstellungen erzeugt.");
        }

        /// <summary>Auto-directs only from <paramref name="from"/> on, keeping earlier manual shots.</summary>
        void AutoDirectRange(float from)
        {
            var seq = Production.Sequence;
            var keep = seq.Shots.FindAll(s => s.End <= from + 0.01f);
            AutoDirector.Direct(seq, Takes, FilmCameras);
            seq.Shots.RemoveAll(s => s.Start < from - 0.01f);
            seq.Shots.InsertRange(0, keep);
            seq.SortShots();
            EventBus.Publish(new ShotsChangedEvent { ShotCount = seq.Shots.Count });
        }

        // ---- Production lifecycle ---------------------------------------------------------------

        public void NewProduction(string wantedName)
        {
            ClearWorld();
            var name = ProductionStore.UniqueName(wantedName);
            Production = new ProductionData
            {
                Name = name,
                WorldId = World != null ? World.Id : "",
                SceneName = SceneManager.GetActiveScene().name,
                CreatedUtc = System.DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                World = new WorldStateData { Environment = Environment.State }
            };
            Takes.SetFolder(ProductionStore.TakesFolder(ProductionStore.FolderFor(name)));
            Sequence.Data = Production.Sequence;
            Sequence.Seek(0f);
            Missions.SetProgress(Production.Progress);
            var player = SpawnPlayer();
            Production.PlayerActorId = player != null ? player.Id : null;
            SpawnExtras();
            SaveProduction(silent: true);
            EventBus.Publish(new ProductionLoadedEvent { Name = name });
            EnterPlay(false);
        }

        public void LoadProduction(string name)
        {
            var data = ProductionStore.Load(name);
            if (data == null) { Notify.Show("Produktion nicht gefunden: " + name); return; }

            if (!string.IsNullOrEmpty(data.SceneName) && data.SceneName != SceneManager.GetActiveScene().name)
            {
                if (Application.CanStreamedLevelBeLoaded(data.SceneName))
                {
                    s_PendingProduction = name;
                    SceneManager.LoadScene(data.SceneName);
                    return;
                }
                Notify.Show($"Szene '{data.SceneName}' ist nicht in den Build Settings – lade in aktueller Welt.", 5f);
            }

            ClearWorld();
            Production = data;
            Takes.SetFolder(ProductionStore.TakesFolder(ProductionStore.FolderFor(data.Name)));
            Environment.SetState(data.World.Environment);
            Props.Restore(data.World.Props);
            FilmCameras.Restore(data.Cameras);

            foreach (var c in data.Cast)
            {
                var a = ActorFactory.SpawnFromCatalog(c.Kind, c.DefinitionId, c.ActorId, c.Position, c.Rotation);
                if (a == null) continue;
                a.Id = c.ActorId;
                if (!string.IsNullOrEmpty(c.DisplayName)) a.DisplayName = c.DisplayName;
                var look = a.GetComponent<CharacterAppearance>();
                if (look != null && c.Attachments != null && c.Attachments.Count > 0) look.SetEnabled(c.Attachments);
            }
            Interiors.LoadAll(data.LoadedInteriors);
            foreach (var os in data.ObjectStates)
            {
                var st = ObjectState.Find(os.Id);
                if (st == null) continue;
                foreach (var e in os.Values) st.SetSilently(e.Key, e.Value);
            }
            foreach (var c in data.Cast)
            {
                if (string.IsNullOrEmpty(c.VehicleActorId)) continue;
                var ch = ActorRegistry.Get(c.ActorId);
                var v = ActorRegistry.Get(c.VehicleActorId);
                if (ch != null && v != null && v.Vehicle != null) v.Vehicle.Enter(ch);
            }
            if (ActorRegistry.Get(data.PlayerActorId) == null)
            {
                var p = SpawnPlayer();
                data.PlayerActorId = p != null ? p.Id : null;
            }
            SpawnExtras();
            foreach (var st in data.LifeStates)
            {
                var a = ActorRegistry.Get(st.ActorId);
                var life = a != null ? a.GetComponent<CharacterLife>() : null;
                if (life == null) continue;
                for (int i = 0; i < st.NeedIds.Count && i < st.Values.Count; i++) life.Set(st.NeedIds[i], st.Values[i]);
            }

            Sequence.Data = data.Sequence;
            Sequence.EnsureActorsExist();
            Missions.SetProgress(data.Progress);
            Sequence.Seek(data.SequenceCursor);
            EventBus.Publish(new ProductionLoadedEvent { Name = data.Name });
            Notify.Show("Geladen: " + data.Name);
            EnterPlay(false);
        }

        public void SaveProduction(bool silent = false)
        {
            if (Production == null) return;
            // While in Director mode, the actors are posed by the timeline: save their live positions instead.
            bool useSnapshot = Mode == AppMode.Director && _liveSnapshot.Count > 0;
            Production.Cast.Clear();
            foreach (var a in ActorRegistry.All)
            {
                if (a == null || IsExtra(a)) continue;
                var entry = new CastEntry
                {
                    ActorId = a.Id,
                    DefinitionId = a.DefinitionId,
                    Kind = a.Kind,
                    DisplayName = a.DisplayName,
                    Position = a.transform.position,
                    Rotation = a.transform.rotation,
                    VehicleActorId = a.CurrentVehicle != null ? a.CurrentVehicle.GetComponent<Actor>().Id : null
                };
                var lookSave = a.GetComponent<CharacterAppearance>();
                if (lookSave != null) entry.Attachments = new List<string>(lookSave.Enabled);
                if (useSnapshot && _liveSnapshot.TryGetValue(a.Id, out var snap))
                {
                    entry.Position = snap.frame.Position;
                    entry.Rotation = snap.frame.Rotation;
                    entry.VehicleActorId = snap.vehicleId;
                }
                Production.Cast.Add(entry);
            }
            Production.ObjectStates.Clear();
            foreach (var st in ObjectState.All)
                if (st != null && !st.Id.StartsWith("actor:"))
                    Production.ObjectStates.Add(new ObjectStateEntry { Id = st.Id, Values = st.Snapshot() });
            Production.LoadedInteriors = new List<string>(Interiors.LoadedIds);
            Production.LifeStates.Clear();
            foreach (var a in ActorRegistry.All)
            {
                if (a == null || IsExtra(a)) continue;
                var life = a.GetComponent<CharacterLife>();
                if (life == null) continue;
                var entry = new LifeStateEntry { ActorId = a.Id };
                foreach (var n in life.Needs) { entry.NeedIds.Add(n.Id); entry.Values.Add(n.Value); }
                Production.LifeStates.Add(entry);
            }
            Production.World.Environment = Environment.State;
            Production.World.Props = Props.Capture();
            Production.Cameras = FilmCameras.Capture();
            Production.Progress = Missions.Progress;
            Production.SequenceCursor = Sequence.Time;
            try
            {
                ProductionStore.Save(Production);
                EventBus.Publish(new ProductionSavedEvent { Name = Production.Name, Path = ProductionStore.FolderFor(Production.Name) });
                if (!silent) Notify.Show("Gespeichert: " + Production.Name);
            }
            catch (System.Exception e)
            {
                PMWLog.Error("Save failed: " + e);
                Notify.Show("Speichern fehlgeschlagen: " + e.Message, 5f);
            }
        }

        public void DeleteProduction(string name)
        {
            if (Production != null && Production.Name == name) { ClearWorld(); Production = null; }
            ProductionStore.Delete(name);
        }

        public void QuitApp()
        {
            if (HasProduction) SaveProduction(silent: true);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ClearWorld()
        {
            if (Recorder.IsRecording) Recorder.Cancel();
            Player.ReleaseControl();
            Tools.ClearSelection();
            var actors = new List<Actor>(ActorRegistry.All);
            foreach (var a in actors)
                if (a != null) { a.gameObject.SetActive(false); Destroy(a.gameObject); } // SetActive frees the id at once
            Props.Clear();
            FilmCameras.Clear();
            _liveSnapshot.Clear();
            Sequence.ExcludedActors.Clear();
        }

        // ---- Spawning -------------------------------------------------------------------------

        public static bool IsExtra(Actor a) => a != null && a.Id != null && a.Id.StartsWith("extra");

        Actor SpawnPlayer()
        {
            var def = Settings.DefaultPlayer;
            if (def == null && Settings.Actors != null && Settings.Actors.Characters.Count > 0) def = Settings.Actors.Characters[0];
            if (def == null) { Notify.Show("Keine Spielfigur konfiguriert (Setup Wizard).", 6f); return null; }
            var pose = World != null ? World.PlayerSpawnPose : new Pose(Vector3.up, Quaternion.identity);
            var a = ActorFactory.SpawnCharacter(def, "player", GroundSnap(pose.position), pose.rotation);
            if (Production != null && a != null) Production.PlayerActorId = a.Id;
            return a;
        }

        void SpawnExtras()
        {
            if (Settings.ExtrasCount <= 0) return;
            var pool = Settings.ExtrasPool != null && Settings.ExtrasPool.Count > 0 ? Settings.ExtrasPool
                     : Settings.Actors != null ? Settings.Actors.Characters : null;
            var center = World != null ? World.PlayerSpawnPose.position : Vector3.zero;
            ExtrasSpawner.Spawn(pool, Settings.ExtrasCount, center, Settings.ExtrasRadius);
        }

        /// <summary>Point in front of the current view on the ground (for placing things in Director mode).</summary>
        public Vector3 PointInView(float maxDistance = 30f)
        {
            var t = Rig.transform;
            if (Physics.Raycast(t.position, t.forward, out var hit, maxDistance, ~0, QueryTriggerInteraction.Ignore)) return hit.point;
            return GroundSnap(t.position + t.forward * 8f);
        }

        /// <summary>
        /// Finds the ground directly below a point. Searches from just above the point first, so a spawn point under
        /// a bridge or roof (common on city maps) is not moved on top of it; only if nothing is below, from high up.
        /// </summary>
        public static Vector3 GroundSnap(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var hit, 200f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point + Vector3.up * 0.05f;
            if (Physics.Raycast(p + Vector3.up * 50f, Vector3.down, out hit, 500f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point + Vector3.up * 0.05f;
            return p;
        }

        public Actor AddCharacter(CharacterDefinition def)
        {
            if (def == null) return null;
            var p = PointInView();
            var a = ActorFactory.SpawnCharacter(def, def.Id, p, Quaternion.Euler(0f, Rig.transform.eulerAngles.y + 180f, 0f));
            if (a != null) a.SetDriver(Mode == AppMode.Director ? (IActorDriver)FrozenDriver.Instance : Life.CreateDriver());
            return a;
        }

        public Actor AddVehicle(VehicleDefinition def)
        {
            if (def == null) return null;
            var p = PointInView() + Vector3.up * 0.3f;
            var a = ActorFactory.SpawnVehicle(def, def.Id, p, Quaternion.Euler(0f, Rig.transform.eulerAngles.y + 90f, 0f));
            if (a != null && Mode == AppMode.Director) a.SetDriver(FrozenDriver.Instance);
            return a;
        }

        public Actor AddAnimal(AnimalDefinition def)
        {
            if (def == null) return null;
            var p = PointInView();
            var a = ActorFactory.SpawnAnimal(def, def.Id, p, Quaternion.Euler(0f, Rig.transform.eulerAngles.y + 180f, 0f));
            if (a != null) a.SetDriver(Mode == AppMode.Director ? (IActorDriver)FrozenDriver.Instance : Life.CreateDriver());
            return a;
        }

        /// <summary>Removes an actor (not the player character). Returns false with a reason.</summary>
        public bool RemoveActor(Actor a, out string reason)
        {
            reason = null;
            if (a == null) { reason = "Nichts gefunden."; return false; }
            if (Production != null && a.Id == Production.PlayerActorId) { reason = "Die Spielfigur kann nicht entfernt werden."; return false; }
            if (a == Player.Character) { reason = "Die gesteuerte Figur kann nicht entfernt werden."; return false; }
            if (Sequence.ActorsInSequence().Contains(a.Id)) { reason = a.Label + " ist in Aufnahmen enthalten (erst Takes entfernen)."; return false; }
            if (a.Vehicle != null && a.Vehicle.Occupant != null) a.Vehicle.Exit();
            AdminSpawned.Remove(a.Id);
            a.gameObject.SetActive(false);
            Destroy(a.gameObject);
            return true;
        }

        /// <summary>The non-player actor closest to the controlled character (or the camera).</summary>
        public Actor NearestActor(float maxDistance = 15f)
        {
            Vector3 from = Player.Character != null ? Player.Character.transform.position : Rig.transform.position;
            Actor best = null;
            float bestD = maxDistance * maxDistance;
            foreach (var a in ActorRegistry.All)
            {
                if (a == null || a == Player.Character || a == Player.Vehicle) continue;
                float d = (a.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = a; }
            }
            return best;
        }

        public void SetPlayerActor(Actor a)
        {
            if (a == null || a.Kind != ActorKind.Character || Production == null) return;
            Production.PlayerActorId = a.Id;
            Notify.Show("Spielfigur: " + a.Label);
        }

        void OnDeleteRequested(SelectionKind kind, Object obj)
        {
            switch (kind)
            {
                case SelectionKind.Prop: Props.Remove(obj as PlacedProp); break;
                case SelectionKind.Camera:
                    var cam = obj as FilmCamera;
                    if (cam != null)
                    {
                        Production.Sequence.Shots.RemoveAll(s => s.CameraId == cam.Id);
                        FilmCameras.Remove(cam);
                    }
                    break;
                case SelectionKind.Actor:
                    var a = obj as Actor;
                    if (a == null) break;
                    if (Production != null && a.Id == Production.PlayerActorId) { Notify.Show("Die Spielfigur kann nicht gelöscht werden."); return; }
                    if (Sequence.ActorsInSequence().Contains(a.Id)) { Notify.Show("Figur ist in Takes enthalten – zuerst Takes entfernen."); return; }
                    if (a.Vehicle != null) a.Vehicle.Exit();
                    a.gameObject.SetActive(false);
                    Destroy(a.gameObject);
                    break;
            }
            Tools.ClearSelection();
        }

        // ---- Export ---------------------------------------------------------------------------

        public void StartExport(CaptureRequest req)
        {
            if (!HasProduction || Capture.IsCapturing) return;
            var seq = Production.Sequence;
            if (seq.Duration <= 0f) { Notify.Show("Die Sequenz ist leer."); return; }
            if (seq.Shots.Count == 0)
            {
                var cam = FilmCameras.Create(Fly.Pose, 35f, "Export-Kamera");
                seq.Shots.Add(new Shot { Id = PMWId.New("shot"), CameraId = cam.Id, Start = 0f, End = seq.Duration });
            }
            if (Mode != AppMode.Director) EnterDirector();
            req.Duration = seq.Duration;
            req.AudioStereo = BuildMixdown(seq);

            Tools.Active = false;
            Tools.ClearSelection();
            Fly.Active = false;
            FilmCameras.SetGizmosVisible(false);
            Sequence.Pause();
            Sequence.AudioPreview = false;
            Sequence.CameraOnAir = true;
            SetMode(AppMode.Export);

            Capture.Begin(req, t =>
            {
                Sequence.Seek(t);
                Rig.ApplyNow();
                return seq.FadeAlpha(t);
            }, result =>
            {
                Sequence.AudioPreview = true;
                Sequence.CameraOnAir = false;
                EnterDirector();
                LastExport = result;
                EventBus.Publish(new ExportFinishedEvent { Success = result.Success, Path = result.OutputPath, Message = result.Message });
                Notify.Show(result.Message, 8f);
            });
        }

        public CaptureResult? LastExport { get; private set; }

        float[] BuildMixdown(SequenceData seq)
        {
            if (Settings.Audio == null || seq.Cues.Count == 0) return null;
            var sources = new List<AudioMixdown.Source>();
            foreach (var cue in seq.Cues)
            {
                var e = Settings.Audio.Find(cue.ClipId);
                if (e == null || !AudioMixdown.TryRead(e.Clip, out var src)) continue;
                src.StartTime = cue.Start;
                src.Volume = cue.Volume * e.Volume;
                sources.Add(src);
            }
            return sources.Count > 0 ? AudioMixdown.Mix(sources, seq.Duration) : null;
        }
    }
}
