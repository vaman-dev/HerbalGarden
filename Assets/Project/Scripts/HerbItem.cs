using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Connects an herb definition to its grabbable scene visual.</summary>
    [DisallowMultipleComponent]
    public sealed class HerbItem : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        [SerializeField] private HerbDataSO herbData;
        [SerializeField] private Renderer visualRenderer;

        private MaterialPropertyBlock propertyBlock;

        public HerbDataSO HerbData => herbData;

        private void Awake()
        {
            ApplyHerbTint();
        }

        private void OnEnable()
        {
            ApplyHerbTint();
        }

        private void OnValidate()
        {
            if (visualRenderer == null)
                visualRenderer = GetComponentInChildren<Renderer>(true);
        }

        private void ApplyHerbTint()
        {
            if (herbData == null)
                return;

            if (visualRenderer == null)
                visualRenderer = GetComponentInChildren<Renderer>(true);
            if (visualRenderer == null)
                return;

            Material material = visualRenderer.sharedMaterial;
            if (material == null)
                return;

            int colorProperty = material.HasProperty(BaseColorId) ? BaseColorId :
                material.HasProperty(LegacyColorId) ? LegacyColorId : -1;
            if (colorProperty == -1)
            {
                Debug.LogWarning($"Material '{material.name}' has no supported color property for herb tinting.", this);
                return;
            }

            propertyBlock ??= new MaterialPropertyBlock();
            visualRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(colorProperty, herbData.TintColor);
            visualRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
