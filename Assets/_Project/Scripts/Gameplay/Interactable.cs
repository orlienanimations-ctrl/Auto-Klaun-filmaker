using PMW.Actors;
using PMW.Core;
using PMW.World;
using UnityEngine;
using UnityEngine.Events;

namespace PMW.Gameplay
{
    /// <summary>
    /// Something the player can use with the Interact key (F / gamepad X). Add it to any object in your map.
    /// The interaction is recorded into takes and can complete mission objectives.
    /// </summary>
    public sealed class Interactable : MonoBehaviour
    {
        public string Id = "interactable";
        public string Prompt = "Benutzen";
        public float Radius = 2.5f;
        public UnityEvent OnInteract = new UnityEvent();

        public void Interact(Actor by)
        {
            OnInteract?.Invoke();
            EventBus.Publish(new ActorActionEvent { ActorId = by != null ? by.Id : "", Action = ActorActions.Interact, Payload = Id });
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, Radius);
        }
    }
}
