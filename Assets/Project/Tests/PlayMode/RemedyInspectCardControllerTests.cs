using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class RemedyInspectCardControllerTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private RemedyRecipeSO _recipe;
        private GameObject _outputObject;
        private OutputRemedyCube _output;
        private RemedyInspectCardController _controller;
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private TMP_Text _title;
        private TMP_Text _effect;
        private TMP_Text _targetArea;
        private TMP_Text _potency;
        private Image _accent;

        [SetUp]
        public void SetUp()
        {
            _recipe = ScriptableObject.CreateInstance<RemedyRecipeSO>();
            _assets.Add(_recipe);
            SetField(_recipe, "remedyName", "Lung Soother");
            SetField(_recipe, "clinicalEffect", "Soothes bronchial inflammation.");
            SetField(_recipe, "targetBodyArea", "Lungs");

            CreateOutputRig(withMesh: true);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _objects.Count - 1; i >= 0; i--)
            {
                if (_objects[i] != null)
                    Object.Destroy(_objects[i]);
            }
            _objects.Clear();

            for (int i = _assets.Count - 1; i >= 0; i--)
            {
                if (_assets[i] != null)
                    Object.Destroy(_assets[i]);
            }
            _assets.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator OutputInitializationDisplaysPayloadAndAnchorsCardAboveMesh()
        {
            Assert.That(_canvas.enabled, Is.False, "The card remains hidden before a remedy payload exists.");
            Assert.That(_canvasRect.sizeDelta, Is.EqualTo(new Vector2(260f, 180f)));
            Vector3 authoredScale = _canvasRect.localScale;
            Vector3 titlePosition = _title.rectTransform.localPosition;
            Vector3 effectPosition = _effect.rectTransform.localPosition;

            Color liquidColor = new Color(0.2f, 0.9f, 1f, 1f);
            var payload = new RemedyPayload(_recipe, 85f, liquidColor);
            _output.Initialize(payload);
            yield return null;

            Assert.That(_canvas.enabled, Is.True);
            Assert.That(_title.text, Is.EqualTo("Lung Soother"));
            Assert.That(_effect.text, Is.EqualTo("Soothes bronchial inflammation."));
            Assert.That(_targetArea.text, Is.EqualTo("Target area: Lungs"));
            Assert.That(_potency.text, Is.EqualTo("85% potency"));
            Assert.That(_accent.color, Is.EqualTo(liquidColor));
            Assert.That(_canvasRect.sizeDelta, Is.EqualTo(new Vector2(260f, 180f)), "Anchoring must not resize the card.");
            Assert.That(_canvasRect.localScale, Is.EqualTo(authoredScale), "Anchoring must preserve its authored scale.");
            Assert.That(_title.rectTransform.localPosition, Is.EqualTo(titlePosition), "Anchoring must not move text layout.");
            Assert.That(_effect.rectTransform.localPosition, Is.EqualTo(effectPosition), "Anchoring must not move text layout.");
            Assert.That(_canvas.GetComponent<GraphicRaycaster>(), Is.Null);
            Assert.That(_canvas.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            Assert.That(_canvas.GetComponent<CanvasGroup>().interactable, Is.False);

            Renderer meshRenderer = _outputObject.GetComponent<Renderer>();
            float bottom = GetWorldBottom(_canvasRect);
            Assert.That(bottom - meshRenderer.bounds.max.y, Is.GreaterThanOrEqualTo(0.039f),
                "The entire card should clear the output mesh by the authored 0.04m gap.");

            _outputObject.transform.position += new Vector3(0.25f, 0.5f, -0.2f);
            yield return null;
            bottom = GetWorldBottom(_canvasRect);
            Assert.That(bottom - meshRenderer.bounds.max.y, Is.GreaterThanOrEqualTo(0.039f),
                "The card should continue following the output as it moves.");
        }

        [UnityTest]
        public IEnumerator CardUsesLocalFallbackOffsetWhenOutputHasNoUsableRenderer()
        {
            _outputObject.GetComponent<Renderer>().enabled = false;
            Vector3 fallbackOffset = new Vector3(0.05f, 0.22f, -0.03f);
            SetField(_controller, "fallbackLocalOffset", fallbackOffset);

            var payload = new RemedyPayload(_recipe, 50f, Color.white);
            _output.Initialize(payload);
            yield return null;

            Assert.That(_canvas.enabled, Is.True);
            Vector3 expected = _outputObject.transform.TransformPoint(fallbackOffset);
            Assert.That(Vector3.Distance(_canvasRect.position, expected), Is.LessThan(0.001f));
        }

        private void CreateOutputRig(bool withMesh)
        {
            _outputObject = withMesh ? GameObject.CreatePrimitive(PrimitiveType.Cube) : new GameObject("Output Without Renderer");
            _outputObject.name = "Remedy Output Test Rig";
            _outputObject.SetActive(false);
            _objects.Add(_outputObject);
            Collider collider = _outputObject.GetComponent<Collider>();
            if (collider != null)
                Object.DestroyImmediate(collider);
            _output = _outputObject.AddComponent<OutputRemedyCube>();

            GameObject canvasObject = new GameObject("Remedy Inspect Card", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(_outputObject.transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvasRect = canvasObject.GetComponent<RectTransform>();
            _canvasRect.sizeDelta = new Vector2(260f, 180f);
            _canvasRect.localScale = Vector3.one * 0.001f;
            CanvasGroup group = canvasObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            _title = CreateText(canvasObject.transform, "Title");
            _effect = CreateText(canvasObject.transform, "Clinical Effect");
            _targetArea = CreateText(canvasObject.transform, "Target Area");
            _potency = CreateText(canvasObject.transform, "Potency");
            GameObject accentObject = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            accentObject.transform.SetParent(canvasObject.transform, false);
            _accent = accentObject.GetComponent<Image>();

            GameObject inactiveMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            inactiveMesh.name = "Disabled Renderer Excluded From Bounds";
            inactiveMesh.transform.SetParent(_outputObject.transform, false);
            inactiveMesh.transform.localPosition = Vector3.up * 50f;
            inactiveMesh.GetComponent<Renderer>().enabled = false;
            Collider inactiveCollider = inactiveMesh.GetComponent<Collider>();
            if (inactiveCollider != null)
                Object.DestroyImmediate(inactiveCollider);

            _controller = _outputObject.AddComponent<RemedyInspectCardController>();
            SetField(_controller, "outputRemedyCube", _output);
            SetField(_controller, "cardCanvas", _canvas);
            SetField(_controller, "cardCanvasGroup", group);
            SetField(_controller, "titleText", _title);
            SetField(_controller, "clinicalEffectText", _effect);
            SetField(_controller, "targetBodyAreaText", _targetArea);
            SetField(_controller, "potencyText", _potency);
            SetField(_controller, "accentBarImage", _accent);
            _outputObject.SetActive(true);
        }

        private static TMP_Text CreateText(Transform parent, string objectName)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            return textObject.GetComponent<TextMeshProUGUI>();
        }

        private static float GetWorldBottom(RectTransform rect)
        {
            float halfWidth = rect.rect.width * rect.lossyScale.x * 0.5f;
            float halfHeight = rect.rect.height * rect.lossyScale.y * 0.5f;
            float projectedHalfHeight = Mathf.Abs(rect.right.y) * halfWidth + Mathf.Abs(rect.up.y) * halfHeight;
            return rect.position.y - projectedHalfHeight;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find serialized field '{fieldName}'.");
            field.SetValue(target, value);
        }
    }
}
