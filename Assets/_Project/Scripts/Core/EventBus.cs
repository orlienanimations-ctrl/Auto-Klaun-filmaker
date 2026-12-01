using System;
using System.Collections.Generic;
using UnityEngine;

namespace PMW.Core
{
    /// <summary>
    /// Typed, struct-based global event bus. The only way Gameplay, Film and App talk to each other
    /// without direct assembly references.
    /// </summary>
    public static class EventBus
    {
        static readonly Dictionary<Type, List<Delegate>> s_Handlers = new Dictionary<Type, List<Delegate>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Handlers.Clear();

        public static IDisposable Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!s_Handlers.TryGetValue(typeof(T), out var list))
                s_Handlers[typeof(T)] = list = new List<Delegate>();
            list.Add(handler);
            return new Subscription(() => list.Remove(handler));
        }

        public static void Publish<T>(T evt) where T : struct
        {
            if (!s_Handlers.TryGetValue(typeof(T), out var list) || list.Count == 0) return;
            // Copy so handlers may unsubscribe while being invoked.
            var snapshot = list.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                try { ((Action<T>)snapshot[i]).Invoke(evt); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        public static int HandlerCount<T>() where T : struct =>
            s_Handlers.TryGetValue(typeof(T), out var l) ? l.Count : 0;

        public static void Clear() => s_Handlers.Clear();

        sealed class Subscription : IDisposable
        {
            Action _dispose;
            public Subscription(Action dispose) { _dispose = dispose; }
            public void Dispose() { _dispose?.Invoke(); _dispose = null; }
        }
    }

    /// <summary>Collects subscriptions so a component can dispose them all in OnDisable/OnDestroy.</summary>
    public sealed class SubscriptionBag : IDisposable
    {
        readonly List<IDisposable> _items = new List<IDisposable>();
        public void Add(IDisposable d) { if (d != null) _items.Add(d); }
        public void Dispose()
        {
            for (int i = 0; i < _items.Count; i++) _items[i].Dispose();
            _items.Clear();
        }
    }
}
