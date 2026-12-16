using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace HerbalGarden.Mixing
{
    [CreateAssetMenu(fileName = "ConditionData", menuName = "Herbal Garden/Data/Condition")]
    public sealed class ConditionDataSO : ScriptableObject
    {
        [SerializeField, Tooltip("Unique, stable identifier for this condition.")]
        private string conditionId;
        [SerializeField] private string conditionName;
        [SerializeField, Tooltip("Stable anchor identifier used to locate the affected organ, such as Lungs.")]
        private string targetOrganAnchorId;
        [SerializeField, Tooltip("Optional case-specific organ effect presentation. Assign this to show case content without choosing an arbitrary remedy profile.")]
        private OrganEffectInfoSO organEffectInfo;
        [SerializeField] private List<CompoundEntry> requiredCompounds = new List<CompoundEntry>();
        [SerializeField, Range(0f, 100f)] private float neutralizationThreshold = 80f;

        [NonSerialized] private ReadOnlyCollection<CompoundEntry> readOnlyRequiredCompounds;

        public string ConditionId => conditionId;
        public string ConditionName => conditionName;
        public string TargetOrganAnchorId => targetOrganAnchorId;
        public OrganEffectInfoSO OrganEffectInfo => organEffectInfo;
        public IReadOnlyList<CompoundEntry> RequiredCompounds
        {
            get
            {
                EnsureCompoundList();
                return readOnlyRequiredCompounds ?? (readOnlyRequiredCompounds = requiredCompounds.AsReadOnly());
            }
        }
        public float NeutralizationThreshold => Mathf.Clamp(neutralizationThreshold, 0f, 100f);

        private void OnValidate()
        {
            EnsureCompoundList();
            for (int i = 0; i < requiredCompounds.Count; i++)
            {
                requiredCompounds[i] = requiredCompounds[i].WithClampedStrength();
            }

            neutralizationThreshold = Mathf.Clamp(neutralizationThreshold, 0f, 100f);
        }

        private void EnsureCompoundList()
        {
            if (requiredCompounds == null)
            {
                requiredCompounds = new List<CompoundEntry>();
            }
        }
    }
}
