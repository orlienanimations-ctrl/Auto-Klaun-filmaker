using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Gameplay
{
    /// <summary>Spawns AI extras (NPCs) on the NavMesh around a point.</summary>
    public static class ExtrasSpawner
    {
        public static List<Actor> Spawn(IList<CharacterDefinition> pool, int count, Vector3 center, float radius)
        {
            var list = new List<Actor>();
            if (pool == null || pool.Count == 0 || count <= 0) return list;
            for (int i = 0; i < count; i++)
            {
                if (!PMW.World.NavArea.RandomPoint(center, radius, out var p))
                {
                    PMWLog.Warn("Keine NavMesh gefunden – Statisten benötigen eine gebackene Nav Area.");
                    break;
                }
                var def = pool[UnityEngine.Random.Range(0, pool.Count)];
                if (def == null) continue;
                var a = ActorFactory.SpawnCharacter(def, "extra", p, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
                if (a == null) continue;
                a.DisplayName = "Statist " + (i + 1);
                a.SetDriver(new AIWanderDriver(p, radius * 0.5f));
                list.Add(a);
            }
            return list;
        }
    }
}
