using System.Collections.Generic;
using NUnit.Framework;
using PMW.Core;
using PMW.Life;
using UnityEngine;

namespace PMW.Tests
{
    public class LifeTests
    {
        static ActivityDefinition Act(string id, params (string need, float amount)[] fx)
        {
            var a = ScriptableObject.CreateInstance<ActivityDefinition>();
            a.Id = id;
            foreach (var e in fx) a.Effects.Add(new NeedEffect { NeedId = e.need, Amount = e.amount });
            return a;
        }

        static List<UtilityPlanner.NeedInput> Needs(float hunger, float energy) => new List<UtilityPlanner.NeedInput>
        {
            new UtilityPlanner.NeedInput { Id = "hunger", Value = hunger, Urgency = 1f - hunger / 100f, Weight = 1f },
            new UtilityPlanner.NeedInput { Id = "energy", Value = energy, Urgency = 1f - energy / 100f, Weight = 1f },
        };

        [Test]
        public void Planner_PrefersMostUrgentNeed()
        {
            var eat = Act("eat", ("hunger", 60f));
            var sleep = Act("sleep", ("energy", 100f));
            var options = new List<UtilityPlanner.Option> { new UtilityPlanner.Option { Activity = sleep }, new UtilityPlanner.Option { Activity = eat } };
            int best = UtilityPlanner.Best(options, Needs(10f, 90f), new UtilityPlanner.Params { Randomness = 0f }, null, out _);
            Assert.AreEqual(eat, options[best].Activity);
        }

        [Test]
        public void Planner_UselessGainScoresLow()
        {
            var eat = Act("eat", ("hunger", 60f));
            float full = UtilityPlanner.NeedScore(eat, Needs(99f, 50f));
            float hungry = UtilityPlanner.NeedScore(eat, Needs(20f, 50f));
            Assert.Less(full, 0.01f);
            Assert.Greater(hungry, 0.3f);
        }

        [Test]
        public void Planner_NearerTargetWins()
        {
            var eat = Act("eat", ("hunger", 60f));
            var options = new List<UtilityPlanner.Option>
            {
                new UtilityPlanner.Option { Activity = eat, Distance = 70f },
                new UtilityPlanner.Option { Activity = eat, Distance = 5f },
            };
            int best = UtilityPlanner.Best(options, Needs(30f, 80f), new UtilityPlanner.Params { Randomness = 0f }, null, out _);
            Assert.AreEqual(1, best);
        }

        [Test]
        public void Planner_CommitmentPreventsFlipFlop()
        {
            var a = Act("a", ("hunger", 50f));
            var b = Act("b", ("hunger", 52f));
            var p = new UtilityPlanner.Params { Randomness = 0f, CommitmentBonus = 0.2f };
            var options = new List<UtilityPlanner.Option>
            {
                new UtilityPlanner.Option { Activity = a, IsCurrent = true },
                new UtilityPlanner.Option { Activity = b },
            };
            Assert.AreEqual(0, UtilityPlanner.Best(options, Needs(40f, 80f), p, null, out _));
        }

        [Test]
        public void Routine_BonusAndWrapAroundMidnight()
        {
            var r = ScriptableObject.CreateInstance<DailyRoutine>();
            r.Blocks.Add(new RoutineBlock { FromHour = 23f, ToHour = 7f, PreferredTags = new List<string> { "sleep" }, Bonus = 0.8f, StayNearHome = true });
            var sleep = Act("sleep");
            sleep.Tags.Add("sleep");
            Assert.AreEqual(0.8f, r.BonusFor(sleep, 2f), 1e-4f);
            Assert.AreEqual(0.8f, r.BonusFor(sleep, 23.5f), 1e-4f);
            Assert.AreEqual(0f, r.BonusFor(sleep, 12f), 1e-4f);
            Assert.IsTrue(r.StayNearHome(3f));
            Assert.IsFalse(r.StayNearHome(15f));
        }

        [Test]
        public void Activity_AvailableHoursWrap()
        {
            var a = Act("x");
            a.Hours = new Vector2(0f, 24f);
            Assert.IsTrue(a.AvailableAt(13f));
            a.Hours = new Vector2(22f, 6f);
            Assert.IsTrue(a.AvailableAt(23f));
            Assert.IsTrue(a.AvailableAt(5f));
            Assert.IsFalse(a.AvailableAt(12f));
        }

        [Test]
        public void Rule_MatchesKeywordsAndExcludes()
        {
            var rule = new SmartObjectRule { Keywords = new List<string> { "chair" }, Exclude = new List<string> { "lod1" } };
            Assert.IsTrue(rule.Matches("SM_Prop_Chair_01"));
            Assert.IsFalse(rule.Matches("SM_Prop_Chair_01_LOD1"));
            Assert.IsFalse(rule.Matches("SM_Prop_Table_01"));
            rule.Enabled = false;
            Assert.IsFalse(rule.Matches("SM_Prop_Chair_01"));
        }

        [Test]
        public void Defaults_AreConsistent()
        {
            var c = LifeDefaults.Create();
            Assert.GreaterOrEqual(c.Needs.Count, 6);
            foreach (var a in c.Activities)
                foreach (var e in a.Effects)
                    Assert.IsNotNull(c.Settings.FindNeed(e.NeedId), $"{a.Id} → {e.NeedId}");
            Assert.IsNotNull(c.Rules.Find("SM_Prop_Bed_Double_01"));
            Assert.IsNotNull(c.Rules.Find("SM_Prop_Fridge_01"));
        }

        [Test]
        public void Input_DefaultBindingsHaveNoConflicts()
        {
            PMWInput.EnsureBuilt();
            var problems = new List<string>();
            foreach (var a in PMWInput.All)
                foreach (int i in PMWInput.KeyboardBindingIndices(a.Action))
                    foreach (var c in PMWInput.FindConflicts(a, i))
                        problems.Add($"{a.Label} ↔ {c.Other.Label} ({PMWInput.BindingLabel(a.Action, i)})");
            CollectionAssert.IsEmpty(problems);
        }

        [Test]
        public void Input_ModifierBindingHasOwnSignature()
        {
            PMWInput.EnsureBuilt();
            var save = PMWInput.Save;
            var idx = PMWInput.KeyboardBindingIndices(save);
            Assert.IsNotEmpty(idx);
            StringAssert.Contains("+", PMWInput.Signature(save, idx[0]));
            Assert.IsFalse(PMWInput.CategoriesOverlap(InputCategory.Spieler, InputCategory.Regie));
            Assert.IsTrue(PMWInput.CategoriesOverlap(InputCategory.Spieler, InputCategory.Kamera));
            Assert.IsTrue(PMWInput.CategoriesOverlap(InputCategory.Allgemein, InputCategory.Regie));
        }
    }
}
