using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Authored registry for resolving stable organ IDs to effect presentation data.</summary>
    [CreateAssetMenu(
        fileName = "MainOrganEffectCatalog",
        menuName = "Herbal Garden/Organ Effect Catalog",
        order = 31)]
    public sealed class OrganEffectCatalogSO : ScriptableObject
    {
        [SerializeField] private List<OrganEffectInfoSO> organEntries = new List<OrganEffectInfoSO>();

        [NonSerialized] private ReadOnlyCollection<OrganEffectInfoSO> readOnlyEntries;

        public IReadOnlyList<OrganEffectInfoSO> Entries
        {
            get
            {
                if (organEntries == null)
                    return Array.Empty<OrganEffectInfoSO>();

                return readOnlyEntries ?? (readOnlyEntries = organEntries.AsReadOnly());
            }
        }

        /// <summary>Finds an entry by stable ID using an ordinal, case-insensitive comparison.</summary>
        public bool TryGetInfo(string organId, out OrganEffectInfoSO info)
        {
            info = null;
            if (string.IsNullOrWhiteSpace(organId) || organEntries == null)
                return false;

            for (int i = 0; i < organEntries.Count; i++)
            {
                OrganEffectInfoSO entry = organEntries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.OrganId))
                    continue;

                if (string.Equals(entry.OrganId, organId.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    info = entry;
                    return true;
                }
            }

            return false;
        }

        private void OnEnable()
        {
            readOnlyEntries = organEntries != null ? organEntries.AsReadOnly() : null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (organEntries == null)
                organEntries = new List<OrganEffectInfoSO>();

            readOnlyEntries = organEntries.AsReadOnly();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < organEntries.Count; i++)
            {
                OrganEffectInfoSO entry = organEntries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.OrganId))
                    continue;

                string key = entry.OrganId.Trim();
                if (!seen.Add(key))
                {
                    Debug.LogWarning($"[OrganEffectCatalogSO] Duplicate organ ID '{key}' in '{name}'.", this);
                }
            }
        }
#endif
    }
}
