using System;
using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>A compound category and its normalized strength in the range 0..1.</summary>
    [Serializable]
    public struct CompoundEntry
    {
        [SerializeField] private CompoundType compoundType;
        [SerializeField, Range(0f, 1f)] private float strength;

        public CompoundType Type => compoundType;
        public float Strength => Mathf.Clamp01(strength);

        public CompoundEntry(CompoundType type, float strength)
        {
            compoundType = type;
            this.strength = Mathf.Clamp01(strength);
        }

        internal CompoundEntry WithClampedStrength()
        {
            strength = Mathf.Clamp01(strength);
            return this;
        }
    }
}
