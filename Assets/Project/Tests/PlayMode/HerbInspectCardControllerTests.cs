using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class HerbInspectCardControllerTests
    {
        private readonly List<GameObject> gameObjects = new List<GameObject>();
        private readonly List<ScriptableObject> scriptableObjects = new List<ScriptableObject>();
        private XRInteractionManager interactionManager;
        private XRDirectInteractor handInteractor;
        private XRSocketInteractor socketInteractor;
        private XRGrabInteractable grabInteractable;
        private HerbInspectCardController controller;
        private Canvas cardCanvas;
        private CanvasGroup cardCanvasGroup;
        private TMP_Text titleText;
        private TMP_Text botanicalText;
        private TMP_Text traitText;
        private TMP_Text compoundsText;
        private TMP_Text summaryText;
        private Image accentImage;
        private HerbDataSO herbData;
        private Keyboard keyboard;
        private InputAction toggleAction;

        [SetUp]
        public void SetUp()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();

            GameObject managerObject = CreateObject("Inspect Test Interaction Manager");
            interactionManager = managerObject.AddComponent<XRInteractionManager>();

            herbData = ScriptableObject.CreateInstance<HerbDataSO>();
            scriptableObjects.Add(herbData);
            SetField(herbData, "herbId", 1);
            SetField(herbData, "displayName", "Echinacea");
            SetField(herbData, "botanicalName", "Echinacea purpurea");
            SetField(herbData, "primaryTraitTag", "Immune Support");
            SetField(herbData, "uiSummary", "Supports the body's natural defenses.");
            SetField(herbData, "tintColor", new Color(0.61f, 0.36f, 0.89f, 1f));
            SetField(herbData, "compounds", new List<CompoundEntry>
            {
                new CompoundEntry(CompoundType.AntiInflammatory, 0.6f),
                new CompoundEntry(CompoundType.Antiseptic, 0.3f)
            });

            GameObject herbObject = CreateObject("Inspectable Herb");
            herbObject.SetActive(false);
            herbObject.AddComponent<BoxCollider>();
            grabInteractable = herbObject.AddComponent<XRGrabInteractable>();
            HerbItem herbItem = herbObject.AddComponent<HerbItem>();
            SetField(herbItem, "herbData", herbData);

            GameObject mainVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mainVisual.name = "Herb Main Visual";
            mainVisual.transform.SetParent(herbObject.transform, false);
            mainVisual.transform.localScale = Vector3.one * 0.5f;

            GameObject tallVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tallVisual.name = "Herb Tall Child Visual";
            tallVisual.transform.SetParent(herbObject.transform, false);
            tallVisual.transform.localPosition = new Vector3(0.2f, 0.6f, 0f);
            tallVisual.transform.localScale = new Vector3(0.4f, 1.2f, 0.4f);

            GameObject disabledVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            disabledVisual.name = "Disabled Renderer Must Not Affect Card Anchor";
            disabledVisual.transform.SetParent(herbObject.transform, false);
            disabledVisual.transform.localPosition = new Vector3(0f, 50f, 0f);
            disabledVisual.GetComponent<Renderer>().enabled = false;

            GameObject canvasObject = new GameObject("Herb Stat Card", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(herbObject.transform, false);
            cardCanvas = canvasObject.GetComponent<Canvas>();
            cardCanvas.renderMode = RenderMode.WorldSpace;
            cardCanvas.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 180f);
            canvasObject.transform.localScale = Vector3.one * 0.001f;
            cardCanvasGroup = canvasObject.AddComponent<CanvasGroup>();
            titleText = CreateText(canvasObject.transform, "Title");
            botanicalText = CreateText(canvasObject.transform, "Botanical");
            traitText = CreateText(canvasObject.transform, "Trait");
            compoundsText = CreateText(canvasObject.transform, "Compounds");
            summaryText = CreateText(canvasObject.transform, "Summary");
            GameObject accentObject = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            accentObject.transform.SetParent(canvasObject.transform, false);
            accentImage = accentObject.GetComponent<Image>();

            toggleAction = new InputAction("Test Toggle Herb Card", InputActionType.Button, "<Keyboard>/space");
            InputActionProperty actionProperty = new InputActionProperty(toggleAction);
            SetField(herbObject.AddComponent<HerbInspectCardController>(), "toggleStatsAction", actionProperty);
            controller = herbObject.GetComponent<HerbInspectCardController>();
            SetField(controller, "herbItem", herbItem);
            SetField(controller, "grabInteractable", grabInteractable);
            SetField(controller, "cardCanvas", cardCanvas);
            SetField(controller, "cardCanvasGroup", cardCanvasGroup);
            SetField(controller, "titleText", titleText);
            SetField(controller, "botanicalText", botanicalText);
            SetField(controller, "traitBadgeText", traitText);
            SetField(controller, "compoundsText", compoundsText);
            SetField(controller, "summaryText", summaryText);
            SetField(controller, "accentBarImage", accentImage);
            herbObject.SetActive(true);

            handInteractor = CreateDirectInteractor("Test Hand Interactor");
            socketInteractor = CreateSocketInteractor("Test Herb Socket");
            grabInteractable.interactionManager = interactionManager;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = gameObjects.Count - 1; i >= 0; i--)
            {
                if (gameObjects[i] != null)
                    Object.Destroy(gameObjects[i]);
            }
            gameObjects.Clear();

            for (int i = scriptableObjects.Count - 1; i >= 0; i--)
            {
                if (scriptableObjects[i] != null)
                    Object.Destroy(scriptableObjects[i]);
            }
            scriptableObjects.Clear();

            yield return null;
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            keyboard = null;
            toggleAction = null; // The controller owns and disposes this action.
        }

        [UnityTest]
        public IEnumerator ToggleInputDoesNotOpenCardUntilHerbIsSelectedByHand()
        {
            AssertHidden();
            PressToggle();
            AssertHidden();

            interactionManager.SelectEnterUnconditionally(handInteractor, grabInteractable);
            Assert.That(grabInteractable.isSelected, Is.True);
            PressToggle();
            Assert.That(cardCanvas.enabled, Is.True);
            Assert.That(cardCanvasGroup.alpha, Is.EqualTo(0f), "The fade starts from the hidden alpha.");

            interactionManager.SelectExit((IXRSelectInteractor)handInteractor, (IXRSelectInteractable)grabInteractable);
            yield return WaitUntilCardDisabled();
        }

        [UnityTest]
        public IEnumerator HandToggleOpensAndClosesCardAndReleaseFinishesFade()
        {
            interactionManager.SelectEnterUnconditionally(handInteractor, grabInteractable);
            PressToggle();
            Assert.That(cardCanvas.enabled, Is.True);

            PressToggle();
            Assert.That(cardCanvas.enabled, Is.True, "The close transition remains enabled until its fade completes.");
            yield return WaitUntilCardDisabled();
            Assert.That(cardCanvasGroup.alpha, Is.Zero);

            PressToggle();
            Assert.That(cardCanvas.enabled, Is.True);
            interactionManager.SelectExit((IXRSelectInteractor)handInteractor, (IXRSelectInteractable)grabInteractable);
            Assert.That(grabInteractable.isSelected, Is.False);
            yield return WaitUntilCardDisabled();
        }

        [UnityTest]
        public IEnumerator BillboardTurnsTheReadableCanvasFaceTowardTheHeadset()
        {
            GameObject cameraObject = CreateObject("Inspect Card Test Headset Camera");
            Camera testCamera = cameraObject.AddComponent<Camera>();
            testCamera.transform.position = cardCanvas.transform.position + Vector3.back * 2f;
            SetField(controller, "_headCameraTransform", testCamera.transform);

            interactionManager.SelectEnterUnconditionally(handInteractor, grabInteractable);
            PressToggle();
            yield return null;

            Vector3 toCamera = (testCamera.transform.position - cardCanvas.transform.position).normalized;
            float frontFacingDot = Vector3.Dot(-cardCanvas.transform.forward, toCamera);
            Assert.That(frontFacingDot, Is.GreaterThan(0.99f),
                "World-space uGUI's readable -Z face should point at the headset, not expose text through the back.");

            interactionManager.SelectExit((IXRSelectInteractor)handInteractor, (IXRSelectInteractable)grabInteractable);
            yield return WaitUntilCardDisabled();
        }

        [UnityTest]
        public IEnumerator CardStaysAboveCombinedHerbRendererBoundsWithoutChangingCanvasSize()
        {
            RectTransform cardRect = cardCanvas.GetComponent<RectTransform>();
            Vector2 originalSize = cardRect.sizeDelta;
            Vector3 originalScale = cardRect.localScale;
            string originalTitle = titleText.text;
            const float clearance = 0.035f;
            SetField(controller, "meshTopClearance", clearance);

            Renderer[] renderers = controller.GetComponentsInChildren<Renderer>(true);
            float herbTop = float.NegativeInfinity;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                    herbTop = Mathf.Max(herbTop, renderer.bounds.max.y);
            }
            Assert.That(herbTop, Is.LessThan(10f), "The disabled renderer at y=50 must be excluded.");

            interactionManager.SelectEnterUnconditionally(handInteractor, grabInteractable);
            PressToggle();
            yield return null;

            float cardBottom = GetCardBottomY(cardRect);
            Assert.That(cardBottom - herbTop, Is.GreaterThanOrEqualTo(clearance - 0.001f),
                "The card's lower edge should clear the top of the combined active child-renderer bounds.");
            Assert.That(cardRect.sizeDelta, Is.EqualTo(originalSize), "Placement must not resize the Canvas layout.");
            Assert.That(cardRect.localScale, Is.EqualTo(originalScale), "Placement must not change the Canvas scale.");
            Assert.That(titleText.text, Is.EqualTo(originalTitle), "Placement must not alter text content or layout.");

            controller.transform.position += new Vector3(0.3f, 0.7f, -0.2f);
            yield return null;
            herbTop = float.NegativeInfinity;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                    herbTop = Mathf.Max(herbTop, renderer.bounds.max.y);
            }
            cardBottom = GetCardBottomY(cardRect);
            Assert.That(cardBottom - herbTop, Is.GreaterThanOrEqualTo(clearance - 0.001f),
                "The card should preserve its world-space clearance as the held herb moves.");

            interactionManager.SelectExit((IXRSelectInteractor)handInteractor, (IXRSelectInteractable)grabInteractable);
            yield return WaitUntilCardDisabled();
        }

        [UnityTest]
        public IEnumerator SocketSelectionDoesNotQualifyAsAHandHoldingTheHerb()
        {
            interactionManager.SelectEnterUnconditionally(socketInteractor, grabInteractable);
            Assert.That(grabInteractable.isSelected, Is.True, "The test must exercise an actual XR selection.");

            PressToggle();

            AssertHidden();
            yield return null;
            AssertHidden();
        }

        [Test]
        public void BindHerbDataPopulatesLabelsAndTintWithoutAddingRaycastBlocking()
        {
            Assert.That(titleText.text, Is.EqualTo("Echinacea"));
            Assert.That(botanicalText.text, Is.EqualTo("Echinacea purpurea"));
            Assert.That(traitText.text, Is.EqualTo("Immune Support"));
            Assert.That(compoundsText.text, Does.Contain("Anti-Inflammatory"));
            Assert.That(compoundsText.text, Does.Contain("60%"));
            Assert.That(compoundsText.text, Does.Contain("Antiseptic"));
            Assert.That(compoundsText.text, Does.Contain("30%"));
            Assert.That(summaryText.text, Is.EqualTo("Supports the body's natural defenses."));
            Assert.That(accentImage.color, Is.EqualTo(herbData.TintColor));
            Assert.That(cardCanvasGroup.blocksRaycasts, Is.False);
            Assert.That(cardCanvasGroup.interactable, Is.False);
            Assert.That(cardCanvas.enabled, Is.False);
        }

        [Test]
        public void UnconfiguredControllerCreatesButtonActionForBothControllerPrimaryButtons()
        {
            GameObject freshControllerObject = CreateObject("Fresh Herb Inspect Controller");
            freshControllerObject.SetActive(false);
            HerbInspectCardController freshController = freshControllerObject.AddComponent<HerbInspectCardController>();
            InputActionProperty inputProperty = GetField<InputActionProperty>(freshController, "toggleStatsAction");
            Assert.That(inputProperty.reference, Is.Null);
            Assert.That(inputProperty.action, Is.Null);

            freshControllerObject.SetActive(true);

            InputAction ownedAction = GetField<InputAction>(freshController, "_ownedToggleAction");
            Assert.That(ownedAction, Is.Not.Null);
            Assert.That(ownedAction.type, Is.EqualTo(InputActionType.Button));
            Assert.That(ownedAction.bindings.Count, Is.EqualTo(2));
            Assert.That(ownedAction.bindings[0].path, Is.EqualTo("<XRController>{RightHand}/primaryButton"));
            Assert.That(ownedAction.bindings[1].path, Is.EqualTo("<XRController>{LeftHand}/primaryButton"));
        }

        [UnityTest]
        public IEnumerator DisableReenableKeepsCurrentHandSelectionAndLaterRegrabDoesNotDuplicateInput()
        {
            interactionManager.SelectEnterUnconditionally(handInteractor, grabInteractable);
            Assert.That(grabInteractable.isSelected, Is.True);

            controller.enabled = false;
            AssertHidden();
            PressToggle();
            AssertHidden();

            controller.enabled = true;
            Assert.That(grabInteractable.isSelected, Is.True,
                "Disabling the card controller should not release the XR grab.");
            PressToggle();
            Assert.That(cardCanvas.enabled, Is.True,
                "A still-selected hand should be recognized after the controller is re-enabled.");

            interactionManager.SelectExit((IXRSelectInteractor)handInteractor, (IXRSelectInteractable)grabInteractable);
            Assert.That(grabInteractable.isSelected, Is.False);
            yield return WaitUntilCardDisabled();
            yield return null;

            // Re-grab after a frame so the XRI selection-exit state is fully reconciled.
            interactionManager.SelectEnterUnconditionally(handInteractor, grabInteractable);
            Assert.That(grabInteractable.isSelected, Is.True);
            PressToggle();

            Assert.That(cardCanvas.enabled, Is.True,
                "A single press after re-grab should toggle once; duplicate action subscriptions would toggle twice.");
            interactionManager.SelectExit((IXRSelectInteractor)handInteractor, (IXRSelectInteractable)grabInteractable);
            yield return WaitUntilCardDisabled();
        }

        private XRDirectInteractor CreateDirectInteractor(string objectName)
        {
            GameObject interactorObject = CreateObject(objectName);
            SphereCollider collider = interactorObject.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            XRDirectInteractor interactor = interactorObject.AddComponent<XRDirectInteractor>();
            interactor.interactionManager = interactionManager;
            return interactor;
        }

        private XRSocketInteractor CreateSocketInteractor(string objectName)
        {
            GameObject interactorObject = CreateObject(objectName);
            SphereCollider collider = interactorObject.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            XRSocketInteractor interactor = interactorObject.AddComponent<XRSocketInteractor>();
            interactor.interactionManager = interactionManager;
            return interactor;
        }

        private static TMP_Text CreateText(Transform parent, string objectName)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            return textObject.GetComponent<TextMeshProUGUI>();
        }

        private GameObject CreateObject(string objectName)
        {
            GameObject created = new GameObject(objectName);
            gameObjects.Add(created);
            return created;
        }

        private void PressToggle()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            InputSystem.Update();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
        }

        private IEnumerator WaitUntilCardDisabled()
        {
            const int frameLimit = 60;
            for (int i = 0; i < frameLimit && cardCanvas.enabled; i++)
                yield return null;
            Assert.That(cardCanvas.enabled, Is.False,
                $"The card should finish its 0.15-second fade within {frameLimit} frames.");
        }

        private void AssertHidden()
        {
            Assert.That(cardCanvas.enabled, Is.False);
            Assert.That(cardCanvasGroup.alpha, Is.Zero);
        }

        private static float GetCardBottomY(RectTransform cardRect)
        {
            float halfWidth = cardRect.rect.width * cardRect.lossyScale.x * 0.5f;
            float halfHeight = cardRect.rect.height * cardRect.lossyScale.y * 0.5f;
            float projectedHalfExtent = Mathf.Abs(cardRect.right.y) * halfWidth
                + Mathf.Abs(cardRect.up.y) * halfHeight;
            return cardRect.position.y - projectedHalfExtent;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find serialized field '{fieldName}'.");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find field '{fieldName}'.");
            return (T)field.GetValue(target);
        }
    }
}
