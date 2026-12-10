using System;
using System.Collections.Generic;

namespace HerbalGarden.Mixing
{
    /// <summary>Builds an order-independent recipe index and resolves herb pairs without per-lookup allocations.</summary>
    public sealed class RecipeResolver
    {
        private const float PotencyPerCompoundStrength = 5f;

        private readonly Dictionary<(int minId, int maxId), RemedyRecipeSO> recipesByPair;

        public RecipeResolver(IReadOnlyList<RemedyRecipeSO> recipes)
        {
            if (recipes == null)
                throw new ArgumentNullException(nameof(recipes));

            recipesByPair = new Dictionary<(int minId, int maxId), RemedyRecipeSO>(recipes.Count);
            for (int i = 0; i < recipes.Count; i++)
            {
                RemedyRecipeSO recipe = recipes[i];
                if (recipe == null || recipe.HerbA == null || recipe.HerbB == null)
                    continue;

                var key = RecipeDatabaseSO.MakePairKey(recipe.HerbA.HerbId, recipe.HerbB.HerbId);
                if (!recipesByPair.TryAdd(key, recipe))
                {
                    throw new InvalidOperationException(
                        $"More than one remedy recipe is defined for herb pair ({key.minId}, {key.maxId}).");
                }
            }
        }

        public bool TryResolve(
            HerbDataSO herbA,
            HerbDataSO herbB,
            out RemedyRecipeSO recipe,
            out float potency)
        {
            recipe = null;
            potency = 0f;
            if (herbA == null || herbB == null)
                return false;

            var key = RecipeDatabaseSO.MakePairKey(herbA.HerbId, herbB.HerbId);
            if (!recipesByPair.TryGetValue(key, out recipe))
                return false;

            potency = Clamp(recipe.BasePotency + SumCompoundStrength(herbA) + SumCompoundStrength(herbB));
            return true;
        }

        public static float GetCombinedCompoundStrength(
            HerbDataSO herbA,
            HerbDataSO herbB,
            CompoundType compoundType)
        {
            return SumCompoundStrength(herbA, compoundType) + SumCompoundStrength(herbB, compoundType);
        }

        private static float SumCompoundStrength(HerbDataSO herb)
        {
            float total = 0f;
            IReadOnlyList<CompoundEntry> compounds = herb.Compounds;
            for (int i = 0; i < compounds.Count; i++)
                total += compounds[i].Strength;

            return total * PotencyPerCompoundStrength;
        }

        private static float SumCompoundStrength(HerbDataSO herb, CompoundType compoundType)
        {
            if (herb == null)
                return 0f;

            float total = 0f;
            IReadOnlyList<CompoundEntry> compounds = herb.Compounds;
            for (int i = 0; i < compounds.Count; i++)
            {
                CompoundEntry compound = compounds[i];
                if (compound.Type == compoundType)
                    total += compound.Strength;
            }

            return total;
        }

        private static float Clamp(float value)
        {
            if (value < 0f)
                return 0f;
            return value > 100f ? 100f : value;
        }
    }
}
