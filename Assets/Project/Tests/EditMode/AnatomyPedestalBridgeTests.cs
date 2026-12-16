using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class AnatomyPedestalBridgeTests
    {
        private GameObject _root;
        private GameObject _targetObject;
        private GameObject _remedyObject;
        private GameObject _beamObject;
        private XRSocketInteractor _socket;
        private XRGrabInteractable _remedyInteractable;
        private OutputRemedyCube _output;
        private LootBeamOrganVfxController _beam;
        private LineRenderer _pointerLine;
        private OrganPointerLineRenderer _pointer;
        private AnatomyPedestalBridge _bridge;
        private ConditionDataSO _condition;
        private RemedyRecipeSO _recipe;
        private ParticleSystem _particleSystem;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("AnatomyPedestalBridgeTest");
            _root.SetActive(false);

            var socketObject = new GameObject("RemedySocket");
            socketObject.transform.SetParent(_root.transform, false);
            _socket = socketObject.AddComponent<XRSocketInteractor>();

            _targetObject = new GameObject("Anchor_Lungs");
            _targetObject.transform.position = new Vector3(0f, 0f, 1f);
            _targetObject.transform.SetParent(_root.transform, true);

            _beamObject = new GameObject("Beam");
            _beamObject.transform.SetParent(_root.transform, false);
            var particleObject = new GameObject("Particle");
            particleObject.transform.SetParent(_beamObject.transform, false);
            _particleSystem = particleObject.AddComponent<ParticleSystem>();
            var particleMain = _particleSystem.main;
            particleMain.playOnAwake = false;
            _beam = _beamObject.AddComponent<LootBeamOrganVfxController>();
            SetField(_beam, "aimPivot", _beamObject.transform);
            SetField(_beam, "rotatedLootVfxRoot", _beamObject.transform);
            SetField(_beam, "organAnchors", new[]
            {
                new SingleMeshOrganAnchor { organId = "Lungs", anchorTransform = _targetObject.transform }
            });

            var pointerObject = new GameObject("OrganPointer");
            pointerObject.transform.SetParent(_root.transform, false);
            _pointerLine = pointerObject.AddComponent<LineRenderer>();
            _pointer = pointerObject.AddComponent<OrganPointerLineRenderer>();
            SetField(_pointer, "originPoint", socketObject.transform);
            SetField(_pointer, "organAnchors", new[]
            {
                new SingleMeshOrganAnchor { organId = "Lungs", anchorTransform = _targetObject.transform }
            });

            _remedyObject = new GameObject("Remedy");
            _remedyObject.transform.SetParent(_root.transform, false);
            _remedyInteractable = _remedyObject.AddComponent<XRGrabInteractable>();
            _output = _remedyObject.AddComponent<OutputRemedyCube>();
            SetField(_output, "riseHeight", 0f);
            SetField(_output, "riseDuration", 0f);

            _condition = ScriptableObject.CreateInstance<ConditionDataSO>();
            SetField(_condition, "conditionId", "bronchial-inflammation");
            SetField(_condition, "targetOrganAnchorId", "Lungs");

            _recipe = ScriptableObject.CreateInstance<RemedyRecipeSO>();
            SetField(_recipe, "liquidColor", new Color(0.2f, 0.8f, 0.7f, 1f));

            _bridge = _root.AddComponent<AnatomyPedestalBridge>();
            SetField(_bridge, "remedySocket", _socket);
            SetField(_bridge, "organBeam", _beam);
            SetField(_bridge, "organPointer", _pointer);

            _root.SetActive(true);
            InvokePrivate(_beam, "CacheParticleLayers");
            InvokePrivate(_beam, "RebuildAnchorLookup");
            _bridge.SetActiveCondition(_condition);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);
            if (_targetObject != null)
                Object.DestroyImmediate(_targetObject);
            if (_condition != null)
                Object.DestroyImmediate(_condition);
            if (_recipe != null)
                Object.DestroyImmediate(_recipe);
        }

        [Test]
        public void SocketSelectEntered_InitializedRemedyStartsBeamAtConditionOrgan_AndSelectExitedStopsIt()
        {
            Color expectedTint = new Color(0.2f, 0.8f, 0.7f, 1f);
            _output.Initialize(new RemedyPayload(_recipe, 85f, expectedTint));

            InvokeHandler("HandleRemedyPlaced", new SelectEnterEventArgs
            {
                interactorObject = _socket,
                interactableObject = _remedyInteractable
            });

            Assert.That(_output.IsInitialized, Is.True);
            Assert.That(_particleSystem.isPlaying, Is.True, "Placing an initialized remedy should start the beam.");
            Assert.That(_pointerLine.enabled, Is.True, "Placing the remedy should show its organ pointer.");
            Assert.That(_pointerLine.GetPosition(1), Is.EqualTo(_targetObject.transform.position));
            Assert.That(Vector3.Dot(_beamObject.transform.forward,
                (_targetObject.transform.position - _beamObject.transform.position).normalized), Is.GreaterThan(0.999f));
            Assert.That(_particleSystem.main.startColor.color.r, Is.EqualTo(expectedTint.r).Within(0.0001f));
            Assert.That(_particleSystem.main.startColor.color.g, Is.EqualTo(expectedTint.g).Within(0.0001f));

            InvokeHandler("HandleRemedyRemoved", new SelectExitEventArgs
            {
                interactorObject = _socket,
                interactableObject = _remedyInteractable
            });

            Assert.That(_particleSystem.isPlaying, Is.False, "Removing the active remedy should stop and clear the beam.");
            Assert.That(_pointerLine.enabled, Is.True, "Removing the remedy should keep the selected condition's organ target visible.");
            Assert.That(_pointerLine.GetPosition(1), Is.EqualTo(_targetObject.transform.position));
        }

        [Test]
        public void SocketSelectEntered_UninitializedRemedyDoesNotStartBeam()
        {
            _socket.selectEntered.Invoke(new SelectEnterEventArgs
            {
                interactorObject = _socket,
                interactableObject = _remedyInteractable
            });

            Assert.That(_output.IsInitialized, Is.False);
            Assert.That(_particleSystem.isPlaying, Is.False);
        }

        [Test]
        public void BeginTreatment_RejectsNullConditionAndUnknownOrganAnchor()
        {
            var payload = new RemedyPayload(_recipe, 85f, Color.cyan);
            Assert.That(_bridge.BeginTreatment(null, payload), Is.False);
            Assert.That(_particleSystem.isPlaying, Is.False);

            SetField(_condition, "targetOrganAnchorId", "MissingOrgan");
            Assert.That(_bridge.BeginTreatment(_condition, payload), Is.False);
            Assert.That(_particleSystem.isPlaying, Is.False);
        }

        [Test]
        public void DisabledBridge_UnsubscribesFromSocketSelectionEvents()
        {
            _output.Initialize(new RemedyPayload(_recipe, 85f, Color.cyan));
            _bridge.enabled = false;

            _socket.selectEntered.Invoke(new SelectEnterEventArgs
            {
                interactorObject = _socket,
                interactableObject = _remedyInteractable
            });

            Assert.That(_particleSystem.isPlaying, Is.False,
                "The disabled bridge must not respond to socket select events after removing its listeners.");
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Expected serialized field '{fieldName}' to exist.");
            field.SetValue(target, value);
        }

        private void InvokeHandler(string methodName, object args)
        {
            var method = typeof(AnatomyPedestalBridge).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"Expected callback '{methodName}' to exist.");
            method.Invoke(_bridge, new[] { args });
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"Expected setup method '{methodName}' to exist.");
            method.Invoke(target, null);
        }
    }
}
