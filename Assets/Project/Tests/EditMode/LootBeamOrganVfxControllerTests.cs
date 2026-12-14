using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class LootBeamOrganVfxControllerTests
    {
        private GameObject _host;
        private GameObject _anchorObject;
        private GameObject _vfxRootObject;
        private LootBeamOrganVfxController _controller;
        private ParticleSystem _movingSystem;
        private ParticleSystem _velocityOnlySystem;
        private ParticleSystem _stationarySystem;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("LootBeamTestRoot");
            _host.SetActive(false);

            _anchorObject = new GameObject("Anchor_Lungs");
            _anchorObject.transform.position = new Vector3(0f, 0f, 2f);

            _vfxRootObject = new GameObject("LootVfxRoot");
            _vfxRootObject.transform.SetParent(_host.transform, false);
            _vfxRootObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            _movingSystem = CreateParticleSystem("MovingByStartSpeed", 2f, 0f, 5f, 0.27f);
            _velocityOnlySystem = CreateParticleSystem("MovingByVelocity", 0f, 0.4f, 6f, 0.41f);
            _stationarySystem = CreateParticleSystem("Stationary", 0f, 0f, 7f, 0.58f);

            _controller = _host.AddComponent<LootBeamOrganVfxController>();
            SetField("aimPivot", _host.transform);
            SetField("rotatedLootVfxRoot", _vfxRootObject.transform);
            SetField("organAnchors", new[]
            {
                new SingleMeshOrganAnchor { organId = "Lungs", anchorTransform = _anchorObject.transform }
            });
            SetField("referenceBeamLength", 1f);
            SetField("streamSpeed", 1.2f);

            _host.SetActive(true);

            // EditMode does not guarantee MonoBehaviour lifecycle callbacks for a
            // transient test object. Invoke Awake after activating it so the
            // controller caches its particle systems and anchor lookup deterministically.
            InvokePrivate("Awake");
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
                Object.DestroyImmediate(_host);
            if (_anchorObject != null)
                Object.DestroyImmediate(_anchorObject);
        }

        [Test]
        public void PlayAtOrgan_UsesCaseInsensitiveAnchorAndAimsAuthoredBeamAxis()
        {
            bool started = _controller.PlayAtOrgan("  lungs  ", Color.cyan);

            Assert.That(started, Is.True);
            Assert.That(Vector3.Dot(_host.transform.forward, (_anchorObject.transform.position - _host.transform.position).normalized), Is.GreaterThan(0.999f));
            Assert.That(_movingSystem.isPlaying, Is.True);
            Assert.That(_velocityOnlySystem.isPlaying, Is.True);
            Assert.That(_stationarySystem.isPlaying, Is.True);
        }

        [Test]
        public void PlayAtOrgan_ScalesTheAuthoredAxisToAnchorDistance()
        {
            _controller.PlayAtOrgan("Lungs", Color.cyan);

            Assert.That(_vfxRootObject.transform.localScale.y, Is.EqualTo(2f).Within(0.0001f));
            Assert.That(_vfxRootObject.transform.localScale.x, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(_vfxRootObject.transform.localScale.z, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void PlayAtOrgan_AppliesRemedyRgbWhilePreservingEachParticleAlpha()
        {
            Color remedyTint = new Color(0.12f, 0.34f, 0.56f, 0.99f);
            _controller.PlayAtOrgan("Lungs", remedyTint);

            AssertTint(_movingSystem, remedyTint, 0.27f);
            AssertTint(_velocityOnlySystem, remedyTint, 0.41f);
            AssertTint(_stationarySystem, remedyTint, 0.58f);
        }

        [Test]
        public void PlayAtOrgan_TintsGradientHueAndPreservesOriginalAlphaKeys()
        {
            var sourceGradient = new Gradient();
            var sourceColors = new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            };
            var sourceAlphas = new[]
            {
                new GradientAlphaKey(0.2f, 0f),
                new GradientAlphaKey(0.75f, 1f)
            };
            sourceGradient.SetKeys(sourceColors, sourceAlphas);
            ParticleSystem.MainModule main = _movingSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(sourceGradient);

            // Refresh the controller's one-time gradient cache after changing the fixture data.
            InvokePrivate("Awake");
            Color remedyTint = new Color(0.2f, 0.6f, 0.8f, 0.99f);
            _controller.PlayAtOrgan("Lungs", remedyTint);

            ParticleSystem.MinMaxGradient result = _movingSystem.main.startColor;
            Assert.That(result.mode, Is.EqualTo(ParticleSystemGradientMode.Gradient));
            Assert.That(result.gradient.colorKeys[0].color.r, Is.EqualTo(remedyTint.r).Within(0.0001f));
            Assert.That(result.gradient.colorKeys[0].color.g, Is.EqualTo(remedyTint.g).Within(0.0001f));
            Assert.That(result.gradient.colorKeys[0].color.b, Is.EqualTo(remedyTint.b).Within(0.0001f));

            GradientAlphaKey[] resultAlphas = result.gradient.alphaKeys;
            Assert.That(resultAlphas.Length, Is.EqualTo(sourceAlphas.Length));
            for (int i = 0; i < sourceAlphas.Length; i++)
            {
                Assert.That(resultAlphas[i].alpha, Is.EqualTo(sourceAlphas[i].alpha).Within(0.0001f));
                Assert.That(resultAlphas[i].time, Is.EqualTo(sourceAlphas[i].time).Within(0.0001f));
            }
        }

        [Test]
        public void PlayAtOrgan_PreservesRandomColorMode()
        {
            var sourceGradient = new Gradient();
            sourceGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.3f, 0f),
                    new GradientAlphaKey(0.8f, 1f)
                });
            ParticleSystem.MainModule main = _movingSystem.main;
            ParticleSystem.MinMaxGradient randomColor =
                new ParticleSystem.MinMaxGradient(sourceGradient);
            randomColor.mode = ParticleSystemGradientMode.RandomColor;
            main.startColor = randomColor;

            // Refresh the one-time cache after changing the fixture's authored color mode.
            InvokePrivate("Awake");
            _controller.PlayAtOrgan("Lungs", Color.magenta);

            ParticleSystem.MinMaxGradient result = _movingSystem.main.startColor;
            Assert.That(result.mode, Is.EqualTo(ParticleSystemGradientMode.RandomColor));
            Assert.That(result.gradient.colorKeys[0].color.r, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(result.gradient.colorKeys[0].color.b, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(result.gradient.alphaKeys[0].alpha, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(result.gradient.alphaKeys[1].alpha, Is.EqualTo(0.8f).Within(0.0001f));
        }

        [Test]
        public void PlayAtOrgan_ClampsTravelLifetimeForStartSpeedAndVelocityButLeavesStationaryLifetime()
        {
            _controller.PlayAtOrgan("Lungs", Color.cyan);

            Assert.That(_movingSystem.main.startLifetime.constant, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(_velocityOnlySystem.main.startLifetime.constant, Is.EqualTo(2.5f).Within(0.0001f));
            Assert.That(_stationarySystem.main.startLifetime.constant, Is.EqualTo(7f).Within(0.0001f));
            Assert.That(_velocityOnlySystem.velocityOverLifetime.space, Is.EqualTo(ParticleSystemSimulationSpace.Local));
        }

        [Test]
        public void StopBeam_ClearsPlayingSystemsAndRestoresBaseScale()
        {
            _controller.PlayAtOrgan("Lungs", Color.cyan);
            _controller.StopBeam(clearImmediate: true);

            Assert.That(_movingSystem.isPlaying, Is.False);
            Assert.That(_velocityOnlySystem.isPlaying, Is.False);
            Assert.That(_stationarySystem.isPlaying, Is.False);
            Assert.That(_vfxRootObject.transform.localScale, Is.EqualTo(Vector3.one));
        }

        private ParticleSystem CreateParticleSystem(string objectName, float startSpeed, float velocityY, float lifetime, float alpha)
        {
            var child = new GameObject(objectName);
            child.transform.SetParent(_vfxRootObject.transform, false);
            ParticleSystem particleSystem = child.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particleSystem.main;
            main.playOnAwake = false;
            main.startSpeed = startSpeed;
            main.startLifetime = lifetime;
            main.startColor = new Color(1f, 1f, 1f, alpha);

            if (velocityY != 0f)
            {
                ParticleSystem.VelocityOverLifetimeModule velocity = particleSystem.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = 0f;
                velocity.y = velocityY;
                velocity.z = 0f;
            }

            return particleSystem;
        }

        private void SetField(string fieldName, object value)
        {
            FieldInfo field = typeof(LootBeamOrganVfxController).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Expected serialized field '{fieldName}' to exist.");
            field.SetValue(_controller, value);
        }

        private void InvokePrivate(string methodName)
        {
            MethodInfo method = typeof(LootBeamOrganVfxController).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"Expected lifecycle method '{methodName}' to exist.");
            method.Invoke(_controller, null);
        }

        private static void AssertTint(ParticleSystem particleSystem, Color expected, float expectedAlpha)
        {
            Color actual = particleSystem.main.startColor.color;
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.0001f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.0001f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.0001f));
            Assert.That(actual.a, Is.EqualTo(expectedAlpha).Within(0.0001f));
        }
    }
}
