using System.Collections.Generic;
using PMW.Actors;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// The default content of the life simulation (needs, activities, daily routine, object rules).
    /// Used at runtime when no LifeSettings asset exists, and by the Setup Wizard to write editable assets.
    /// </summary>
    public static class LifeDefaults
    {
        public sealed class Content
        {
            public LifeSettings Settings;
            public readonly List<NeedDefinition> Needs = new List<NeedDefinition>();
            public readonly List<ActivityDefinition> Activities = new List<ActivityDefinition>();
            public DailyRoutine Routine;
            public SmartObjectRules Rules;
        }

        public static Content Create()
        {
            var c = new Content();
            NeedDefinition Need(string id, string name, float decay, Color col, float weight = 1f, float critical = 20f)
            {
                var n = ScriptableObject.CreateInstance<NeedDefinition>();
                n.name = "Need_" + id;
                n.Id = id; n.DisplayName = name; n.DecayPerHour = decay; n.Color = col; n.Weight = weight; n.CriticalBelow = critical;
                c.Needs.Add(n);
                return n;
            }
            Need("hunger", "Hunger", 6f, new Color(0.95f, 0.6f, 0.2f), 1.2f);
            Need("thirst", "Durst", 9f, new Color(0.3f, 0.7f, 1f), 1.2f);
            Need("energy", "Energie", 5f, new Color(0.6f, 0.5f, 1f), 1.1f, 15f);
            Need("hygiene", "Hygiene", 4f, new Color(0.4f, 0.9f, 0.9f), 0.8f, 15f);
            Need("social", "Sozial", 6f, new Color(1f, 0.5f, 0.7f), 0.9f, 15f);
            Need("fun", "Freizeit", 7f, new Color(0.5f, 0.9f, 0.4f), 0.9f, 15f);

            ActivityDefinition Act(string id, string label, ActivityKind kind, ActivityAnim anim, float min, float max,
                                   string tags, params (string need, float amount)[] fx)
            {
                var a = ScriptableObject.CreateInstance<ActivityDefinition>();
                a.name = "Activity_" + id;
                a.Id = id; a.MenuLabel = label; a.Kind = kind; a.Animation = anim; a.Duration = new Vector2(min, max);
                a.Tags = new List<string>(tags.Split(','));
                foreach (var e in fx) a.Effects.Add(new NeedEffect { NeedId = e.need, Amount = e.amount });
                c.Activities.Add(a);
                return a;
            }

            var sit = Act("sit", "Hinsetzen", ActivityKind.AtObject, ActivityAnim.Sit, 10f, 20f, "rest", ("energy", 8f), ("fun", 5f));
            sit.PlayerUntilCancelled = true;
            var relax = Act("relax", "Entspannen", ActivityKind.AtObject, ActivityAnim.Relax, 15f, 25f, "rest,fun", ("energy", 20f), ("fun", 12f));
            relax.PlayerUntilCancelled = true;
            var sleep = Act("sleep", "Schlafen", ActivityKind.AtObject, ActivityAnim.Lie, 40f, 60f, "sleep,rest", ("energy", 100f));
            sleep.PlayerUntilCancelled = true;
            var snack = Act("snack", "Snack essen", ActivityKind.AtObject, ActivityAnim.Eat, 6f, 9f, "food", ("hunger", 35f));
            snack.AlignToSlot = false;
            var cook = Act("cook", "Kochen & essen", ActivityKind.AtObject, ActivityAnim.Use, 14f, 20f, "food,kitchen", ("hunger", 80f), ("fun", 5f));
            cook.AlignToSlot = false;
            var drink = Act("drink", "Trinken", ActivityKind.AtObject, ActivityAnim.Drink, 4f, 6f, "drink", ("thirst", 60f));
            drink.AlignToSlot = false;
            var shower = Act("shower", "Duschen", ActivityKind.AtObject, ActivityAnim.Wash, 12f, 16f, "hygiene", ("hygiene", 90f));
            var wash = Act("wash", "Hände waschen", ActivityKind.AtObject, ActivityAnim.Wash, 4f, 6f, "hygiene", ("hygiene", 25f));
            wash.AlignToSlot = false;
            var tv = Act("watch_tv", "Fernsehen", ActivityKind.AtObject, ActivityAnim.Relax, 20f, 30f, "fun,rest", ("fun", 45f), ("energy", 5f));
            tv.AlignToSlot = false;
            tv.PlayerUntilCancelled = true;
            var door = Act("door", "Tür öffnen/schließen", ActivityKind.AtObject, ActivityAnim.Use, 0.8f, 0.8f, "door");
            door.AlignToSlot = false;
            door.AllowNPC = false;
            Act("talk", "Unterhalten", ActivityKind.Conversation, ActivityAnim.Talk, 6f, 12f, "social", ("social", 45f), ("fun", 10f));
            var stroll = Act("stroll", "Spazieren gehen", ActivityKind.Stroll, ActivityAnim.None, 2f, 4f, "fun,outside", ("fun", 12f), ("social", 3f));
            stroll.AllowPlayer = false;
            stroll.AllowAnimals = true;

            // Animals
            var feed = Act("animal_eat", "Fressen", ActivityKind.AtObject, ActivityAnim.Eat, 6f, 10f, "food,animal", ("hunger", 60f), ("thirst", 40f));
            feed.AlignToSlot = false; feed.AllowAnimals = true; feed.AnimalsOnly = true; feed.AllowPlayer = false;
            var animalRest = Act("animal_rest", "Dösen", ActivityKind.InPlace, ActivityAnim.Lie, 15f, 30f, "sleep,rest,animal", ("energy", 60f));
            animalRest.AllowAnimals = true; animalRest.AnimalsOnly = true; animalRest.AllowPlayer = false;

            c.Routine = ScriptableObject.CreateInstance<DailyRoutine>();
            c.Routine.name = "Routine_Standard";
            void Block(string label, float from, float to, string tags, float bonus, bool home = false) =>
                c.Routine.Blocks.Add(new RoutineBlock { Label = label, FromHour = from, ToHour = to, PreferredTags = new List<string>(tags.Split(',')), Bonus = bonus, StayNearHome = home });
            Block("Nachtruhe", 23f, 7f, "sleep", 0.8f, true);
            Block("Frühstück", 7f, 9f, "food,drink,hygiene", 0.35f, true);
            Block("Vormittag", 9f, 12f, "fun,social,outside", 0.2f);
            Block("Mittagessen", 12f, 14f, "food,drink", 0.35f);
            Block("Nachmittag", 14f, 18f, "fun,social,outside", 0.2f);
            Block("Abendessen", 18f, 20f, "food,drink", 0.35f);
            Block("Feierabend", 20f, 23f, "fun,rest,social", 0.3f);

            c.Rules = ScriptableObject.CreateInstance<SmartObjectRules>();
            c.Rules.name = "SmartObjectRules";
            void Rule(string name, string keys, SlotLayout layout, float front, params ActivityDefinition[] acts) =>
                c.Rules.Rules.Add(new SmartObjectRule
                {
                    Name = name, Keywords = new List<string>(keys.Split(',')), Layout = layout, FrontDistance = front,
                    Activities = new List<ActivityDefinition>(acts), Exclude = new List<string> { "lod1", "lod2", "lod3", "broken", "_destroyed" }
                });
            Rule("Bett", "bed,bett,mattress", SlotLayout.Bed, 0.5f, sleep, relax);
            Rule("Sofa / Bank", "sofa,couch,bench", SlotLayout.Bench, 0.5f, sit, relax);
            Rule("Stuhl / Sessel", "chair,stool,armchair,stuhl,sessel", SlotLayout.Seat, 0.6f, sit, relax);
            Rule("Kühlschrank", "fridge,refrigerator,kuehlschrank,kühlschrank", SlotLayout.Front, 0.5f, snack, drink);
            Rule("Herd / Küche", "stove,oven,cooker,herd,kitchen_counter", SlotLayout.Front, 0.5f, cook);
            Rule("Automat", "vending,vendor,automat", SlotLayout.Front, 0.5f, snack, drink);
            Rule("Waschbecken", "sink,basin,waschbecken", SlotLayout.Front, 0.45f, wash, drink);
            Rule("Dusche / Bad", "shower,dusche,bathtub", SlotLayout.Front, 0.3f, shower);
            Rule("Fernseher", "tv,television,fernseher", SlotLayout.Front, 2.2f, tv);
            Rule("Futternapf", "bowl,napf,trough,futter,feeder", SlotLayout.Front, 0.4f, feed);
            Rule("Tür", "door,tuer,tür", SlotLayout.Front, 0.6f, door);
            // Doors only work when they are separate objects with their pivot on the hinge – off by default.
            c.Rules.Rules[c.Rules.Rules.Count - 1].Enabled = false;

            c.Settings = ScriptableObject.CreateInstance<LifeSettings>();
            c.Settings.name = "LifeSettings";
            c.Settings.Needs.AddRange(c.Needs);
            c.Settings.Activities.AddRange(c.Activities);
            c.Settings.DefaultRoutine = c.Routine;
            c.Settings.Rules = c.Rules;
            return c;
        }
    }
}
