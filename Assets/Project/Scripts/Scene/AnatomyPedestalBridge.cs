using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HerbalGarden.Mixing
{
    /// <summary>
    /// Connects a remedy placed on the anatomy pedestal to its authored organ beam.
    /// This bridge presents the selected condition and payload; it does not evaluate efficacy.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnatomyPedestalBridge : MonoBehaviour
    {
        [Header("Pedestal Inputs")]
        [SerializeField] private XRSocketInteractor remedySocket;
        [SerializeField] private ConditionDataSO activeCondition;

        [Header("Beam Presentation")]
        [SerializeField] private LootBeamOrganVfxController organBeam;
        [SerializeField] private OrganPointerLineRenderer organPointer;
        [SerializeField] private OrganEffectCanvasController organEffectCanvas;
        [SerializeField] private RemedyAnatomyDisplayRouter anatomyDisplayRouter;

        private OutputRemedyCube activeRemedy;

        private void Reset()
        {
            FindLocalReferences();
        }

        private void Awake()
        {
            FindLocalReferences();
        }

        private void OnEnable()
        {
            if (remedySocket == null)
                FindLocalReferences();

            if (remedySocket != null)
            {
                remedySocket.selectEntered.AddListener(HandleRemedyPlaced);
                remedySocket.selectExited.AddListener(HandleRemedyRemoved);
            }

            ReconcileDockedRemedy();
        }

        private void OnDisable()
        {
            if (remedySocket != null)
            {
                remedySocket.selectEntered.RemoveListener(HandleRemedyPlaced);
                remedySocket.selectExited.RemoveListener(HandleRemedyRemoved);
            }

            ClearTreatment();
        }

        /// <summary>Sets the current case supplied by the caller before a remedy is placed.</summary>
        public void SetActiveCondition(ConditionDataSO condition)
        {
            if (activeCondition == condition)
                return;

            activeCondition = condition;
            ClearTreatment();
            ReconcileDockedRemedy();
        }

        /// <summary>
        /// Starts the organ beam for an already-authorized case and immutable remedy payload.
        /// Treatment scoring and case progression remain owned by the caller.
        /// </summary>
        public bool BeginTreatment(ConditionDataSO condition, RemedyPayload payload)
        {
            if (condition == null || organBeam == null)
            {
                ClearTreatment();
                return false;
            }

            string organId = ResolveTargetOrganId(payload, condition);
            if (string.IsNullOrWhiteSpace(organId) || !organBeam.PlayAtOrgan(organId, payload))
            {
                ClearTreatment();
                return false;
            }

            PresentRemedy(payload, organId);

            activeCondition = condition;
            OutputRemedyCube dockedRemedy = GetDockedRemedy();
            activeRemedy = dockedRemedy != null && dockedRemedy.IsInitialized &&
                           dockedRemedy.Payload.Recipe == payload.Recipe &&
                           Mathf.Approximately(dockedRemedy.Payload.PotencyPercent, payload.PotencyPercent)
                ? dockedRemedy
                : null;
            return true;
        }

        /// <summary>Stops the visual stream when the owning treatment system reports completion.</summary>
        public void CompleteTreatment()
        {
            ClearTreatment();
        }

        /// <summary>Clears the current visual state, for example when a case is reset.</summary>
        public void ClearTreatment()
        {
            activeRemedy = null;
            if (organBeam != null)
                organBeam.StopBeam(clearImmediate: true);
            if (anatomyDisplayRouter != null)
            {
                anatomyDisplayRouter.ClearPresentation();
            }
            else
            {
                if (organPointer != null)
                    organPointer.HidePointer();
                if (organEffectCanvas != null)
                    organEffectCanvas.HideCanvas();
            }
        }

        private void HandleRemedyPlaced(SelectEnterEventArgs args)
        {
            if (args == null || args.interactableObject == null)
                return;

            OutputRemedyCube remedy = args.interactableObject.transform.GetComponentInParent<OutputRemedyCube>();
            if (remedy == null || !remedy.IsInitialized)
                return;

            TryStartRemedy(remedy);
        }

        private void HandleRemedyRemoved(SelectExitEventArgs args)
        {
            if (args == null || args.interactableObject == null)
                return;

            OutputRemedyCube removedRemedy = args.interactableObject.transform.GetComponentInParent<OutputRemedyCube>();
            if (removedRemedy != null && removedRemedy == activeRemedy)
            {
                ClearTreatment();
                PresentActiveCondition();
            }
        }

        private void ReconcileDockedRemedy()
        {
            OutputRemedyCube dockedRemedy = GetDockedRemedy();
            if (dockedRemedy != null)
            {
                TryStartRemedy(dockedRemedy);
                return;
            }

            ClearTreatment();
            PresentActiveCondition();
        }

        private OutputRemedyCube GetDockedRemedy()
        {
            if (remedySocket == null || remedySocket.interactablesSelected.Count == 0)
                return null;

            var selected = remedySocket.interactablesSelected[0];
            return selected != null
                ? selected.transform.GetComponentInParent<OutputRemedyCube>()
                : null;
        }

        private bool TryStartRemedy(OutputRemedyCube remedy)
        {
            if (remedy == null || !remedy.IsInitialized || organBeam == null)
            {
                ClearTreatment();
                return false;
            }

            string organId = ResolveTargetOrganId(remedy.Payload, activeCondition);

            if (string.IsNullOrWhiteSpace(organId) || !organBeam.PlayAtOrgan(organId, remedy.Payload))
            {
                ClearTreatment();
                return false;
            }

            PresentRemedy(remedy.Payload, organId);

            activeRemedy = remedy;
            return true;
        }

        private static string ResolveTargetOrganId(RemedyPayload payload, ConditionDataSO condition)
        {
            RemedyRecipeSO recipe = payload.Recipe;
            if (recipe != null && recipe.OrganEffectInfo != null)
                return recipe.OrganEffectInfo.TargetOrganId;

            if (condition != null)
                return condition.TargetOrganAnchorId;

            return recipe != null ? recipe.TargetBodyArea : null;
        }

        private void PresentRemedy(RemedyPayload payload, string fallbackOrganId)
        {
            if (anatomyDisplayRouter != null)
            {
                anatomyDisplayRouter.PresentRemedyEffect(payload, fallbackOrganId);
                return;
            }

            ShowEffectCanvasForOrganIfPointerLocked(fallbackOrganId);
        }

        private void PresentActiveCondition()
        {
            if (activeCondition == null)
                return;

            string organId = activeCondition.TargetOrganAnchorId;
            if (anatomyDisplayRouter != null)
            {
                anatomyDisplayRouter.PresentConditionEffect(activeCondition);
                return;
            }

            ShowEffectCanvasForOrganIfPointerLocked(organId);
        }

        private void ShowEffectCanvasForOrganIfPointerLocked(string organId)
        {
            bool pointerLocked = organPointer != null && organPointer.PointAtOrgan(organId);
            if (organEffectCanvas == null)
                return;

            if (!pointerLocked || !organEffectCanvas.ShowForOrgan(organId))
                organEffectCanvas.HideCanvas();
        }

        private void FindLocalReferences()
        {
            if (remedySocket == null)
                remedySocket = GetComponentInChildren<XRSocketInteractor>(true);

            if (organBeam == null)
                organBeam = GetComponentInChildren<LootBeamOrganVfxController>(true);
            if (organPointer == null)
                organPointer = GetComponentInChildren<OrganPointerLineRenderer>(true);
            if (organEffectCanvas == null && transform.parent != null)
                organEffectCanvas = transform.parent.GetComponentInChildren<OrganEffectCanvasController>(true);
            if (anatomyDisplayRouter == null)
                anatomyDisplayRouter = GetComponentInChildren<RemedyAnatomyDisplayRouter>(true);
        }
    }
}
