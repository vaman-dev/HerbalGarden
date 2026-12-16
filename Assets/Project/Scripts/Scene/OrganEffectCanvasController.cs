using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace HerbalGarden.Mixing
{
    /// <summary>Displays authored organ information and an optional looping video on a world-space canvas.</summary>
    [DisallowMultipleComponent]
    public sealed class OrganEffectCanvasController : MonoBehaviour
    {
        [Header("Data Source")]
        [SerializeField] private OrganEffectCatalogSO organCatalog;

        [Header("World-Space Canvas")]
        [SerializeField] private Canvas targetCanvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField, Min(0.01f)] private float fadeSpeed = 10f;

        [Header("Organ Information")]
        [SerializeField] private TMP_Text organTitleText;
        [SerializeField] private Image headerAccentImage;
        [SerializeField] private TMP_Text whatItDoesText;
        [SerializeField] private TMP_Text howItWorksText;
        [SerializeField] private TMP_Text propertiesText;

        [Header("Optional Effect Video")]
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private RawImage videoDisplayImage;
        [Tooltip("Optional viewport parent to hide when there is no clip. Keep this separate from this controller and the VideoPlayer.")]
        [SerializeField] private GameObject videoContainerRoot;
        [SerializeField, Min(128)] private int renderTextureWidth = 512;
        [SerializeField, Min(128)] private int renderTextureHeight = 288;

        private readonly StringBuilder propertiesBuilder = new StringBuilder(256);
        private RenderTexture videoRenderTexture;
        private VideoClip requestedVideoClip;
        private bool isVisible;
        private float targetAlpha;

        private void Reset()
        {
            ResolveReferences();
        }

        private void Awake()
        {
            ResolveReferences();
            SetupVideoPipeline();
            HideImmediate();
        }

        private void OnEnable()
        {
            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted -= HandleVideoPrepared;
                videoPlayer.prepareCompleted += HandleVideoPrepared;
            }
        }

        private void OnDisable()
        {
            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted -= HandleVideoPrepared;
                videoPlayer.Stop();
            }

            HideImmediate();
        }

        private void OnDestroy()
        {
            ReleaseVideoTexture();
        }

        private void OnValidate()
        {
            fadeSpeed = Mathf.Max(0.01f, fadeSpeed);
            renderTextureWidth = Mathf.Clamp(renderTextureWidth, 128, 1920);
            renderTextureHeight = Mathf.Clamp(renderTextureHeight, 128, 1080);

            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void LateUpdate()
        {
            if (targetCanvas == null || !targetCanvas.enabled || canvasGroup == null)
                return;

            canvasGroup.alpha = Mathf.MoveTowards(
                canvasGroup.alpha,
                targetAlpha,
                fadeSpeed * Time.unscaledDeltaTime);

            if (!isVisible && canvasGroup.alpha <= 0.001f)
            {
                canvasGroup.alpha = 0f;
                targetCanvas.enabled = false;
            }
        }

        /// <summary>Shows a unique organ-level profile. Ambiguous recipe-specific profiles require a direct asset reference.</summary>
        public bool ShowForOrgan(string organId)
        {
            if (organCatalog == null || !organCatalog.TryGetUniqueByTargetOrganId(organId, out OrganEffectInfoSO info) || info == null)
            {
                HideCanvas();
                Debug.LogWarning($"[OrganEffectCanvas] No unique organ effect profile is registered for '{organId}'.", this);
                return false;
            }

            return ShowEffect(info);
        }

        /// <summary>Shows an authored effect profile directly without a catalog lookup.</summary>
        public bool ShowEffect(OrganEffectInfoSO info)
        {
            if (info == null)
            {
                HideCanvas();
                return false;
            }

            BindInfo(info);
            isVisible = true;
            targetAlpha = 1f;

            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (targetCanvas != null)
                targetCanvas.enabled = true;

            return true;
        }

        /// <summary>Starts the hide transition and stops video decoding immediately.</summary>
        public void HideCanvas()
        {
            isVisible = false;
            targetAlpha = 0f;
            StopVideo();
            ReleaseVideoTexture();
            SetVideoViewportVisible(false);

            if (canvasGroup == null && targetCanvas != null)
                targetCanvas.enabled = false;
        }

        private void ResolveReferences()
        {
            if (targetCanvas == null)
                targetCanvas = GetComponentInChildren<Canvas>(true);
            if (canvasGroup == null && targetCanvas != null)
                canvasGroup = targetCanvas.GetComponent<CanvasGroup>();
            if (videoPlayer == null)
                videoPlayer = GetComponentInChildren<VideoPlayer>(true);
            if (videoDisplayImage == null)
                videoDisplayImage = GetComponentInChildren<RawImage>(true);
        }

        private void BindInfo(OrganEffectInfoSO info)
        {
            if (organTitleText != null)
                organTitleText.text = info.OrganTitle;
            if (headerAccentImage != null)
                headerAccentImage.color = info.AccentColor;
            if (whatItDoesText != null)
                whatItDoesText.text = info.WhatItDoes;
            if (howItWorksText != null)
                howItWorksText.text = info.HowItWorks;

            BindProperties(info);
            BindVideo(info.RealLifeEffectVideo, info.VideoPlaybackSpeed);
        }

        private void BindProperties(OrganEffectInfoSO info)
        {
            if (propertiesText == null)
                return;

            propertiesBuilder.Clear();
            var entries = info.Properties;
            if (entries != null && entries.Count > 0)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (i > 0)
                        propertiesBuilder.Append('\n');

                    OrganPropertyEntry entry = entries[i];
                    propertiesBuilder.Append((char)0x2022).Append(" <b>")
                        .Append(entry.Label ?? string.Empty)
                        .Append(":</b> ")
                        .Append(entry.Value ?? string.Empty);
                }
            }
            else
            {
                propertiesBuilder.Append((char)0x2022).Append(" No additional properties listed.");
            }

            propertiesText.SetText(propertiesBuilder);
        }

        private void BindVideo(VideoClip clip, float playbackSpeed)
        {
            if (videoPlayer == null || videoDisplayImage == null)
            {
                SetVideoViewportVisible(false);
                return;
            }

            if (clip == null)
            {
                requestedVideoClip = null;
                StopVideo();
                ReleaseVideoTexture();
                SetVideoViewportVisible(false);
                return;
            }

            if (!EnsureVideoRenderTexture())
            {
                SetVideoViewportVisible(false);
                return;
            }

            SetVideoViewportVisible(true);
            videoDisplayImage.texture = videoRenderTexture;
            videoDisplayImage.enabled = true;
            videoPlayer.playbackSpeed = Mathf.Clamp(playbackSpeed, 0.25f, 2f);

            if (requestedVideoClip != clip || videoPlayer.clip != clip)
            {
                videoPlayer.Stop();
                requestedVideoClip = clip;
                videoPlayer.clip = clip;
                videoPlayer.Prepare();
                return;
            }

            if (videoPlayer.isPlaying)
                return;

            if (videoPlayer.isPrepared)
                videoPlayer.Play();
            else
                videoPlayer.Prepare();
        }

        private void HandleVideoPrepared(VideoPlayer source)
        {
            if (isVisible && source != null && source.clip != null && source.clip == requestedVideoClip)
                source.Play();
        }

        private void SetupVideoPipeline()
        {
            if (videoPlayer == null || videoDisplayImage == null)
                return;

            videoPlayer.playOnAwake = false;
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.isLooping = true;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            videoPlayer.waitForFirstFrame = true;
            videoPlayer.skipOnDrop = true;
            videoDisplayImage.enabled = false;
        }

        private bool EnsureVideoRenderTexture()
        {
            if (videoRenderTexture == null)
            {
                int width = Mathf.Clamp(renderTextureWidth, 128, 1920);
                int height = Mathf.Clamp(renderTextureHeight, 128, 1080);
                videoRenderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
                {
                    name = "RT_OrganEffectVideo",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    useMipMap = false,
                    autoGenerateMips = false
                };
            }

            if (!videoRenderTexture.IsCreated() && !videoRenderTexture.Create())
            {
                ReleaseVideoTexture();
                return false;
            }

            videoPlayer.targetTexture = videoRenderTexture;
            videoDisplayImage.texture = videoRenderTexture;
            return true;
        }

        private void SetVideoViewportVisible(bool visible)
        {
            if (videoContainerRoot != null && CanToggleVideoContainer())
                videoContainerRoot.SetActive(visible);

            if (videoDisplayImage != null)
                videoDisplayImage.enabled = visible;
        }

        private bool CanToggleVideoContainer()
        {
            Transform root = videoContainerRoot.transform;
            if (root == transform || transform.IsChildOf(root))
                return false;

            return videoPlayer == null || !videoPlayer.transform.IsChildOf(root);
        }

        private void StopVideo()
        {
            if (videoPlayer != null)
                videoPlayer.Stop();
        }

        private void HideImmediate()
        {
            isVisible = false;
            targetAlpha = 0f;
            StopVideo();
            ReleaseVideoTexture();

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (targetCanvas != null)
                targetCanvas.enabled = false;

            SetVideoViewportVisible(false);
        }

        private void ReleaseVideoTexture()
        {
            if (videoRenderTexture == null)
                return;

            if (videoPlayer != null && videoPlayer.targetTexture == videoRenderTexture)
                videoPlayer.targetTexture = null;

            if (videoDisplayImage != null && videoDisplayImage.texture == videoRenderTexture)
                videoDisplayImage.texture = null;

            videoRenderTexture.Release();
            if (Application.isPlaying)
                Destroy(videoRenderTexture);
            else
                DestroyImmediate(videoRenderTexture);

            videoRenderTexture = null;
        }
    }
}
