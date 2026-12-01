using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Gameplay
{
    public enum ObjectiveType
    {
        ReachMarker = 0,   // TargetId = MissionMarker.Id
        Interact = 1,      // TargetId = Interactable.Id
        EnterVehicle = 2,  // TargetId = vehicle definition id (empty = any)
        Emote = 3,         // TargetId = emote number (empty = any)
        RecordTake = 4,    // Value = minimum seconds
        CreateShots = 5,   // Value = minimum shot count
        ExportMovie = 6,
    }

    [Serializable]
    public sealed class Objective
    {
        public string Description = "Ziel";
        public ObjectiveType Type;
        public string TargetId;
        public float Value;
    }

    /// <summary>A mission: ordered objectives that can span game AND film actions (e.g. "drive to X, record it, cut it").</summary>
    [CreateAssetMenu(menuName = "PMW/Mission", fileName = "Mission_New")]
    public sealed class MissionDefinition : ScriptableObject
    {
        public string Id;
        public string Title = "Neue Mission";
        [TextArea] public string Description;
        public List<Objective> Objectives = new List<Objective>();
        [Tooltip("Unlock ids granted on completion (props, characters, vehicles with matching RequiredUnlock).")]
        public List<string> Unlocks = new List<string>();
        [Tooltip("Mission started automatically after this one.")]
        public MissionDefinition Next;
    }

    [Serializable]
    public sealed class GameProgressData
    {
        public string ActiveMissionId;
        public int ObjectiveIndex;
        public List<string> CompletedMissions = new List<string>();
        public List<string> Unlocks = new List<string>();
    }
}
