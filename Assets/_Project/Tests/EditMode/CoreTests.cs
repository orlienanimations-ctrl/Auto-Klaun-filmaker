using System.Collections.Generic;
using NUnit.Framework;
using PMW.Core;

namespace PMW.Tests
{
    public class CoreTests
    {
        struct Ping { public int Value; }

        [SetUp] public void SetUp() { EventBus.Clear(); Services.Clear(); }
        [TearDown] public void TearDown() { EventBus.Clear(); Services.Clear(); }

        [Test]
        public void EventBus_DeliversToSubscribers_AndStopsAfterDispose()
        {
            var got = new List<int>();
            var sub = EventBus.Subscribe<Ping>(p => got.Add(p.Value));
            EventBus.Publish(new Ping { Value = 1 });
            sub.Dispose();
            EventBus.Publish(new Ping { Value = 2 });
            CollectionAssert.AreEqual(new[] { 1 }, got);
            Assert.AreEqual(0, EventBus.HandlerCount<Ping>());
        }

        [Test]
        public void EventBus_HandlerMayUnsubscribeDuringPublish()
        {
            int calls = 0;
            System.IDisposable sub = null;
            sub = EventBus.Subscribe<Ping>(p => { calls++; sub.Dispose(); });
            EventBus.Subscribe<Ping>(p => calls++);
            EventBus.Publish(new Ping());
            EventBus.Publish(new Ping());
            Assert.AreEqual(3, calls);
        }

        [Test]
        public void Services_RegisterGetUnregister()
        {
            var list = new List<string>();
            Services.Register(list);
            Assert.AreSame(list, Services.Get<List<string>>());
            Services.Unregister(list);
            Assert.IsFalse(Services.TryGet<List<string>>(out _));
        }

        [Test]
        public void PMWId_SanitizeRemovesInvalidChars()
        {
            Assert.AreEqual("Mein_Film_2", PMWId.Sanitize("Mein Film/2"));
            Assert.AreEqual("unnamed", PMWId.Sanitize("  "));
            Assert.AreNotEqual(PMWId.New("x"), PMWId.New("x"));
        }
    }
}
