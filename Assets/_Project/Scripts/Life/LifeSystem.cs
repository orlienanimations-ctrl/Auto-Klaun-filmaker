using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.World;
using UnityEngine;
using UnityEngine.AI;

namespace PMW.Life
{
    /// <summary>
    /// Runtime service of the life simulation. Created by the App; you never add it by hand.
    /// - gives every character a CharacterLife (needs),
    /// - lets needs decay while the game mode runs (paused in Director/Export),
    /// - turns map objects and placed props into Smart Objects via the rules (runtime only, scene file unchanged),
    /// - collects activity options for NPC brains and arranges conversations.
    /// </summary>
    public sealed class LifeSystem : MonoBehaviour
    {
        public LifeSettings Settings { get; private set; }
        /// <summary>True in game mode. False = needs frozen, NPC brains idle.</summary>
        public bool Running { get; set; }
        public int AutoTaggedCount { get; private set; }
        /// <summary>Built-in "Streicheln" interaction for animals.</summary>
        public InteractionDefinition PetInteraction { get; private set; }

        readonly List<CharacterLife> _lives = new List<CharacterLife>();
        readonly List<Actor> _candidates = new List<Actor>();

        public static LifeSystem Instance { get; private set; }

        public void Init(LifeSettings settings)
        {
            Instance = this;
            Services.Register(this);
            Settings = settings != null ? settings : LifeDefaults.Create().Settings;
            PetInteraction = InteractionTemplates.CreatePetAnimal();
            ActorRegistry.Added += OnActorAdded;
            foreach (var a in ActorRegistry.All) OnActorAdded(a);
        }

        void OnDestroy()
        {
            ActorRegistry.Added -= OnActorAdded;
            Services.Unregister(this);
            if (Instance == this) Instance = null;
        }

        void OnActorAdded(Actor a)
        {
            if (a == null || !a.IsLiving || Settings == null) return;
            var life = a.GetComponent<CharacterLife>();
            if (life == null) life = a.gameObject.AddComponent<CharacterLife>();
            IList<string> only = null;
            if (a.Kind == ActorKind.Animal)
            {
                var def = ActorFactory.Catalog != null ? ActorFactory.Catalog.FindAnimal(a.DefinitionId) : null;
                only = def != null && def.NeedIds.Count > 0 ? def.NeedIds : new List<string> { "hunger", "thirst", "energy" };
            }
            life.Init(Settings, a, only);
            if (!_lives.Contains(life)) _lives.Add(life);
        }

        public CharacterLife LifeOf(Actor a) => a != null ? a.GetComponent<CharacterLife>() : null;

        public float CurrentHour =>
            Services.TryGet<EnvironmentController>(out var env) ? env.Hour : 12f;

        void Update()
        {
            if (!Running || Settings == null) return;
            float gameHours = Time.deltaTime * Settings.HoursPerRealMinute / 60f;
            _lives.RemoveAll(l => l == null);
            foreach (var l in _lives)
            {
                var a = l.Actor;
                if (a == null || !a.isActiveAndEnabled || a.Driver is IPosingDriver) continue;
                if (!Settings.PlayerNeedsDecay && a.Driver is IPlayerControlled) continue;
                l.Decay(gameHours);
            }
        }

        // ---- Smart object auto tagging ----------------------------------------------------

        /// <summary>Applies the Smart Object rules to objects in the loaded scene (runtime only).</summary>
        public int AutoTagScene()
        {
            if (Settings == null || Settings.Rules == null || !Settings.AutoTagSceneObjects) return 0;
            int count = 0;
            foreach (var mf in WorldRoot.FindAll<MeshFilter>())
            {
                if (AutoTaggedCount >= Settings.MaxAutoTagged) break;
                if (TryTag(mf.gameObject)) count++;
            }
            if (count > 0) PMWLog.Info($"Interaktionsobjekte automatisch erkannt: {count}");
            return count;
        }

        public bool TryTag(GameObject go)
        {
            if (go == null || Settings?.Rules == null) return false;
            if (go.GetComponentInParent<Actor>() != null || go.GetComponent<SmartObject>() != null) return false;
            if (go.GetComponentInParent<SmartObject>() != null) return false;
            var rule = Settings.Rules.Find(go.name);
            if (rule == null || rule.Activities.Count == 0) return false;
            SmartObjectBuilder.Apply(go, rule);
            AutoTaggedCount++;
            return true;
        }

        public void TagPlacedProp(PlacedProp p)
        {
            if (p == null || Settings == null || !Settings.AutoTagPlacedProps || Settings.Rules == null) return;
            if (!TryTag(p.gameObject))
                foreach (var mf in p.GetComponentsInChildren<MeshFilter>())
                    if (TryTag(mf.gameObject)) break;
        }

        // ---- Options for the NPC brain ----------------------------------------------------

