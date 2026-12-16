using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Owns the shared ambient music and one-shot interaction audio channels.</summary>
    [DisallowMultipleComponent]
    public sealed class SoundManager : MonoBehaviour
    {
        private enum BrewAudioState
        {
            Idle,
            FadingIn,
            Playing,
            FadingOut
        }

        public static SoundManager Instance { get; private set; }

        [Header("Lifecycle")]
        [SerializeField] private bool persistAcrossScenes = true;

        [Header("Background Music")]
        [SerializeField] private AudioSource bgAudioSource;
        [SerializeField] private AudioClip bgMusicClip;
        [SerializeField] private bool playBgOnStart = true;
        [SerializeField, Range(0f, 1f)] private float bgVolume = 0.40f;
        [Tooltip("A slightly reduced pitch keeps long ambient tracks gentle.")]
        [SerializeField, Range(0.5f, 1.2f)] private float bgPitch = 0.88f;

        [Header("One-Shot SFX Channel")]
        [SerializeField] private AudioSource sfxAudioSource;

        [Header("Herb Grab")]
        [SerializeField] private AudioClip herbGrabClip;
        [SerializeField, Range(0f, 1f)] private float herbGrabVolume = 0.85f;
        [SerializeField, Range(0.7f, 1.3f)] private float herbGrabBasePitch = 1f;

        [Header("Remedy Grab")]
        [SerializeField] private AudioClip remedyGrabClip;
        [SerializeField, Range(0f, 1f)] private float remedyGrabVolume = 0.90f;
        [SerializeField, Range(0.7f, 1.3f)] private float remedyGrabBasePitch = 1.02f;

        [Header("SFX Variation")]
        [SerializeField, Range(0f, 0.1f)] private float sfxPitchJitter = 0.03f;

        [Header("Brewing Sound")]
        [SerializeField] private AudioSource brewingAudioSource;
        [Tooltip("Assign the brewing clip from Assets/Project/Sound's/BrewingSound.")]
        [SerializeField] private AudioClip brewingClip;
        [SerializeField, Range(0f, 1f)] private float brewingVolume = 0.75f;
        [Tooltip("Keep at 1.0 for natural playback speed. The brew timer never changes pitch.")]
        [SerializeField, Range(0.5f, 1.25f)] private float brewingPitch = 1f;
        [SerializeField, Range(0f, 1f)] private float brewingSpatialBlend = 1f;

        [Header("Brewing Timer and Fades")]
        [Tooltip("Brews shorter than this duration do not play the brewing sound.")]
        [SerializeField, Min(0f)] private float minBrewDurationForSound = 0.75f;
        [SerializeField, Min(0f)] private float brewingFadeInDuration = 0.15f;
        [SerializeField, Min(0f)] private float brewingFadeOutDuration = 0.25f;

        private BrewAudioState _brewAudioState;
        private float _brewRemainingTimer;
        private float _brewFadeTimer;
        private float _brewFadeStartVolume;
        private float _activeFadeInDuration;
        private float _activeFadeOutDuration;

        public bool IsBrewingSoundActive => _brewAudioState != BrewAudioState.Idle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance()
        {
            // SubsystemRegistration runs even when Enter Play Mode has domain reload disabled.
            Instance = null;
        }

        private void OnEnable()
        {
            // Claim only when no enabled manager currently owns the service,
            // including re-enable. Disable only this component if another owner
            // took over while this one was disabled; do not destroy its GameObject.
            if (Instance == null)
                Instance = this;
            else if (Instance != this)
                enabled = false;
        }

        private void OnDisable()
        {
            StopBrewingSoundImmediate();

            if (Instance == this)
                Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsureAudioSources();
            ApplyBackgroundSettings();

            // Unity only preserves root GameObjects across scene changes. Keep authored
            // hierarchy intact and make the limitation explicit instead of reparenting.
            if (persistAcrossScenes)
            {
                if (transform.parent == null)
                    DontDestroyOnLoad(gameObject);
                else
                    Debug.LogWarning("SoundManager is parented, so it cannot persist across scenes. " +
                                     "Place it on a root GameObject or disable Persist Across Scenes.", this);
            }
        }

        private void Start()
        {
            if (playBgOnStart && bgMusicClip != null)
                PlayBackgroundMusic();
        }

        private void OnValidate()
        {
            bgVolume = Mathf.Clamp01(bgVolume);
            bgPitch = Mathf.Clamp(bgPitch, 0.5f, 1.2f);
            herbGrabVolume = Mathf.Clamp01(herbGrabVolume);
            remedyGrabVolume = Mathf.Clamp01(remedyGrabVolume);
            sfxPitchJitter = Mathf.Clamp(sfxPitchJitter, 0f, 0.1f);
            brewingVolume = Mathf.Clamp01(brewingVolume);
            brewingPitch = Mathf.Clamp(brewingPitch, 0.5f, 1.25f);
            brewingSpatialBlend = Mathf.Clamp01(brewingSpatialBlend);
            minBrewDurationForSound = Mathf.Max(0f, IsFiniteDuration(minBrewDurationForSound) ? minBrewDurationForSound : 0f);
            brewingFadeInDuration = Mathf.Max(0f, IsFiniteDuration(brewingFadeInDuration) ? brewingFadeInDuration : 0f);
            brewingFadeOutDuration = Mathf.Max(0f, IsFiniteDuration(brewingFadeOutDuration) ? brewingFadeOutDuration : 0f);
            ApplyBackgroundSettings();
            ApplyBrewingAudioSettings();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void PlayBackgroundMusic()
        {
            if (bgAudioSource == null || bgMusicClip == null)
                return;

            ApplyBackgroundSettings();
            if (bgAudioSource.clip != bgMusicClip)
                bgAudioSource.clip = bgMusicClip;

            if (!bgAudioSource.isPlaying)
                bgAudioSource.Play();
        }

        public void StopBackgroundMusic()
        {
            if (bgAudioSource != null && bgAudioSource.isPlaying)
                bgAudioSource.Stop();
        }

        public void SetBackgroundPitch(float pitch)
        {
            bgPitch = Mathf.Clamp(pitch, 0.5f, 1.2f);
            if (bgAudioSource != null)
                bgAudioSource.pitch = bgPitch;
        }

        public void SetBackgroundVolume(float volume)
        {
            bgVolume = Mathf.Clamp01(volume);
            if (bgAudioSource != null)
                bgAudioSource.volume = bgVolume;
        }

        /// <summary>
        /// Starts brewing audio after the mixer has accepted a brew. Short or invalid
        /// durations, and missing audio configuration, leave the channel idle.
        /// </summary>
        public void StartBrewingSound(float brewDuration)
        {
            if (!IsFiniteDuration(brewDuration) || brewDuration <= 0f ||
                brewDuration < minBrewDurationForSound || brewingClip == null ||
                brewingClip.length <= 0f || brewingAudioSource == null)
            {
                StopBrewingSoundImmediate();
                return;
            }

            _activeFadeInDuration = Mathf.Min(brewingFadeInDuration, brewDuration * 0.35f);
            _activeFadeOutDuration = Mathf.Min(brewingFadeOutDuration, brewDuration * 0.35f);
            _brewRemainingTimer = brewDuration;
            _brewFadeTimer = 0f;
            _brewFadeStartVolume = 0f;

            brewingAudioSource.Stop();
            brewingAudioSource.clip = brewingClip;
            brewingAudioSource.loop = true;
            brewingAudioSource.pitch = brewingPitch;
            brewingAudioSource.spatialBlend = brewingSpatialBlend;
            brewingAudioSource.volume = 0f;
            brewingAudioSource.Play();

            if (_activeFadeInDuration > 0.001f)
            {
                _brewAudioState = BrewAudioState.FadingIn;
            }
            else
            {
                brewingAudioSource.volume = brewingVolume;
                _brewAudioState = BrewAudioState.Playing;
            }
        }

        /// <summary>Fades out audio on completion or cancellation of an accepted brew.</summary>
        public void StopBrewingSound()
        {
            if (_brewAudioState == BrewAudioState.Idle || _brewAudioState == BrewAudioState.FadingOut)
                return;

            if (brewingAudioSource == null || !brewingAudioSource.isPlaying || _activeFadeOutDuration <= 0.001f)
            {
                StopBrewingSoundImmediate();
                return;
            }

            _brewFadeStartVolume = brewingAudioSource.volume;
            _brewFadeTimer = 0f;
            _brewAudioState = BrewAudioState.FadingOut;
        }

        public void SetBrewingVolume(float normalizedVolume)
        {
            brewingVolume = Mathf.Clamp01(normalizedVolume);
            if (_brewAudioState == BrewAudioState.Playing && brewingAudioSource != null)
                brewingAudioSource.volume = brewingVolume;
        }

        public void PlayHerbGrabSound()
        {
            PlayOneShotInternal(herbGrabClip, herbGrabVolume, herbGrabBasePitch);
        }

        public void PlayRemedyGrabSound()
        {
            PlayOneShotInternal(remedyGrabClip, remedyGrabVolume, remedyGrabBasePitch);
        }

        public void PlayOneShot(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            PlayOneShotInternal(clip, volumeScale, pitch);
        }

        private void PlayOneShotInternal(AudioClip clip, float volumeScale, float basePitch)
        {
            if (clip == null || sfxAudioSource == null)
                return;

            float jitter = sfxPitchJitter > 0f
                ? Random.Range(-sfxPitchJitter, sfxPitchJitter)
                : 0f;
            sfxAudioSource.pitch = Mathf.Clamp(basePitch + jitter, 0.5f, 1.5f);
            sfxAudioSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        private void Update()
        {
            if (_brewAudioState == BrewAudioState.Idle)
                return;

            if (brewingAudioSource == null)
            {
                StopBrewingSoundImmediate();
                return;
            }

            float deltaTime = Mathf.Max(0f, Time.deltaTime);

            if (_brewAudioState == BrewAudioState.FadingOut)
            {
                AdvanceBrewingFadeOut(deltaTime);
                return;
            }

            _brewRemainingTimer -= deltaTime;
            if (_brewRemainingTimer <= _activeFadeOutDuration)
            {
                StopBrewingSound();
                if (_brewAudioState == BrewAudioState.FadingOut)
                    AdvanceBrewingFadeOut(deltaTime);
                return;
            }

            if (_brewAudioState == BrewAudioState.FadingIn)
            {
                _brewFadeTimer += deltaTime;
                float t = Mathf.Clamp01(_brewFadeTimer / _activeFadeInDuration);
                brewingAudioSource.volume = Mathf.Lerp(0f, brewingVolume, t);
                if (t >= 1f)
                    _brewAudioState = BrewAudioState.Playing;
            }
            else
            {
                brewingAudioSource.volume = brewingVolume;
                brewingAudioSource.pitch = brewingPitch;
            }
        }

        private void AdvanceBrewingFadeOut(float deltaTime)
        {
            _brewFadeTimer += deltaTime;
            float t = _activeFadeOutDuration <= 0.001f
                ? 1f
                : Mathf.Clamp01(_brewFadeTimer / _activeFadeOutDuration);
            brewingAudioSource.volume = Mathf.Lerp(_brewFadeStartVolume, 0f, t);

            if (t >= 1f)
                StopBrewingSoundImmediate();
        }

        private void StopBrewingSoundImmediate()
        {
            if (brewingAudioSource != null)
            {
                if (brewingAudioSource.isPlaying)
                    brewingAudioSource.Stop();

                brewingAudioSource.volume = 0f;
                brewingAudioSource.loop = false;
            }

            _brewRemainingTimer = 0f;
            _brewFadeTimer = 0f;
            _brewFadeStartVolume = 0f;
            _activeFadeInDuration = 0f;
            _activeFadeOutDuration = 0f;
            _brewAudioState = BrewAudioState.Idle;
        }

        private void EnsureAudioSources()
        {
            if (bgAudioSource == null)
                bgAudioSource = gameObject.AddComponent<AudioSource>();

            // A single AudioSource cannot independently retain the music and SFX
            // channel settings/pitch when one-shots overlap ambient playback.
            if (sfxAudioSource == bgAudioSource)
                sfxAudioSource = null;
            if (sfxAudioSource == null)
                sfxAudioSource = gameObject.AddComponent<AudioSource>();

            // Brewing needs its own persistent source so its loop, pitch and spatial
            // settings cannot alter background music or overlapping pickup one-shots.
            if (brewingAudioSource == bgAudioSource || brewingAudioSource == sfxAudioSource)
                brewingAudioSource = null;
            if (brewingAudioSource == null)
                brewingAudioSource = gameObject.AddComponent<AudioSource>();

            bgAudioSource.playOnAwake = false;
            bgAudioSource.loop = true;
            bgAudioSource.spatialBlend = 0f;

            sfxAudioSource.playOnAwake = false;
            sfxAudioSource.loop = false;
            sfxAudioSource.spatialBlend = 0f;

            ApplyBrewingAudioSettings();
        }

        private void ApplyBackgroundSettings()
        {
            if (bgAudioSource == null)
                return;

            bgAudioSource.loop = true;
            bgAudioSource.volume = bgVolume;
            bgAudioSource.pitch = bgPitch;
        }

        private void ApplyBrewingAudioSettings()
        {
            if (brewingAudioSource == null)
                return;

            brewingAudioSource.playOnAwake = false;
            brewingAudioSource.pitch = brewingPitch;
            brewingAudioSource.spatialBlend = brewingSpatialBlend;
            if (_brewAudioState == BrewAudioState.Idle)
            {
                brewingAudioSource.loop = false;
                brewingAudioSource.volume = 0f;
            }
        }

        private static bool IsFiniteDuration(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
