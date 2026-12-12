using System.Collections;
using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Stores one brewed payload and presents its recipe tint on an output cube.</summary>
    [DisallowMultipleComponent]
    public sealed class OutputRemedyCube : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        [SerializeField, Min(0f)] private float riseHeight = 0.08f;
        [SerializeField, Min(0f)] private float riseDuration = 0.3f;

        private Renderer[] renderers;
        private Rigidbody body;
        private MaterialPropertyBlock propertyBlock;
        private int[] colorPropertyIds;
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
            CacheRenderers();
            body = GetComponent<Rigidbody>();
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

            if (renderers == null)
                CacheRenderers();
            ApplyTint(payload.LiquidColor);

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

        private void CacheRenderers()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            colorPropertyIds = new int[renderers.Length];
            propertyBlock = new MaterialPropertyBlock();

            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i] != null ? renderers[i].sharedMaterial : null;
                colorPropertyIds[i] = material == null ? -1 :
                    material.HasProperty(BaseColorId) ? BaseColorId :
                    material.HasProperty(LegacyColorId) ? LegacyColorId : -1;
            }
        }

        private void ApplyTint(Color color)
        {
            if (renderers == null || propertyBlock == null)
                return;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer targetRenderer = renderers[i];
                int propertyId = colorPropertyIds[i];
                if (targetRenderer == null || propertyId == -1)
                    continue;

                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(propertyId, color);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }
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
