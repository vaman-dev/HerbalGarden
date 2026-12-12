using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class MixerSessionTimingTests
    {
        private readonly List<ScriptableObject> transientAssets = new List<ScriptableObject>();
        private HerbDataSO herbA;
        private HerbDataSO herbB;
        private HerbDataSO unrelatedHerb;
        private RemedyRecipeSO recipe;
        private MixerSession session;

        [SetUp]
        public void SetUp()
        {
            herbA = CreateHerb(1);
            herbB = CreateHerb(2);
            unrelatedHerb = CreateHerb(3);
            recipe = CreateRecipe(herbA, herbB);
            session = new MixerSession(new RecipeResolver(new[] { recipe }));
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = transientAssets.Count - 1; i >= 0; i--)
            {
                if (transientAssets[i] != null)
                    Object.DestroyImmediate(transientAssets[i]);
            }

            transientAssets.Clear();
        }

        [Test]
        public void StartBrew_IsRejectedWhileIdle()
        {
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Idle));

            Assert.That(session.StartBrew(new MixerTimingConfig(1f, 1f, 1f)), Is.False);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Idle));
        }

        [Test]
        public void StartBrew_IsRejectedWhenOnlyOneHerbIsLoaded()
        {
            Assert.That(session.TrySetSlotA(herbA), Is.True);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.OneLoaded));

            Assert.That(session.StartBrew(new MixerTimingConfig(1f, 1f, 1f)), Is.False);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.OneLoaded));
        }

        [Test]
        public void StartBrew_IsRejectedForInvalidPreview()
        {
            Assert.That(session.TrySetSlotA(herbA), Is.True);
            Assert.That(session.TrySetSlotB(unrelatedHerb), Is.True);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing));
            Assert.That(session.LastPreview.isValidRecipe, Is.False);

            Assert.That(session.StartBrew(new MixerTimingConfig(1f, 1f, 1f)), Is.False);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing));
        }

        [Test]
        public void Tick_AdvancesFillHoldAndDrainAtExactConfiguredBoundaries()
        {
            AssertValidPreview();
            int completionCount = 0;
            RemedyPayload completedPayload = default;
            MixerState completionState = MixerState.Idle;
            float completionFill = -1f;
            session.OnDrainCompleted += payload =>
            {
                completionCount++;
                completedPayload = payload;
                completionState = session.CurrentState;
                completionFill = session.CurrentFill;
            };

            Assert.That(session.StartBrew(new MixerTimingConfig(2f, 0.5f, 1f)), Is.True);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Assert.That(session.CurrentFill, Is.EqualTo(0f));

            session.Tick(1f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Assert.That(session.CurrentFill, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(completionCount, Is.Zero);

            session.Tick(1f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Holding));
            Assert.That(session.CurrentFill, Is.EqualTo(1f));
            Assert.That(completionCount, Is.Zero);

            session.Tick(0.49f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Holding));
            Assert.That(session.CurrentFill, Is.EqualTo(1f));
            Assert.That(completionCount, Is.Zero);

            session.Tick(0.01f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Draining));
            Assert.That(session.CurrentFill, Is.EqualTo(1f));
            Assert.That(completionCount, Is.Zero);

            session.Tick(0.5f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Draining));
            Assert.That(session.CurrentFill, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(completionCount, Is.Zero, "The result must not be published before the drain reaches zero.");

            session.Tick(0.5f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Completed));
            Assert.That(session.CurrentFill, Is.EqualTo(0f));
            Assert.That(completionCount, Is.EqualTo(1));
            Assert.That(completionState, Is.EqualTo(MixerState.Completed));
            Assert.That(completionFill, Is.EqualTo(0f));
            Assert.That(completedPayload.Recipe, Is.SameAs(recipe));
        }

        [TestCase(0f, 1f, 1f, 2f)]
        [TestCase(1f, 0f, 1f, 2f)]
        [TestCase(1f, 1f, 0f, 2f)]
        [TestCase(0f, 0f, 0f, 2f)]
        public void Tick_ZeroDurationPhasesCompleteWithoutNaN(
            float fillDuration,
            float holdDuration,
            float drainDuration,
            float tickDelta)
        {
            AssertValidPreview();
            int completionCount = 0;
            session.OnDrainCompleted += _ => completionCount++;

            Assert.That(session.StartBrew(
                new MixerTimingConfig(fillDuration, holdDuration, drainDuration)), Is.True);

            session.Tick(tickDelta);

            Assert.That(float.IsNaN(session.CurrentFill), Is.False);
            Assert.That(float.IsInfinity(session.CurrentFill), Is.False);
            Assert.That(session.CurrentFill, Is.EqualTo(0f));
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Completed));
            Assert.That(completionCount, Is.EqualTo(1));
        }

        [Test]
        public void Session_CanStartAndCompleteASecondCycle()
        {
            AssertValidPreview();
            int completionCount = 0;
            session.OnDrainCompleted += _ => completionCount++;
            MixerTimingConfig timing = new MixerTimingConfig(0.25f, 0.25f, 0.25f);

            Assert.That(session.StartBrew(timing), Is.True);
            session.Tick(0.75f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Completed));
            Assert.That(completionCount, Is.EqualTo(1));

            Assert.That(session.ReevaluateSlots(), Is.True);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing));
            Assert.That(session.LastPreview.isValidRecipe, Is.True);
            Assert.That(session.StartBrew(timing), Is.True);
            session.Tick(0.75f);

            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Completed));
            Assert.That(completionCount, Is.EqualTo(2));
        }

        private void AssertValidPreview()
        {
            Assert.That(session.TrySetSlotA(herbA), Is.True);
            Assert.That(session.TrySetSlotB(herbB), Is.True);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing));
            Assert.That(session.LastPreview.isValidRecipe, Is.True);
        }

        private HerbDataSO CreateHerb(int herbId)
        {
            HerbDataSO herb = ScriptableObject.CreateInstance<HerbDataSO>();
            transientAssets.Add(herb);
            SerializedObject serialized = new SerializedObject(herb);
            serialized.FindProperty("herbId").intValue = herbId;
            serialized.FindProperty("compounds").arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return herb;
        }

        private RemedyRecipeSO CreateRecipe(HerbDataSO first, HerbDataSO second)
        {
            RemedyRecipeSO createdRecipe = ScriptableObject.CreateInstance<RemedyRecipeSO>();
            transientAssets.Add(createdRecipe);
            SerializedObject serialized = new SerializedObject(createdRecipe);
            serialized.FindProperty("herbA").objectReferenceValue = first;
            serialized.FindProperty("herbB").objectReferenceValue = second;
            serialized.FindProperty("remedyName").stringValue = "Test Remedy";
            serialized.FindProperty("basePotency").floatValue = 80f;
            serialized.FindProperty("liquidColor").colorValue = Color.cyan;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return createdRecipe;
        }
    }
}
