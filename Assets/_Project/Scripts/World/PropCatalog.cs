using System;
using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.World
{
    [CreateAssetMenu(menuName = "PMW/Prop Catalog", fileName = "PropCatalog")]
    public sealed class PropCatalog : ScriptableObject
    {
        public List<PropDefinition> Props = new List<PropDefinition>();

        public PropDefinition Find(string id)
        {
            for (int i = 0; i < Props.Count; i++)
                if (Props[i] != null && Props[i].Id == id) return Props[i];
            return null;
        }
    }
}
