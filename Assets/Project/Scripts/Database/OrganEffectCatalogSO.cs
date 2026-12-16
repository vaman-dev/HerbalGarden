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

        /// <summary>Finds the first registered profile for an organ anchor ID.</summary>
        public bool TryGetInfo(string organId, out OrganEffectInfoSO info)
        {
            return TryGetByTargetOrganId(organId, out info);
        }

        /// <summary>Finds the first registered profile matching an organ anchor ID.</summary>
        public bool TryGetByTargetOrganId(string targetOrganId, out OrganEffectInfoSO info)
        {
            info = null;
            if (string.IsNullOrWhiteSpace(targetOrganId) || organEntries == null)
                return false;

            string requestedId = targetOrganId.Trim();

            for (int i = 0; i < organEntries.Count; i++)
            {
                OrganEffectInfoSO entry = organEntries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.TargetOrganId))
                    continue;

                if (string.Equals(entry.TargetOrganId.Trim(), requestedId, StringComparison.OrdinalIgnoreCase))
                {
                    info = entry;
                    return true;
                }
            }

            return false;
        }

        /// <summary>Finds a target-organ profile only when exactly one profile maps to that organ.</summary>
        public bool TryGetUniqueByTargetOrganId(string targetOrganId, out OrganEffectInfoSO info)
        {
            info = null;
            if (string.IsNullOrWhiteSpace(targetOrganId) || organEntries == null)
                return false;

            string requestedId = targetOrganId.Trim();
            for (int i = 0; i < organEntries.Count; i++)
            {
                OrganEffectInfoSO entry = organEntries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.TargetOrganId) ||
                    !string.Equals(entry.TargetOrganId.Trim(), requestedId, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (info != null)
                {
                    info = null;
                    return false;
                }

                info = entry;
            }

            return info != null;
        }

        /// <summary>Finds a profile by its unique authored profile ID.</summary>
        public bool TryGetByEffectProfileId(string effectProfileId, out OrganEffectInfoSO info)
        {
            info = null;
            if (string.IsNullOrWhiteSpace(effectProfileId) || organEntries == null)
                return false;

            string requestedId = effectProfileId.Trim();
            for (int i = 0; i < organEntries.Count; i++)
            {
                OrganEffectInfoSO entry = organEntries[i];
                if (entry != null && !string.IsNullOrWhiteSpace(entry.EffectProfileId) &&
                    string.Equals(entry.EffectProfileId.Trim(), requestedId, StringComparison.OrdinalIgnoreCase))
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
                if (entry == null || string.IsNullOrWhiteSpace(entry.EffectProfileId))
                    continue;

                string key = entry.EffectProfileId.Trim();
                if (!seen.Add(key))
                {
                    Debug.LogWarning($"[OrganEffectCatalogSO] Duplicate effect profile ID '{key}' in '{name}'.", this);
                }
            }
        }
#endif
    }
}
