using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PMW.Core;
using PMW.Life;
using PMW.Recording;
using PMW.World;
using UnityEngine;

namespace PMW.Tests
{
    /// <summary>v0.5: command console, recorded object states, interaction building blocks and templates.</summary>
    public class InteractionTests
    {
        // ---- Command console -------------------------------------------------------------------

        [Test]
        public void Commands_SplitKeepsQuotedText()
        {
            var parts = PMWCommands.Split("state  set \"Tür Küche\" offen ja");
            CollectionAssert.AreEqual(new[] { "state", "set", "Tür Küche", "offen", "ja" }, parts);
        }

        [Test]
        public void Commands_FloatParsingAcceptsComma()
        {
            var a = new[] { "speed", "2,5", "x" };
            Assert.AreEqual(2.5f, PMWCommands.F(a, 1, 0f), 1e-5f);
            Assert.AreEqual(7f, PMWCommands.F(a, 2, 7f));
            Assert.AreEqual(3f, PMWCommands.F(a, 9, 3f));
        }

        [Test]
        public void Commands_ExecuteRunsRegisteredCommandCaseInsensitive()
        {
            string[] got = null;
            PMWCommands.Register("pmwtestcmd", "pmwtestcmd <a>", "Test", a => { got = a; return "ok:" + a.Length; });
            Assert.AreEqual("ok:2", PMWCommands.Execute("PMWTESTCMD eins \"zwei drei\""));
            Assert.AreEqual("zwei drei", got[1]);
            StringAssert.Contains("pmwtestcmd", PMWCommands.HelpText());
        }

        // ---- Object states in takes ------------------------------------------------------------

        static TakeEvent State(float t, string obj, string kv) => new TakeEvent { Time = t, ActorId = obj, Action = ActorActions.State, Payload = kv };

        [Test]
        public void Take_StatesAtReturnsLatestValuePerKey()
        {
            var take = new Take();
            take.Events.Add(State(0f, "obj:Tuer", "offen=nein"));
            take.Events.Add(State(0f, "obj:Kuehlschrank", "inhalt=Apfel;Milch"));
            take.Events.Add(State(2f, "obj:Tuer", "offen=ja"));
            take.Events.Add(new TakeEvent { Time = 2.5f, ActorId = "a1", Action = "jump" });
            take.Events.Add(State(4f, "obj:Kuehlschrank", "inhalt=Milch"));

            var at1 = take.StatesAt(1f);
            Assert.AreEqual("nein", at1[("obj:Tuer", "offen")]);
            Assert.AreEqual("Apfel;Milch", at1[("obj:Kuehlschrank", "inhalt")]);

            var at3 = take.StatesAt(3f);
            Assert.AreEqual("ja", at3[("obj:Tuer", "offen")]);
            Assert.AreEqual(2, at3.Count);

            Assert.AreEqual("Milch", take.StatesAt(10f)[("obj:Kuehlschrank", "inhalt")]);
        }

        [Test]
        public void Take_StatesAtKeepsEqualsSignInValue()
        {
            var take = new Take();
            take.Events.Add(State(0f, "obj:Zettel", "text=a=b"));
            Assert.AreEqual("a=b", take.StatesAt(0f)[("obj:Zettel", "text")]);
        }

        // ---- Building blocks -------------------------------------------------------------------

        [Test]
        public void Steps_CloneForRunDoesNotShareRuntimeState()
        {
            var w = new WaitStep { Seconds = 2f };
            var c = w.CloneForRun();
            Assert.AreNotSame(w, c);
            Assert.AreEqual(2f, ((WaitStep)c).Seconds);
        }

        [Test]
        public void Steps_EveryStepTypeHasCategoryAndName()
        {
            var types = typeof(InteractionStep).Assembly.GetTypes().Where(t => !t.IsAbstract && typeof(InteractionStep).IsAssignableFrom(t)).ToList();
            Assert.GreaterOrEqual(types.Count, 20);
            var cats = new HashSet<StepCategory>();
            foreach (var t in types)
            {
                var s = (InteractionStep)System.Activator.CreateInstance(t);
                Assert.IsFalse(string.IsNullOrEmpty(s.DisplayName), t.Name);
                cats.Add(s.Category);
            }
            // every category of the editor palette is backed by at least one block
            foreach (StepCategory c in System.Enum.GetValues(typeof(StepCategory))) Assert.IsTrue(cats.Contains(c), c.ToString());
        }

        [Test]
        public void Condition_UnsetAlwaysTrue()
        {
            Assert.IsTrue(new StepCondition().Evaluate(new InteractionContext()));
        }

        // ---- Templates (need Unity runtime: ScriptableObject.CreateInstance) --------------------

        [Test]
        public void Templates_AreCompleteAndUnique()
        {
            var all = InteractionTemplates.CreateAll();
            var ids = all.Select(d => d.Id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
            foreach (var id in new[] { "door_open", "door_close", "door_lock", "door_unlock", "fridge_take", "write_note", "pet_animal" })
                CollectionAssert.Contains(ids, id);
            foreach (var d in all)
            {
                Assert.IsNotEmpty(d.Steps, d.Id);
                Assert.IsFalse(d.Steps.Any(s => s == null), d.Id);
                Assert.IsFalse(string.IsNullOrEmpty(d.MenuLabel), d.Id);
            }
            var note = all.First(d => d.Id == "write_note");
            Assert.IsTrue(note.HasInputSteps);
            Assert.IsTrue(note.Steps.Any(s => s is TextInputStep));
            Assert.IsTrue(note.Steps.Any(s => s is SetStateStep st && st.Child == "Zettel" && st.Key == "text"));
            foreach (var d in all) Object.DestroyImmediate(d);
        }

        // ---- ObjectState (needs Unity runtime: GameObject) ---------------------------------------

        [Test]
        public void ObjectState_ListsAndEvents()
        {
            var go = new GameObject("Kuehlschrank");
            try
            {
                var st = ObjectState.On(go); // EditMode: OnEnable/registration does not run, so no Find() here
                Assert.AreEqual("obj:Kuehlschrank", st.Id);
                var seen = new List<string>();
                st.Changed += (k, v, instant) => seen.Add(k + "=" + v);
                st.Set("inhalt", "Apfel; Milch");
                st.AddToList("inhalt", "Käse");
                CollectionAssert.AreEqual(new[] { "Apfel", "Milch", "Käse" }, st.GetList("inhalt"));
                st.RemoveFromList("inhalt", "Milch");
                CollectionAssert.AreEqual(new[] { "Apfel", "Käse" }, st.GetList("inhalt"));
                st.SetSilently("offen", "ja", true);
                Assert.IsTrue(st.Is("offen", "ja"));
                Assert.GreaterOrEqual(seen.Count, 3);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
