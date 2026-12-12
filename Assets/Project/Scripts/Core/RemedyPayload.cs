using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Immutable recipe result captured when a valid brew starts.</summary>
    public readonly struct RemedyPayload
    {
        public RemedyRecipeSO Recipe { get; }
        public float PotencyPercent { get; }
        public Color LiquidColor { get; }

        // Lower-case aliases preserve the payload contract used by the mixer bridge.
        public RemedyRecipeSO recipe => Recipe;
        public float potencyPercent => PotencyPercent;
        public Color liquidColor => LiquidColor;

        public RemedyPayload(RemedyRecipeSO recipe, float potencyPercent, Color liquidColor)
        {
            Recipe = recipe;
            PotencyPercent = float.IsNaN(potencyPercent) || float.IsInfinity(potencyPercent)
                ? 0f
                : Mathf.Clamp(potencyPercent, 0f, 100f);
            LiquidColor = liquidColor;
        }
    }
}
