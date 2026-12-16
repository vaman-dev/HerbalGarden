using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace HerbalGarden.Mixing.Tests
{
    /// <summary>
    /// Serialization checks for the authored Apple Vision Pro uGUI theme.
    /// These tests deliberately inspect prefab contents without opening or changing a scene.
    /// </summary>
    public sealed class AppleVisionUiThemeTests
    {
        private const string MixingStationPath = "Assets/Project/Prefabs/Mixier/Mixing_Station.prefab";
        private const string HerbBasePath = "Assets/Project/HerbalMixing/Prefabs/Herbs/PF_Herb_Base.prefab";
        private const string MixtureBasePath = "Assets/Project/HerbalMixing/Prefabs/Mixtures/PF_Mixture_Base.prefab";
        private const string WindowSpritePath = "Assets/Packages/Apple-Vision-Pro-UI-Kit/Runtime/Sprites/Windows/WindowGlassNoAlpha.png";
        private const string SpecularRimSpritePath = "Assets/Packages/Apple-Vision-Pro-UI-Kit/Runtime/Sprites/Windows/WindowGlassSmallerSpecular.png";
        private const string RoundedMaskSpritePath = "Assets/Packages/Apple-Vision-Pro-UI-Kit/Runtime/Sprites/Buttons/RoundedRectBackground.png";

        [Test]
        public void ReadOnlyUiPrefabs_UseSimpleKitGlassAndNonBlockingGraphics()
        {
            Sprite windowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WindowSpritePath);
            Sprite rimSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpecularRimSpritePath);
            Assert.That(windowSprite, Is.Not.Null, $"Missing kit glass sprite at {WindowSpritePath}.");
            Assert.That(rimSprite, Is.Not.Null, $"Missing kit rim sprite at {SpecularRimSpritePath}.");

            AssertPrefabTheme(MixingStationPath, windowSprite, rimSprite, "OrganEffect_Canvas", "HerbStatCard_Canvas");
            AssertPrefabTheme(HerbBasePath, windowSprite, rimSprite, "HerbStatCard_Canvas");
            AssertPrefabTheme(MixtureBasePath, windowSprite, rimSprite, "RemedyStatCard_Canvas");
        }

        [Test]
        public void OrganEffectCanvas_UsesSimpleKitVideoFrame_AndDecorativeRawImageDoesNotRaycast()
        {
            Sprite windowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedMaskSpritePath);
            Sprite rimSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpecularRimSpritePath);
            Assert.That(windowSprite, Is.Not.Null, $"Missing kit rounded mask sprite at {RoundedMaskSpritePath}.");
            Assert.That(rimSprite, Is.Not.Null, $"Missing kit rim sprite at {SpecularRimSpritePath}.");

            GameObject root = PrefabUtility.LoadPrefabContents(MixingStationPath);
            Assert.That(root, Is.Not.Null, $"Could not load prefab contents: {MixingStationPath}.");
            try
            {
                Transform organCanvasTransform = FindCanvasTransform(root.transform, "OrganEffect_Canvas");
                Assert.That(organCanvasTransform, Is.Not.Null, "Mixing_Station has no OrganEffect_Canvas.");

                Transform viewportTransform = FindDescendant(organCanvasTransform, "VideoViewport");
                Assert.That(viewportTransform, Is.Not.Null, "OrganEffect_Canvas has no VideoViewport.");
                Image viewport = viewportTransform.GetComponent<Image>();
                Assert.That(viewport, Is.Not.Null, "VideoViewport has no Image frame.");
                Assert.That(viewport.sprite, Is.SameAs(windowSprite), "VideoViewport should use the kit's rounded stencil sprite.");
                Assert.That(viewport.type, Is.EqualTo(Image.Type.Simple), "VideoViewport stencil should use a simple image.");
                Assert.That(viewport.raycastTarget, Is.False, "VideoViewport frame is decorative and must not intercept XR UI rays.");

                Mask roundedMask = viewportTransform.GetComponent<Mask>();
                Assert.That(roundedMask, Is.Not.Null, "VideoViewport must use a uGUI Mask to clip video to rounded corners.");
                Assert.That(roundedMask.showMaskGraphic, Is.False, "Rounded video mask must not draw an extra copy of its mask graphic.");

                Transform videoDisplayTransform = FindDescendant(organCanvasTransform, "VideoDisplay");
                Assert.That(videoDisplayTransform, Is.Not.Null, "OrganEffect_Canvas has no VideoDisplay.");
                RawImage videoDisplay = videoDisplayTransform.GetComponent<RawImage>();
                Assert.That(videoDisplay, Is.Not.Null, "VideoDisplay has no RawImage.");
                Assert.That(videoDisplay.raycastTarget, Is.False, "The video RawImage is decorative and must not intercept XR UI rays.");
                Assert.That(videoDisplay.maskable, Is.True, "VideoDisplay must participate in the rounded uGUI mask.");

                Transform videoRimTransform = FindDescendant(viewportTransform, "AppleVisionSpecularRim");
                Assert.That(videoRimTransform, Is.Not.Null, "VideoViewport has no specular rim overlay.");
                Assert.That(videoRimTransform.parent, Is.SameAs(videoDisplayTransform.parent),
                    "The VideoViewport rim must be a sibling of VideoDisplay so it can overlay the video.");
                Assert.That(videoRimTransform.GetSiblingIndex(), Is.GreaterThan(videoDisplayTransform.GetSiblingIndex()),
                    "The VideoViewport rim must render after VideoDisplay in sibling order.");
                Image videoRim = videoRimTransform.GetComponent<Image>();
                Assert.That(videoRim, Is.Not.Null, "The VideoViewport rim overlay has no Image.");
                Assert.That(videoRim.sprite, Is.SameAs(rimSprite), "The VideoViewport rim must use the kit specular sprite.");
                Assert.That(videoRim.type, Is.EqualTo(Image.Type.Simple), "The VideoViewport rim should use a simple image.");
                Assert.That(videoRim.raycastTarget, Is.False, "The VideoViewport rim is decorative and must not raycast.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void MixingStation_HasNoUguiButtonsToTheme_AndPhysicalPushButtonIsNotCountedAsOne()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MixingStationPath);
            Assert.That(root, Is.Not.Null, $"Could not load prefab contents: {MixingStationPath}.");
            try
            {
                Button[] buttons = root.GetComponentsInChildren<Button>(true);
                Assert.That(buttons, Is.Empty,
                    "Current Mixing_Station control is a physical XR push button; this prefab should not contain a uGUI Button.");

                Assert.That(FindDescendant(root.transform, "PushButton 1"), Is.Not.Null,
                    "Expected the physical PushButton 1 to remain present in the mixing station prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssertPrefabTheme(
            string prefabPath,
            Sprite windowSprite,
            Sprite rimSprite,
            params string[] canvasNames)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Assert.That(root, Is.Not.Null, $"Could not load prefab contents: {prefabPath}.");
            try
            {
                for (int i = 0; i < canvasNames.Length; i++)
                {
                    List<Transform> canvasTransforms = FindCanvasTransforms(root.transform, canvasNames[i]);
                    Assert.That(canvasTransforms, Is.Not.Empty,
                        $"Prefab '{prefabPath}' has no Canvas named '{canvasNames[i]}'.");

                    for (int c = 0; c < canvasTransforms.Count; c++)
                    {
                        Canvas canvas = canvasTransforms[c].GetComponent<Canvas>();
                        Assert.That(canvas, Is.Not.Null, $"'{canvasNames[i]}' is missing its Canvas component in '{prefabPath}'.");

                        CanvasGroup canvasGroup = canvas.GetComponent<CanvasGroup>();
                        Assert.That(canvasGroup, Is.Not.Null, $"'{canvasNames[i]}' is missing its CanvasGroup in '{prefabPath}'.");
                        Assert.That(canvasGroup.interactable, Is.False, $"'{canvasNames[i]}' is read-only and must not be interactable.");
                        Assert.That(canvasGroup.blocksRaycasts, Is.False, $"'{canvasNames[i]}' must not block XR UI raycasts.");

                        Transform backgroundTransform = FindDescendant(canvas.transform, "Background");
                        Assert.That(backgroundTransform, Is.Not.Null, $"'{canvasNames[i]}' has no Background object in '{prefabPath}'.");
                        Image background = backgroundTransform.GetComponent<Image>();
                        Assert.That(background, Is.Not.Null, $"'{canvasNames[i]}/Background' has no Image in '{prefabPath}'.");
                        Assert.That(background.sprite, Is.SameAs(windowSprite),
                            $"'{canvasNames[i]}/Background' must reference the kit's no-alpha glass sprite.");
                        Assert.That(background.type, Is.EqualTo(Image.Type.Simple),
                            $"'{canvasNames[i]}/Background' must use a simple image.");
                        Assert.That(background.raycastTarget, Is.False,
                            $"'{canvasNames[i]}/Background' is decorative and must not intercept XR UI rays.");

                        Transform rimTransform = backgroundTransform.Find("AppleVisionSpecularRim");
                        Assert.That(rimTransform, Is.Not.Null,
                            $"'{canvasNames[i]}/Background' has no AppleVisionSpecularRim child.");
                        Image rim = rimTransform.GetComponent<Image>();
                        Assert.That(rim, Is.Not.Null, "AppleVisionSpecularRim has no Image component.");
                        Assert.That(rim.sprite, Is.SameAs(rimSprite), "AppleVisionSpecularRim must use the kit specular sprite.");
                        Assert.That(rim.type, Is.EqualTo(Image.Type.Simple), "AppleVisionSpecularRim should use a simple image.");
                        Assert.That(rim.raycastTarget, Is.False, "AppleVisionSpecularRim is decorative and must not intercept XR UI rays.");

                        Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
                        var interactiveTargets = new HashSet<Graphic>();
                        for (int b = 0; b < buttons.Length; b++)
                            if (buttons[b] != null && buttons[b].targetGraphic != null)
                                interactiveTargets.Add(buttons[b].targetGraphic);

                        Graphic[] graphics = canvas.GetComponentsInChildren<Graphic>(true);
                        for (int g = 0; g < graphics.Length; g++)
                        {
                            Graphic graphic = graphics[g];
                            if (graphic != null && !interactiveTargets.Contains(graphic))
                                Assert.That(graphic.raycastTarget, Is.False,
                                    $"Decorative graphic '{graphic.name}' under '{canvasNames[i]}' must not raycast.");
                        }
                    }
                }

                if (string.Equals(prefabPath, MixingStationPath, StringComparison.Ordinal))
                {
                    Transform organCanvas = FindCanvasTransform(root.transform, "OrganEffect_Canvas");
                    Assert.That(organCanvas, Is.Not.Null);
                    VideoPlayer player = organCanvas.GetComponent<VideoPlayer>();
                    Assert.That(player, Is.Not.Null, "OrganEffect_Canvas should retain its VideoPlayer component.");

                    AssertSectionPanel(organCanvas, "Section_What_Panel", windowSprite);
                    AssertSectionPanel(organCanvas, "Section_How_Panel", windowSprite);
                    AssertSectionPanel(organCanvas, "Section_Video_Panel", windowSprite);
                    AssertSectionPanel(organCanvas, "Section_Properties_Panel", windowSprite);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssertSectionPanel(Transform organCanvas, string panelName, Sprite windowSprite)
        {
            Transform panelTransform = FindDescendant(organCanvas, panelName);
            Assert.That(panelTransform, Is.Not.Null, $"OrganEffect_Canvas has no named section panel '{panelName}'.");
            Image panelImage = panelTransform.GetComponent<Image>();
            Assert.That(panelImage, Is.Not.Null, $"'{panelName}' must have a glass panel Image.");
            Assert.That(panelImage.sprite, Is.SameAs(windowSprite), $"'{panelName}' must use the kit's no-alpha glass sprite.");
            Assert.That(panelImage.type, Is.EqualTo(Image.Type.Simple), $"'{panelName}' must use a simple image.");
            Assert.That(panelImage.raycastTarget, Is.False, $"'{panelName}' is decorative and must not raycast.");

            Graphic[] graphics = panelTransform.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic != null)
                    Assert.That(graphic.raycastTarget, Is.False,
                        $"Section panel graphic '{graphic.name}' under '{panelName}' must be decorative and non-raycast.");
            }
        }

        private static List<Transform> FindCanvasTransforms(Transform root, string objectName)
        {
            var results = new List<Transform>();
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform candidate = all[i];
                if (string.Equals(candidate.name, objectName, StringComparison.Ordinal) &&
                    candidate.GetComponent<Canvas>() != null)
                {
                    results.Add(candidate);
                }
            }

            return results;
        }

        private static Transform FindCanvasTransform(Transform root, string objectName)
        {
            List<Transform> matches = FindCanvasTransforms(root, objectName);
            return matches.Count > 0 ? matches[0] : null;
        }

        private static Transform FindDescendant(Transform root, string objectName)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != root && string.Equals(all[i].name, objectName, StringComparison.Ordinal))
                    return all[i];
            return null;
        }
    }
}
