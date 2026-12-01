using UnityEngine;
using UnityEngine.AI;

namespace PMW.Actors
{
    /// <summary>
    /// Fallback NPC behaviour when no life/needs system is available: strolls between reachable NavMesh points
    /// around its home, pauses, and picks a new goal when the way is blocked (via CharacterNavigator).
    /// The needs-based LifeAIDriver (PMW.Life) is the normal NPC driver.
    /// </summary>
    public sealed class AIWanderDriver : IActorDriver
    {
        public string Name => "KI (Spaziergang)";
        public Vector3 Home;
        public float Radius = 25f;
        public float MinWait = 2f, MaxWait = 6f;
        public bool Run;

        Actor _actor;
        CharacterNavigator _nav;
        float _wait;

        public AIWanderDriver(Vector3 home, float radius = 25f)
        {
            Home = home;
            Radius = radius;
        }

        public void Attach(Actor actor)
        {
            _actor = actor;
            _nav = actor.GetComponent<CharacterNavigator>();
            _wait = Random.Range(0f, MaxWait);
        }

        public void Detach()
        {
            if (_nav != null) _nav.Stop();
            _actor = null;
            _nav = null;
        }

        public void Tick(float dt)
        {
            if (_nav == null) return;
            switch (_nav.State)
            {
                case NavState.Moving: return;
                case NavState.Arrived:
                case NavState.Failed:
                    _nav.ClearState();
                    _wait = Random.Range(MinWait, MaxWait);
                    return;
            }
            _wait -= dt;
            if (_wait > 0f) return;
            _wait = Random.Range(MinWait, MaxWait);
            for (int i = 0; i < 6; i++)
            {
                var candidate = Home + Random.insideUnitSphere * Radius;
                if (NavMesh.SamplePosition(candidate, out var hit, 4f, NavMesh.AllAreas) &&
                    (hit.position - _actor.transform.position).sqrMagnitude > 9f &&
                    _nav.SetDestination(hit.position, Run))
                    return;
            }
        }
    }
}
