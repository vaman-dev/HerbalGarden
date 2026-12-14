using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class OrganPointerLineRendererTests
    {
        private GameObject _root;
        private GameObject _anchor;
        private LineRenderer _line;
        private OrganPointerLineRenderer _pointer;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("OrganPointerTest");
            _root.SetActive(false);

            _line = _root.AddComponent<LineRenderer>();
            _pointer = _root.AddComponent<OrganPointerLineRenderer>();
            _anchor = new GameObject("Anchor_Lungs");
            _anchor.transform.position = new Vector3(0.4f, 0.7f, 1.2f);

            SetField(_pointer, "originPoint", _root.transform);
            SetField(_pointer, "organAnchors", new[]
            {
                new SingleMeshOrganAnchor { organId = "Lungs", anchorTransform = _anchor.transform }
            });
            _root.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);
            if (_anchor != null)
                Object.DestroyImmediate(_anchor);
        }

        [Test]
        public void PointAtOrgan_EnablesLineAndSetsDockAndAnchorEndpointsInRed()
        {
            Assert.That(_pointer.PointAtOrgan("lungs"), Is.True, "Anchor matching should ignore case.");

            Assert.That(_line.enabled, Is.True);
            Assert.That(_line.positionCount, Is.EqualTo(2));
            Assert.That(_line.GetPosition(0), Is.EqualTo(_root.transform.position));
            Assert.That(_line.GetPosition(1), Is.EqualTo(_anchor.transform.position));
            Assert.That(_line.startColor.r, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(_line.startColor.g, Is.EqualTo(0.12f).Within(0.002f));
            Assert.That(_line.startColor.b, Is.EqualTo(0.1f).Within(0.002f));
        }

        [Test]
        public void SetThickness_UpdatesImmediatelyAndClampsToSupportedRange()
        {
            _pointer.SetThickness(0.01f);
            Assert.That(_line.startWidth, Is.EqualTo(0.01f).Within(0.0001f));
            Assert.That(_line.endWidth, Is.EqualTo(0.0075f).Within(0.0001f));

            _pointer.SetThickness(0f);
            Assert.That(_line.startWidth, Is.EqualTo(0.001f).Within(0.0001f));
        }

        [Test]
        public void HidePointer_DisablesLineAndUnknownOrganDoesNotRemainVisible()
        {
            Assert.That(_pointer.PointAtOrgan("Lungs"), Is.True);
            _pointer.HidePointer();
            Assert.That(_line.enabled, Is.False);

            LogAssert.Expect(LogType.Warning, "[OrganPointerLine] No organ anchor registered for 'MissingOrgan'.");
            Assert.That(_pointer.PointAtOrgan("MissingOrgan"), Is.False);
            Assert.That(_line.enabled, Is.False);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Expected serialized field '{fieldName}' to exist.");
            field.SetValue(target, value);
        }
    }
}
