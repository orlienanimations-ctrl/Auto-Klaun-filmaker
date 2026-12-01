using System.Collections;
using NUnit.Framework;
using PMW.Actors;
using PMW.Life;
using PMW.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace PMW.Tests
{
    /// <summary>Navigation and life simulation in a generated mini world (ground, wall, runtime NavMesh).</summary>
    public class LifeIntegrationTests
    {
        GameObject _world;

        [SetUp]
        public void SetUp()
        {
            _world = new GameObject("TestWorld");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.SetParent(_world.transform);
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.transform.SetParent(_world.transform);
            wall.transform.position = new Vector3(0f, 1f, 0f);
            wall.transform.localScale = new Vector3(8f, 2f, 0.4f);
            Physics.SyncTransforms();
            var area = new GameObject("Nav").AddComponent<NavArea>();
            area.transform.SetParent(_world.transform);
            area.Size = new Vector3(40f, 10f, 40f);
            area.Data = area.Build();
            area.AddData();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var a in new System.Collections.Generic.List<Actor>(ActorRegistry.All)) if (a != null) Object.Destroy(a.gameObject);
            var sys = Object.FindAnyObjectByType<LifeSystem>();
            if (sys != null) Object.Destroy(sys.gameObject);
            Object.Destroy(_world);
        }

        static Actor SpawnTester(Vector3 pos)
        {
            var def = ScriptableObject.CreateInstance<CharacterDefinition>();
            def.Id = "tester";
            return ActorFactory.SpawnCharacter(def, "tester", pos, Quaternion.identity);
        }

        [UnityTest]
        public IEnumerator Navigator_WalksAroundWall_AndArrives()
        {
            var a = SpawnTester(new Vector3(0f, 0.1f, -5f));
            a.SetDriver(IdleDriver.Instance);
            yield return null;
            var nav = a.GetComponent<CharacterNavigator>();
            Assert.IsTrue(nav.SetDestination(new Vector3(0f, 0f, 5f)), nav.FailReason);
            float t = 0f;
            while (nav.State == NavState.Moving && t < 20f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(NavState.Arrived, nav.State, nav.FailReason);
            Assert.Less(Vector3.Distance(a.transform.position, new Vector3(0f, a.transform.position.y, 5f)), 1f);
        }

        [UnityTest]
        public IEnumerator Npc_WithLowThirst_UsesFridge()
        {
            var sys = new GameObject("Life").AddComponent<LifeSystem>();
            sys.Init(null); // built-in defaults
            sys.Running = true;
            var fridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fridge.name = "Test_Fridge";
            fridge.transform.SetParent(_world.transform);
            fridge.transform.position = new Vector3(6f, 0.9f, -6f);
            fridge.transform.localScale = new Vector3(0.8f, 1.8f, 0.7f);
            Assert.IsTrue(sys.TryTag(fridge), "Kühlschrank-Regel sollte greifen.");

            var a = SpawnTester(new Vector3(-6f, 0.1f, -6f));
            yield return null;
            var life = a.GetComponent<CharacterLife>();
            Assert.IsNotNull(life);
            foreach (var n in life.Needs) n.Value = 100f;
            life.Set("thirst", 5f);
            a.SetDriver(sys.CreateDriver());

            float t = 0f;
            while (life.Get("thirst") < 40f && t < 40f) { t += Time.deltaTime; yield return null; }
            Assert.GreaterOrEqual(life.Get("thirst"), 40f, "NPC hat nicht getrunken. Status: " + ((LifeAIDriver)a.Driver).Status);
        }

        [UnityTest]
        public IEnumerator Player_ActivityAtChair_FinishesAndReturnsControl()
        {
            var sys = new GameObject("Life").AddComponent<LifeSystem>();
            sys.Init(null);
            var chair = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chair.name = "Test_Chair";
            chair.transform.SetParent(_world.transform);
            chair.transform.position = new Vector3(5f, 0.45f, -3f);
            chair.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            Assert.IsTrue(sys.TryTag(chair));
            var so = chair.GetComponent<SmartObject>();
            var sit = sys.Settings.FindActivity("sit");

            var a = SpawnTester(new Vector3(-3f, 0.1f, -5f));
            yield return null;
            bool finished = false, ok = false;
            sit.PlayerUntilCancelled = false;
            sit.Duration = new Vector2(1f, 1f);
            a.SetDriver(new ActivityDriver(sit, so, r => { finished = true; ok = r; }));
            float t = 0f;
            while (!finished && t < 25f) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(finished, "Aktivität wurde nicht beendet.");
            Assert.IsTrue(ok, "Aktivität fehlgeschlagen: " + ((ActivityDriver)a.Driver).Runner.FailReason);
            Assert.IsTrue(a.Motor.Simulated, "Figur muss danach wieder steuerbar sein.");
        }
    }
}
