using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Maps normalized mixer fill updates onto the audited URP liquid shader contract.</summary>
    [DisallowMultipleComponent]
    public sealed class LiquidFillController : MonoBehaviour
    {
        private static readonly int FillAmountId = Shader.PropertyToID("_FillAmount");
        private static readonly int LiquidColorId = Shader.PropertyToID("_LiquidColor");
        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");

        [SerializeField] private Renderer liquidRenderer;
        [SerializeField] private float emptyShaderValue = -1f;
        [SerializeField] private float fullShaderValue = 1f;

        private MaterialPropertyBlock propertyBlock;
        private bool supportsFill;
        private bool supportsLiquidColor;
        private bool supportsTopColor;
        private bool supportsFoamColor;
        private float normalizedFill;
        private Color liquidColor = Color.white;

        private void Awake()
        {
            CacheRendererContract();
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void OnValidate()
        {
            if (liquidRenderer == null)
                liquidRenderer = GetComponent<Renderer>();

            if (!IsFinite(emptyShaderValue))
                emptyShaderValue = -1f;
            if (!IsFinite(fullShaderValue))
                fullShaderValue = 1f;
        }

        /// <summary>Applies a normalized [0,1] fill value without creating a material instance.</summary>
        public void SetFill(float normalized, Color color)
        {
            normalizedFill = IsFinite(normalized) ? Mathf.Clamp01(normalized) : 0f;
            liquidColor = color;
            Apply();
        }

        private void CacheRendererContract()
        {
            if (liquidRenderer == null)
                liquidRenderer = GetComponent<Renderer>();

            Material material = liquidRenderer != null ? liquidRenderer.sharedMaterial : null;
            supportsFill = material != null && material.HasProperty(FillAmountId);
            supportsLiquidColor = material != null && material.HasProperty(LiquidColorId);
            supportsTopColor = material != null && material.HasProperty(TopColorId);
            supportsFoamColor = material != null && material.HasProperty(FoamColorId);
            propertyBlock ??= new MaterialPropertyBlock();
        }

        private void Apply()
        {
            if (liquidRenderer == null)
                return;
            if (propertyBlock == null)
                CacheRendererContract();
            if (!supportsFill && !supportsLiquidColor && !supportsTopColor && !supportsFoamColor)
                return;

            liquidRenderer.GetPropertyBlock(propertyBlock);
            if (supportsFill)
                propertyBlock.SetFloat(FillAmountId, Mathf.Lerp(emptyShaderValue, fullShaderValue, normalizedFill));
            if (supportsLiquidColor)
                propertyBlock.SetColor(LiquidColorId, liquidColor);
            if (supportsTopColor)
                propertyBlock.SetColor(TopColorId, liquidColor);
            liquidRenderer.SetPropertyBlock(propertyBlock);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
