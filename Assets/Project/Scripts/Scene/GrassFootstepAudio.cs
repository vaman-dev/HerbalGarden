using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>
    /// Loops the configured grass-walk recording while the XR Origin is moving
    /// horizontally and its CharacterController is on a walkable surface.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class GrassFootstepAudio : MonoBehaviour
    {
        [Header("XR Origin")]
        [SerializeField] private CharacterController characterController;

        [Header("Grass Footsteps")]
        [SerializeField] private AudioSource footstepsSource;
        [SerializeField] private AudioClip grassWalkClip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;
        [SerializeField, Min(0f)] private float minimumMoveSpeed = 0.15f;
        [SerializeField, Min(0f)] private float maximumMoveSpeed = 6f;

        [Header("Ground Detection")]
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Min(0.01f)] private float groundProbeDistance = 0.2f;

        private Vector3 _previousPosition;
        private bool _hasPositionSample;

        private void Reset()
        {
            characterController = GetComponent<CharacterController>();
            footstepsSource = GetComponent<AudioSource>();
        }

        private void Awake()
        {
            if (characterController == null)
                characterController = GetComponent<CharacterController>();

            if (footstepsSource == null)
                footstepsSource = GetComponent<AudioSource>();

            if (footstepsSource == null)
                footstepsSource = gameObject.AddComponent<AudioSource>();

            ConfigureAudioSource();
            SamplePosition();
        }

        private void OnEnable()
        {
            SamplePosition();
        }

        private void OnDisable()
        {
            if (footstepsSource != null && footstepsSource.isPlaying)
                footstepsSource.Stop();

            _hasPositionSample = false;
        }

        private void OnValidate()
        {
            volume = Mathf.Clamp01(volume);
            minimumMoveSpeed = Mathf.Max(0f, minimumMoveSpeed);
            maximumMoveSpeed = Mathf.Max(minimumMoveSpeed, maximumMoveSpeed);
            groundProbeDistance = Mathf.Max(0.01f, groundProbeDistance);

            if (footstepsSource != null)
                ConfigureAudioSource();
        }

        private void Update()
        {
            Vector3 currentPosition = transform.position;
            if (!_hasPositionSample)
            {
                _previousPosition = currentPosition;
                _hasPositionSample = true;
                return;
            }

            float deltaTime = Time.deltaTime;
            Vector3 displacement = currentPosition - _previousPosition;
            _previousPosition = currentPosition;

            if (footstepsSource == null || grassWalkClip == null || characterController == null || deltaTime <= 0f)
            {
                StopFootsteps();
                return;
            }

            displacement.y = 0f;
            float horizontalSpeed = displacement.magnitude / deltaTime;
            bool movingAtWalkingSpeed = horizontalSpeed >= minimumMoveSpeed && horizontalSpeed <= maximumMoveSpeed;
            bool shouldPlay = movingAtWalkingSpeed && IsGrounded();

            if (shouldPlay)
            {
                if (footstepsSource.clip != grassWalkClip)
                    footstepsSource.clip = grassWalkClip;

                if (!footstepsSource.isPlaying)
                    footstepsSource.Play();
            }
            else
            {
                StopFootsteps();
            }
        }

        private bool IsGrounded()
        {
            if (characterController.isGrounded)
                return true;

            Bounds bounds = characterController.bounds;
            Vector3 origin = bounds.center;
            origin.y = bounds.min.y + 0.04f;
            return Physics.Raycast(
                origin,
                Vector3.down,
                groundProbeDistance,
                groundLayers,
                QueryTriggerInteraction.Ignore);
        }

        private void SamplePosition()
        {
            _previousPosition = transform.position;
            _hasPositionSample = true;
        }

        private void ConfigureAudioSource()
        {
            footstepsSource.playOnAwake = false;
            footstepsSource.loop = true;
            footstepsSource.spatialBlend = 1f;
            footstepsSource.volume = volume;
            footstepsSource.rolloffMode = AudioRolloffMode.Linear;
            footstepsSource.minDistance = 0.5f;
            footstepsSource.maxDistance = 5f;

            if (grassWalkClip != null)
                footstepsSource.clip = grassWalkClip;
        }

        private void StopFootsteps()
        {
            if (footstepsSource != null && footstepsSource.isPlaying)
                footstepsSource.Stop();
        }
    }
}
