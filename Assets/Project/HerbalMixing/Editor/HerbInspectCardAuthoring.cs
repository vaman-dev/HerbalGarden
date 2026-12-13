using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;

namespace HerbalGarden.Mixing.Editor
{
    /// <summary>Creates the inspect-card view and safely propagates it through the herb base prefab.</summary>
    public static class HerbInspectCardAuthoring
    {
        private const string ScenePath = "Assets/Scenes/UIBox_Gym.unity";
        private const string BasePrefabPath = "Assets/Project/HerbalMixing/Prefabs/Herbs/PF_Herb_Base.prefab";
        private const float CanvasWorldScale = 0.001f;
        private const float CardWorldWidth = 0.26f;
        private const float CardWorldHeight = 0.18f;
        private const float CardWorldOffset = 0.16f;
        private const string HerbDataFolder = "Assets/Project/HerbalMixing/Data/Herbs";

        [MenuItem("Tools/Herbal Garden/1. Create Test Inspect Card On Echinacea")]
        public static void CreateTestCardOnEchinacea()
        {
            EnsureHerbCardCopy();
            Scene scene = GetLoadedGymScene();
            HerbItem target = FindEchinacea(scene);
            if (target == null)
                throw new InvalidOperationException("UIBox_Gym needs a Cube_Echinacea HerbItem before the test card can be created.");

            EnsureCard(target.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = target.gameObject;
            Debug.Log("Created the hidden world-space inspect card on Cube_Echinacea in UIBox_Gym.", target);
        }

        [MenuItem("Tools/Herbal Garden/2. Propagate Inspect Card To Herb Base And UIBox_Gym")]
        public static void PropagateCardToBaseAndScene()
        {
            EnsureHerbCardCopy();
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(BasePrefabPath);
            try
            {
                EnsureCard(prefabRoot);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, BasePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            Scene scene = GetLoadedGymScene();
            HerbItem[] herbItems = UnityEngine.Object.FindObjectsByType<HerbItem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int authoredCards = 0;
            for (int i = 0; i < herbItems.Length; i++)
            {
                HerbItem item = herbItems[i];
                if (item == null || item.gameObject.scene != scene)
                    continue;

                if (EnsureCard(item.gameObject))
                    authoredCards++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Propagated the inspect card through PF_Herb_Base and ensured cards on {authoredCards} UIBox_Gym herb object(s). Prefab variants inherit the base card.");
        }

        private static Scene GetLoadedGymScene()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"Open {ScenePath} in the Unity Editor before authoring the inspect card.");
            return scene;
        }

        private static HerbItem FindEchinacea(Scene scene)
        {
            HerbItem[] items = UnityEngine.Object.FindObjectsByType<HerbItem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < items.Length; i++)
            {
                HerbItem item = items[i];
                if (item != null && item.gameObject.scene == scene && item.HerbData != null &&
                    (item.HerbData.HerbId == 1 || item.HerbData.DisplayName == "Echinacea"))
                    return item;
            }
            return null;
        }

