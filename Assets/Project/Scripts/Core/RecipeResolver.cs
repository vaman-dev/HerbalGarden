using System.Collections.Generic;

namespace HerbalGarden.Mixing
{
    /// <summary>Builds an order-independent recipe index and resolves herb pairs without per-lookup allocations.</summary>
    public sealed class RecipeResolver
    {
        private const float PotencyPerCompoundStrength = 5f;

        private readonly Dictionary<(int minId, int maxId), RemedyRecipeSO> recipesByPair;
        private readonly Dictionary<int, HerbDataSO> herbsById;
        private readonly HashSet<int> ambiguousHerbIds;

        /// <summary>
        /// Creates an immutable lookup snapshot. A null database list is treated as empty.
        /// For duplicate recipe pairs, the first valid entry wins deterministically.
        /// </summary>
        public RecipeResolver(IReadOnlyList<RemedyRecipeSO> recipes)
        {
            int count = recipes != null ? recipes.Count : 0;
            recipesByPair = new Dictionary<(int minId, int maxId), RemedyRecipeSO>(count);
            herbsById = new Dictionary<int, HerbDataSO>(count * 2);
            ambiguousHerbIds = new HashSet<int>();

            if (recipes == null)
                return;

            // First detect conflicting assets that claim the same stable ID. Such IDs cannot
            // safely participate in a pair lookup, so every recipe using them is excluded.
            for (int i = 0; i < count; i++)
            {
                RemedyRecipeSO recipe = recipes[i];
                if (recipe == null || recipe.HerbA == null || recipe.HerbB == null)
                    continue;

                RegisterHerb(recipe.HerbA);
                RegisterHerb(recipe.HerbB);
            }

            for (int i = 0; i < count; i++)
            {
                RemedyRecipeSO recipe = recipes[i];
                if (recipe == null || recipe.HerbA == null || recipe.HerbB == null)
                    continue;

                int herbAId = recipe.HerbA.HerbId;
                int herbBId = recipe.HerbB.HerbId;
                if (ambiguousHerbIds.Contains(herbAId) || ambiguousHerbIds.Contains(herbBId))
                    continue;

                var key = RecipeDatabaseSO.MakePairKey(herbAId, herbBId);
                if (!recipesByPair.ContainsKey(key))
                    recipesByPair.Add(key, recipe);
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
            if (herbA == null || herbB == null ||
                ambiguousHerbIds.Contains(herbA.HerbId) || ambiguousHerbIds.Contains(herbB.HerbId) ||
                !IsCanonicalHerb(herbA) || !IsCanonicalHerb(herbB))
                return false;

            var key = RecipeDatabaseSO.MakePairKey(herbA.HerbId, herbB.HerbId);
            if (!recipesByPair.TryGetValue(key, out recipe) || recipe == null)
                return false;

            // A same-herb pair is valid only when that exact unordered pair is registered.
            // That is naturally enforced by the indexed recipe lookup above.
            potency = Clamp(recipe.BasePotency + SumCompoundStrength(herbA) + SumCompoundStrength(herbB));
            return true;
        }

        /// <summary>Evaluates an unordered herb pair and returns its reusable preview value.</summary>
        public MixerPreview Evaluate(HerbDataSO herbA, HerbDataSO herbB)
        {
            bool isValid = TryResolve(herbA, herbB, out RemedyRecipeSO recipe, out float potency);
            return new MixerPreview(isValid, recipe, potency);
        }

        public static float GetCombinedCompoundStrength(
            HerbDataSO herbA,
            HerbDataSO herbB,
            CompoundType compoundType)
        {
            return SumCompoundStrength(herbA, compoundType) + SumCompoundStrength(herbB, compoundType);
        }

        private void RegisterHerb(HerbDataSO herb)
        {
            int id = herb.HerbId;
            if (herbsById.TryGetValue(id, out HerbDataSO existing))
            {
                if (existing != herb)
                    ambiguousHerbIds.Add(id);
                return;
            }

            herbsById.Add(id, herb);
        }

        private bool IsCanonicalHerb(HerbDataSO herb)
        {
            return !herbsById.TryGetValue(herb.HerbId, out HerbDataSO canonical) || canonical == herb;
        }

        private static float SumCompoundStrength(HerbDataSO herb)
        {
            if (herb == null)
                return 0f;

            float total = 0f;
            IReadOnlyList<CompoundEntry> compounds = herb.Compounds;
            if (compounds == null)
                return 0f;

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
            if (compounds == null)
                return 0f;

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
            if (float.IsNaN(value) || value < 0f)
                return 0f;
            return value > 100f ? 100f : value;
        }
    }
}
