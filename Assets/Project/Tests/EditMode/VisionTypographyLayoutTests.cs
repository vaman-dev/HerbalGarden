using System;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HerbalGarden.Mixing.Tests
{
    /// <summary>
    /// Serialization regressions for the Inter TMP family and VR card layout.
    /// Uses prefab contents only; it does not open or save production scenes.
    /// </summary>
    public sealed class VisionTypographyLayoutTests
    {
        private const string FontFolder = "Assets/Packages/Apple-Vision-Pro-UI-Kit/Fonts/TMP/";
        private const string RegularFontPath = FontFolder + "Inter-Regular SDF.asset";
        private const string MediumFontPath = FontFolder + "Inter-Medium SDF.asset";
        private const string SemiBoldFontPath = FontFolder + "Inter-SemiBold SDF.asset";
        private const string BoldFontPath = FontFolder + "Inter-Bold SDF.asset";

        private const string StationPath = "Assets/Project/Prefabs/Mixier/Mixing_Station.prefab";
        private const string HerbBasePath = "Assets/Project/HerbalMixing/Prefabs/Herbs/PF_Herb_Base.prefab";
        private const string RemedyBasePath = "Assets/Project/HerbalMixing/Prefabs/Mixtures/PF_Mixture_Base.prefab";

        private static readonly string[] RequiredCanvasNames =
        {
            "OrganEffect_Canvas",
            "HerbStatCard_Canvas",
            "RemedyStatCard_Canvas"
        };

        [Test]
        public void InterSdfFamily_HasDynamicSdfAtlasesAndNativeWeightMappings()
        {
            TMP_FontAsset regular = LoadFont(RegularFontPath);
            TMP_FontAsset medium = LoadFont(MediumFontPath);
            TMP_FontAsset semiBold = LoadFont(SemiBoldFontPath);
            TMP_FontAsset bold = LoadFont(BoldFontPath);

            AssertSdfAsset(regular, RegularFontPath);
            AssertSdfAsset(medium, MediumFontPath);
            AssertSdfAsset(semiBold, SemiBoldFontPath);
            AssertSdfAsset(bold, BoldFontPath);
            Assert.That(regular.HasCharacter('•'), Is.True, "The bullet glyph must exist in the generated atlas.");
            Assert.That(regular.HasCharacter('—'), Is.True, "The em dash glyph must exist in the generated atlas.");
            Assert.That(regular.HasCharacter('%'), Is.True, "The percent glyph must exist in the generated atlas.");
            Assert.That(regular.HasCharacter('κ'), Is.True, "The Greek kappa glyph must exist in the generated atlas.");

            TMP_FontWeightPair[] weights = regular.fontWeightTable;
            Assert.That(weights, Is.Not.Null.And.Length.GreaterThan(7), "TMP uses weight indices 5, 6, and 7 for 500/600/700.");
            Assert.That(weights[5].regularTypeface, Is.SameAs(medium), "Inter Medium must be the native weight 500 face.");
            Assert.That(weights[6].regularTypeface, Is.SameAs(semiBold), "Inter SemiBold must be the native weight 600 face.");
            Assert.That(weights[7].regularTypeface, Is.SameAs(bold), "Inter Bold must be the native weight 700 face.");
        }

        [TestCase(StationPath, "OrganEffect_Canvas")]
        [TestCase(StationPath, "HerbStatCard_Canvas")]
        [TestCase(HerbBasePath, "HerbStatCard_Canvas")]
        [TestCase(RemedyBasePath, "RemedyStatCard_Canvas")]
        public void TargetCanvasTexts_UseInterAndHaveBoundedWrappingAndInsets(string prefabPath, string canvasName)
        {
            TMP_FontAsset regular = LoadFont(RegularFontPath);
            GameObject root = LoadPrefab(prefabPath);
            try
            {
                List<Transform> canvases = FindNamedTransforms(root.transform, canvasName);
                Assert.That(canvases, Is.Not.Empty, $"No {canvasName} exists in {prefabPath}.");

                int inspectedTextCount = 0;
                for (int c = 0; c < canvases.Count; c++)
                {
                    // Prefab contents loaded in EditMode do not necessarily receive the
                    // Canvas layout pass that runs at runtime. Evaluate each authored
                    // layout group before measuring RectTransforms so layout-driven
                    // children are checked at their actual resolved positions.
                    LayoutGroup[] layoutGroups = canvases[c].GetComponentsInChildren<LayoutGroup>(true);
                    for (int i = layoutGroups.Length - 1; i >= 0; i--)
                    {
                        if (layoutGroups[i] is Behaviour layoutBehaviour && layoutBehaviour.transform is RectTransform layoutRect)
                            LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRect);
                    }
                    Canvas.ForceUpdateCanvases();

                    TMP_Text[] texts = canvases[c].GetComponentsInChildren<TMP_Text>(true);
                    Assert.That(texts, Is.Not.Empty, $"{canvasName} in {prefabPath} has no TMP text.");
                    var textRects = new Rect[texts.Length];
                    for (int i = 0; i < texts.Length; i++)
                    {
                        TMP_Text text = texts[i];
                        Assert.That(text.font, Is.SameAs(regular), $"{text.name} still uses a fallback/default font.");
                        Assert.That(text.textWrappingMode, Is.EqualTo(TextWrappingModes.Normal), $"{text.name} must wrap normally.");
                        Assert.That(text.overflowMode, Is.EqualTo(TextOverflowModes.Ellipsis), $"{text.name} must bound overflow.");
                        Assert.That(text.enableAutoSizing, Is.True, $"{text.name} must use bounded auto sizing for variable content.");
                        Assert.That(text.fontSizeMin, Is.GreaterThan(0f).And.LessThanOrEqualTo(text.fontSizeMax),
                            $"{text.name} has invalid auto-size bounds.");
                        AssertTextHasSafePanelInset(text, canvases[c]);
                        textRects[i] = GetRectInSpace(text.rectTransform, (RectTransform)canvases[c]);
                        inspectedTextCount++;
                    }

                    for (int a = 0; a < texts.Length; a++)
                    {
                        for (int b = a + 1; b < texts.Length; b++)
                        {
                            Assert.That(textRects[a].Overlaps(textRects[b]), Is.False,
                                $"TMP blocks '{texts[a].name}' and '{texts[b].name}' overlap in {canvasName}, including across different parents.");
                        }
                    }

                    Image[] images = canvases[c].GetComponentsInChildren<Image>(true);
                    for (int i = 0; i < images.Length; i++)
                    {
                        if (images[i] != null && images[i].sprite != null)
                            Assert.That(images[i].type, Is.EqualTo(Image.Type.Simple),
                                $"{images[i].name} must retain the project's Simple Image constraint.");
                    }
                }

                Assert.That(inspectedTextCount, Is.GreaterThan(0));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void OrganEffectSectionPanels_DoNotOverlapAndKeepAtLeastSixteenPixelGaps()
        {
            GameObject root = LoadPrefab(StationPath);
            try
            {
                Transform organCanvas = FindFirstNamedTransform(root.transform, "OrganEffect_Canvas");
                Assert.That(organCanvas, Is.Not.Null, "Mixing_Station has no OrganEffect_Canvas.");

                string[] names =
                {
                    "Section_What_Panel",
                    "Section_How_Panel",
                    "Section_Video_Panel",
                    "Section_Properties_Panel"
                };

                var panels = new List<RectTransform>(names.Length);
                for (int i = 0; i < names.Length; i++)
                {
                    Transform panel = FindFirstNamedTransform(organCanvas, names[i]);
                    Assert.That(panel, Is.Not.Null, $"OrganEffect_Canvas is missing {names[i]}.");
                    Assert.That(panel.GetComponent<Image>(), Is.Not.Null, $"{names[i]} is missing its background Image.");
                    panels.Add(panel as RectTransform);
                    Assert.That(panels[i], Is.Not.Null, $"{names[i]} must have a RectTransform.");
                }

                RectTransform canvasRect = organCanvas as RectTransform;
                Assert.That(canvasRect, Is.Not.Null);
                var rects = new Rect[panels.Count];
                for (int i = 0; i < panels.Count; i++)
                    rects[i] = GetRectInSpace(panels[i], canvasRect);

                for (int a = 0; a < rects.Length; a++)
                {
                    for (int b = a + 1; b < rects.Length; b++)
                    {
                        Rect first = rects[a];
                        Rect second = rects[b];
                        float horizontalGap = Mathf.Max(first.xMin - second.xMax, second.xMin - first.xMax);
                        float verticalGap = Mathf.Max(first.yMin - second.yMax, second.yMin - first.yMax);

                        bool separatedHorizontally = horizontalGap >= 0f;
                        bool separatedVertically = verticalGap >= 0f;
                        Assert.That(separatedHorizontally || separatedVertically, Is.True,
                            $"Panels '{names[a]}' and '{names[b]}' overlap in OrganEffect_Canvas local space: {first} vs {second}.");

                        float nearestClearGap = Mathf.Max(horizontalGap, verticalGap);
                        Assert.That(nearestClearGap, Is.GreaterThanOrEqualTo(16f),
                            $"Panels '{names[a]}' and '{names[b]}' have less than 16 px separation: {nearestClearGap} px.");
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void TargetUiPrefabs_ContainNoLiberationSansFontReferences()
        {
            AssertNoLiberationSans(StationPath, RequiredCanvasNames[0], RequiredCanvasNames[1]);
            AssertNoLiberationSans(HerbBasePath, RequiredCanvasNames[1]);
            AssertNoLiberationSans(RemedyBasePath, RequiredCanvasNames[2]);
            AssertNoLiberationSansInFolder("Assets/Project/HerbalMixing/Prefabs/Herbs");
            AssertNoLiberationSansInFolder("Assets/Project/HerbalMixing/Prefabs/Mixtures");
        }

        [Test]
        public void MixingStation_ColorAffordancesUseUrpLitBaseColorProperty()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(litShader, Is.Not.Null, "URP/Lit shader must be available.");
            bool shaderHasBaseColor = false;
            for (int i = 0; i < litShader.GetPropertyCount(); i++)
                shaderHasBaseColor |= litShader.GetPropertyName(i) == "_BaseColor";
            Assert.That(shaderHasBaseColor, Is.True,
                "URP/Lit must expose the _BaseColor property used by XRI.");

            GameObject root = LoadPrefab(StationPath);
            try
            {
                Component[] components = root.GetComponentsInChildren<Component>(true);
                int colorAffordanceCount = 0;
                for (int i = 0; i < components.Length; i++)
                {
                    Component component = components[i];
                    if (component == null)
                        continue;

                    var serialized = new SerializedObject(component);
                    SerializedProperty propertyName = serialized.FindProperty("m_ColorPropertyName");
                    if (propertyName == null)
                        continue;

                    colorAffordanceCount++;
                    Assert.That(propertyName.stringValue, Is.EqualTo("_BaseColor"),
                        $"{component.name} must use the unquoted URP/Lit property name.");
                }

                Assert.That(colorAffordanceCount, Is.GreaterThan(0), "Expected herb color affordance components in the station prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssertNoLiberationSans(string prefabPath, params string[] canvasNames)
        {
            GameObject root = LoadPrefab(prefabPath);
            try
            {
                for (int c = 0; c < canvasNames.Length; c++)
                {
                    List<Transform> canvases = FindNamedTransforms(root.transform, canvasNames[c]);
                    Assert.That(canvases, Is.Not.Empty, $"No {canvasNames[c]} exists in {prefabPath}.");
                    for (int i = 0; i < canvases.Count; i++)
                    {
                        TMP_Text[] texts = canvases[i].GetComponentsInChildren<TMP_Text>(true);
                        for (int t = 0; t < texts.Length; t++)
                            Assert.That(texts[t].font.name, Does.Not.Contain("LiberationSans"),
                                $"{texts[t].name} still references LiberationSans SDF.");
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssertNoLiberationSansInFolder(string folder)
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
            Assert.That(prefabGuids, Is.Not.Empty, $"No prefab assets were found under {folder}.");
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                GameObject root = LoadPrefab(path);
                try
                {
                    TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
                    for (int t = 0; t < texts.Length; t++)
                    {
                        Assert.That(texts[t].font, Is.Not.Null, $"{texts[t].name} has no TMP font in {path}.");
                        Assert.That(texts[t].font.name, Does.Not.Contain("LiberationSans"),
                            $"{texts[t].name} still references LiberationSans SDF in {path}.");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void AssertSdfAsset(TMP_FontAsset font, string path)
        {
            Assert.That(font, Is.Not.Null, $"Missing TMP font asset at {path}.");
            Assert.That(font.atlasTexture, Is.Not.Null, $"{path} has no atlas texture.");
            Assert.That(font.material, Is.Not.Null, $"{path} has no material.");
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Dynamic), $"{path} must be dynamic.");
            Assert.That(font.atlasWidth, Is.EqualTo(1024), $"{path} atlas width differs from 1024.");
            Assert.That(font.atlasHeight, Is.EqualTo(1024), $"{path} atlas height differs from 1024.");
            Assert.That(font.atlasPadding, Is.EqualTo(9), $"{path} atlas padding differs from 9 px.");
            Assert.That(font.atlasRenderMode, Is.EqualTo(GlyphRenderMode.SDFAA), $"{path} must use SDFAA.");
            Assert.That(font.atlasTexture.width, Is.EqualTo(1024));
            Assert.That(font.atlasTexture.height, Is.EqualTo(1024));
            Assert.That(font.material.HasProperty(ShaderUtilities.ID_WeightNormal), Is.True,
                $"{path} material is missing TMP's normal SDF weight property.");
        }

        private static void AssertTextHasSafePanelInset(TMP_Text text, Transform canvas)
        {
            RectTransform canvasRect = canvas as RectTransform;
            Assert.That(canvasRect, Is.Not.Null, $"{canvas.name} must have a RectTransform.");
            Rect textBounds = GetRectInSpace(text.rectTransform, canvasRect);

            var panels = new List<RectTransform>();
            Transform[] descendants = canvas.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < descendants.Length; i++)
            {
                Transform candidate = descendants[i];
                if (candidate.GetComponent<Image>() == null || candidate is not RectTransform candidateRect)
                    continue;

                bool isKnownPanel = string.Equals(candidate.name, "Background", StringComparison.Ordinal) ||
                                    candidate.name.StartsWith("Section_", StringComparison.Ordinal);
                if (isKnownPanel)
                    panels.Add(candidateRect);
            }

            bool contained = false;
            for (int p = 0; p < panels.Count; p++)
            {
                Rect safeBounds = GetRectInSpace(panels[p], canvasRect);
                safeBounds.xMin += 18f;
                safeBounds.xMax -= 18f;
                safeBounds.yMin += 18f;
                safeBounds.yMax -= 18f;

                if (safeBounds.Contains(textBounds.min) && safeBounds.Contains(textBounds.max))
                {
                    contained = true;
                    break;
                }
            }

            Assert.That(contained, Is.True,
                $"Text '{text.name}' is not fully inside any Background/Section panel with an 18 px inset.");
        }

        private static TMP_FontAsset LoadFont(string path)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            Assert.That(font, Is.Not.Null, $"Expected generated TMP font asset at {path}.");
            return font;
        }

        private static GameObject LoadPrefab(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Assert.That(root, Is.Not.Null, $"Could not load prefab contents: {path}.");
            return root;
        }

        private static Rect GetRectInSpace(RectTransform rectTransform, RectTransform destination)
        {
            Vector3[] corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            Vector3 first = destination.InverseTransformPoint(corners[0]);
            float xMin = first.x;
            float xMax = first.x;
            float yMin = first.y;
            float yMax = first.y;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector3 local = destination.InverseTransformPoint(corners[i]);
                xMin = Mathf.Min(xMin, local.x);
                xMax = Mathf.Max(xMax, local.x);
                yMin = Mathf.Min(yMin, local.y);
                yMax = Mathf.Max(yMax, local.y);
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static List<Transform> FindNamedTransforms(Transform root, string objectName)
        {
            var results = new List<Transform>();
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (string.Equals(all[i].name, objectName, StringComparison.Ordinal))
                    results.Add(all[i]);
            return results;
        }

        private static Transform FindFirstNamedTransform(Transform root, string objectName)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (string.Equals(all[i].name, objectName, StringComparison.Ordinal))
                    return all[i];
            return null;
        }
    }
}
