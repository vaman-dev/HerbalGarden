using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Video;

namespace HerbalGarden.Mixing
{
    [Serializable]
    public struct OrganPropertyEntry
    {
        [SerializeField] private string label;
        [SerializeField] private string value;

        public string Label => label;
        public string Value => value;
    }

    /// <summary>Authored, immutable-at-runtime presentation data for one organ.</summary>
    [CreateAssetMenu(
        fileName = "OrganEffect_New",
        menuName = "Herbal Garden/Organ Effect Info",
        order = 30)]
    public sealed class OrganEffectInfoSO : ScriptableObject
    {
        [Header("Target Organ Mapping")]
        [SerializeField, Tooltip("Stable ID matching an organ pointer anchor, for example Lungs.")]
        private string organId = "Lungs";
        [SerializeField] private string organTitle = "Lungs & Bronchial Airways";
        [SerializeField] private Color accentColor = new Color(0.22f, 0.95f, 1f, 1f);

        [Header("1. What Does It Do")]
        [SerializeField, TextArea(2, 5)]
        private string whatItDoes = "Relaxes constricted bronchial passages, clears excess mucus buildup, and calms acute airway inflammation.";

        [Header("2. How Does It Do It")]
        [SerializeField, TextArea(3, 6)]
        private string howItWorks = "Volatile menthol activates TRPM8 cooling receptors to widen smooth airway muscle, while Echinacea alkylamides down-regulate local inflammatory cytokines.";

        [Header("3. Real-Life Effect Video")]
        [SerializeField, Tooltip("Optional short MP4/WebM clip illustrating the authored effect.")]
        private VideoClip realLifeEffectVideo;
        [SerializeField, Range(0.25f, 2f)]
        private float videoPlaybackSpeed = 1f;

        [Header("4. Key Properties")]
        [SerializeField] private List<OrganPropertyEntry> properties = new List<OrganPropertyEntry>();

        [NonSerialized] private ReadOnlyCollection<OrganPropertyEntry> readOnlyProperties;

        public string OrganId => organId;
        public string OrganTitle => organTitle;
        public Color AccentColor => accentColor;
        public string WhatItDoes => whatItDoes;
        public string HowItWorks => howItWorks;
        public VideoClip RealLifeEffectVideo => realLifeEffectVideo;
        public float VideoPlaybackSpeed => Mathf.Clamp(videoPlaybackSpeed, 0.25f, 2f);

        /// <summary>Read-only view; callers cannot mutate the serialized list through this API.</summary>
        public IReadOnlyList<OrganPropertyEntry> Properties
        {
            get
            {
                if (properties == null)
                    return Array.Empty<OrganPropertyEntry>();

                return readOnlyProperties ?? (readOnlyProperties = properties.AsReadOnly());
            }
        }

        private void OnEnable()
        {
            readOnlyProperties = properties != null ? properties.AsReadOnly() : null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            organId = organId != null ? organId.Trim() : string.Empty;
            videoPlaybackSpeed = Mathf.Clamp(videoPlaybackSpeed, 0.25f, 2f);
            if (properties == null)
                properties = new List<OrganPropertyEntry>();

            readOnlyProperties = properties.AsReadOnly();
        }
#endif
    }
}
