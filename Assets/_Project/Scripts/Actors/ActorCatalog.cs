using System.Collections.Generic;
using UnityEngine;

namespace PMW.Actors
{
    /// <summary>All characters and vehicles available in the project.</summary>
    [CreateAssetMenu(menuName = "PMW/Actor Catalog", fileName = "ActorCatalog")]
    public sealed class ActorCatalog : ScriptableObject
    {
        public List<CharacterDefinition> Characters = new List<CharacterDefinition>();
        public List<VehicleDefinition> Vehicles = new List<VehicleDefinition>();
        public List<AnimalDefinition> Animals = new List<AnimalDefinition>();

        public CharacterDefinition FindCharacter(string id)
        {
            foreach (var c in Characters) if (c != null && c.Id == id) return c;
            return null;
        }

        public AnimalDefinition FindAnimal(string id)
        {
            foreach (var a in Animals) if (a != null && a.Id == id) return a;
            return null;
        }

        public VehicleDefinition FindVehicle(string id)
        {
            foreach (var v in Vehicles) if (v != null && v.Id == id) return v;
            return null;
        }
    }
}
