using PMW.Actors;

namespace PMW.Life
{
    /// <summary>
    /// Optional extra behaviour of a Smart Object (open a door, switch on a TV …). Implement on a component next
    /// to the SmartObject; it is called when an activity begins and ends.
    /// </summary>
    public interface IInteractionBehaviour
    {
        void OnActivityBegin(Actor actor, ActivityDefinition activity);
        void OnActivityEnd(Actor actor, ActivityDefinition activity);
    }
}
