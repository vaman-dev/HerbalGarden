using System;

namespace HerbalGarden.Mixing
{
    /// <summary>Validated, non-negative durations for one fill/hold/drain cycle.</summary>
    public readonly struct MixerTimingConfig
    {
        public readonly float fillDuration;
        public readonly float holdDuration;
        public readonly float drainDuration;

        public float FillDuration => fillDuration;
        public float HoldDuration => holdDuration;
        public float DrainDuration => drainDuration;

        public MixerTimingConfig(float fillDuration, float holdDuration, float drainDuration)
        {
            ValidateDuration(fillDuration, nameof(fillDuration));
            ValidateDuration(holdDuration, nameof(holdDuration));
            ValidateDuration(drainDuration, nameof(drainDuration));

            this.fillDuration = fillDuration;
            this.holdDuration = holdDuration;
            this.drainDuration = drainDuration;
        }

        private static void ValidateDuration(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                throw new ArgumentOutOfRangeException(parameterName, value,
                    "Mixer phase durations must be finite values greater than or equal to zero.");
        }
    }
}
