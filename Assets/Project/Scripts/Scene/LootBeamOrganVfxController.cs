using System;
using System.Collections.Generic;
using UnityEngine;

namespace HerbalGarden.Mixing
{
    [Serializable]
    public struct SingleMeshOrganAnchor
    {
        [Tooltip("Stable organ identifier used by the condition data, such as Lungs or Heart.")]
        public string organId;
        [Tooltip("Transform positioned at the organ inside the anatomy mesh.")]
        public Transform anchorTransform;
    }

    /// <summary>
    /// Controls the authored Loot Drop particle effect as an organ-directed healing stream.
    /// Assign the VFX child with its existing authored orientation: its beam axis must point
    /// along the aim pivot's local +Z. This component never adds another rotation to the asset.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LootBeamOrganVfxController : MonoBehaviour
    {
        [Header("Loot VFX Hierarchy")]
        [Tooltip("Pivot whose local +Z is aimed at the active organ.")]
        [SerializeField] private Transform aimPivot;
        [Tooltip("Authored Loot Drop root under the pivot. Keep its prefab-authored rotation; its beam axis should align with pivot +Z.")]
        [SerializeField] private Transform rotatedLootVfxRoot;

        [Header("Organ Anchors")]
        [SerializeField] private SingleMeshOrganAnchor[] organAnchors = Array.Empty<SingleMeshOrganAnchor>();

        [Header("Beam Reach")]
        [Tooltip("World-space beam length represented by the child prefab at its base scale.")]
        [Min(0.05f)]
        [SerializeField] private float referenceBeamLength = 0.55f;
        [SerializeField] private bool scaleChildBeamAxisToDistance = true;
        [SerializeField] private bool clampParticleTravelToDistance = true;
        [Min(0.1f)]
        [SerializeField] private float streamSpeed = 1.2f;
        [Min(0.01f)]
        [SerializeField] private float minDistance = 0.08f;
        [Tooltip("Stops moving particles slightly before the anchor so their rendered size cannot extend beyond it.")]
        [Min(0f)]
        [SerializeField] private float endpointInset = 0.03f;

        [Header("Particle Presentation")]
        [SerializeField] private bool enforceHierarchyScalingMode = true;
        [SerializeField] private bool tintWithRemedyColor = true;
        [SerializeField] private bool trackTargetContinuously = true;

        private readonly Dictionary<string, Transform> _anchorMap =
            new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
        private ParticleSystem[] _particleSystems = Array.Empty<ParticleSystem>();
        private ParticleSystem.Particle[][] _particleBuffers = Array.Empty<ParticleSystem.Particle[]>();
        private StartColorTintCache[] _startColorTintCaches = Array.Empty<StartColorTintCache>();
        private bool[] _isMovingEmitter = Array.Empty<bool>();
        private Vector3 _baseChildLocalScale = Vector3.one;
        private Transform _currentTarget;
        private bool _isPlaying;

        private void Awake()
        {
            if (aimPivot == null)
                aimPivot = transform;

            if (rotatedLootVfxRoot == null && aimPivot.childCount > 0)
                rotatedLootVfxRoot = aimPivot.GetChild(0);

            if (rotatedLootVfxRoot != null)
                _baseChildLocalScale = rotatedLootVfxRoot.localScale;

            CacheParticleLayers();
            RebuildAnchorLookup();
            StopBeam(clearImmediate: true);
        }

        private void OnEnable()
        {
            // A parent can be activated after its child hierarchy is assembled. In that
            // case Awake may have cached an empty set before serialized references settled.
            if (aimPivot == null)
                aimPivot = transform;
            if (rotatedLootVfxRoot == null && aimPivot.childCount > 0)
                rotatedLootVfxRoot = aimPivot.GetChild(0);
            if (_particleSystems.Length == 0)
                CacheParticleLayers();
            if (_anchorMap.Count == 0)
                RebuildAnchorLookup();
        }

        private void OnValidate()
        {
            referenceBeamLength = Mathf.Max(0.05f, referenceBeamLength);
            streamSpeed = Mathf.Max(0.1f, streamSpeed);
            minDistance = Mathf.Max(0.01f, minDistance);
            endpointInset = Mathf.Max(0f, endpointInset);
        }

        private void OnDisable()
        {
            StopBeam(clearImmediate: true);
        }

        private void LateUpdate()
        {
            if (!_isPlaying)
                return;

            if (_currentTarget == null)
            {
                StopBeam(clearImmediate: true);
                return;
            }

            if (trackTargetContinuously)
                AimAndFitToTarget(_currentTarget.position);

            ClampMovingParticlesAtAnchor();
        }

        /// <summary>Aims the beam at a configured organ and applies the remedy tint.</summary>
        public bool PlayAtOrgan(string organId, Color remedyColor)
        {
            // Also supports components configured through runtime composition before the
            // first activation (for example, test rigs and dynamically assembled pedestals).
            if (_anchorMap.Count == 0)
                RebuildAnchorLookup();

            if (string.IsNullOrWhiteSpace(organId) || !_anchorMap.TryGetValue(organId.Trim(), out Transform target) || target == null)
            {
                Debug.LogWarning($"[LootBeamOrganVfx] Organ anchor '{organId}' was not found or is unassigned.", this);
                return false;
            }

            if (aimPivot == null || _particleSystems.Length == 0)
            {
                Debug.LogWarning("[LootBeamOrganVfx] Aim pivot or child particle systems are unavailable.", this);
                return false;
            }

            _currentTarget = target;
            _isPlaying = true;

            // Clear particles from a previous remedy before changing aim or tint.
            for (int i = 0; i < _particleSystems.Length; i++)
            {
                if (_particleSystems[i] != null)
                    _particleSystems[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (tintWithRemedyColor)
                ApplyRemedyTint(remedyColor);

            AimAndFitToTarget(target.position);
            for (int i = 0; i < _particleSystems.Length; i++)
            {
                ParticleSystem particleSystem = _particleSystems[i];
                if (particleSystem != null)
                    particleSystem.Play(false);
            }

            return true;
        }

        /// <summary>Aims the beam using the immutable color captured in a remedy payload.</summary>
        public bool PlayAtOrgan(string organId, RemedyPayload payload)
        {
            return PlayAtOrgan(organId, payload.LiquidColor);
        }

        public void StopBeam(bool clearImmediate = false)
        {
            _isPlaying = false;
            _currentTarget = null;
            if (clearImmediate && rotatedLootVfxRoot != null)
                rotatedLootVfxRoot.localScale = _baseChildLocalScale;

            ParticleSystemStopBehavior stopBehavior = clearImmediate
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting;

            for (int i = 0; i < _particleSystems.Length; i++)
            {
                ParticleSystem particleSystem = _particleSystems[i];
                if (particleSystem != null)
                    particleSystem.Stop(false, stopBehavior);
            }
        }

        private void AimAndFitToTarget(Vector3 targetWorldPosition)
        {
            Vector3 origin = aimPivot.position;
            Vector3 delta = targetWorldPosition - origin;
            float distance = Mathf.Max(delta.magnitude, minDistance);
            if (delta.sqrMagnitude > 0.00001f)
            {
                Vector3 up = Mathf.Abs(Vector3.Dot(delta.normalized, Vector3.up)) > 0.98f
                    ? Vector3.forward
                    : Vector3.up;
                aimPivot.rotation = Quaternion.LookRotation(delta.normalized, up);
            }

            if (scaleChildBeamAxisToDistance && rotatedLootVfxRoot != null)
                ScaleAuthoredBeamAxis(distance);

            if (!clampParticleTravelToDistance)
                return;

            for (int i = 0; i < _particleSystems.Length; i++)
            {
                ParticleSystem particleSystem = _particleSystems[i];
                if (particleSystem == null || !_isMovingEmitter[i])
                    continue;

                ParticleSystem.MainModule main = particleSystem.main;
                float estimatedSpeed = EstimateWorldTravelSpeed(particleSystem, main);
                float usableDistance = Mathf.Max(0f, distance - endpointInset);
                float travelLifetime = usableDistance / (estimatedSpeed > 0.01f ? estimatedSpeed : streamSpeed);
                main.startLifetime = new ParticleSystem.MinMaxCurve(travelLifetime);
            }
        }

        /// <summary>
        /// Enforces a hard endpoint for moving particles. Lifetime scaling alone is only an
        /// estimate for the imported effect, so clamp particle positions against the target plane.
        /// Buffers are allocated once when the effect hierarchy is cached.
        /// </summary>
        private void ClampMovingParticlesAtAnchor()
        {
            if (!clampParticleTravelToDistance)
                return;

            Vector3 origin = aimPivot.position;
            Vector3 delta = _currentTarget.position - origin;
            float targetDistance = delta.magnitude;
            if (targetDistance <= 0.0001f)
                return;

            Vector3 direction = delta / targetDistance;
            float stopDistance = Mathf.Max(0f, targetDistance - endpointInset);

            for (int i = 0; i < _particleSystems.Length; i++)
            {
                ParticleSystem system = _particleSystems[i];
                ParticleSystem.Particle[] particles = _particleBuffers[i];
                if (system == null || !_isMovingEmitter[i] || particles == null)
                    continue;

                int particleCount = system.GetParticles(particles, particles.Length);
                if (particleCount == 0)
                    continue;

                Transform simulationTransform = system.transform;
                ParticleSystem.MainModule main = system.main;
                if (main.simulationSpace == ParticleSystemSimulationSpace.Custom && main.customSimulationSpace != null)
                    simulationTransform = main.customSimulationSpace;

                float speed = EstimateWorldTravelSpeed(system, main);
                for (int particleIndex = 0; particleIndex < particleCount; particleIndex++)
                {
                    ParticleSystem.Particle particle = particles[particleIndex];
                    Vector3 particleWorldPosition = main.simulationSpace == ParticleSystemSimulationSpace.World
                        ? particle.position
                        : simulationTransform.TransformPoint(particle.position);
                    float distanceAlongBeam = Vector3.Dot(particleWorldPosition - origin, direction);
                    float distanceRemaining = stopDistance - distanceAlongBeam;

                    if (distanceRemaining <= 0f)
                    {
                        particle.remainingLifetime = 0f;
                    }
                    else
                    {
                        // Keep each particle's remaining life no longer than the time left to
                        // the endpoint. This lets authored Color over Lifetime fades finish there.
                        float lifetimeToEndpoint = distanceRemaining / Mathf.Max(speed, 0.01f);
                        particle.remainingLifetime = Mathf.Min(particle.remainingLifetime, lifetimeToEndpoint);
                    }

                    particles[particleIndex] = particle;
                }

                system.SetParticles(particles, particleCount);
            }
        }

        private void ScaleAuthoredBeamAxis(float distance)
        {
            Vector3 towardTarget = (_currentTarget.position - aimPivot.position).normalized;
            Vector3 localXWorld = rotatedLootVfxRoot.TransformDirection(Vector3.right);
            Vector3 localYWorld = rotatedLootVfxRoot.TransformDirection(Vector3.up);
            Vector3 localZWorld = rotatedLootVfxRoot.TransformDirection(Vector3.forward);

            float xAlignment = Mathf.Abs(Vector3.Dot(localXWorld.normalized, towardTarget));
            float yAlignment = Mathf.Abs(Vector3.Dot(localYWorld.normalized, towardTarget));
            float zAlignment = Mathf.Abs(Vector3.Dot(localZWorld.normalized, towardTarget));
            Vector3 scale = _baseChildLocalScale;
            float multiplier = distance / referenceBeamLength;

            if (xAlignment >= yAlignment && xAlignment >= zAlignment)
                scale.x *= multiplier;
            else if (yAlignment >= zAlignment)
                scale.y *= multiplier;
            else
                scale.z *= multiplier;

            rotatedLootVfxRoot.localScale = scale;
        }

        private void ApplyRemedyTint(Color remedyColor)
        {
            for (int i = 0; i < _particleSystems.Length; i++)
            {
                ParticleSystem particleSystem = _particleSystems[i];
                if (particleSystem == null)
                    continue;

                ParticleSystem.MainModule main = particleSystem.main;
                main.startColor = _startColorTintCaches[i].Apply(remedyColor);
            }
        }

        private static Color TintToRemedyHue(Color source, Color remedyColor)
        {
            float brightness = Mathf.Max(source.r, Mathf.Max(source.g, source.b));
            return new Color(remedyColor.r * brightness, remedyColor.g * brightness, remedyColor.b * brightness, source.a);
        }

        private sealed class StartColorTintCache
        {
            private readonly ParticleSystem.MinMaxGradient _original;
            private readonly GradientTintBuffer _gradient;
            private readonly GradientTintBuffer _gradientMin;
            private readonly GradientTintBuffer _gradientMax;

            public StartColorTintCache(ParticleSystem.MinMaxGradient original)
            {
                _original = original;
                switch (original.mode)
                {
                    case ParticleSystemGradientMode.Gradient:
                    case ParticleSystemGradientMode.RandomColor:
                        _gradient = new GradientTintBuffer(original.gradient);
                        break;
                    case ParticleSystemGradientMode.TwoGradients:
                        _gradientMin = new GradientTintBuffer(original.gradientMin);
                        _gradientMax = new GradientTintBuffer(original.gradientMax);
                        break;
                }
            }

            public ParticleSystem.MinMaxGradient Apply(Color remedyColor)
            {
                switch (_original.mode)
                {
                    case ParticleSystemGradientMode.TwoColors:
                        return new ParticleSystem.MinMaxGradient(
                            TintToRemedyHue(_original.colorMin, remedyColor),
                            TintToRemedyHue(_original.colorMax, remedyColor));
                    case ParticleSystemGradientMode.Gradient:
                        return new ParticleSystem.MinMaxGradient(_gradient.Apply(remedyColor));
                    case ParticleSystemGradientMode.RandomColor:
                        ParticleSystem.MinMaxGradient randomColor =
                            new ParticleSystem.MinMaxGradient(_gradient.Apply(remedyColor));
                        randomColor.mode = ParticleSystemGradientMode.RandomColor;
                        return randomColor;
                    case ParticleSystemGradientMode.TwoGradients:
                        return new ParticleSystem.MinMaxGradient(
                            _gradientMin.Apply(remedyColor),
                            _gradientMax.Apply(remedyColor));
                    default:
                        return new ParticleSystem.MinMaxGradient(TintToRemedyHue(_original.color, remedyColor));
                }
            }
        }

        private sealed class GradientTintBuffer
        {
            private readonly Gradient _tintedGradient;
            private readonly GradientColorKey[] _sourceColorKeys;
            private readonly GradientColorKey[] _tintedColorKeys;
            private readonly GradientAlphaKey[] _alphaKeys;

            public GradientTintBuffer(Gradient source)
            {
                if (source == null)
                    source = new Gradient();

                _sourceColorKeys = source.colorKeys;
                _tintedColorKeys = (GradientColorKey[])_sourceColorKeys.Clone();
                _alphaKeys = source.alphaKeys;
                _tintedGradient = new Gradient { mode = source.mode };
            }

            public Gradient Apply(Color remedyColor)
            {
                for (int i = 0; i < _sourceColorKeys.Length; i++)
                {
                    GradientColorKey key = _sourceColorKeys[i];
                    key.color = TintToRemedyHue(key.color, remedyColor);
                    _tintedColorKeys[i] = key;
                }

                _tintedGradient.SetKeys(_tintedColorKeys, _alphaKeys);
                return _tintedGradient;
            }
        }

        private void CacheParticleLayers()
        {
            Transform searchRoot = rotatedLootVfxRoot != null ? rotatedLootVfxRoot : aimPivot;
            if (searchRoot == null)
                return;

            _particleSystems = searchRoot.GetComponentsInChildren<ParticleSystem>(true);
            _particleBuffers = new ParticleSystem.Particle[_particleSystems.Length][];
            _startColorTintCaches = new StartColorTintCache[_particleSystems.Length];
            _isMovingEmitter = new bool[_particleSystems.Length];

            for (int i = 0; i < _particleSystems.Length; i++)
            {
                ParticleSystem particleSystem = _particleSystems[i];
                if (particleSystem == null)
                    continue;

                ParticleSystem.MainModule main = particleSystem.main;
                main.playOnAwake = false;
                if (enforceHierarchyScalingMode)
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;

                _startColorTintCaches[i] = new StartColorTintCache(main.startColor);
                _isMovingEmitter[i] = HasParticleTravel(particleSystem, main);
                if (_isMovingEmitter[i])
                    _particleBuffers[i] = new ParticleSystem.Particle[Mathf.Max(1, main.maxParticles)];

                ParticleSystem.VelocityOverLifetimeModule velocity = particleSystem.velocityOverLifetime;
                if (velocity.enabled)
                    velocity.space = ParticleSystemSimulationSpace.Local;
            }
        }

        private static bool HasParticleTravel(ParticleSystem particleSystem, ParticleSystem.MainModule main)
        {
            if (CurveHasMagnitude(main.startSpeed))
                return true;

            ParticleSystem.VelocityOverLifetimeModule velocity = particleSystem.velocityOverLifetime;
            if (!velocity.enabled)
                return false;

            return CurveHasMagnitude(velocity.x) || CurveHasMagnitude(velocity.y) || CurveHasMagnitude(velocity.z) ||
                   CurveHasMagnitude(velocity.radial);
        }

        private static float EstimateWorldTravelSpeed(ParticleSystem particleSystem, ParticleSystem.MainModule main)
        {
            Transform emitter = particleSystem.transform;
            // The Loot Drop asset's authored beam and travel direction use local +Y.
            float beamAxisScale = emitter.TransformVector(Vector3.up).magnitude;
            float startSpeed = Mathf.Max(Mathf.Abs(main.startSpeed.constantMin), Mathf.Abs(main.startSpeed.constantMax));
            float speed = startSpeed * beamAxisScale;
            ParticleSystem.VelocityOverLifetimeModule velocity = particleSystem.velocityOverLifetime;
            if (velocity.enabled)
            {
                float x = Mathf.Max(Mathf.Abs(velocity.x.constantMin), Mathf.Abs(velocity.x.constantMax));
                float y = Mathf.Max(Mathf.Abs(velocity.y.constantMin), Mathf.Abs(velocity.y.constantMax));
                float z = Mathf.Max(Mathf.Abs(velocity.z.constantMin), Mathf.Abs(velocity.z.constantMax));
                float radial = Mathf.Max(Mathf.Abs(velocity.radial.constantMin), Mathf.Abs(velocity.radial.constantMax));
                Vector3 worldVelocity = emitter.TransformVector(new Vector3(x, y, z));
                speed += worldVelocity.magnitude + radial * beamAxisScale;
            }

            return Mathf.Max(speed, 0.01f);
        }

        private static bool CurveHasMagnitude(ParticleSystem.MinMaxCurve curve)
        {
            return Mathf.Abs(curve.constantMin) > 0.02f || Mathf.Abs(curve.constantMax) > 0.02f;
        }

        private void RebuildAnchorLookup()
        {
            _anchorMap.Clear();
            if (organAnchors == null)
                return;

            for (int i = 0; i < organAnchors.Length; i++)
            {
                string id = organAnchors[i].organId;
                Transform anchor = organAnchors[i].anchorTransform;
                if (!string.IsNullOrWhiteSpace(id) && anchor != null)
                    _anchorMap[id.Trim()] = anchor;
            }
        }
    }
}
