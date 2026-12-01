using System;
using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.World
{
    /// <summary>A placeable set piece (one Synty prefab). Create in bulk: PMW > Content > Create Prop Definitions from Selection.</summary>
    [CreateAssetMenu(menuName = "PMW/Prop Definition", fileName = "PropDefinition_New")]
    public sealed class PropDefinition : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public string Category = "Allgemein";
        public GameObject Prefab;
        [Tooltip("Optional unlock id granted by a mission. Empty = always available.")]
        public string RequiredUnlock;

        public string Label => string.IsNullOrEmpty(DisplayName) ? name : DisplayName;
    }
}
