using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.TestTools;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class OrganEffectCanvasTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private GameObject host;
        private GameObject videoContainer;
        private OrganEffectInfoSO organInfo;
        private OrganEffectCatalogSO catalog;
        private OrganEffectCanvasController controller;
        private Canvas canvas;
        private CanvasGroup canvasGroup;
        private TMP_Text titleText;
        private TMP_Text whatText;
        private TMP_Text howText;
        private TMP_Text propertiesText;
        private VideoPlayer videoPlayer;

        [SetUp]
        public void SetUp()
        {
            organInfo = ScriptableObject.CreateInstance<OrganEffectInfoSO>();
            createdObjects.Add(organInfo);
            SetField(organInfo, "targetOrganId", "Lungs");
            SetField(organInfo, "organTitle", "Lung Test Title");
            SetField(organInfo, "whatItDoes", "Relaxes the airways.");
            SetField(organInfo, "howItWorks", "Reduces local inflammation.");
            SetField(organInfo, "properties", new List<OrganPropertyEntry>
            {
                MakeProperty("Target System", "Respiratory / Bronchi"),
                MakeProperty("Primary Action", "Bronchodilator")
            });
            InvokePrivate(organInfo, "OnEnable");

            catalog = ScriptableObject.CreateInstance<OrganEffectCatalogSO>();
            createdObjects.Add(catalog);
            SetField(catalog, "organEntries", new List<OrganEffectInfoSO> { organInfo });
            InvokePrivate(catalog, "OnEnable");

            host = new GameObject("OrganEffectCanvasTestHost");
            host.SetActive(false);
            createdObjects.Add(host);

            GameObject canvasObject = new GameObject("OrganEffectCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            canvasObject.transform.SetParent(host.transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGroup = canvasObject.GetComponent<CanvasGroup>();

            titleText = CreateText("Title", canvasObject.transform);
            whatText = CreateText("What", canvasObject.transform);
            howText = CreateText("How", canvasObject.transform);
            propertiesText = CreateText("Properties", canvasObject.transform);

            GameObject videoObject = new GameObject("VideoPlayer");
            videoObject.transform.SetParent(host.transform, false);
            videoPlayer = videoObject.AddComponent<VideoPlayer>();

            GameObject videoImageObject = new GameObject("VideoImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            videoImageObject.transform.SetParent(canvasObject.transform, false);
            RawImage videoImage = videoImageObject.GetComponent<RawImage>();

            videoContainer = new GameObject("VideoContainer");
            videoContainer.transform.SetParent(host.transform, false);

            controller = host.AddComponent<OrganEffectCanvasController>();
            SetField(controller, "organCatalog", catalog);
            SetField(controller, "targetCanvas", canvas);
            SetField(controller, "canvasGroup", canvasGroup);
            SetField(controller, "organTitleText", titleText);
            SetField(controller, "whatItDoesText", whatText);
            SetField(controller, "howItWorksText", howText);
            SetField(controller, "propertiesText", propertiesText);
            SetField(controller, "videoPlayer", videoPlayer);
            SetField(controller, "videoDisplayImage", videoImage);
            SetField(controller, "videoContainerRoot", videoContainer);

            // Activate once so Unity runs Awake and guarantees OnDestroy releases the owned RenderTexture.
            host.SetActive(true);
            host.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                    Object.DestroyImmediate(createdObjects[i]);
            }

            createdObjects.Clear();
        }

        [Test]
        public void Catalog_TryGetInfoMatchesOrganIdCaseInsensitivelyAndTrimsWhitespace()
        {
            bool found = catalog.TryGetInfo("  lUnGs  ", out OrganEffectInfoSO resolved);

            Assert.That(found, Is.True);
            Assert.That(resolved, Is.SameAs(organInfo));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Heart")]
        public void Catalog_TryGetInfoReturnsFalseForUnknownOrEmptyIds(string organId)
        {
            bool found = catalog.TryGetInfo(organId, out OrganEffectInfoSO resolved);

            Assert.That(found, Is.False);
            Assert.That(resolved, Is.Null);
        }

        [Test]
        public void ShowForOrgan_PopulatesAllTextSectionsAndEnablesCanvas()
        {
            bool shown = controller.ShowForOrgan("lungs");

            Assert.That(shown, Is.True);
            Assert.That(canvas.enabled, Is.True);
            Assert.That(titleText.text, Is.EqualTo("Lung Test Title"));
            Assert.That(whatText.text, Is.EqualTo("Relaxes the airways."));
            Assert.That(howText.text, Is.EqualTo("Reduces local inflammation."));
            Assert.That(propertiesText.text, Does.Contain("Target System"));
            Assert.That(propertiesText.text, Does.Contain("Respiratory / Bronchi"));
            Assert.That(propertiesText.text, Does.Contain("Primary Action"));
            Assert.That(propertiesText.text, Does.Contain("Bronchodilator"));
            Assert.That(canvasGroup.blocksRaycasts, Is.False);
            Assert.That(canvasGroup.interactable, Is.False);
        }

        [Test]
        public void ShowForOrgan_WithNullVideoClipKeepsCanvasVisibleAndHidesVideoViewport()
        {
            Assert.That(controller.ShowForOrgan("Lungs"), Is.True);

            Assert.That(canvas.enabled, Is.True);
            Assert.That(videoContainer.activeSelf, Is.False);
            Assert.That(videoPlayer.clip, Is.Null);
            Assert.That(videoPlayer.isPlaying, Is.False);
            Assert.That(GetField<RenderTexture>(controller, "videoRenderTexture"), Is.Null,
                "The hidden video surface should not allocate GPU memory until a clip is assigned.");
        }

        [Test]
        public void ShowForOrgan_WithUnknownOrganHidesPreviouslyShownContent()
        {
            Assert.That(controller.ShowForOrgan("Lungs"), Is.True);
            LogAssert.Expect(LogType.Warning, new Regex("No unique organ effect profile is registered for 'Heart'"));
            Assert.That(controller.ShowForOrgan("Heart"), Is.False);

            Assert.That(GetField<float>(controller, "targetAlpha"), Is.Zero);
            Assert.That(videoPlayer.isPlaying, Is.False);
        }

        [Test]
        public void HideCanvas_StopsVideoAndSetsFadeTargetToHidden()
        {
            Assert.That(controller.ShowForOrgan("Lungs"), Is.True);
            canvasGroup.alpha = 1f;

            controller.HideCanvas();

            Assert.That(videoPlayer.isPlaying, Is.False);
            Assert.That(canvasGroup.alpha, Is.EqualTo(1f), "Hide begins a fade instead of hiding the canvas immediately.");
            Assert.That(canvas.enabled, Is.True, "Canvas remains enabled during the fade transition.");
            Assert.That(GetField<float>(controller, "targetAlpha"), Is.EqualTo(0f));
        }

        private static TMP_Text CreateText(string objectName, Transform parent)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            return textObject.GetComponent<TextMeshProUGUI>();
        }

        private static OrganPropertyEntry MakeProperty(string label, string value)
        {
            object boxed = default(OrganPropertyEntry);
            SetField(boxed, "label", label);
            SetField(boxed, "value", value);
            return (OrganPropertyEntry)boxed;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Expected serialized field '{fieldName}' to exist on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Expected field '{fieldName}' to exist on {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"Expected private method '{methodName}' to exist on {target.GetType().Name}.");
            method.Invoke(target, null);
        }

    }
}
