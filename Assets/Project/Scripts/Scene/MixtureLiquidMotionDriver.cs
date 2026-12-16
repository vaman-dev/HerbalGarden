using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>
    /// Converts flask Rigidbody motion into bounded liquid slosh values without
    /// changing a renderer's shared material or shader.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MixtureLiquidMotionDriver : MonoBehaviour
    {
        private static readonly int SloshId = Shader.PropertyToID("_Slosh");
        private static readonly int MotionStrengthId = Shader.PropertyToID("_MotionStrength");

        [Header("References")]
        [SerializeField] private Rigidbody flaskBody;
        [Tooltip("Coordinate frame used for slosh X/Z. Defaults to this flask transform.")]
        [SerializeField] private Transform sloshFrame;
        [Tooltip("Optional explicit fluid renderers. If empty, compatible child renderers are discovered automatically.")]
        [SerializeField] private Renderer[] fluidRenderers;

        [Header("Slosh Limits")]
        [Tooltip("Maximum normalized local X/Z liquid plane slope written to _Slosh.xy.")]
        [SerializeField, Min(0f)] private float maxSloshSlope = 0.35f;
        [Tooltip("Acceleration cap used when estimating the effective gravity direction.")]
        [SerializeField, Min(0.1f)] private float maxLinearAcceleration = 8f;

        [Header("Motion Response")]
        [SerializeField, Min(0.1f)] private float referenceLinearSpeed = 2f;
        [SerializeField, Min(0.1f)] private float referenceAngularSpeed = 3f;
        [SerializeField, Range(0f, 1f)] private float speedInfluence = 0.20f;
        [SerializeField, Range(0f, 1f)] private float accelerationInfluence = 0.60f;
        [SerializeField, Range(0f, 1f)] private float angularInfluence = 0.35f;
        [SerializeField, Range(0f, 1f)] private float maxMotionStrength = 0.45f;
        [SerializeField, Min(0f)] private float linearSpeedDeadZone = 0.03f;
        [SerializeField, Min(0f)] private float accelerationDeadZone = 0.10f;
        [SerializeField, Min(0f)] private float angularSpeedDeadZone = 0.05f;
        [SerializeField, Min(0.001f)] private float smoothingTime = 0.12f;

        private MaterialPropertyBlock propertyBlock;
        private bool[] supportsSlosh;
        private bool[] supportsMotionStrength;
        private Vector3 previousPosition;
        private Vector3 previousVelocity;
        private Quaternion previousRotation;
        private bool hasPreviousSample;
        private Vector2 targetSlosh;
        private float targetMotionStrength;
        private Vector2 currentSlosh;
        private float currentMotionStrength;
        private bool hasFluidRenderer;

        private void Awake()
        {
            CacheReferencesAndRenderers();
            ResetMotionState();
        }

        private void OnEnable()
        {
            if (propertyBlock == null)
                CacheReferencesAndRenderers();

            ResetMotionState();
            WriteMotionProperties(Vector2.zero, 0f);
        }

        private void OnDisable()
        {
            targetSlosh = Vector2.zero;
            targetMotionStrength = 0f;
            currentSlosh = Vector2.zero;
            currentMotionStrength = 0f;
            WriteMotionProperties(Vector2.zero, 0f);
            hasPreviousSample = false;
        }

        private void OnValidate()
        {
            maxSloshSlope = Mathf.Max(0f, maxSloshSlope);
            maxLinearAcceleration = Mathf.Max(0.1f, maxLinearAcceleration);
            referenceLinearSpeed = Mathf.Max(0.1f, referenceLinearSpeed);
            referenceAngularSpeed = Mathf.Max(0.1f, referenceAngularSpeed);
            smoothingTime = Mathf.Max(0.001f, smoothingTime);
        }

        private void FixedUpdate()
        {
            if (!hasFluidRenderer)
                return;

            if (flaskBody == null || !flaskBody.gameObject.activeInHierarchy)
            {
                targetSlosh = Vector2.zero;
                targetMotionStrength = 0f;
                hasPreviousSample = false;
                return;
            }

            float deltaTime = Time.fixedDeltaTime;
            if (deltaTime <= 0f)
                return;

            Transform frame = sloshFrame != null ? sloshFrame : transform;
            Vector3 position = flaskBody.position;
            Quaternion rotation = flaskBody.rotation;
            Vector3 velocity = flaskBody.linearVelocity;
            Vector3 angularVelocity = flaskBody.angularVelocity;

            // XRI can move a kinematic body through poses while reporting zero velocity.
            // Estimate those velocities from the sampled Rigidbody pose in that case.
            if (flaskBody.isKinematic)
            {
                if (hasPreviousSample)
                {
                    velocity = (position - previousPosition) / deltaTime;
                    angularVelocity = EstimateAngularVelocity(previousRotation, rotation, deltaTime);
                }
                else
                {
                    velocity = Vector3.zero;
                    angularVelocity = Vector3.zero;
                }
            }

            Vector3 acceleration = Vector3.zero;
            if (hasPreviousSample)
                acceleration = (velocity - previousVelocity) / deltaTime;

            acceleration = Vector3.ClampMagnitude(acceleration, maxLinearAcceleration);
            targetSlosh = CalculateSlosh(frame, acceleration);
            targetMotionStrength = CalculateMotionStrength(velocity, acceleration, angularVelocity);

            previousPosition = position;
            previousRotation = rotation;
            previousVelocity = velocity;
            hasPreviousSample = true;
        }

        private void LateUpdate()
        {
            if (!hasFluidRenderer)
                return;

            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            float blend = 1f - Mathf.Exp(-deltaTime / smoothingTime);
            currentSlosh = Vector2.Lerp(currentSlosh, targetSlosh, blend);
            currentMotionStrength = Mathf.Lerp(currentMotionStrength, targetMotionStrength, blend);
            WriteMotionProperties(currentSlosh, currentMotionStrength);
        }

        private Vector2 CalculateSlosh(Transform frame, Vector3 flaskAcceleration)
        {
            // A free liquid surface is perpendicular to effective gravity. Subtracting
            // flask acceleration gives the expected inertial lean during starts/stops.
            Vector3 effectiveGravity = Physics.gravity - flaskAcceleration;
            Vector3 fluidUpWorld = effectiveGravity.sqrMagnitude > 0.0001f
                ? -effectiveGravity.normalized
                : Vector3.up;

            Vector3 localUp = frame.InverseTransformDirection(fluidUpWorld);
            float verticalComponent = Mathf.Max(Mathf.Abs(localUp.y), 0.2f);
            Vector2 slope = new Vector2(
                -localUp.x / verticalComponent,
                -localUp.z / verticalComponent);
            return Vector2.ClampMagnitude(slope, maxSloshSlope);
        }

        private float CalculateMotionStrength(Vector3 velocity, Vector3 acceleration, Vector3 angularVelocity)
        {
            float linearSpeed = velocity.magnitude;
            float linearAcceleration = acceleration.magnitude;
            float angularSpeed = angularVelocity.magnitude;
            if (linearSpeed < linearSpeedDeadZone)
                linearSpeed = 0f;
            if (linearAcceleration < accelerationDeadZone)
                linearAcceleration = 0f;
            if (angularSpeed < angularSpeedDeadZone)
                angularSpeed = 0f;

            float strength =
                Mathf.Clamp01(linearSpeed / referenceLinearSpeed) * speedInfluence +
                Mathf.Clamp01(linearAcceleration / maxLinearAcceleration) * accelerationInfluence +
                Mathf.Clamp01(angularSpeed / referenceAngularSpeed) * angularInfluence;
            return Mathf.Min(maxMotionStrength, Mathf.Clamp01(strength));
        }

        private void CacheReferencesAndRenderers()
        {
            if (flaskBody == null)
                flaskBody = GetComponent<Rigidbody>();
            if (sloshFrame == null)
                sloshFrame = transform;
            if (fluidRenderers == null || fluidRenderers.Length == 0)
                fluidRenderers = GetComponentsInChildren<Renderer>(true);

            propertyBlock ??= new MaterialPropertyBlock();
            supportsSlosh = new bool[fluidRenderers.Length];
            supportsMotionStrength = new bool[fluidRenderers.Length];
            hasFluidRenderer = false;

            for (int i = 0; i < fluidRenderers.Length; i++)
            {
                Renderer fluidRenderer = fluidRenderers[i];
                if (fluidRenderer == null)
                    continue;

                // sharedMaterials allocates only during initialization; never access
                // Renderer.material, which would clone the material at runtime.
                Material[] materials = fluidRenderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                {
                    Material material = materials[materialIndex];
                    if (material == null)
                        continue;

                    supportsSlosh[i] |= material.HasProperty(SloshId);
                    supportsMotionStrength[i] |= material.HasProperty(MotionStrengthId);
                }

                hasFluidRenderer |= supportsSlosh[i] || supportsMotionStrength[i];
            }
        }

        private void ResetMotionState()
        {
            targetSlosh = Vector2.zero;
            targetMotionStrength = 0f;
            currentSlosh = Vector2.zero;
            currentMotionStrength = 0f;
            hasPreviousSample = false;

            if (flaskBody != null)
            {
                previousPosition = flaskBody.position;
                previousRotation = flaskBody.rotation;
                previousVelocity = flaskBody.linearVelocity;
            }
        }

        private void WriteMotionProperties(Vector2 slosh, float motionStrength)
        {
            if (propertyBlock == null || fluidRenderers == null)
                return;

            Vector4 sloshValue = new Vector4(slosh.x, slosh.y, 0f, 0f);
            float strengthValue = Mathf.Clamp01(motionStrength);
            for (int i = 0; i < fluidRenderers.Length; i++)
            {
                Renderer fluidRenderer = fluidRenderers[i];
                if (fluidRenderer == null || (!supportsSlosh[i] && !supportsMotionStrength[i]))
                    continue;

                // Read-modify-write preserves shader properties set by other systems,
                // including recipe tint and fill level.
                fluidRenderer.GetPropertyBlock(propertyBlock);
                if (supportsSlosh[i])
                    propertyBlock.SetVector(SloshId, sloshValue);
                if (supportsMotionStrength[i])
                    propertyBlock.SetFloat(MotionStrengthId, strengthValue);
                fluidRenderer.SetPropertyBlock(propertyBlock);
            }
        }

        private static Vector3 EstimateAngularVelocity(Quaternion previous, Quaternion current, float deltaTime)
        {
            Quaternion deltaRotation = current * Quaternion.Inverse(previous);
            deltaRotation.ToAngleAxis(out float angleDegrees, out Vector3 axis);
            if (angleDegrees > 180f)
                angleDegrees -= 360f;
            return axis * (angleDegrees * Mathf.Deg2Rad / deltaTime);
        }
    }
}
