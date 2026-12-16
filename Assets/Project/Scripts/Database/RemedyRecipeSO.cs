using UnityEngine;

namespace HerbalGarden.Mixing
{
    [CreateAssetMenu(fileName = "RemedyRecipe", menuName = "Herbal Garden/Remedy Recipe")]
    public sealed class RemedyRecipeSO : ScriptableObject
    {
        [SerializeField] private HerbDataSO herbA;
        [SerializeField] private HerbDataSO herbB;
        [SerializeField] private string remedyName;
        [SerializeField] private Color liquidColor = Color.white;
        [SerializeField, Range(0f, 100f)] private float basePotency;
        [SerializeField, Min(0.01f)] private float brewDuration = 3f;
        [SerializeField, TextArea] private string clinicalEffect;
        [SerializeField, Tooltip("Human-readable body area this remedy is intended to support, such as Lungs or Joints.")]
        private string targetBodyArea;
        [Header("CCO Anatomy Diagnostic Presentation")]
        [SerializeField, Tooltip("Optional authored organ effect profile shown when this remedy is presented on the anatomy pedestal.")]
        private OrganEffectInfoSO organEffectInfo;
        [SerializeField] private Material outputMaterial;
        [SerializeField] private GameObject outputPrefab;

        public HerbDataSO HerbA => herbA;
        public HerbDataSO HerbB => herbB;
        public string RemedyName => remedyName;
        public Color LiquidColor => liquidColor;
        public float BasePotency => Mathf.Clamp(basePotency, 0f, 100f);
        public float BrewDuration => Mathf.Max(0.01f, brewDuration);
        public string ClinicalEffect => clinicalEffect;
        public string TargetBodyArea => targetBodyArea;
        public OrganEffectInfoSO OrganEffectInfo => organEffectInfo;
        public Material OutputMaterial => outputMaterial;
        public GameObject OutputPrefab => outputPrefab;

        private void OnValidate()
        {
            basePotency = Mathf.Clamp(basePotency, 0f, 100f);
            brewDuration = Mathf.Max(0.01f, brewDuration);
        }
    }
}
