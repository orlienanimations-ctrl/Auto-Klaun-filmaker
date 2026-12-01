using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.Life;
using PMW.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PMW.Gameplay
{
    /// <summary>One entry of the interaction menu.</summary>
    public struct InteractionOption
    {
        public string Label;
        public string Hint;
        public bool Enabled;
        public Action Execute;
    }

    /// <summary>
    /// Owns the player-controlled character in game mode:
    /// - look at an object and press Interact (default E) → interaction menu with all fitting actions
    ///   (Smart Object activities, vehicles, talking to characters, legacy Interactables),
    /// - the character then walks to the right spot by itself (ActivityDriver) and returns control afterwards,
    /// - character switching (default C / X): the previous character continues autonomously (needs AI).
    /// </summary>
    public sealed class PlayerController : MonoBehaviour
    {
        public bool Active;
        [Tooltip("Maximale Entfernung Figur → Objekt für Interaktionen (m).")]
        public float InteractRange = 3.5f;
        [Tooltip("Wie weit die Kamera-Blickrichtung nach Objekten sucht (m).")]
        public float LookRange = 12f;

        public Actor Character { get; private set; }
        public Actor Vehicle => Character != null && Character.CurrentVehicle != null ? Character.CurrentVehicle.GetComponent<Actor>() : null;
        /// <summary>The actor currently receiving input (vehicle while driving).</summary>
        public Actor Controlled => Vehicle != null ? Vehicle : Character;
        public string Prompt { get; private set; }

        public bool MenuOpen { get; private set; }
        public int MenuClosedFrame { get; private set; } = -10;
        public string MenuTitle { get; private set; }
        public readonly List<InteractionOption> MenuOptions = new List<InteractionOption>();

        /// <summary>Driver for characters the player leaves (set by the App: needs-based AI).</summary>
        public Func<Actor, IActorDriver> AutonomousDriver;
        /// <summary>Which characters can be switched to (set by the App).</summary>
        public Func<Actor, bool> SwitchFilter = a => true;

        readonly PlayerCharacterDriver _charDriver = new PlayerCharacterDriver();
        readonly PlayerVehicleDriver _vehDriver = new PlayerVehicleDriver();
        ThirdPersonCamera _cam;
        Component _focus;
        string _focusLabel;
        Vector3 _menuPos;

        static readonly Key[] DigitKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };

        void Awake() => Services.Register(this);
        void OnDestroy() { Services.Unregister(this); PlayerCharacterDriver.Suspended = false; }

        public void Init(ThirdPersonCamera cam) => _cam = cam;

        // ---- Control ------------------------------------------------------------------------

        /// <summary>Gives control of a character to the player (does not change Active).</summary>
        public void Possess(Actor character)
        {
            CloseMenu();
            if (Character != null && Character != character && Character.Driver is IPlayerControlled) Character.SetDriver(null);
            Character = character;
            if (Character == null) return;
            if (Character.CurrentVehicle != null)
            {
                var vActor = Character.CurrentVehicle.GetComponent<Actor>();
                vActor.SetDriver(_vehDriver);
            }
            else Character.SetDriver(_charDriver);
            if (_cam != null) { _cam.Target = Controlled; _cam.SnapBehindTarget(); }
            EventBus.Publish(new ControlledCharacterChangedEvent { ActorId = Character.Id });
        }

        public void ReleaseControl()
        {
            CloseMenu();
            if (Character == null) return;
            if (Vehicle != null && Vehicle.Driver == (IActorDriver)_vehDriver) Vehicle.SetDriver(null);
            if (Character.Driver is IPlayerControlled) Character.SetDriver(null);
        }

        /// <summary>Switches control to another character; the previous one continues autonomously.</summary>
        public void TakeControl(Actor next)
        {
            if (next == null || next == Character || next.Kind != ActorKind.Character) return;
            var previous = Character;
            var previousVehicle = Vehicle;
            Possess(next);
            if (previous != null)
            {
                if (previousVehicle != null) previousVehicle.SetDriver(null); // parks; the character stays seated
                else previous.SetDriver(AutonomousDriver != null ? AutonomousDriver(previous) : IdleDriver.Instance);
            }
            Notify.Show("Du steuerst jetzt: " + next.Label, 2.5f);
        }

        public List<Actor> SwitchableCharacters()
        {
            var list = new List<Actor>();
            foreach (var a in ActorRegistry.All)
                if (a != null && a.Kind == ActorKind.Character && a.isActiveAndEnabled && (SwitchFilter == null || SwitchFilter(a)))
                    list.Add(a);
            list.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));
            return list;
        }

        public void SwitchCharacter(int direction)
        {
            var list = SwitchableCharacters();
            if (list.Count < 2) { Notify.Show("Keine weitere Figur zum Wechseln. (Regiemodus → Besetzung → Figur hinzufügen)"); return; }
            int i = Mathf.Max(0, list.IndexOf(Character));
            TakeControl(list[(i + direction + list.Count) % list.Count]);
        }

        // ---- Update ---------------------------------------------------------------------------

        void Update()
        {
            Prompt = null;
            if (!Active || Character == null) { CloseMenu(); return; }

            if (MenuOpen) { UpdateMenu(); return; }

            if (Character.Driver is InteractionDriver idrv)
            {
                var step = idrv.Runner.CurrentStep;
                Prompt = idrv.Runner.Context?.Definition != null ? idrv.Runner.Context.Definition.Label + (step != null ? "  –  " + step.DisplayName : "") : null;
                return;
            }

            if (Character.Driver is ActivityDriver ad)
            {
                var r = ad.Runner;
                if (r != null && r.Activity != null)
                    Prompt = r.Phase == RunnerPhase.Approach ? $"Geht zu: {r.Activity.Label}" :
                             $"{r.Activity.Label}  –  [{KeyName(PMWInput.Interact)}] oder Bewegen beendet";
                return;
            }

            if (PMWInput.Pressed(PMWInput.SwitchNext)) { SwitchCharacter(+1); return; }
            if (PMWInput.Pressed(PMWInput.SwitchPrev)) { SwitchCharacter(-1); return; }

            if (Vehicle != null)
            {
                Prompt = $"[{KeyName(PMWInput.Interact)}] Aussteigen";
                if (PMWInput.Pressed(PMWInput.Interact)) ExitVehicle();
                return;
            }

            FindFocus();
            if (_focus != null) Prompt = $"[{KeyName(PMWInput.Interact)}] {_focusLabel}";
            if (PMWInput.Pressed(PMWInput.Interact) && _focus != null) OpenMenu();

            if (Services.TryGet<WorldRoot>(out var world) && Character.transform.position.y < world.KillHeight)
            {
                var p = world.PlayerSpawnPose;
                Character.Motor?.Teleport(p.position, p.rotation);
                Notify.Show("Zurück zum Startpunkt.");
            }
        }

        public static string KeyName(InputAction a)
        {
            if (a == null) return "?";
            foreach (int i in PMWInput.KeyboardBindingIndices(a)) return PMWInput.BindingLabel(a, i);
            return a.GetBindingDisplayString();
        }

        // ---- Focus (what the player looks at) -------------------------------------------------

        void FindFocus()
        {
            _focus = null;
            _focusLabel = null;
            var cam = Camera.main;
            Vector3 me = Character.transform.position;

            if (cam != null)
            {
                float camDist = Vector3.Distance(cam.transform.position, me);
                var hits = Physics.RaycastAll(cam.transform.position, cam.transform.forward, camDist + LookRange, ~0, QueryTriggerInteraction.Collide);
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var h in hits)
                {
                    if (h.transform.IsChildOf(Character.transform)) continue;
                    var c = Candidate(h.collider);
                    if (c != null && InReach(c)) { SetFocus(c); return; }
                    if (!h.collider.isTrigger) break; // first solid thing blocks the view
                }
            }

            // Fallback: the closest candidate in front of the character.
            float best = float.MaxValue;
            Component bestC = null;
            foreach (var col in Physics.OverlapSphere(me + Vector3.up, InteractRange, ~0, QueryTriggerInteraction.Collide))
            {
                if (col.transform.IsChildOf(Character.transform)) continue;
                var c = Candidate(col);
                if (c == null) continue;
                Vector3 to = c.transform.position - me; to.y = 0f;
                if (to.sqrMagnitude > 0.25f && Vector3.Dot(Character.transform.forward, to.normalized) < 0.2f) continue;
                if (to.sqrMagnitude < best) { best = to.sqrMagnitude; bestC = c; }
            }
            foreach (var e in WorldRoot.FindAll<BuildingEntrance>())
            {
                Vector3 to = e.transform.position - me; to.y = 0f;
                if (to.magnitude <= e.Range && to.sqrMagnitude < best) { best = to.sqrMagnitude; bestC = e; }
            }
            foreach (var x in WorldRoot.FindAll<InteriorExit>())
            {
                Vector3 to = x.transform.position - me; to.y = 0f;
                if (to.magnitude <= x.Range && to.sqrMagnitude < best) { best = to.sqrMagnitude; bestC = x; }
            }
            foreach (var so in SmartObject.All)
            {
                if (so == null) continue;
                Vector3 to = so.transform.position - me; to.y = 0f;
                if (to.magnitude > Mathf.Min(InteractRange, so.InteractionRange)) continue;
                if (to.sqrMagnitude > 0.25f && Vector3.Dot(Character.transform.forward, to.normalized) < 0.2f) continue;
                if (to.sqrMagnitude < best) { best = to.sqrMagnitude; bestC = so; }
            }
            if (bestC != null) SetFocus(bestC);
        }

        Component Candidate(Collider col)
        {
            var so = col.GetComponentInParent<SmartObject>();
            if (so != null && (so.Activities.Count > 0 || so.Interactions.Count > 0)) return so;
            var entrance = col.GetComponentInParent<BuildingEntrance>();
            if (entrance != null) return entrance;
            var exit = col.GetComponentInParent<InteriorExit>();
            if (exit != null) return exit;
            var it = col.GetComponentInParent<Interactable>();
            if (it != null) return it;
            var actor = col.GetComponentInParent<Actor>();
            if (actor != null && actor != Character)
            {
                if (actor.Vehicle != null && actor.Vehicle.Occupant == null) return actor;
                if (actor.IsLiving && actor.CurrentVehicle == null) return actor;
            }
            return null;
        }

        bool InReach(Component c)
        {
            Vector3 me = Character.transform.position;
            float range = InteractRange;
            if (c is SmartObject so) range = Mathf.Max(range, so.InteractionRange);
            if (c is Interactable it) range = Mathf.Max(range, it.Radius);
            var col = c.GetComponentInChildren<Collider>();
            Vector3 closest = col != null ? col.ClosestPoint(me) : c.transform.position;
            return Vector3.Distance(me, closest) <= range;
        }

        void SetFocus(Component c)
        {
            _focus = c;
            switch (c)
            {
                case SmartObject so: _focusLabel = so.Label; break;
                case BuildingEntrance be: _focusLabel = be.MenuLabel; break;
                case InteriorExit ie: _focusLabel = ie.Label; break;
                case Interactable it: _focusLabel = it.Prompt; break;
                case Actor a: _focusLabel = a.Vehicle != null ? "Fahrzeug: " + a.Label : a.Label; break;
            }
        }

        // ---- Menu -----------------------------------------------------------------------------

        public void OpenMenu()
        {
            MenuOptions.Clear();
            MenuTitle = _focusLabel;
            switch (_focus)
            {
                case BuildingEntrance be:
                    MenuOptions.Add(new InteractionOption { Label = be.MenuLabel, Enabled = be.Interior != null, Hint = be.Interior == null ? "kein Innenraum zugewiesen" : "", Execute = () => EnterBuilding(be) });
                    break;
                case InteriorExit ie:
                    MenuOptions.Add(new InteractionOption { Label = ie.Label, Enabled = true, Execute = ExitBuilding });
                    break;
                case SmartObject so:
                    foreach (var inter in so.Interactions)
                    {
                        if (inter == null || !inter.AllowPlayer) continue;
                        var def = inter;
                        var ctx = new InteractionContext { Actor = Character, Target = so.gameObject, Smart = so, Definition = def, IsPlayer = true };
                        bool can = def.CanStart(ctx, out var why);
                        if (!can && !def.ShowWhenUnavailable) continue;
                        MenuOptions.Add(new InteractionOption { Label = def.Label, Enabled = can, Hint = can ? def.Description : why, Execute = () => StartInteraction(def, so.gameObject) });
                    }
                    foreach (var a in so.Activities)
                    {
                        if (a == null || !a.AllowPlayer) continue;
                        var act = a;
                        bool free = so.FreeSlotCount(a) > 0 || so.IsUsedBy(Character);
                        MenuOptions.Add(new InteractionOption
                        {
                            Label = a.Label, Enabled = free, Hint = free ? EffectHint(a) : "belegt",
                            Execute = () => StartActivity(act, so)
                        });
                    }
                    break;
                case Interactable it:
                    MenuOptions.Add(new InteractionOption { Label = it.Prompt, Enabled = true, Execute = () => it.Interact(Character) });
                    break;
                case Actor actor when actor.Vehicle != null:
                {
                    var vs = actor.GetComponent<ObjectState>();
                    bool locked = vs != null && vs.Is(VehicleController.LockedKey, "ja");
                    MenuOptions.Add(new InteractionOption { Label = "Einsteigen", Enabled = actor.Vehicle.Occupant == null && !locked, Hint = locked ? "verriegelt" : "", Execute = () => EnterVehicle(actor.Vehicle) });
                    if (vs != null)
                        MenuOptions.Add(new InteractionOption
                        {
                            Label = locked ? "Aufschließen" : "Abschließen", Enabled = true,
                            Execute = () => { vs.Set(VehicleController.LockedKey, locked ? "nein" : "ja"); Notify.Show(actor.Label + (locked ? " aufgeschlossen." : " abgeschlossen."), 2f); }
                        });
                    break;
                }
                case Actor animal when animal.Kind == ActorKind.Animal:
                {
                    var pet = Services.TryGet<LifeSystem>(out var lsys) ? lsys.PetInteraction : null;
                    if (pet != null) MenuOptions.Add(new InteractionOption { Label = pet.Label, Enabled = true, Execute = () => StartInteraction(pet, animal.gameObject) });
                    break;
                }
                case Actor person:
                    var life = Services.TryGet<LifeSystem>(out var ls) ? ls : null;
                    var talk = life != null ? life.FindConversationActivity() : null;
                    if (talk != null)
                        MenuOptions.Add(new InteractionOption { Label = "Ansprechen", Enabled = person.Driver is LifeAIDriver, Hint = EffectHint(talk), Execute = () => Talk(person, talk) });
                    if (SwitchFilter == null || SwitchFilter(person))
                        MenuOptions.Add(new InteractionOption { Label = "Diese Figur steuern", Enabled = true, Execute = () => TakeControl(person) });
                    break;
            }
            if (MenuOptions.Count == 0) return;
            MenuOpen = true;
            _menuPos = Character.transform.position;
            PlayerCharacterDriver.Suspended = true;
            PMWInput.SetCursorLocked(false);
        }

        public void CloseMenu()
        {
            if (!MenuOpen) return;
            MenuOpen = false;
            MenuClosedFrame = Time.frameCount;
            PlayerCharacterDriver.Suspended = false;
            if (Active) PMWInput.SetCursorLocked(true);
        }

        public void Choose(int index)
        {
            if (index < 0 || index >= MenuOptions.Count || !MenuOptions[index].Enabled) return;
            var option = MenuOptions[index];
            CloseMenu();
            option.Execute?.Invoke();
        }

        void UpdateMenu()
        {
            if (PMWInput.Pressed(PMWInput.Interact) || PMWInput.Pressed(PMWInput.Pause)) { CloseMenu(); return; }
            var kb = Keyboard.current;
            if (kb != null)
                for (int i = 0; i < DigitKeys.Length && i < MenuOptions.Count; i++)
                    if (kb[DigitKeys[i]].wasPressedThisFrame) { Choose(i); return; }
            if ((Character.transform.position - _menuPos).sqrMagnitude > 4f) CloseMenu();
        }

        static string EffectHint(ActivityDefinition a)
        {
            if (a.Effects.Count == 0) return "";
            var parts = new List<string>();
            var settings = Services.TryGet<LifeSystem>(out var ls) ? ls.Settings : null;
            foreach (var e in a.Effects)
            {
                var n = settings != null ? settings.FindNeed(e.NeedId) : null;
                parts.Add((n != null ? n.Label : e.NeedId) + (e.Amount >= 0 ? " +" : " ") + Mathf.RoundToInt(e.Amount));
            }
            return string.Join(", ", parts);
        }

        // ---- Actions --------------------------------------------------------------------------

        void StartActivity(ActivityDefinition a, SmartObject so)
        {
            var actor = Character;
            ActivityDriver driver = null;
            driver = new ActivityDriver(a, so, ok =>
            {
                if (Character == actor && actor.Driver == (IActorDriver)driver) actor.SetDriver(_charDriver);
            });
            actor.SetDriver(driver);
        }

        public void StartInteraction(InteractionDefinition def, GameObject target)
        {
            var actor = Character;
            InteractionDriver driver = null;
            driver = new InteractionDriver(def, target, ok =>
            {
                if (Character == actor && actor.Driver == (IActorDriver)driver) actor.SetDriver(_charDriver);
            });
            actor.SetDriver(driver);
        }

        void EnterBuilding(BuildingEntrance be)
        {
            if (!Services.TryGet<InteriorService>(out var interiors) || be.Interior == null) return;
            var pose = interiors.Enter(Character.Id, be);
            Character.Motor?.Teleport(pose.position, pose.rotation);
            if (_cam != null) _cam.SnapBehindTarget();
            Notify.Show(be.Interior.Label, 2f);
        }

        void ExitBuilding()
        {
            if (!Services.TryGet<InteriorService>(out var interiors)) return;
            var fallback = Services.TryGet<WorldRoot>(out var w) ? w.PlayerSpawnPose : new Pose(Vector3.zero, Quaternion.identity);
            var pose = interiors.Exit(Character.Id, fallback);
            Character.Motor?.Teleport(pose.position, pose.rotation);
            if (_cam != null) _cam.SnapBehindTarget();
        }

        void Talk(Actor person, ActivityDefinition talk)
        {
            if (!Services.TryGet<LifeSystem>(out var life)) return;
            var c = life.TryStartConversation(Character, person, talk, true);
            if (c == null) { Notify.Show(person.Label + " hat gerade keine Zeit."); return; }
            var actor = Character;
            ActivityDriver driver = null;
            driver = new ActivityDriver(c, ok =>
            {
                if (Character == actor && actor.Driver == (IActorDriver)driver) actor.SetDriver(_charDriver);
            });
            actor.SetDriver(driver);
        }

        public void EnterVehicle(VehicleController v)
        {
            if (v == null || Character == null) return;
            Character.SetDriver(null);
            if (!v.Enter(Character)) { Character.SetDriver(_charDriver); return; }
            var vActor = v.GetComponent<Actor>();
            vActor.SetDriver(_vehDriver);
            if (_cam != null) { _cam.Target = vActor; _cam.SnapBehindTarget(); }
            EventBus.Publish(new ActorActionEvent { ActorId = Character.Id, Action = ActorActions.EnterVehicle, Payload = vActor.Id });
        }

        public void ExitVehicle()
        {
            var vActor = Vehicle;
            if (vActor == null) return;
            vActor.SetDriver(null);
            vActor.Vehicle.Exit();
            Character.SetDriver(_charDriver);
            if (_cam != null) { _cam.Target = Character; _cam.SnapBehindTarget(); }
            EventBus.Publish(new ActorActionEvent { ActorId = Character.Id, Action = ActorActions.ExitVehicle, Payload = vActor.Id });
        }
    }
}
