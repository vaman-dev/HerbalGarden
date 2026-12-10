using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Shows the current recipe tint on the table's non-interactive result cube.</summary>
    [DisallowMultipleComponent]
    public sealed class MixerResultCubeVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        [SerializeField] private MixerStationBridge mixerBridge;
        [SerializeField] private Renderer resultCubeRenderer;
        [SerializeField] private Color idleColor = new Color(0.12f, 0.12f, 0.12f, 1f);

        private MaterialPropertyBlock propertyBlock;
        private int colorPropertyId = -1;

        private void Awake()
        {
            CacheRendererProperties();
        }

        private void OnEnable()
        {
            if (mixerBridge != null)
                mixerBridge.PreviewChanged += UpdateVisual;
            UpdateVisual();
        }

        private void OnDisable()
        {
            if (mixerBridge != null)
                mixerBridge.PreviewChanged -= UpdateVisual;
        }

        private void OnValidate()
        {
            if (resultCubeRenderer == null)
                resultCubeRenderer = GetComponent<Renderer>();
        }

        private void CacheRendererProperties()
        {
            if (resultCubeRenderer == null)
                resultCubeRenderer = GetComponent<Renderer>();

            Material material = resultCubeRenderer != null ? resultCubeRenderer.sharedMaterial : null;
            if (material != null)
            {
                colorPropertyId = material.HasProperty(BaseColorId) ? BaseColorId :
                    material.HasProperty(LegacyColorId) ? LegacyColorId : -1;
            }
        }

        private void UpdateVisual()
        {
            if (resultCubeRenderer == null)
                return;
            if (colorPropertyId == -1)
                CacheRendererProperties();
            if (colorPropertyId == -1)
                return;

            Color color = mixerBridge != null && mixerBridge.HasValidRecipe && mixerBridge.CurrentRecipe != null
                ? mixerBridge.CurrentRecipe.LiquidColor
                : idleColor;

            propertyBlock ??= new MaterialPropertyBlock();
            resultCubeRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(colorPropertyId, color);
            resultCubeRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