        /// <returns>True if a new card hierarchy was authored.</returns>
        private static bool EnsureCard(GameObject herbRoot)
        {
            HerbInspectCardController controller = herbRoot.GetComponent<HerbInspectCardController>();
            Canvas cardCanvas = FindChildCanvas(herbRoot.transform);
            bool created = false;

            if (cardCanvas == null)
            {
                cardCanvas = CreateCardCanvas(herbRoot.transform);
                created = true;
            }

            if (controller == null)
                controller = Undo.AddComponent<HerbInspectCardController>(herbRoot);

            CanvasGroup group = cardCanvas.GetComponent<CanvasGroup>();
            if (group == null)
                group = Undo.AddComponent<CanvasGroup>(cardCanvas.gameObject);
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            cardCanvas.enabled = false;

            SerializedObject serialized = new SerializedObject(controller);
            Assign(serialized, "herbItem", herbRoot.GetComponent<HerbItem>());
            Assign(serialized, "grabInteractable", herbRoot.GetComponent<XRGrabInteractable>());
            Assign(serialized, "cardCanvas", cardCanvas);
            Assign(serialized, "cardCanvasGroup", group);
            Assign(serialized, "titleText", FindText(cardCanvas.transform, "Background/TitleText"));
            Assign(serialized, "botanicalText", FindText(cardCanvas.transform, "Background/BotanicalText"));
            Assign(serialized, "traitBadgeText", FindText(cardCanvas.transform, "Background/TraitBadge/TraitBadgeText"));
            Assign(serialized, "compoundsText", FindText(cardCanvas.transform, "Background/CompoundsText"));
            Assign(serialized, "summaryText", FindText(cardCanvas.transform, "Background/SummaryText"));
            Assign(serialized, "accentBarImage", FindImage(cardCanvas.transform, "Background/AccentBar"));

            Transform cardTransform = cardCanvas.transform;
            Vector3 parentScale = herbRoot.transform.lossyScale;
            Vector3 canvasLocalScale = new Vector3(
                CanvasWorldScale / Mathf.Max(Mathf.Abs(parentScale.x), 0.0001f),
                CanvasWorldScale / Mathf.Max(Mathf.Abs(parentScale.y), 0.0001f),
                CanvasWorldScale / Mathf.Max(Mathf.Abs(parentScale.z), 0.0001f));
            cardTransform.localScale = canvasLocalScale;
            Vector3 localOffset = new Vector3(0f, CardWorldOffset / Mathf.Max(Mathf.Abs(parentScale.y), 0.0001f), 0f);
            cardTransform.localPosition = localOffset;
            SerializedProperty offsetProperty = serialized.FindProperty("localOffset");
            if (offsetProperty != null)
                offsetProperty.vector3Value = localOffset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            controller.BindHerbData();
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(cardCanvas);
            EditorUtility.SetDirty(group);
            return created;
        }

        private static Canvas CreateCardCanvas(Transform herbRoot)
        {
            GameObject canvasObject = new GameObject(
                "HerbStatCard_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Create herb inspect card");
            canvasObject.transform.SetParent(herbRoot, false);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.enabled = false;
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(CardWorldWidth / CanvasWorldScale, CardWorldHeight / CanvasWorldScale);

            CanvasGroup group = canvasObject.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            Image background = CreateImage(canvasRect, "Background", new Color32(13, 36, 43, 230),
                new Vector2(0.5f, 0.5f), new Vector2(260f, 180f), Vector2.zero);
            background.raycastTarget = false;
            CreateImage(background.rectTransform, "AccentBar", Color.white,
                new Vector2(0f, 1f), new Vector2(260f, 6f), new Vector2(0f, -3f)).raycastTarget = false;
            Image traitBadge = CreateImage(background.rectTransform, "TraitBadge", new Color32(38, 75, 77, 230),
                new Vector2(0f, 1f), new Vector2(180f, 20f), new Vector2(14f, -67f));
            traitBadge.raycastTarget = false;

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null)
                throw new InvalidOperationException("TextMeshPro has no default font asset. Import TMP Essentials and retry.");

            CreateText(background.rectTransform, "TitleText", "Herb", font, 22f,
                new Color32(242, 248, 246, 255), TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(232f, 28f), new Vector2(14f, -13f), FontStyles.Bold);
            CreateText(background.rectTransform, "BotanicalText", "Botanical name", font, 14f,
                new Color32(155, 178, 184, 255), TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(232f, 20f), new Vector2(14f, -42f), FontStyles.Italic);
            CreateText(traitBadge.rectTransform, "TraitBadgeText", "Medicinal Herb", font, 12f,
                new Color32(230, 242, 245, 255), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(172f, 18f), Vector2.zero, FontStyles.Bold);
            CreateText(background.rectTransform, "CompoundsText", "", font, 13f,
                new Color32(77, 255, 158, 255), TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(232f, 55f), new Vector2(14f, -91f), FontStyles.Normal);
            CreateText(background.rectTransform, "SummaryText", "", font, 12f,
                new Color32(230, 242, 245, 255), TextAlignmentOptions.TopLeft,
                new Vector2(0f, 1f), new Vector2(232f, 26f), new Vector2(14f, -146f), FontStyles.Normal);
            CreateText(background.rectTransform, "PromptText", "[A / X] Hide Stats", font, 10f,
                new Color32(155, 178, 184, 255), TextAlignmentOptions.Right,
                new Vector2(1f, 0f), new Vector2(232f, 14f), new Vector2(-14f, 8f), FontStyles.Normal);
            return canvas;
        }

