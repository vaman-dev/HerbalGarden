using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace HerbalGarden.Mixing
{
    [CreateAssetMenu(fileName = "HerbData", menuName = "Herbal Garden/Herb Data")]
    public sealed class HerbDataSO : ScriptableObject
    {
        [SerializeField, Tooltip("Unique, stable ID shared by no other herb definition.")]
        private int herbId;
        [SerializeField] private string displayName;
        [SerializeField] private string botanicalName;
        [SerializeField, Tooltip("Short medicinal trait shown on the herb inspection card.")]
        private string primaryTraitTag;
        [SerializeField, TextArea, Tooltip("Concise clinical note shown on the herb inspection card.")]
        private string uiSummary;
        [SerializeField] private Color tintColor = Color.white;
        [SerializeField] private Sprite icon;
        [SerializeField] private List<CompoundEntry> compounds = new List<CompoundEntry>();
        [SerializeField] private Material herbMaterial;
        [SerializeField] private GameObject herbPrefab;

        [NonSerialized] private ReadOnlyCollection<CompoundEntry> readOnlyCompounds;

        public int HerbId => herbId;
        public string DisplayName => displayName;
        public string BotanicalName => botanicalName;
        public string PrimaryTraitTag => primaryTraitTag;
        public string UiSummary => uiSummary;
        public Color TintColor => tintColor;
        public Sprite Icon => icon;
        public Material HerbMaterial => herbMaterial;
        public GameObject HerbPrefab => herbPrefab;
        public IReadOnlyList<CompoundEntry> Compounds
        {
            get
            {
                EnsureCompoundList();
                return readOnlyCompounds ?? (readOnlyCompounds = compounds.AsReadOnly());
            }
        }

        private void OnValidate()
        {
            EnsureCompoundList();
            for (int i = 0; i < compounds.Count; i++)
            {
                compounds[i] = compounds[i].WithClampedStrength();
            }
        }

        private void EnsureCompoundList()
        {
            if (compounds == null)
            {
                compounds = new List<CompoundEntry>();
            }
        }
    }
}
