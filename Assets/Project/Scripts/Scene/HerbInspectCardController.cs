using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HerbalGarden.Mixing
{
    /// <summary>Shows the held herb's authored information when the player presses A or X.</summary>
    [DisallowMultipleComponent]
    public sealed class HerbInspectCardController : MonoBehaviour
    {
        [Header("Data and XR")]
        [SerializeField] private HerbItem herbItem;
        [SerializeField] private XRGrabInteractable grabInteractable;

        [Header("Input")]
        [Tooltip("Optional shared action reference. If unset, this component creates and owns a Right A / Left X action.")]
        [SerializeField] private InputActionProperty toggleStatsAction;

        [Header("World Space Card")]
        [SerializeField] private Canvas cardCanvas;
        [SerializeField] private CanvasGroup cardCanvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text botanicalText;
        [SerializeField] private TMP_Text traitBadgeText;
        [SerializeField] private TMP_Text compoundsText;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Image accentBarImage;

        [Header("Behavior")]
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 0.16f, 0f);
        [SerializeField, Min(0.01f)] private float fadeDuration = 0.15f;
        [SerializeField] private bool hideWhenReleased = true;
        [SerializeField] private bool billboardToHeadset = true;
        [Tooltip("World-space gap in meters between the herb mesh top and the card's lower edge.")]
        [SerializeField, Min(0f)] private float meshTopClearance = 0.04f;

        [Header("Optional Feedback")]
        [SerializeField] private UnityEvent<bool> onCardToggled;

        private readonly StringBuilder _statsBuilder = new StringBuilder(128);
        private readonly System.Collections.Generic.List<IXRSelectInteractor> _handInteractors =
            new System.Collections.Generic.List<IXRSelectInteractor>(2);
        private Renderer[] _herbRenderers;
        private Transform _cardTransform;
        private Transform _headCameraTransform;
        private InputAction _toggleAction;
        private InputAction _ownedToggleAction;
        private string _formattedCompoundStats;
        private bool _isCardVisible;
        private float _targetAlpha;

        private void Reset()
        {
            herbItem = GetComponent<HerbItem>();
            grabInteractable = GetComponent<XRGrabInteractable>();
            cardCanvas = GetComponentInChildren<Canvas>(true);
            if (cardCanvas != null)
                cardCanvasGroup = cardCanvas.GetComponent<CanvasGroup>();

            SetCanvasHiddenForAuthoring();
        }

        private void Awake()
        {
            if (herbItem == null)
                herbItem = GetComponent<HerbItem>();
            if (grabInteractable == null)
                grabInteractable = GetComponent<XRGrabInteractable>();
            if (cardCanvas == null)
                cardCanvas = GetComponentInChildren<Canvas>(true);
            if (cardCanvas != null)
            {
                _cardTransform = cardCanvas.transform;
                if (cardCanvasGroup == null)
                    cardCanvasGroup = cardCanvas.GetComponent<CanvasGroup>();
            }

            // Cache only the herb's visual renderers. The card is a Canvas and does not
            // contribute a Renderer, so its geometry cannot pull its own anchor upward.
            _herbRenderers = GetComponentsInChildren<Renderer>(true);

            _headCameraTransform = Camera.main != null ? Camera.main.transform : null;
            ResolveToggleAction();
            BindHerbData();
            SetVisibleImmediate(false);
        }

        private void OnEnable()
        {
            // Awake normally resolves this first; keep reactivation robust if references changed.
            if (_toggleAction == null)
                ResolveToggleAction();

            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.AddListener(HandleSelectEntered);
                grabInteractable.selectExited.AddListener(HandleSelectExited);

                // A component may be disabled while its herb is still selected. Reconcile
                // the current state so input gating remains correct after re-enabling it.
                var selectingInteractors = grabInteractable.interactorsSelecting;
                for (int i = 0; i < selectingInteractors.Count; i++)
                {
                    IXRSelectInteractor interactor = selectingInteractors[i];
                    if (IsHandInteractor(interactor) && !_handInteractors.Contains(interactor))
                        _handInteractors.Add(interactor);
                }
            }

            if (_toggleAction != null)
            {
                _toggleAction.performed += HandleTogglePerformed;
                if (_ownedToggleAction != null)
                    _ownedToggleAction.Enable();
            }
        }

        private void OnDisable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.RemoveListener(HandleSelectEntered);
                grabInteractable.selectExited.RemoveListener(HandleSelectExited);
            }

            if (_toggleAction != null)
                _toggleAction.performed -= HandleTogglePerformed;
            if (_ownedToggleAction != null)
                _ownedToggleAction.Disable();

            _handInteractors.Clear();
            SetVisibleImmediate(false);
        }

        private void OnDestroy()
        {
            if (_ownedToggleAction == null)
                return;

            _ownedToggleAction.Dispose();
            _ownedToggleAction = null;
            _toggleAction = null;
        }

        private void OnValidate()
        {
            fadeDuration = Mathf.Max(0.01f, fadeDuration);
            meshTopClearance = Mathf.Max(0f, meshTopClearance);
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.interactable = false;
                cardCanvasGroup.blocksRaycasts = false;
            }

            if (!Application.isPlaying)
                SetCanvasHiddenForAuthoring();
        }

        private void LateUpdate()
        {
            // The Canvas is disabled when idle, so this method exits before doing any card work.
            if (cardCanvas == null || !cardCanvas.enabled)
                return;

            if (cardCanvasGroup != null)
            {
                float alpha = Mathf.MoveTowards(
                    cardCanvasGroup.alpha,
                    _targetAlpha,
                    Time.unscaledDeltaTime / fadeDuration);
                cardCanvasGroup.alpha = alpha;

                if (!_isCardVisible && alpha <= 0.001f)
                {
                    cardCanvasGroup.alpha = 0f;
                    cardCanvas.enabled = false;
                    return;
                }
            }

            PositionCardAboveHerb();

            if (!billboardToHeadset || _cardTransform == null)
                return;

            if (_headCameraTransform == null && Camera.main != null)
                _headCameraTransform = Camera.main.transform;
            if (_headCameraTransform == null)
                return;

            Vector3 toCamera = _headCameraTransform.position - _cardTransform.position;
            if (toCamera.sqrMagnitude > 0.0001f)
            {
                // World-space uGUI content presents its readable face along local -Z.
                // Point local +Z away from the headset so the card's front faces it;
                // otherwise Cull-Off UI shaders make the text readable through the back.
                _cardTransform.rotation = Quaternion.LookRotation(-toCamera, Vector3.up);
            }
        }

        private void PositionCardAboveHerb()
        {
            if (_cardTransform == null)
                return;

            if (!TryGetHerbWorldBounds(out Bounds herbBounds))
            {
                // Keep the authored local offset as a fallback for prefabs without a
                // usable visual renderer (for example, an intentionally invisible proxy).
                _cardTransform.position = transform.TransformPoint(localOffset);
                return;
            }

            float cardVerticalHalfExtent = 0f;
            RectTransform cardRect = _cardTransform as RectTransform;
            if (cardRect != null)
            {
                float halfWidth = cardRect.rect.width * _cardTransform.lossyScale.x * 0.5f;
                float halfHeight = cardRect.rect.height * _cardTransform.lossyScale.y * 0.5f;
                cardVerticalHalfExtent = Mathf.Abs(_cardTransform.right.y) * halfWidth
                    + Mathf.Abs(_cardTransform.up.y) * halfHeight;
            }

            Vector3 position = herbBounds.center;
            position.y = herbBounds.max.y + meshTopClearance + cardVerticalHalfExtent;
            _cardTransform.position = position;
        }

        private bool TryGetHerbWorldBounds(out Bounds combinedBounds)
        {
            combinedBounds = default;
            if (_herbRenderers == null || _herbRenderers.Length == 0)
                return false;

            bool hasBounds = false;
            for (int i = 0; i < _herbRenderers.Length; i++)
            {
                Renderer renderer = _herbRenderers[i];
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;

                Bounds bounds = renderer.bounds;
                Vector3 size = bounds.size;
                if (!IsFinite(bounds.center) || !IsFinite(size) || size.sqrMagnitude <= 0.000001f)
                    continue;

                if (!hasBounds)
                {
                    combinedBounds = bounds;
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(bounds);
                }
            }

            return hasBounds;
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        /// <summary>Reads and formats the static herb data. Called once at initialization.</summary>
        public void BindHerbData()
        {
            HerbDataSO data = herbItem != null ? herbItem.HerbData : null;
            if (data == null)
                return;

            if (titleText != null)
                titleText.text = data.DisplayName;
            if (botanicalText != null)
                botanicalText.text = data.BotanicalName;
            if (traitBadgeText != null)
                traitBadgeText.text = string.IsNullOrWhiteSpace(data.PrimaryTraitTag)
                    ? "Medicinal Herb"
                    : data.PrimaryTraitTag;
            if (summaryText != null)
                summaryText.text = data.UiSummary;
            if (accentBarImage != null)
                accentBarImage.color = data.TintColor;

            CacheCompoundStats(data.Compounds);
            if (compoundsText != null)
                compoundsText.text = _formattedCompoundStats;
        }

        /// <summary>Toggles the card. Input-driven callers are gated by the current grab state.</summary>
        public void ToggleCard()
        {
            if (!IsHeldByHand())
                return;

            SetCardVisible(!_isCardVisible);
        }

        public void SetCardVisible(bool visible)
        {
            if (visible && !IsHeldByHand())
                return;
            if (_isCardVisible == visible)
                return;

            _isCardVisible = visible;
            _targetAlpha = visible ? 1f : 0f;

            if (cardCanvas != null)
            {
                if (visible)
                {
                    if (_cardTransform != null)
                        _cardTransform.localPosition = localOffset;
                    cardCanvas.enabled = true;
                }
                else if (cardCanvasGroup == null)
                {
                    cardCanvas.enabled = false;
                }
            }

            if (cardCanvasGroup == null && visible && cardCanvas != null)
            {
                // Without a CanvasGroup there is no fade path; keep visibility deterministic.
                cardCanvas.enabled = true;
            }

            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.interactable = false;
                cardCanvasGroup.blocksRaycasts = false;
            }

            if (onCardToggled != null)
                onCardToggled.Invoke(_isCardVisible);
        }

        private void ResolveToggleAction()
        {
            if (toggleStatsAction.reference != null)
            {
                // A referenced action is owned and enabled by its action asset's owner.
                _toggleAction = toggleStatsAction.action;
                return;
            }

            InputAction embeddedAction = toggleStatsAction.action;
            if (embeddedAction != null)
            {
                if (embeddedAction.type == InputActionType.Button)
                {
                    // An authored inline button action is owned by this component instance.
                    EnsureHandPrimaryBindings(embeddedAction);
                    _toggleAction = embeddedAction;
                    _ownedToggleAction = embeddedAction;
                    return;
                }

                // InputActionProperty may deserialize as an empty Value action. Replace it
                // with the requested button action so a button press only toggles once.
                embeddedAction.Dispose();
                CreateDefaultToggleAction();
                return;
            }

            // Create per-component action at runtime; each herb owns only this fallback action.
            CreateDefaultToggleAction();
        }

        private void CreateDefaultToggleAction()
        {
            _ownedToggleAction = new InputAction("ToggleHerbStats", InputActionType.Button);
            EnsureHandPrimaryBindings(_ownedToggleAction);
            _toggleAction = _ownedToggleAction;
        }

        private static void EnsureHandPrimaryBindings(InputAction action)
        {
            bool hasRightPrimary = false;
            bool hasLeftPrimary = false;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                string path = action.bindings[i].effectivePath;
                hasRightPrimary |= path == "<XRController>{RightHand}/primaryButton";
                hasLeftPrimary |= path == "<XRController>{LeftHand}/primaryButton";
            }

            if (!hasRightPrimary)
                action.AddBinding("<XRController>{RightHand}/primaryButton");
            if (!hasLeftPrimary)
                action.AddBinding("<XRController>{LeftHand}/primaryButton");
        }

        private void CacheCompoundStats(System.Collections.Generic.IReadOnlyList<CompoundEntry> compounds)
        {
            _statsBuilder.Clear();
            if (compounds == null || compounds.Count == 0)
            {
                _statsBuilder.Append("No active compounds listed.");
            }
            else
            {
                for (int i = 0; i < compounds.Count; i++)
                {
                    if (i > 0)
                        _statsBuilder.Append('\n');

                    CompoundEntry entry = compounds[i];
                    int percent = Mathf.RoundToInt(Mathf.Clamp01(entry.Strength) * 100f);
                    _statsBuilder.Append("\u2022 ")
                        .Append(GetCompoundDisplayName(entry.Type))
                        .Append(": <b>")
                        .Append(percent)
                        .Append("%</b>");
                }
            }

            // The only formatting allocation happens during initialization/data binding, never on toggle.
            _formattedCompoundStats = _statsBuilder.ToString();
        }

        private void SetVisibleImmediate(bool visible)
        {
            _isCardVisible = visible;
            _targetAlpha = visible ? 1f : 0f;
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.alpha = _targetAlpha;
                cardCanvasGroup.interactable = false;
                cardCanvasGroup.blocksRaycasts = false;
            }
            if (cardCanvas != null)
                cardCanvas.enabled = visible;
        }

        private void SetCanvasHiddenForAuthoring()
        {
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.alpha = 0f;
                cardCanvasGroup.interactable = false;
                cardCanvasGroup.blocksRaycasts = false;
            }
            if (cardCanvas != null)
                cardCanvas.enabled = false;
        }

        private void HandleTogglePerformed(InputAction.CallbackContext context)
        {
            if (IsHeldByHand())
                SetCardVisible(!_isCardVisible);
        }

        private void HandleSelectEntered(SelectEnterEventArgs args)
        {
            if (IsHandInteractor(args.interactorObject) && !_handInteractors.Contains(args.interactorObject))
                _handInteractors.Add(args.interactorObject);
        }

        private void HandleSelectExited(SelectExitEventArgs args)
        {
            if (IsHandInteractor(args.interactorObject))
                _handInteractors.Remove(args.interactorObject);

            // Socket selection is not treated as a hand hold. Hide as soon as the last hand releases.
            if (hideWhenReleased && _handInteractors.Count == 0)
                SetCardVisible(false);
        }

        private bool IsHeldByHand()
        {
            return grabInteractable != null && grabInteractable.isSelected && _handInteractors.Count > 0;
        }

        private static bool IsHandInteractor(IXRSelectInteractor interactor)
        {
            // Includes NearFarInteractor used by UIBox_Gym, while excluding socket interactors.
            return interactor is XRBaseInputInteractor;
        }

        private static string GetCompoundDisplayName(CompoundType type)
        {
            switch (type)
            {
                case CompoundType.AntiInflammatory: return "Anti-Inflammatory";
                case CompoundType.Bronchodilator: return "Bronchodilator";
                case CompoundType.Soothing: return "Soothing";
                case CompoundType.Antiseptic: return "Antiseptic";
                case CompoundType.Analgesic: return "Analgesic";
                default: return type.ToString();
            }
        }
    }
}