        private static Image CreateImage(RectTransform parent, string name, Color color,
            Vector2 anchor, Vector2 size, Vector2 anchoredPosition)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(imageObject, "Create herb inspect card visual");
            imageObject.transform.SetParent(parent, false);
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text CreateText(RectTransform parent, string name, string initialText,
            TMP_FontAsset font, float fontSize, Color color, TextAlignmentOptions alignment,
            Vector2 anchor, Vector2 size, Vector2 anchoredPosition, FontStyles style)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            Undo.RegisterCreatedObjectUndo(textObject, "Create herb inspect card text");
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = initialText;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static Canvas FindChildCanvas(Transform root)
        {
            Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < canvases.Length; i++)
                if (canvases[i] != null && canvases[i].name == "HerbStatCard_Canvas")
                    return canvases[i];
            return null;
        }

        private static TMP_Text FindText(Transform root, string path)
        {
            Transform target = root.Find(path);
            return target != null ? target.GetComponent<TMP_Text>() : null;
        }

        private static Image FindImage(Transform root, string path)
        {
            Transform target = root.Find(path);
            return target != null ? target.GetComponent<Image>() : null;
        }

        private static void Assign(SerializedObject serialized, string field, UnityEngine.Object value)
        {
            SerializedProperty property = serialized.FindProperty(field);
            if (property != null)
                property.objectReferenceValue = value;
        }

        private static void EnsureHerbCardCopy()
        {
            string[] guids = AssetDatabase.FindAssets("t:HerbDataSO", new[] { HerbDataFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                HerbDataSO data = AssetDatabase.LoadAssetAtPath<HerbDataSO>(path);
                if (data == null)
                    continue;

                string trait = data.PrimaryTraitTag;
                string summary = data.UiSummary;
                GetDefaultCardCopy(data.DisplayName, out string defaultTrait, out string defaultSummary);
                bool changed = false;
                if (string.IsNullOrWhiteSpace(trait))
                {
                    trait = defaultTrait;
                    changed = true;
                }
                if (string.IsNullOrWhiteSpace(summary))
                {
                    summary = defaultSummary;
                    changed = true;
                }
                if (!changed)
                    continue;

                SerializedObject serialized = new SerializedObject(data);
                serialized.FindProperty("primaryTraitTag").stringValue = trait;
                serialized.FindProperty("uiSummary").stringValue = summary;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
        }

        private static void GetDefaultCardCopy(string displayName, out string trait, out string summary)
        {
            switch (displayName)
            {
                case "Echinacea":
                    trait = "Immune Support";
                    summary = "In this simulation, its extract is used to support tissue recovery.";
                    return;
                case "Peppermint":
                    trait = "Airway Soothing";
                    summary = "In this simulation, its extract is used to soothe irritated airways.";
                    return;
                case "Ginger":
                    trait = "Comforting";
                    summary = "In this simulation, its extract supports comfort and joint care.";
                    return;
                case "Turmeric":
                    trait = "Inflammation Support";
                    summary = "In this simulation, its extract supports inflammation care.";
                    return;
                case "Chamomile":
                    trait = "Calming";
                    summary = "In this simulation, its extract is used for calming and comfort.";
                    return;
                case "Tulsi":
                    trait = "Airway & Skin Care";
                    summary = "In this simulation, its extract supports airway and skin care.";
                    return;
                default:
                    trait = "Medicinal Herb";
                    summary = "A medicinal herb used in the conservatory's alchemy recipes.";
                    return;
            }
        }
    }
}
