using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class RemedyAnatomyDisplayRouterTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private OrganEffectInfoSO _lungSootherInfo;
        private OrganEffectInfoSO _airwayPurifierInfo;
        private OrganEffectCatalogSO _catalog;
        private RemedyRecipeSO _airwayRecipe;
        private GameObject _host;
        private GameObject _lungAnchor;
        private LineRenderer _line;
        private Canvas _canvas;
        private TMP_Text _titleText;
        private TMP_Text _whatText;
        private OrganPointerLineRenderer _pointer;
        private OrganEffectCanvasController _effectCanvas;
        private RemedyAnatomyDisplayRouter _router;

        [SetUp]
        public void SetUp()
        {
            _lungSootherInfo = CreateEffect("Effect_LungSoother", "Lungs", "Lung Soother Profile", "Calms lower airway inflammation.");
            _airwayPurifierInfo = CreateEffect("Effect_AirwayPurifier", "Lungs", "Airway Purifier Profile", "Clears upper airway congestion.");

            _catalog = ScriptableObject.CreateInstance<OrganEffectCatalogSO>();
            _createdObjects.Add(_catalog);
            SetField(_catalog, "organEntries", new List<OrganEffectInfoSO> { _lungSootherInfo, _airwayPurifierInfo });

            _airwayRecipe = ScriptableObject.CreateInstance<RemedyRecipeSO>();
            _createdObjects.Add(_airwayRecipe);
            SetField(_airwayRecipe, "organEffectInfo", _airwayPurifierInfo);

            _lungAnchor = new GameObject("Anchor_Lungs");
            _createdObjects.Add(_lungAnchor);
            _lungAnchor.transform.position = new Vector3(0.4f, 0.7f, 1.2f);

            _host = new GameObject("RemedyAnatomyDisplayRouterTestHost");
            _host.SetActive(false);
            _createdObjects.Add(_host);

            _line = _host.AddComponent<LineRenderer>();
            _pointer = _host.AddComponent<OrganPointerLineRenderer>();
            SetField(_pointer, "organAnchors", new[]
            {
                new SingleMeshOrganAnchor { organId = "Lungs", anchorTransform = _lungAnchor.transform }
            });

            GameObject canvasObject = new GameObject("OrganEffectCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            canvasObject.transform.SetParent(_host.transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _titleText = CreateText("OrganTitle", canvasObject.transform);
            _whatText = CreateText("WhatItDoes", canvasObject.transform);

            _effectCanvas = _host.AddComponent<OrganEffectCanvasController>();
            SetField(_effectCanvas, "targetCanvas", _canvas);
            SetField(_effectCanvas, "canvasGroup", canvasObject.GetComponent<CanvasGroup>());
            SetField(_effectCanvas, "organCatalog", _catalog);
            SetField(_effectCanvas, "organTitleText", _titleText);
            SetField(_effectCanvas, "whatItDoesText", _whatText);

            _router = _host.AddComponent<RemedyAnatomyDisplayRouter>();
            SetField(_router, "pointerLine", _pointer);
            SetField(_router, "effectCanvas", _effectCanvas);
            SetField(_router, "fallbackCatalog", _catalog);

            _host.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                    Object.DestroyImmediate(_createdObjects[i]);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void OrganEffectInfo_ExposesDistinctProfileAndSharedTargetIdentity()
        {
            Assert.That(_lungSootherInfo.EffectProfileId, Is.EqualTo("Effect_LungSoother"));
            Assert.That(_airwayPurifierInfo.EffectProfileId, Is.EqualTo("Effect_AirwayPurifier"));
            Assert.That(_lungSootherInfo.TargetOrganId, Is.EqualTo("Lungs"));
            Assert.That(_airwayPurifierInfo.TargetOrganId, Is.EqualTo("Lungs"));
        }

        [Test]
        public void Catalog_LooksUpUniqueEffectProfileAndAllowsMultipleProfilesPerOrgan()
        {
            Assert.That(_catalog.TryGetByEffectProfileId(" effect_airwaypurifier ", out OrganEffectInfoSO byProfile), Is.True);
            Assert.That(byProfile, Is.SameAs(_airwayPurifierInfo));

            Assert.That(_catalog.TryGetByTargetOrganId(" lungs ", out OrganEffectInfoSO byOrgan), Is.True);
            Assert.That(byOrgan, Is.SameAs(_lungSootherInfo), "Target-organ lookup returns the first registered profile; multiple profiles may share the anchor.");
        }

        [Test]
        public void RemedyRecipe_ExposesItsDirectOrganEffectReference()
        {
            Assert.That(_airwayRecipe.OrganEffectInfo, Is.SameAs(_airwayPurifierInfo));
        }

        [Test]
        public void Router_PresentsRecipeSpecificProfileWhileAimingAtSharedOrganAnchor()
        {
            var payload = new RemedyPayload(_airwayRecipe, 90f, Color.green);

            _router.PresentRemedyEffect(payload);

            Assert.That(_line.enabled, Is.True);
            Assert.That(_line.GetPosition(1), Is.EqualTo(_lungAnchor.transform.position));
            Assert.That(_canvas.enabled, Is.True);
            Assert.That(_titleText.text, Is.EqualTo("Airway Purifier Profile"));
            Assert.That(_whatText.text, Is.EqualTo("Clears upper airway congestion."));
        }

        [Test]
        public void AuthoredRecipeManifest_ReferencesFiveDistinctProfilesAndCorrectTargets()
        {
            string[] recipeNames =
            {
                "Recipe_LungSoother", "Recipe_AirwayPurifier", "Recipe_JointElixir",
                "Recipe_CalmTincture", "Recipe_WoundAntiseptic"
            };
            string[] profileNames =
            {
                "OrganEffect_LungSoother", "OrganEffect_AirwayPurifier", "OrganEffect_JointElixir",
                "OrganEffect_CalmTincture", "OrganEffect_WoundAntiseptic"
            };
            string[] targetOrganIds = { "Lungs", "Lungs", "Joints", "Stomach", "Heart" };
            var profileIds = new HashSet<string>();

            for (int i = 0; i < recipeNames.Length; i++)
            {
                var recipe = AssetDatabase.LoadAssetAtPath<RemedyRecipeSO>(
                    $"Assets/Project/HerbalMixing/Data/Recipes/{recipeNames[i]}.asset");
                var expectedProfile = AssetDatabase.LoadAssetAtPath<OrganEffectInfoSO>(
                    $"Assets/Project/HerbalMixing/Data/Organs/{profileNames[i]}.asset");

                Assert.That(recipe, Is.Not.Null, $"Missing authored recipe {recipeNames[i]}.");
                Assert.That(expectedProfile, Is.Not.Null, $"Missing authored effect profile {profileNames[i]}.");
                Assert.That(recipe.OrganEffectInfo, Is.SameAs(expectedProfile), $"Wrong effect link on {recipeNames[i]}.");
                Assert.That(recipe.OrganEffectInfo.TargetOrganId, Is.EqualTo(targetOrganIds[i]));
                if (i < 3)
                {
                    Assert.That(recipe.OrganEffectInfo.RealLifeEffectVideo, Is.Not.Null,
                        $"Expected a video clip on {profileNames[i]} because a matching project video exists.");
                }
                Assert.That(profileIds.Add(recipe.OrganEffectInfo.EffectProfileId), Is.True,
                    $"Effect profile ID '{recipe.OrganEffectInfo.EffectProfileId}' is duplicated.");
            }
        }

        [Test]
        public void Router_MissingRecipeProfileKeepsFallbackPointerAndHidesRecipeCanvas()
        {
            string originalTitle = _titleText.text;
            SetField(_airwayRecipe, "organEffectInfo", null);
            var payload = new RemedyPayload(_airwayRecipe, 90f, Color.green);

            _router.PresentRemedyEffect(payload, "Lungs");

            Assert.That(_line.enabled, Is.True);
            Assert.That(_line.GetPosition(1), Is.EqualTo(_lungAnchor.transform.position));
            Assert.That(_titleText.text, Is.EqualTo(originalTitle), "A missing recipe profile must not display unrelated recipe content.");
        }

        [Test]
        public void Router_AmbiguousConditionTargetPointsOrganWithoutShowingArbitraryRecipeProfile()
        {
            string originalTitle = _titleText.text;
            _router.PresentConditionOrgan("Lungs");

            Assert.That(_line.enabled, Is.True);
            Assert.That(_line.GetPosition(1), Is.EqualTo(_lungAnchor.transform.position));
            Assert.That(_titleText.text, Is.EqualTo(originalTitle), "An ambiguous organ lookup must not choose the first recipe profile.");
        }

        [Test]
        public void Router_PresentsExplicitConditionProfileForSharedOrgan()
        {
            ConditionDataSO condition = ScriptableObject.CreateInstance<ConditionDataSO>();
            _createdObjects.Add(condition);
            SetField(condition, "targetOrganAnchorId", "Lungs");
            SetField(condition, "organEffectInfo", _airwayPurifierInfo);

            Assert.That(_router.PresentConditionEffect(condition), Is.True);

            Assert.That(_line.enabled, Is.True);
            Assert.That(_line.GetPosition(1), Is.EqualTo(_lungAnchor.transform.position));
            Assert.That(_canvas.enabled, Is.True);
            Assert.That(_titleText.text, Is.EqualTo("Airway Purifier Profile"));
        }

        [Test]
        public void Router_ConditionWithoutExplicitProfileKeepsPointerAndHidesCanvas()
        {
            ConditionDataSO condition = ScriptableObject.CreateInstance<ConditionDataSO>();
            _createdObjects.Add(condition);
            SetField(condition, "targetOrganAnchorId", "Lungs");
            string originalTitle = _titleText.text;

            Assert.That(_router.PresentConditionEffect(condition), Is.False);

            Assert.That(_line.enabled, Is.True);
            Assert.That(_line.GetPosition(1), Is.EqualTo(_lungAnchor.transform.position));
            Assert.That(_titleText.text, Is.EqualTo(originalTitle));
        }

        [Test]
        public void EffectCanvas_ShowEffectHandlesMissingVideoClip()
        {
            Assert.That(_airwayPurifierInfo.RealLifeEffectVideo, Is.Null);
            Assert.DoesNotThrow(() => _effectCanvas.ShowEffect(_airwayPurifierInfo));
            Assert.That(_canvas.enabled, Is.True);
        }

        [Test]
        public void EffectCanvas_ShowForOrganRejectsAmbiguousRecipeProfiles()
        {
            Assert.That(_effectCanvas.ShowForOrgan("Lungs"), Is.False);
            Assert.That(_titleText.text, Is.Not.EqualTo("Lung Soother Profile"));
            Assert.That(_titleText.text, Is.Not.EqualTo("Airway Purifier Profile"));
        }

        private OrganEffectInfoSO CreateEffect(string profileId, string targetOrganId, string title, string what)
        {
            OrganEffectInfoSO info = ScriptableObject.CreateInstance<OrganEffectInfoSO>();
            _createdObjects.Add(info);
            SetField(info, "effectProfileId", profileId);
            SetField(info, "targetOrganId", targetOrganId);
            SetField(info, "organTitle", title);
            SetField(info, "whatItDoes", what);
            return info;
        }

        private static TMP_Text CreateText(string objectName, Transform parent)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            return textObject.GetComponent<TextMeshProUGUI>();
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Expected serialized field '{fieldName}' on {target.GetType().Name}.");
            field.SetValue(target, value);
        }
    }
}
