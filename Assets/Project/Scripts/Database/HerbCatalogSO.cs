using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Authored registry of herb definitions available to the project.</summary>
    [CreateAssetMenu(fileName = "HerbCatalog", menuName = "Herbal Garden/Herb Catalog")]
    public sealed class HerbCatalogSO : ScriptableObject
    {
        [SerializeField] private List<HerbDataSO> herbs = new List<HerbDataSO>();

        [System.NonSerialized] private ReadOnlyCollection<HerbDataSO> readOnlyHerbs;

        public IReadOnlyList<HerbDataSO> Herbs
        {
            get
            {
                EnsureHerbList();
                return readOnlyHerbs ?? (readOnlyHerbs = herbs.AsReadOnly());
            }
        }

        private void OnValidate()
        {
            EnsureHerbList();

            for (int i = 0; i < herbs.Count; i++)
            {
                HerbDataSO herb = herbs[i];
                if (herb == null)
                    continue;

                for (int j = 0; j < i; j++)
                {
                    HerbDataSO previous = herbs[j];
                    if (previous == null || previous.HerbId != herb.HerbId)
                        continue;

                    Debug.LogWarning(
                        $"Herb catalog '{name}' contains duplicate herb ID {herb.HerbId} ('{previous.name}' and '{herb.name}').",
                        this);
                    break;
                }
            }
        }

        private void EnsureHerbList()
        {
            if (herbs == null)
                herbs = new List<HerbDataSO>();
        }
    }
}
