using System.Collections;
using NUnit.Framework;
using PMW.Actors;
using PMW.App;
using PMW.Core;
using PMW.Recording;
using PMW.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace PMW.Tests
{
    /// <summary>Runs in an empty test scene: builds a minimal world and exercises game ↔ film integration.</summary>
    public class IntegrationTests
    {
        GameObject _ground, _world;

        [SetUp]
        public void SetUp()
        {
            _ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _ground.transform.localScale = new Vector3(20f, 1f, 20f);
            _world = new GameObject("World");
            _world.AddComponent<WorldRoot>();
            var sp = new GameObject("Spawn").AddComponent<SpawnPoint>();
            sp.transform.position = new Vector3(0f, 0.1f, 0f);
            sp.transform.SetParent(_world.transform);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var a in new System.Collections.Generic.List<Actor>(ActorRegistry.All)) if (a != null) Object.Destroy(a.gameObject);
            Object.Destroy(_ground);
            Object.Destroy(_world);
            var app = WorldRoot.FindFirst<AppController>();
            if (app != null) Object.Destroy(app.gameObject);
        }

        sealed class ScriptedDriver : IActorDriver
        {
            Actor _a;
            public string Name => "Test";
            public void Attach(Actor a) => _a = a;
            public void Detach() => _a = null;
            public void Tick(float dt) => _a.Motor.SetMoveInput(Vector3.forward, true);
        }

        [UnityTest]
        public IEnumerator Record_Then_Playback_ReproducesPositions()
        {
            var def = ScriptableObject.CreateInstance<CharacterDefinition>();
            def.Id = "test_char";
            var actor = ActorFactory.SpawnCharacter(def, "tester", new Vector3(0f, 0.1f, 0f), Quaternion.identity);
            actor.SetDriver(new ScriptedDriver());
            var recGo = new GameObject("Recorder");
            var rec = recGo.AddComponent<TakeRecorder>();
            yield return null;

            rec.StartRecording("t", a => a == actor);
            yield return new WaitForSeconds(1f);
            var take = rec.StopRecording();
            Assert.IsNotNull(take);
            var track = take.FindTrack(actor.Id);
            Assert.Greater(track.Frames.Count, 15);
            Vector3 endLive = actor.transform.position;
            Assert.Greater(endLive.z, 1f, "Character should have moved forward.");

            actor.SetDriver(PlaybackDriver.Instance);
            ActorPoser.Apply(actor, track.Sample(0f));
            Assert.Less(Vector3.Distance(actor.transform.position, track.Frames[0].Position), 0.01f);
            ActorPoser.Apply(actor, track.Sample(take.Duration));
            Assert.Less(Vector3.Distance(actor.transform.position, track.Frames[track.Frames.Count - 1].Position), 0.01f);

            Object.Destroy(recGo);
            Object.Destroy(def);
        }

        [UnityTest]
        public IEnumerator App_Boots_And_SwitchesModes()
        {
            LogAssert.ignoreFailingMessages = true; // project may lack content in CI; we test the flow
            var app = new GameObject("[PMW]").AddComponent<AppController>();
            yield return null;
            Assert.AreEqual(AppMode.MainMenu, app.Mode);

            app.NewProduction("__pmw_selftest");
            yield return null;
            Assert.AreEqual(AppMode.Play, app.Mode);
            Assert.IsTrue(app.HasProduction);

            app.EnterDirector();
            yield return null;
            Assert.AreEqual(AppMode.Director, app.Mode);

            app.EnterPlay();
            yield return null;
            Assert.AreEqual(AppMode.Play, app.Mode);

            app.EnterMainMenu();
            app.DeleteProduction(app.Production.Name);
            LogAssert.ignoreFailingMessages = false;
        }
    }
}