        public void GatherOptions(Actor actor, CharacterLife life, Dictionary<string, float> blocked, List<UtilityPlanner.Option> result)
        {
            result.Clear();
            if (Settings == null) return;
            float hour = CurrentHour;
            var routine = life.Routine != null ? life.Routine : Settings.DefaultRoutine;
            bool stayHome = routine != null && routine.StayNearHome(hour);
            Vector3 pos = actor.transform.position;
            float maxSqr = Settings.MaxSearchRadius * Settings.MaxSearchRadius;
            bool animal = actor.Kind == ActorKind.Animal;

            foreach (var so in SmartObject.All)
            {
                if (so == null || !so.isActiveAndEnabled) continue;
                if (blocked != null && blocked.ContainsKey(so.Id)) continue;
                Vector3 p = so.transform.position;
                float dSqr = (p - pos).sqrMagnitude;
                if (dSqr > maxSqr) continue;
                if (stayHome && (p - life.Home).sqrMagnitude > Settings.HomeRadius * Settings.HomeRadius * 4f) continue;
                foreach (var a in so.Activities)
                {
                    if (a == null || !a.AvailableAt(hour) || !Allowed(a, animal)) continue;
                    if (so.FreeSlotCount(a) == 0 && !so.IsUsedBy(actor)) continue;
                    result.Add(new UtilityPlanner.Option
                    {
                        Activity = a, Target = so, Distance = Mathf.Sqrt(dSqr),
                        RoutineBonus = routine != null ? routine.BonusFor(a, hour) : 0f
                    });
                }
                if (animal) continue;
                foreach (var i in so.Interactions)
                {
                    if (i == null || !i.AllowNPC || i.Effects.Count == 0) continue;
                    if (so.Slots.Count > 0 && so.FreeSlotCount(null) == 0 && !so.IsUsedBy(actor)) continue;
                    var ctx = new InteractionContext { Actor = actor, Target = so.gameObject, Smart = so, Definition = i };
                    if (!i.CanStart(ctx, out _)) continue;
                    result.Add(new UtilityPlanner.Option
                    {
                        Interaction = i, Target = so, Distance = Mathf.Sqrt(dSqr),
                        RoutineBonus = routine != null ? routine.BonusForTags(i.Tags, hour) : 0f
                    });
                }
            }

            foreach (var a in Settings.Activities)
            {
                if (a == null || !a.AvailableAt(hour) || !Allowed(a, animal)) continue;
                if (animal && a.Kind == ActivityKind.Conversation) continue;
                float bonus = routine != null ? routine.BonusFor(a, hour) : 0f;
                switch (a.Kind)
                {
                    case ActivityKind.Conversation:
                        var partner = FindChatPartner(actor);
                        if (partner != null)
                            result.Add(new UtilityPlanner.Option { Activity = a, Target = partner, Distance = Vector3.Distance(partner.transform.position, pos), RoutineBonus = bonus });
                        break;
                    case ActivityKind.Stroll:
                    case ActivityKind.InPlace:
                        result.Add(new UtilityPlanner.Option { Activity = a, Distance = 0f, RoutineBonus = bonus });
                        break;
                }
            }
        }

        static bool Allowed(ActivityDefinition a, bool animal) => animal ? a.AllowAnimals : a.AllowNPC && !a.AnimalsOnly;

        Actor FindChatPartner(Actor self)
        {
            Actor best = null;
            float bestD = Settings.SocialRadius * Settings.SocialRadius;
            foreach (var a in ActorRegistry.All)
            {
                if (a == null || a == self || a.Kind != ActorKind.Character || a.CurrentVehicle != null) continue;
                if (!(a.Driver is LifeAIDriver d) || !d.CanChat) continue;
                float dd = (a.transform.position - self.transform.position).sqrMagnitude;
                if (dd < bestD) { bestD = dd; best = a; }
            }
            return best;
        }

        /// <summary>Asks <paramref name="partner"/> to talk. With force = true (player initiates) the NPC always agrees.</summary>
        public Conversation TryStartConversation(Actor initiator, Actor partner, ActivityDefinition activity, bool force)
        {
            if (initiator == null || partner == null || activity == null) return null;
            var c = new Conversation
            {
                Initiator = initiator, Partner = partner, Activity = activity,
                Duration = activity.RandomDuration(),
                MeetPoint = (initiator.transform.position + partner.transform.position) * 0.5f
            };
            if (partner.Driver is LifeAIDriver d && d.AcceptConversation(c, force)) return c;
            return null;
        }

        public ActivityDefinition FindStrollActivity()
        {
            if (Settings == null) return null;
            foreach (var a in Settings.Activities) if (a != null && a.Kind == ActivityKind.Stroll && (a.AllowNPC || a.AllowAnimals)) return a;
            return null;
        }

        public ActivityDefinition FindConversationActivity()
        {
            if (Settings == null) return null;
            foreach (var a in Settings.Activities) if (a != null && a.Kind == ActivityKind.Conversation) return a;
            return null;
        }

        /// <summary>A reachable point for a short walk (near home when the routine says so).</summary>
        public Vector3 StrollPoint(Actor actor, CharacterLife life)
        {
            var routine = life != null && life.Routine != null ? life.Routine : Settings.DefaultRoutine;
            bool home = life != null && routine != null && routine.StayNearHome(CurrentHour);
            Vector3 center = home ? life.Home : actor.transform.position;
            float min = Settings.StrollDistance.x, max = home ? Mathf.Min(Settings.HomeRadius, Settings.StrollDistance.y) : Settings.StrollDistance.y;
            for (int i = 0; i < 8; i++)
            {
                var dir = Random.insideUnitCircle.normalized * Random.Range(min, Mathf.Max(min, max));
                var p = center + new Vector3(dir.x, 0f, dir.y);
                if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) return hit.position;
            }
            return actor.transform.position;
        }

        /// <summary>The driver the App gives to autonomous characters.</summary>
        public IActorDriver CreateDriver() => new LifeAIDriver(this);
    }
}
