namespace PMW.Core
{
    public enum AppMode { Boot, MainMenu, Play, Director, Export }

    // ---- Application -------------------------------------------------------------------------
    public struct ModeChangedEvent { public AppMode From; public AppMode To; }
    public struct ProductionLoadedEvent { public string Name; }
    public struct ProductionSavedEvent { public string Name; public string Path; }
    public struct NotificationEvent { public string Text; public float Seconds; }

    // ---- Actors ------------------------------------------------------------------------------
    /// <summary>Something an actor did that is worth recording or reacting to (emote, interact, speak, enter vehicle...).</summary>
    public struct ActorActionEvent
    {
        public string ActorId;
        public string Action;   // see ActorActions
        public string Payload;  // free text: emote index, target id, ...
    }

    public static class ActorActions
    {
        public const string Emote = "emote";
        public const string Interact = "interact";
        public const string EnterVehicle = "enter_vehicle";
        public const string ExitVehicle = "exit_vehicle";
        public const string Speak = "speak";
        public const string Jump = "jump";
        public const string Activity = "activity";
        public const string State = "state";
        public const string Interaction = "interaction";
    }

    // ---- Recording ---------------------------------------------------------------------------
    public struct RecordingStartedEvent { public bool Layered; }
    public struct TakeRecordedEvent { public string TakeId; public float Duration; public int ActorCount; }

    // ---- Film --------------------------------------------------------------------------------
    public struct ShotsChangedEvent { public int ShotCount; }
    public struct ExportFinishedEvent { public bool Success; public string Path; public string Message; }

    // ---- Gameplay ----------------------------------------------------------------------------
    public struct MarkerReachedEvent { public string MarkerId; public string ActorId; }
    public struct MissionStartedEvent { public string MissionId; }
    public struct MissionCompletedEvent { public string MissionId; }
    public struct UnlockedEvent { public string UnlockId; }
    public struct ControlledCharacterChangedEvent { public string ActorId; }

    // ---- World -------------------------------------------------------------------------------
    /// <summary>A live (gameplay) change of an object state – recorded into takes.</summary>
    public struct ObjectStateChangedEvent { public string ObjectId; public string Key; public string Value; }
    public struct InteriorChangedEvent { public string ActorId; public string InteriorId; public bool Entered; }

    public static class Notify
    {
        public static void Show(string text, float seconds = 3f) =>
            EventBus.Publish(new NotificationEvent { Text = text, Seconds = seconds });
    }
}
