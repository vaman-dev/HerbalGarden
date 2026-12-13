using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Owns the shared ambient music and one-shot interaction audio channels.</summary>
    [DisallowMultipleComponent]
    public sealed class SoundManager : MonoBehaviour
    {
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
            ApplyBackgroundSettings();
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

            bgAudioSource.playOnAwake = false;
            bgAudioSource.loop = true;
            bgAudioSource.spatialBlend = 0f;

            sfxAudioSource.playOnAwake = false;
            sfxAudioSource.loop = false;
            sfxAudioSource.spatialBlend = 0f;
        }

        private void ApplyBackgroundSettings()
        {
            if (bgAudioSource == null)
                return;

            bgAudioSource.loop = true;
            bgAudioSource.volume = bgVolume;
            bgAudioSource.pitch = bgPitch;
        }
    }
}
