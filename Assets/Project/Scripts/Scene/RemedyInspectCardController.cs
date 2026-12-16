using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HerbalGarden.Mixing
{
    /// <summary>Displays the remedy created by an output cube above its visible mesh.</summary>
    [DisallowMultipleComponent]
    public sealed class RemedyInspectCardController : MonoBehaviour
    {
        [Header("Output Data")]
        [SerializeField] private OutputRemedyCube outputRemedyCube;

        [Header("World Space Card")]
        [SerializeField] private Canvas cardCanvas;
        [SerializeField] private CanvasGroup cardCanvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text clinicalEffectText;
        [SerializeField] private TMP_Text targetBodyAreaText;
        [SerializeField] private TMP_Text potencyText;
        [SerializeField] private Image accentBarImage;

        [Header("Placement")]
        [Tooltip("World-space gap between the highest active output renderer and the card's lower edge.")]
        [SerializeField, Min(0f)] private float meshTopClearance = 0.04f;
        [Tooltip("Used when the output has no enabled renderer with usable bounds.")]
        [SerializeField] private Vector3 fallbackLocalOffset = new Vector3(0f, 0.16f, 0f);
        [SerializeField] private bool billboardToCamera = true;

        private Renderer[] _outputRenderers;
        private RectTransform _cardRect;
        private readonly Vector3[] _cardCorners = new Vector3[4];
        private Transform _headCameraTransform;
        private RemedyRecipeSO _boundRecipe;
        private float _boundPotency = float.NaN;
        private bool _hasBoundPayload;

        private void Reset()
        {
            outputRemedyCube = GetComponentInParent<OutputRemedyCube>();
            cardCanvas = GetComponentInChildren<Canvas>(true);
            if (cardCanvas != null)
                cardCanvasGroup = cardCanvas.GetComponent<CanvasGroup>();
        }

        private void Awake()
        {
            ResolveReferences();
            CacheOutputRenderers();
            _headCameraTransform = Camera.main != null ? Camera.main.transform : null;
            SetCardVisible(false);
        }

        private void OnEnable()
        {
            // OutputRemedyCube.Initialize is called immediately after Instantiate, which can
            // occur after this component's Awake/OnEnable. LateUpdate waits for that payload.
            if (outputRemedyCube == null)
                outputRemedyCube = GetComponentInParent<OutputRemedyCube>();
        }

        private void OnValidate()
        {
            meshTopClearance = Mathf.Max(0f, meshTopClearance);
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.interactable = false;
                cardCanvasGroup.blocksRaycasts = false;
            }

            if (!Application.isPlaying)
                SetCardVisible(false);
        }

        private void LateUpdate()
        {
            if (outputRemedyCube == null)
                outputRemedyCube = GetComponentInParent<OutputRemedyCube>();

            if (outputRemedyCube == null || !outputRemedyCube.IsInitialized)
            {
                if (cardCanvas != null && cardCanvas.enabled)
                    SetCardVisible(false);
                return;
            }

            RemedyPayload payload = outputRemedyCube.Payload;
            if (payload.Recipe == null)
            {
                SetCardVisible(false);
                return;
            }

            if (!_hasBoundPayload || _boundRecipe != payload.Recipe || !Mathf.Approximately(_boundPotency, payload.PotencyPercent))
                BindPayload(payload);

            if (cardCanvas == null || !cardCanvas.enabled)
                SetCardVisible(true);

            FaceCamera();
            PositionCardAboveOutput();
        }

        private void ResolveReferences()
        {
            if (outputRemedyCube == null)
                outputRemedyCube = GetComponentInParent<OutputRemedyCube>();
            if (cardCanvas == null)
                cardCanvas = GetComponentInChildren<Canvas>(true);
            if (cardCanvas != null)
            {
                _cardRect = cardCanvas.transform as RectTransform;
                if (cardCanvasGroup == null)
                    cardCanvasGroup = cardCanvas.GetComponent<CanvasGroup>();
            }
        }

        private void CacheOutputRenderers()
        {
            _outputRenderers = GetComponentsInChildren<Renderer>(true);
        }

        /// <summary>Receives the completed output payload after OutputRemedyCube initialization.</summary>
        public void Initialize(RemedyPayload payload)
        {
            ResolveReferences();
            if (payload.Recipe == null)
            {
                _hasBoundPayload = false;
                SetCardVisible(false);
                return;
            }

            if (_outputRenderers == null)
                CacheOutputRenderers();
            BindPayload(payload);
            SetCardVisible(true);
            FaceCamera();
            PositionCardAboveOutput();
        }

        private void BindPayload(RemedyPayload payload)
        {
            RemedyRecipeSO recipe = payload.Recipe;
            if (titleText != null)
                titleText.text = recipe.RemedyName;
            if (clinicalEffectText != null)
                clinicalEffectText.text = recipe.ClinicalEffect;
            if (targetBodyAreaText != null)
                targetBodyAreaText.text = string.IsNullOrWhiteSpace(recipe.TargetBodyArea)
                    ? "Target area: Unspecified"
                    : "Target area: " + recipe.TargetBodyArea;
            if (potencyText != null)
                potencyText.SetText("{0:0}% potency", payload.PotencyPercent);
            if (accentBarImage != null)
                accentBarImage.color = payload.LiquidColor;

            _boundRecipe = recipe;
            _boundPotency = payload.PotencyPercent;
            _hasBoundPayload = true;
        }

        private void PositionCardAboveOutput()
        {
            if (_cardRect == null)
                return;

            if (!TryGetOutputWorldBounds(out Bounds outputBounds))
            {
                _cardRect.position = transform.TransformPoint(fallbackLocalOffset);
                return;
            }

            Vector3 position = outputBounds.center;
            _cardRect.position = position;
            _cardRect.GetWorldCorners(_cardCorners);

            float cardBottom = _cardCorners[0].y;
            for (int i = 1; i < _cardCorners.Length; i++)
                cardBottom = Mathf.Min(cardBottom, _cardCorners[i].y);

            // Account for arbitrary RectTransform pivots and billboard rotation by moving
            // the actual lowest corner to the requested world-space clearance.
            position.y += outputBounds.max.y + meshTopClearance - cardBottom;
            _cardRect.position = position;
        }

        private bool TryGetOutputWorldBounds(out Bounds combinedBounds)
        {
            combinedBounds = default;
            if (_outputRenderers == null || _outputRenderers.Length == 0)
                return false;

            bool found = false;
            for (int i = 0; i < _outputRenderers.Length; i++)
            {
                Renderer renderer = _outputRenderers[i];
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;

                // Ignore visuals inside the UI card if a custom prefab uses renderer-based UI.
                if (cardCanvas != null && renderer.transform.IsChildOf(cardCanvas.transform))
                    continue;

                Bounds bounds = renderer.bounds;
                if (!IsFinite(bounds.center) || !IsFinite(bounds.size) || bounds.size.sqrMagnitude <= 0.000001f)
                    continue;

                if (!found)
                {
                    combinedBounds = bounds;
                    found = true;
                }
                else
                {
                    combinedBounds.Encapsulate(bounds);
                }
            }

            return found;
        }

        private void FaceCamera()
        {
            if (!billboardToCamera || _cardRect == null)
                return;

            if (_headCameraTransform == null && Camera.main != null)
                _headCameraTransform = Camera.main.transform;
            if (_headCameraTransform == null)
                return;

            Vector3 toCamera = _headCameraTransform.position - _cardRect.position;
            if (toCamera.sqrMagnitude > 0.0001f)
                _cardRect.rotation = Quaternion.LookRotation(-toCamera, Vector3.up);
        }

        private void SetCardVisible(bool visible)
        {
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.interactable = false;
                cardCanvasGroup.blocksRaycasts = false;
                cardCanvasGroup.alpha = visible ? 1f : 0f;
            }

            if (cardCanvas != null)
                cardCanvas.enabled = visible;
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
