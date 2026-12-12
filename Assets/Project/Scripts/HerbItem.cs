using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Connects an herb definition to its grabbable scene visual.</summary>
    [DisallowMultipleComponent]
    public sealed class HerbItem : MonoBehaviour
    {
        [SerializeField] private HerbDataSO herbData;
        [SerializeField] private Renderer visualRenderer;

        public HerbDataSO HerbData => herbData;

        private void Awake()
        {
            ApplyAuthoredMaterial();
        }

        private void OnValidate()
        {
            if (visualRenderer == null)
                visualRenderer = GetComponentInChildren<Renderer>(true);

            ApplyAuthoredMaterial();
        }

        private void ApplyAuthoredMaterial()
        {
            if (herbData == null || herbData.HerbMaterial == null)
                return;

            if (visualRenderer == null)
                visualRenderer = GetComponentInChildren<Renderer>(true);
            if (visualRenderer == null)
                return;

            visualRenderer.sharedMaterial = herbData.HerbMaterial;
        }
    }
}
