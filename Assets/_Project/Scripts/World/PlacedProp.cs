using System;
using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.World
{
    [Serializable]
    public struct PlacedPropData
    {
        public string InstanceId;
        public string DefinitionId;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
    }

    /// <summary>Marks a prop instance placed by the Director (so it is saved with the production).</summary>
    public sealed class PlacedProp : MonoBehaviour
    {
        public string InstanceId;
        public string DefinitionId;
    }
}
