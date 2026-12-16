using System.Collections;
using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Stores one brewed payload and presents its recipe tint on an output cube.</summary>
    [DisallowMultipleComponent]
    public sealed class OutputRemedyCube : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float riseHeight = 0.08f;
        [SerializeField, Min(0f)] private float riseDuration = 0.3f;

        private Rigidbody body;
        private Renderer visualRenderer;
        private RemedyInspectCardController inspectCard;
        private Coroutine riseRoutine;
        private Vector3 targetPosition;
        private bool originalIsKinematic;
        private bool originalUseGravity;
        private RemedyPayload remedyPayload;
        private bool isInitialized;

        public RemedyPayload Payload => remedyPayload;
        public bool IsInitialized => isInitialized;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            visualRenderer = GetComponentInChildren<Renderer>(true);
            inspectCard = GetComponentInChildren<RemedyInspectCardController>(true);
        }

        private void OnValidate()
        {
            riseHeight = Mathf.Max(0f, riseHeight);
            riseDuration = Mathf.Max(0f, riseDuration);
        }

        private void OnDisable()
        {
            if (riseRoutine == null)
                return;

            StopCoroutine(riseRoutine);
            riseRoutine = null;
            if (isInitialized)
                transform.position = targetPosition;
            RestorePhysics();
        }

        /// <summary>Initializes immutable remedy data and starts an optional one-shot rise animation.</summary>
        public void Initialize(RemedyPayload payload)
        {
            remedyPayload = payload;
            isInitialized = true;
            targetPosition = transform.position;

            // Presentation reads the immutable payload from this output component. Keep
            // the recipe details in the card controller, while this component remains the
            // owner of the spawned remedy payload and existing output animation/physics.
            if (inspectCard == null)
                inspectCard = GetComponentInChildren<RemedyInspectCardController>(true);
            if (inspectCard != null)
                inspectCard.Initialize(payload);

            // Recipe variants already carry their authored shared material. This fallback
            // assignment also keeps the legacy/default output prefab recipe-correct without
            // cloning or mutating a material instance.
            if (visualRenderer == null)
                visualRenderer = GetComponentInChildren<Renderer>(true);
            if (visualRenderer != null && payload.Recipe != null && payload.Recipe.OutputMaterial != null &&
                visualRenderer.sharedMaterial != payload.Recipe.OutputMaterial)
                visualRenderer.sharedMaterial = payload.Recipe.OutputMaterial;

            if (riseRoutine != null)
            {
                StopCoroutine(riseRoutine);
                riseRoutine = null;
            }

            if (riseHeight <= 0f || riseDuration <= 0f)
                return;

            SuspendPhysics();
            transform.position = targetPosition - Vector3.up * riseHeight;
            riseRoutine = StartCoroutine(RiseToTarget());
        }

        private IEnumerator RiseToTarget()
        {
            Vector3 startPosition = transform.position;
            float elapsed = 0f;
            while (elapsed < riseDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / riseDuration);
                float easedProgress = 1f - (1f - progress) * (1f - progress) * (1f - progress);
                transform.position = Vector3.LerpUnclamped(startPosition, targetPosition, easedProgress);
                yield return null;
            }

            transform.position = targetPosition;
            riseRoutine = null;
            RestorePhysics();
        }

        private void SuspendPhysics()
        {
            if (body == null)
                body = GetComponent<Rigidbody>();
            if (body == null)
                return;

            originalIsKinematic = body.isKinematic;
            originalUseGravity = body.useGravity;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.useGravity = false;
        }

        private void RestorePhysics()
        {
            if (body == null)
                return;

            body.isKinematic = originalIsKinematic;
            body.useGravity = originalUseGravity;
        }
    }
}
