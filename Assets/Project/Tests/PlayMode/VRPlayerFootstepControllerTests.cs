using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class VRPlayerFootstepControllerTests
    {
        private readonly List<GameObject> objects = new List<GameObject>();
        private AudioClip testClip;
        private GameObject rigObject;
        private CharacterController characterController;
        private AudioSource primarySource;
        private AudioSource brushSource;
        private VRPlayerFootstepController controller;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameObject ground = CreateObject("Footstep Test Ground");
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(20f, 1f, 20f);
            ground.AddComponent<BoxCollider>();

            testClip = AudioClip.Create("Footstep Test Clip", 88200, 1, 44100, false);

            rigObject = CreateObject("Footstep Test XR Origin");
            rigObject.SetActive(false);
            characterController = rigObject.AddComponent<CharacterController>();
            characterController.height = 1.8f;
            characterController.radius = 0.2f;
            characterController.center = new Vector3(0f, 0.9f, 0f);
            primarySource = rigObject.AddComponent<AudioSource>();
            brushSource = rigObject.AddComponent<AudioSource>();
            controller = rigObject.AddComponent<VRPlayerFootstepController>();

            SetField(controller, "characterController", characterController);
            SetField(controller, "primaryStepSource", primarySource);
            SetField(controller, "brushLayerSource", brushSource);
            SetField(controller, "grassClips", new[] { testClip });
            SetField(controller, "enableFoliageBrushLayer", true);
            SetField(controller, "vrStepDistance", 0.65f);
            SetField(controller, "vrStepsPerFootstep", 3);
            SetField(controller, "minSecondsBetweenSteps", 0.58f);
            SetField(controller, "responsiveFirstStep", true);
            SetField(controller, "waitForPreviousStepToFinish", true);

            rigObject.SetActive(true);
            Physics.SyncTransforms();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = objects.Count - 1; i >= 0; i--)
            {
                if (objects[i] != null)
                    Object.Destroy(objects[i]);
            }
            objects.Clear();

            if (testClip != null)
                Object.Destroy(testClip);

            yield return null;
        }

        [UnityTest]
        public IEnumerator ResponsiveFirstStepUsesOneMicroStepThenDividerRequiresThree()
        {
            Assert.That(GetField<int>(controller, "_completedVrSteps"), Is.EqualTo(2),
                "With responsive first step enabled, the internal divider starts at two of three.");

            MoveAndEvaluate(0.65f);
            Assert.That(GetField<bool>(controller, "_isLeftFoot"), Is.False,
                "The first audible step should trigger after one 0.65 m movement unit.");

            primarySource.Stop();
            SetField(controller, "_lastAudibleStepTime", Time.time - 1f);
            MoveAndEvaluate(0.65f);
            Assert.That(GetField<bool>(controller, "_isLeftFoot"), Is.False,
                "The first of the next three movement units must not trigger a step.");

            MoveAndEvaluate(0.65f);
            Assert.That(GetField<bool>(controller, "_isLeftFoot"), Is.False,
                "The second of the next three movement units must not trigger a step.");

            MoveAndEvaluate(0.65f);
            Assert.That(GetField<bool>(controller, "_isLeftFoot"), Is.True,
                "The third 0.65 m unit should trigger the next alternating footstep.");
            Assert.That(GetField<int>(controller, "_completedVrSteps"), Is.Zero);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CooldownAndPlayingClipBothBlockAudibleStep()
        {
            Assert.That(GetField<float>(controller, "minSecondsBetweenSteps"), Is.EqualTo(0.58f));
            SetField(controller, "_lastAudibleStepTime", Time.time);
            Assert.That(CanPlayFootstep(), Is.False,
                "The minimum 0.58 second interval must block an immediate second step.");

            SetField(controller, "_lastAudibleStepTime", Time.time - 1f);
            primarySource.clip = testClip;
            primarySource.loop = true;
            primarySource.Play();
            Assert.That(primarySource.isPlaying, Is.True);
            Assert.That(CanPlayFootstep(), Is.False,
                "The overlap guard must block a new step while the previous clip plays, even after cooldown.");

            primarySource.Stop();
            Assert.That(CanPlayFootstep(), Is.True,
                "Once both playback and cooldown guards clear, another step may play.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BlockedDividerReleasesOnlyOneStepWhenGuardsClear()
        {
            SetField(controller, "_lastAudibleStepTime", Time.time);
            MoveAndEvaluate(0.65f);
            Assert.That(GetField<bool>(controller, "_isLeftFoot"), Is.True,
                "Cooldown should prevent an audible step at the reached divider threshold.");
            Assert.That(GetField<int>(controller, "_completedVrSteps"), Is.EqualTo(3),
                "The divider should hold one pending step instead of queuing extra movement.");

            SetField(controller, "_lastAudibleStepTime", Time.time - 1f);
            Vector3 position = rigObject.transform.position;
            position.x += 0.01f;
            rigObject.transform.position = position;
            Physics.SyncTransforms();
            controller.SendMessage("Update");

            Assert.That(GetField<bool>(controller, "_isLeftFoot"), Is.False,
                "Clearing the guards should emit exactly one pending step.");
            Assert.That(GetField<int>(controller, "_completedVrSteps"), Is.Zero,
                "The pending divider count should reset after one emitted step.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator StoppingCancelsPendingBrushButDisableStopsBothSources()
        {
            MoveAndEvaluate(0.65f);
            Assert.That(GetField<bool>(controller, "_hasPendingBrush"), Is.True,
                "A triggered step should schedule its delayed grass-brush layer.");

            controller.SendMessage("Update");
            Assert.That(GetField<bool>(controller, "_hasPendingBrush"), Is.False,
                "A stop should cancel the delayed brush instead of playing it after movement ends.");
            Assert.That(primarySource.isPlaying, Is.True,
                "Stopping movement should allow the already-triggered primary step to finish naturally.");
            Assert.That(brushSource.isPlaying, Is.False);

            primarySource.Stop();
            MoveAndEvaluate(0.65f);
            Assert.That(GetField<bool>(controller, "_hasPendingBrush"), Is.True);
            controller.enabled = false;
            Assert.That(GetField<bool>(controller, "_hasPendingBrush"), Is.False,
                "Disabling the component must clear any delayed brush callback state.");
            Assert.That(primarySource.isPlaying, Is.False);
            Assert.That(brushSource.isPlaying, Is.False);
            yield return null;
        }

        private void MoveAndEvaluate(float distance)
        {
            Vector3 position = rigObject.transform.position;
            position.x += distance;
            rigObject.transform.position = position;
            Physics.SyncTransforms();
            controller.SendMessage("Update");
        }

        private bool CanPlayFootstep()
        {
            MethodInfo method = typeof(VRPlayerFootstepController).GetMethod(
                "CanPlayFootstep", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "Expected the cadence guard to exist.");
            return (bool)method.Invoke(controller, null);
        }

        private GameObject CreateObject(string objectName)
        {
            GameObject created = new GameObject(objectName);
            objects.Add(created);
            return created;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find field '{fieldName}'.");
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
