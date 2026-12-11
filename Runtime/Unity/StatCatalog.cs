using System;
using System.Collections.Generic;
using UnityEngine;

namespace StatAttributes.Unity
{
    [CreateAssetMenu(menuName = "Stats/Stat Catalog")]
    public sealed class StatCatalog : ScriptableObject
    {
        public StatDefinitionAsset[] definitions = Array.Empty<StatDefinitionAsset>();

        public StatSet CreateStatSet()
        {
            if (definitions == null)
                throw new InvalidOperationException($"The stat catalog {name} has no definitions array.");

            var catalog = new List<StatDefinition>(definitions.Length);
            foreach (var definition in definitions)
            {
                if (!definition)
                    throw new InvalidOperationException($"The stat catalog {name} contains a missing definition.");
                catalog.Add(definition.ToDefinition());
            }
            return new StatSet(catalog);
        }
    }
}
