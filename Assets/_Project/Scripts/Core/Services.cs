using System;
using System.Collections.Generic;
using UnityEngine;

namespace PMW.Core
{
    /// <summary>
    /// Minimal service registry. Modules register their services by interface or concrete type;
    /// other modules resolve them without knowing the implementing assembly.
    /// </summary>
    public static class Services
    {
        static readonly Dictionary<Type, object> s_Services = new Dictionary<Type, object>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Services.Clear();

        public static void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            s_Services[typeof(T)] = service;
        }

        public static void Unregister<T>(T service) where T : class
        {
            if (s_Services.TryGetValue(typeof(T), out var current) && ReferenceEquals(current, service))
                s_Services.Remove(typeof(T));
        }

        public static T Get<T>() where T : class
        {
            if (TryGet<T>(out var s)) return s;
            throw new InvalidOperationException($"[PMW] Service '{typeof(T).Name}' is not registered.");
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (s_Services.TryGetValue(typeof(T), out var o) && o is T t)
            {
                // Destroyed Unity objects compare equal to null.
                if (t is UnityEngine.Object uo && uo == null) { service = null; return false; }
                service = t;
                return true;
            }
            service = null;
            return false;
        }

        public static void Clear() => s_Services.Clear();
    }
}
