using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace HerbalGarden.Mixing
{
    [CreateAssetMenu(fileName = "RecipeDatabase", menuName = "Herbal Garden/Recipe Database")]
    public sealed class RecipeDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<RemedyRecipeSO> recipes = new List<RemedyRecipeSO>();

        [System.NonSerialized] private ReadOnlyCollection<RemedyRecipeSO> readOnlyRecipes;

        public IReadOnlyList<RemedyRecipeSO> Recipes
        {
            get
            {
                EnsureRecipeList();
                return readOnlyRecipes ?? (readOnlyRecipes = recipes.AsReadOnly());
            }
        }

        /// <summary>Returns an order-independent key for a pair of herb IDs.</summary>
        public static (int minId, int maxId) MakePairKey(int idA, int idB)
        {
            return idA <= idB ? (idA, idB) : (idB, idA);
        }

        private void OnValidate()
        {
            EnsureRecipeList();

            for (int i = 0; i < recipes.Count; i++)
            {
                RemedyRecipeSO recipe = recipes[i];
                if (recipe == null)
                {
                    continue;
                }

                if (recipe.OutputPrefab == null)
                {
                    Debug.LogWarning(
                        $"Recipe '{recipe.name}' in database '{name}' has no output prefab assigned.",
                        recipe);
                }

                if (recipe.HerbA == null || recipe.HerbB == null)
                {
                    continue;
                }

                (int minId, int maxId) key = MakePairKey(recipe.HerbA.HerbId, recipe.HerbB.HerbId);
                for (int j = 0; j < i; j++)
                {
                    RemedyRecipeSO previous = recipes[j];
                    if (previous == null || previous.HerbA == null || previous.HerbB == null)
                    {
                        continue;
                    }

                    if (MakePairKey(previous.HerbA.HerbId, previous.HerbB.HerbId) == key)
                    {
                        Debug.LogWarning(
                            $"Recipe database '{name}' contains more than one recipe for herb pair ({key.minId}, {key.maxId}).",
                            this);
                        break;
                    }
                }
            }
        }

        private void EnsureRecipeList()
        {
            if (recipes == null)
            {
                recipes = new List<RemedyRecipeSO>();
            }
        }
    }
}
