using UnityEngine;
using UnityEngine.Audio;

namespace HerbalGarden.Mixing
{
    /// <summary>
    /// Plays discrete footstep sounds based on horizontal XR Origin travel distance.
    /// Supports Audio Random Containers through AudioSource.resource and AudioClip arrays.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class VRPlayerFootstepController : MonoBehaviour
    {
        [SerializeField] private CharacterController characterController;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource primaryStepSource;
        [SerializeField] private AudioSource brushLayerSource;
        [Tooltip("Used when the primary source has no Audio Random Container resource.")]
        [SerializeField] private AudioClip[] grassClips;

        [Header("3-to-1 Stride Cadence")]
        [Tooltip("Distance represented by one internal VR movement step.")]
        [SerializeField, Min(0.05f)] private float vrStepDistance = 0.65f;
        [Tooltip("Number of internal VR movement steps per audible footstep.")]
        [SerializeField, Min(1)] private int vrStepsPerFootstep = 3;
        [Tooltip("Minimum time between audible steps, independent of movement speed.")]
        [SerializeField, Min(0f)] private float minSecondsBetweenSteps = 0.58f;
        [Tooltip("Trigger the first audible step after one movement unit, then use the full divider.")]
        [SerializeField] private bool responsiveFirstStep = true;
        [Tooltip("Wait until the previous primary footstep has finished before playing another.")]
        [SerializeField] private bool waitForPreviousStepToFinish = true;
        [SerializeField, Min(0f)] private float minMoveSpeed = 0.18f;
        [SerializeField, Min(0.1f)] private float referenceWalkSpeed = 1.8f;
        [SerializeField, Min(0.1f)] private float teleportDistance = 1.5f;

        [Header("Per-Step Variation")]
        [SerializeField, Range(0f, 1f)] private float baseVolume = 0.55f;
        [SerializeField] private Vector2 pitchJitterRange = new Vector2(0.94f, 1.06f);
        [SerializeField] private Vector2 volumeJitterRange = new Vector2(0.90f, 1.08f);
        [SerializeField] private float leftFootPitchBias = -0.025f;
        [SerializeField] private float rightFootPitchBias = 0.025f;
        [SerializeField] private float leftFootVolumeBias = 1.04f;
        [SerializeField] private float rightFootVolumeBias = 0.96f;

        [Header("Delayed Grass Brush")]
        [SerializeField] private bool enableFoliageBrushLayer = true;
        [SerializeField, Range(0f, 1f)] private float brushLayerVolumeScale = 0.48f;
        [SerializeField] private float brushLayerPitchOffset = 0.09f;
        [Tooltip("Brush delay at fast and slow walking speeds, in seconds.")]
        [SerializeField] private Vector2 brushDelayMinMax = new Vector2(0.022f, 0.048f);

        private Vector3 _lastHorizontalPosition;
        private float _accumulatedDistance;
        private int _completedVrSteps;
        private float _lastAudibleStepTime = -10f;
        private bool _isLeftFoot = true;
        private int[] _shuffleIndices;
        private int _shuffleCursor;
        private int _lastPlayedClipIndex = -1;
        private bool _hasPendingBrush;
        private float _brushTriggerTime;
        private float _pendingBrushVolume;
        private float _pendingBrushPitch;
        private AudioClip _pendingBrushClip;

        private void Reset()
        {
            characterController = GetComponent<CharacterController>();
            primaryStepSource = GetComponent<AudioSource>();
            RebuildShuffleBag();
        }

        private void Awake()
        {
            if (characterController == null)
                characterController = GetComponent<CharacterController>();
            EnsureAudioSources();
            RebuildShuffleBag();
            ResetStrideSample();
        }

        private void OnEnable()
        {
            ResetStrideSample();
            _hasPendingBrush = false;
        }

        private void OnDisable()
        {
            _hasPendingBrush = false;
            StopSource(primaryStepSource);
            StopSource(brushLayerSource);
        }

        private void OnValidate()
        {
            vrStepDistance = Mathf.Max(0.05f, vrStepDistance);
            vrStepsPerFootstep = Mathf.Max(1, vrStepsPerFootstep);
            minSecondsBetweenSteps = Mathf.Max(0f, minSecondsBetweenSteps);
            minMoveSpeed = Mathf.Max(0f, minMoveSpeed);
            referenceWalkSpeed = Mathf.Max(0.1f, referenceWalkSpeed);
            teleportDistance = Mathf.Max(0.1f, teleportDistance);
            baseVolume = Mathf.Clamp01(baseVolume);
            brushLayerVolumeScale = Mathf.Clamp01(brushLayerVolumeScale);
            brushDelayMinMax.x = Mathf.Max(0f, brushDelayMinMax.x);
            brushDelayMinMax.y = Mathf.Max(brushDelayMinMax.x, brushDelayMinMax.y);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            Vector3 currentPosition = GetHorizontalPosition();
            float frameDistance = Vector3.Distance(currentPosition, _lastHorizontalPosition);
            _lastHorizontalPosition = currentPosition;

            if (deltaTime <= 0.00001f)
                return;

            if (frameDistance > teleportDistance)
            {
                ResetStrideAndCancelBrush();
                return;
            }

            float speed = frameDistance / deltaTime;
            if (speed < minMoveSpeed || !IsGrounded())
            {
                ResetStrideAndCancelBrush();
                return;
            }

            if (_hasPendingBrush && Time.time >= _brushTriggerTime)
            {
                _hasPendingBrush = false;
                PlayBrushLayerNow();
            }

            float stepUnit = Mathf.Max(0.05f, vrStepDistance);
            int requiredSteps = Mathf.Max(1, vrStepsPerFootstep);

            // If distance reached the threshold while playback/cooldown blocked it,
            // release exactly one step as soon as the guard clears. No extra distance
            // is needed and no additional steps can accumulate behind this one.
            if (_completedVrSteps >= requiredSteps && CanPlayFootstep())
            {
                _completedVrSteps = 0;
                _lastAudibleStepTime = Time.time;
                TriggerFootstep(speed);
            }

            _accumulatedDistance += frameDistance;
            while (_accumulatedDistance >= stepUnit)
            {
                _accumulatedDistance -= stepUnit;
                if (_completedVrSteps < requiredSteps)
                    _completedVrSteps++;

                if (_completedVrSteps < requiredSteps)
                    continue;

                if (CanPlayFootstep())
                {
                    _completedVrSteps = 0;
                    _lastAudibleStepTime = Time.time;
                    TriggerFootstep(speed);
                }
                else
                {
                    // Hold at the threshold while blocked. Movement during cooldown or
                    // playback cannot queue extra steps that burst afterward.
                    _completedVrSteps = requiredSteps;
                }
            }
        }

        private bool CanPlayFootstep()
        {
            if (primaryStepSource == null || Time.time - _lastAudibleStepTime < minSecondsBetweenSteps)
                return false;

            return !waitForPreviousStepToFinish || !primaryStepSource.isPlaying;
        }

        private void TriggerFootstep(float currentSpeed)
        {
            if (primaryStepSource == null)
                return;

            bool isLeftFoot = _isLeftFoot;
            _isLeftFoot = !_isLeftFoot;

            float footPitchBias = isLeftFoot ? leftFootPitchBias : rightFootPitchBias;
            float footVolumeBias = isLeftFoot ? leftFootVolumeBias : rightFootVolumeBias;
            float pitch = Mathf.Clamp(Random.Range(pitchJitterRange.x, pitchJitterRange.y) + footPitchBias, 0.65f, 1.45f);
            float speedGain = Mathf.Lerp(0.85f, 1.12f, Mathf.Clamp01(currentSpeed / referenceWalkSpeed));
            float volume = Mathf.Clamp01(baseVolume * Random.Range(volumeJitterRange.x, volumeJitterRange.y) * footVolumeBias * speedGain);

            AudioResource resource = primaryStepSource.resource;
            if (resource != null && !(resource is AudioClip))
            {
                primaryStepSource.pitch = pitch;
                primaryStepSource.volume = volume;
                primaryStepSource.Play();
                ScheduleBrushLayer(GetNextShuffledClip(), volume, pitch, currentSpeed);
                return;
            }

            AudioClip clip = GetNextShuffledClip();
            if (clip == null && resource is AudioClip resourceClip)
                clip = resourceClip;
            if (clip == null)
                return;

            primaryStepSource.pitch = pitch;
            primaryStepSource.PlayOneShot(clip, volume);
            ScheduleBrushLayer(clip, volume, pitch, currentSpeed);
        }

        private void ScheduleBrushLayer(AudioClip clip, float stepVolume, float stepPitch, float currentSpeed)
        {
            if (!enableFoliageBrushLayer || brushLayerSource == null)
                return;

            float speed01 = Mathf.Clamp01(currentSpeed / referenceWalkSpeed);
            float delay = Mathf.Lerp(brushDelayMinMax.y, brushDelayMinMax.x, speed01);
            _pendingBrushClip = clip;
            _pendingBrushVolume = Mathf.Clamp01(stepVolume * brushLayerVolumeScale);
            _pendingBrushPitch = Mathf.Clamp(stepPitch + brushLayerPitchOffset + Random.Range(-0.02f, 0.02f), 0.7f, 1.5f);
            _brushTriggerTime = Time.time + delay;
            _hasPendingBrush = true;
        }

        private void PlayBrushLayerNow()
        {
            if (brushLayerSource == null)
                return;

            brushLayerSource.pitch = _pendingBrushPitch;
            AudioResource resource = brushLayerSource.resource;
            if (resource != null && !(resource is AudioClip))
            {
                brushLayerSource.volume = _pendingBrushVolume;
                brushLayerSource.Play();
            }
            else if (_pendingBrushClip != null)
            {
                brushLayerSource.PlayOneShot(_pendingBrushClip, _pendingBrushVolume);
            }
        }

        private AudioClip GetNextShuffledClip()
        {
            if (grassClips == null || grassClips.Length == 0)
                return null;
            if (grassClips.Length == 1)
                return grassClips[0];

            if (_shuffleIndices == null || _shuffleIndices.Length != grassClips.Length)
                RebuildShuffleBag();
            if (_shuffleCursor >= _shuffleIndices.Length)
                ReshuffleBag();

            int clipIndex = _shuffleIndices[_shuffleCursor++];
            _lastPlayedClipIndex = clipIndex;
            return grassClips[clipIndex];
        }

        private void RebuildShuffleBag()
        {
            int count = grassClips == null ? 0 : grassClips.Length;
            if (count == 0)
            {
                _shuffleIndices = System.Array.Empty<int>();
                _shuffleCursor = 0;
                return;
            }

            _shuffleIndices = new int[count];
            for (int i = 0; i < count; i++)
                _shuffleIndices[i] = i;
            ReshuffleBag();
        }

        private void ReshuffleBag()
        {
            int count = _shuffleIndices.Length;
            for (int i = count - 1; i > 0; i--)
            {
                int swapIndex = Random.Range(0, i + 1);
                (_shuffleIndices[i], _shuffleIndices[swapIndex]) = (_shuffleIndices[swapIndex], _shuffleIndices[i]);
            }

            if (count > 1 && _shuffleIndices[0] == _lastPlayedClipIndex)
            {
                int swapIndex = Random.Range(1, count);
                (_shuffleIndices[0], _shuffleIndices[swapIndex]) = (_shuffleIndices[swapIndex], _shuffleIndices[0]);
            }

            _shuffleCursor = 0;
        }

        private bool IsGrounded()
        {
            if (characterController == null)
                return false;
            if (characterController.isGrounded)
                return true;

            Bounds bounds = characterController.bounds;
            Vector3 origin = bounds.center;
            origin.y = bounds.min.y + 0.04f;
            return Physics.Raycast(origin, Vector3.down, 0.2f, ~0, QueryTriggerInteraction.Ignore);
        }

        private Vector3 GetHorizontalPosition()
        {
            Vector3 position = transform.position;
            position.y = 0f;
            return position;
        }

        private void ResetStrideSample()
        {
            _lastHorizontalPosition = GetHorizontalPosition();
            _accumulatedDistance = 0f;
            _completedVrSteps = responsiveFirstStep && vrStepsPerFootstep > 1
                ? vrStepsPerFootstep - 1
                : 0;
            _lastAudibleStepTime = -10f;
        }

        private void ResetStrideAndCancelBrush()
        {
            _accumulatedDistance = 0f;
            _completedVrSteps = responsiveFirstStep && vrStepsPerFootstep > 1
                ? vrStepsPerFootstep - 1
                : 0;
            _lastAudibleStepTime = -10f;
            _hasPendingBrush = false;
        }

        private void EnsureAudioSources()
        {
            if (primaryStepSource == null)
                primaryStepSource = GetComponent<AudioSource>();
            if (primaryStepSource == null)
                primaryStepSource = gameObject.AddComponent<AudioSource>();
            if (brushLayerSource == null)
                brushLayerSource = gameObject.AddComponent<AudioSource>();

            ConfigureFootstepSource(primaryStepSource);
            ConfigureFootstepSource(brushLayerSource);
        }

        private static void ConfigureFootstepSource(AudioSource source)
        {
            if (source == null)
                return;
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.5f;
            source.maxDistance = 5f;
        }

        private static void StopSource(AudioSource source)
        {
            if (source != null && source.isPlaying)
                source.Stop();
        }
    }
}
