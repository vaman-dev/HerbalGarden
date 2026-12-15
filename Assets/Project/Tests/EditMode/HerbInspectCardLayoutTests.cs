using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HerbalGarden.Mixing.Tests
{
    /// <summary>
    /// Regression coverage for the shared herb inspect-card layout and its variants.
    /// Loads prefab contents without saving or changing the source assets.
    /// </summary>
    public sealed class HerbInspectCardLayoutTests
    {
        private const string BasePrefabPath = "Assets/Project/HerbalMixing/Prefabs/Herbs/PF_Herb_Base.prefab";
        private const string HerbPrefabFolder = "Assets/Project/HerbalMixing/Prefabs/Herbs";
        private const string CanvasName = "HerbStatCard_Canvas";
        private const string CardName = "Background";
        private const float BoundsTolerance = 0.5f;

        private static readonly string[] VariantNames =
        {
            "PF_Herb_Echinacea",
            "PF_Herb_Peppermint",
            "PF_Herb_Ginger",
            "PF_Herb_Turmeric",
            "PF_Herb_Chamomile",
            "PF_Herb_Tulsi"
        };

        private static readonly string[] ExpectedVisualOrder =
        {
            "TitleText",
            "BotanicalText",
            "AccentBar",
            "TraitBadge",
            "CompoundsText",
            "SummaryText",
            "FooterHintText"
        };

        [Test]
        public void BaseHerbCard_UsesVerticalFlowAndSizedRows()
        {
            GameObject root = LoadPrefab(BasePrefabPath);
            try
            {
                RectTransform card = FindCard(root.transform);
                Assert.That(card, Is.Not.Null, "The base herb prefab must contain its card Background.");

                Transform layoutRoot = FindLayoutRoot(card);
                VerticalLayoutGroup layout = layoutRoot.GetComponent<VerticalLayoutGroup>();
                Assert.That(layout, Is.Not.Null, "The card must use a VerticalLayoutGroup so rows cannot collide when text grows.");
                Assert.That(layout.padding.left, Is.EqualTo(28));
                Assert.That(layout.padding.right, Is.EqualTo(28));
                Assert.That(layout.padding.top, Is.InRange(20, 24));
                Assert.That(layout.padding.bottom, Is.InRange(18, 20));
                Assert.That(layout.spacing, Is.InRange(10f, 12f));
                Assert.That(layout.childAlignment, Is.EqualTo(TextAnchor.UpperLeft));
                Assert.That(layout.childControlWidth, Is.True);
                Assert.That(layout.childControlHeight, Is.True);
                Assert.That(layout.childForceExpandWidth, Is.True);
                Assert.That(layout.childForceExpandHeight, Is.False);

                AssertChildOrder(layoutRoot, ExpectedVisualOrder);
                AssertRowHeight(layoutRoot, "AccentBar", 4f, 4f);
                AssertRowHeight(layoutRoot, "TraitBadge", 34f, 36f);
                AssertRowHeight(layoutRoot, "FooterHintText", 22f, float.PositiveInfinity);

                Transform badge = FindDirectChild(layoutRoot, "TraitBadge");
                Image badgeImage = badge != null ? badge.GetComponent<Image>() : null;
                Assert.That(badgeImage, Is.Not.Null, "TraitBadge must have its own pill background Image.");
                Assert.That(badgeImage.sprite, Is.Not.Null, "TraitBadge must use the authored rounded badge sprite.");
                Assert.That(badgeImage.raycastTarget, Is.False, "The decorative pill must not block XR UI interaction.");

                TMP_Text stats = FindDirectChild(layoutRoot, "CompoundsText")?.GetComponent<TMP_Text>();
                TMP_Text summary = FindDirectChild(layoutRoot, "SummaryText")?.GetComponent<TMP_Text>();
                AssertTextFlowSettings(stats, "CompoundsText");
                AssertTextFlowSettings(summary, "SummaryText");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void BaseHerbCard_BadgeStatsAndInsetDividerDoNotOverlap()
        {
            GameObject root = LoadPrefab(BasePrefabPath);
            try
            {
                RectTransform card = FindCard(root.transform);
                Assert.That(card, Is.Not.Null);
                Transform layoutRoot = FindLayoutRoot(card);
                LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot as RectTransform);
                Canvas.ForceUpdateCanvases();

                RectTransform badge = FindDirectChild(layoutRoot, "TraitBadge") as RectTransform;
                RectTransform stats = FindDirectChild(layoutRoot, "CompoundsText") as RectTransform;
                RectTransform divider = FindDirectChild(layoutRoot, "AccentBar") as RectTransform;
                RectTransform title = FindDirectChild(layoutRoot, "TitleText") as RectTransform;
                RectTransform subtitle = FindDirectChild(layoutRoot, "BotanicalText") as RectTransform;

                AssertNoOverlap(badge, stats, card, "Category badge and compound stats must occupy separate layout rows.");
                AssertNoOverlap(divider, title, card, "Accent divider must not overlap the title.");
                AssertNoOverlap(divider, subtitle, card, "Accent divider must not touch the scientific name.");

                Rect cardBounds = RectInCardSpace(card, card);
                Rect dividerBounds = RectInCardSpace(divider, card);
                Assert.That(dividerBounds.xMin, Is.GreaterThanOrEqualTo(cardBounds.xMin + 20f - BoundsTolerance),
                    "Divider must be inset from the card's left edge.");
                Assert.That(dividerBounds.xMax, Is.LessThanOrEqualTo(cardBounds.xMax - 20f + BoundsTolerance),
                    "Divider must be inset from the card's right edge.");

                AssertAllSiblingTextIsSeparated(layoutRoot as RectTransform, card);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [TestCaseSource(nameof(HerbVariantPaths))]
        public void HerbVariant_InheritsBaseCardLayoutWithoutRectTransformOverrides(string prefabPath)
        {
            GameObject baseRoot = LoadPrefab(BasePrefabPath);
            GameObject variantRoot = LoadPrefab(prefabPath);
            try
            {
                RectTransform baseCard = FindCard(baseRoot.transform);
                RectTransform variantCard = FindCard(variantRoot.transform);
                Assert.That(variantCard, Is.Not.Null, $"{prefabPath} is missing the inherited herb card.");

                HerbInspectCardController cardController = variantRoot.GetComponent<HerbInspectCardController>();
                Assert.That(cardController, Is.Not.Null, $"{prefabPath} is missing HerbInspectCardController.");
                cardController.BindHerbData();

                Transform baseLayoutRoot = FindLayoutRoot(baseCard);
                Transform variantLayoutRoot = FindLayoutRoot(variantCard);
                LayoutRebuilder.ForceRebuildLayoutImmediate(baseLayoutRoot as RectTransform);
                LayoutRebuilder.ForceRebuildLayoutImmediate(variantLayoutRoot as RectTransform);
                Canvas.ForceUpdateCanvases();

                VerticalLayoutGroup baseLayout = baseLayoutRoot.GetComponent<VerticalLayoutGroup>();
                VerticalLayoutGroup variantLayout = variantLayoutRoot.GetComponent<VerticalLayoutGroup>();
                Assert.That(variantLayout, Is.Not.Null, $"{prefabPath} does not inherit the base VerticalLayoutGroup.");
                Assert.That(variantLayout.padding.left, Is.EqualTo(baseLayout.padding.left));
                Assert.That(variantLayout.padding.right, Is.EqualTo(baseLayout.padding.right));
                Assert.That(variantLayout.padding.top, Is.EqualTo(baseLayout.padding.top));
                Assert.That(variantLayout.padding.bottom, Is.EqualTo(baseLayout.padding.bottom));
                Assert.That(variantLayout.spacing, Is.EqualTo(baseLayout.spacing));

                for (int i = 0; i < ExpectedVisualOrder.Length; i++)
                {
                    RectTransform baseChild = FindDirectChild(baseLayoutRoot, ExpectedVisualOrder[i]) as RectTransform;
                    RectTransform variantChild = FindDirectChild(variantLayoutRoot, ExpectedVisualOrder[i]) as RectTransform;
                    Assert.That(variantChild, Is.Not.Null, $"{prefabPath} is missing {ExpectedVisualOrder[i]}.");
                    Assert.That(variantChild.anchorMin, Is.EqualTo(baseChild.anchorMin), $"Anchor override on {ExpectedVisualOrder[i]} in {prefabPath}.");
                    Assert.That(variantChild.anchorMax, Is.EqualTo(baseChild.anchorMax), $"Anchor override on {ExpectedVisualOrder[i]} in {prefabPath}.");
                    Assert.That(variantChild.sizeDelta, Is.EqualTo(baseChild.sizeDelta), $"Size override on {ExpectedVisualOrder[i]} in {prefabPath}.");
                    Assert.That(variantChild.anchoredPosition, Is.EqualTo(baseChild.anchoredPosition), $"Position override on {ExpectedVisualOrder[i]} in {prefabPath}.");
                }

                AssertNoRectTransformOverrides(prefabPath);
                AssertNoOverlap(FindDirectChild(variantLayoutRoot, "TraitBadge") as RectTransform,
                    FindDirectChild(variantLayoutRoot, "CompoundsText") as RectTransform, variantCard,
                    $"Badge and stats overlap in {prefabPath}.");

                RectTransform divider = FindDirectChild(variantLayoutRoot, "AccentBar") as RectTransform;
                Rect cardBounds = RectInCardSpace(variantCard, variantCard);
                Rect dividerBounds = RectInCardSpace(divider, variantCard);
                Assert.That(dividerBounds.xMin, Is.GreaterThanOrEqualTo(cardBounds.xMin + 20f - BoundsTolerance),
                    $"Divider is not inset from the left edge in {prefabPath}.");
                Assert.That(dividerBounds.xMax, Is.LessThanOrEqualTo(cardBounds.xMax - 20f + BoundsTolerance),
                    $"Divider is not inset from the right edge in {prefabPath}.");
                AssertAllSiblingTextIsSeparated(variantLayoutRoot as RectTransform, variantCard);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(variantRoot);
                PrefabUtility.UnloadPrefabContents(baseRoot);
            }
        }

        private static IEnumerable<TestCaseData> HerbVariantPaths()
        {
            for (int i = 0; i < VariantNames.Length; i++)
            {
                string path = $"{HerbPrefabFolder}/{VariantNames[i]}.prefab";
                yield return new TestCaseData(path).SetName($"HerbVariant_InheritsBaseCardLayout_{VariantNames[i]}");
            }
        }

        private static GameObject LoadPrefab(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Assert.That(root, Is.Not.Null, $"Could not load prefab contents at {path}.");
            return root;
        }

        private static RectTransform FindCard(Transform root)
        {
            Transform canvas = FindNamed(root, CanvasName);
            return canvas != null ? FindNamed(canvas, CardName) as RectTransform : null;
        }

        private static Transform FindLayoutRoot(RectTransform card)
        {
            if (HasAllExpectedChildren(card))
                return card;

            for (int i = 0; i < card.childCount; i++)
            {
                Transform child = card.GetChild(i);
                if (HasAllExpectedChildren(child))
                    return child;
            }

            return card;
        }

        private static bool HasAllExpectedChildren(Transform parent)
        {
            for (int i = 0; i < ExpectedVisualOrder.Length; i++)
                if (FindDirectChild(parent, ExpectedVisualOrder[i]) == null)
                    return false;
            return true;
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name)
                return root;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindNamed(root.GetChild(i), name);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static Transform FindDirectChild(Transform parent, string childName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == childName)
                    return child;
            }

            return null;
        }

        private static void AssertChildOrder(Transform parent, string[] expected)
        {
            int previousIndex = -1;
            for (int i = 0; i < expected.Length; i++)
            {
                Transform child = FindDirectChild(parent, expected[i]);
                Assert.That(child, Is.Not.Null, $"Card is missing required row {expected[i]}.");
                Assert.That(child.GetSiblingIndex(), Is.GreaterThan(previousIndex),
                    $"{expected[i]} must follow the preceding row in top-to-bottom order.");
                previousIndex = child.GetSiblingIndex();
            }
        }

        private static void AssertRowHeight(Transform card, string childName, float minHeight, float maxHeight)
        {
            Transform child = FindDirectChild(card, childName);
            Assert.That(child, Is.Not.Null, $"Card is missing {childName}.");
            LayoutElement element = child.GetComponent<LayoutElement>();
            Assert.That(element, Is.Not.Null, $"{childName} needs a LayoutElement.");
            Assert.That(element.minHeight, Is.GreaterThanOrEqualTo(minHeight));
            if (!float.IsPositiveInfinity(maxHeight))
                Assert.That(element.minHeight, Is.LessThanOrEqualTo(maxHeight));
            if (childName == "AccentBar")
                Assert.That(element.preferredHeight, Is.EqualTo(4f));
        }

        private static void AssertTextFlowSettings(TMP_Text text, string label)
        {
            Assert.That(text, Is.Not.Null, $"{label} is missing TMP_Text.");
            Assert.That(text.textWrappingMode, Is.EqualTo(TextWrappingModes.Normal), $"{label} must wrap normally.");
            Assert.That(text.overflowMode, Is.EqualTo(TextOverflowModes.Ellipsis), $"{label} must use bounded overflow.");
            Assert.That(text.raycastTarget, Is.False, $"{label} must not block XR interaction.");
        }

        private static void AssertAllSiblingTextIsSeparated(RectTransform layoutRoot, RectTransform cardBoundsRoot)
        {
            TMP_Text[] texts = layoutRoot.GetComponentsInChildren<TMP_Text>(true);
            var bounds = new Rect[texts.Length];
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].ForceMeshUpdate();
                bounds[i] = RectInCardSpace(texts[i].rectTransform, cardBoundsRoot);
                Assert.That(texts[i].textWrappingMode, Is.EqualTo(TextWrappingModes.Normal), $"{texts[i].name} must wrap normally.");
                Assert.That(texts[i].overflowMode, Is.EqualTo(TextOverflowModes.Ellipsis), $"{texts[i].name} must use ellipsis overflow.");
                Assert.That(texts[i].raycastTarget, Is.False, $"Decorative text {texts[i].name} must not receive raycasts.");
                Assert.That(texts[i].isTextTruncated, Is.False, $"{texts[i].name} has truncated placeholder text.");
            }

            for (int a = 0; a < texts.Length; a++)
            {
                for (int b = a + 1; b < texts.Length; b++)
                    AssertNoOverlap(bounds[a], bounds[b], $"TMP blocks {texts[a].name} and {texts[b].name} overlap.");
            }
        }

        private static void AssertNoOverlap(RectTransform first, RectTransform second, RectTransform card, string message)
        {
            Assert.That(first, Is.Not.Null, message);
            Assert.That(second, Is.Not.Null, message);
            AssertNoOverlap(RectInCardSpace(first, card), RectInCardSpace(second, card), message);
        }

        private static void AssertNoOverlap(Rect first, Rect second, string message)
        {
            float overlapWidth = Mathf.Min(first.xMax, second.xMax) - Mathf.Max(first.xMin, second.xMin);
            float overlapHeight = Mathf.Min(first.yMax, second.yMax) - Mathf.Max(first.yMin, second.yMin);
            Assert.That(overlapWidth > BoundsTolerance && overlapHeight > BoundsTolerance, Is.False,
                $"{message} Bounds: {first} vs {second}.");
        }

        private static Rect RectInCardSpace(RectTransform rect, RectTransform card)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 min = card.InverseTransformPoint(corners[0]);
            Vector3 max = card.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void AssertNoRectTransformOverrides(string variantPath)
        {
            PropertyModification[] modifications = PrefabUtility.GetPropertyModifications(AssetDatabase.LoadAssetAtPath<GameObject>(variantPath));
            if (modifications == null)
                return;

            for (int i = 0; i < modifications.Length; i++)
            {
                PropertyModification modification = modifications[i];
                if (modification.target == null || !IsCardChildName(modification.target.name))
                    continue;

                bool isRectTransformLayoutProperty =
                    modification.target is RectTransform &&
                    (modification.propertyPath.StartsWith("m_AnchoredPosition") ||
                     modification.propertyPath.StartsWith("m_LocalPosition") ||
                     modification.propertyPath.StartsWith("m_SizeDelta") ||
                     modification.propertyPath.StartsWith("m_AnchorMin") ||
                     modification.propertyPath.StartsWith("m_AnchorMax") ||
                     modification.propertyPath.StartsWith("m_Pivot"));
                Assert.That(isRectTransformLayoutProperty, Is.False,
                    $"{variantPath} has a stale RectTransform override on {modification.target.name}.{modification.propertyPath}.");
            }
        }

        private static bool IsCardChildName(string objectName)
        {
            for (int i = 0; i < ExpectedVisualOrder.Length; i++)
                if (objectName == ExpectedVisualOrder[i])
                    return true;
            return false;
        }
    }
}
