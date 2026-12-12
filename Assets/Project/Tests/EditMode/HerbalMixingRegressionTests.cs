using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class HerbalMixingRegressionTests
    {
        private readonly List<ScriptableObject> transientAssets = new List<ScriptableObject>();
        private HerbDataSO echinacea;
        private HerbDataSO peppermint;
        private HerbDataSO ginger;
        private RemedyRecipeSO lungSoother;

        [TearDown]
        public void TearDown()
        {
            for (int i = transientAssets.Count - 1; i >= 0; i--)
            {
                if (transientAssets[i] != null)
                    UnityEngine.Object.DestroyImmediate(transientAssets[i]);
            }
            transientAssets.Clear();
        }

        [SetUp]
        public void SetUp()
        {
            echinacea = CreateHerb(1, "Echinacea", new Color(0.6f, 0.2f, 0.8f),
                new CompoundEntry(CompoundType.AntiInflammatory, 0.6f),
                new CompoundEntry(CompoundType.Antiseptic, 0.3f));
            peppermint = CreateHerb(2, "Peppermint", Color.green,
                new CompoundEntry(CompoundType.Bronchodilator, 0.5f),
                new CompoundEntry(CompoundType.Soothing, 0.5f));
            ginger = CreateHerb(3, "Ginger", new Color(0.8f, 0.35f, 0.1f),
                new CompoundEntry(CompoundType.Analgesic, 0.4f));
            lungSoother = CreateRecipe(echinacea, peppermint, "Lung Soother", Color.cyan, 85f);
        }

        [Test]
        public void IdleAndSingleSlotStatesRejectBrewAndClearPreview()
        {
            MixerSession session = CreateSession(lungSoother);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Idle));
            Assert.That(session.LastPreview.recipe, Is.Null);
            Assert.That(session.StartBrew(Timing), Is.False);

            session.SetSlotA(echinacea);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.OneLoaded));
            Assert.That(session.LastPreview.recipe, Is.Null);
            Assert.That(session.StartBrew(Timing), Is.False);

            session.SetSlotA(null);
            session.SetSlotB(peppermint);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.OneLoaded));
            Assert.That(session.LastPreview.recipe, Is.Null);
            Assert.That(session.StartBrew(Timing), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CompatiblePairResolvesOrderIndependently(bool reverse)
        {
            MixerSession session = CreateSession(lungSoother);
            session.SetSlotA(reverse ? peppermint : echinacea);
            session.SetSlotB(reverse ? echinacea : peppermint);

            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing));
            Assert.That(session.LastPreview.isValidRecipe, Is.True);
            Assert.That(session.LastPreview.recipe, Is.SameAs(lungSoother));
            Assert.That(session.LastPreview.potency, Is.EqualTo(94.5f));
            Assert.That(session.CurrentRecipe.LiquidColor, Is.EqualTo(Color.cyan));
            Assert.That(RecipeResolver.GetCombinedCompoundStrength(
                session.HerbA, session.HerbB, CompoundType.AntiInflammatory), Is.EqualTo(0.6f));
            Assert.That(session.StartBrew(Timing), Is.True);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void UnregisteredPairIsInvalid(int herbId)
        {
            MixerSession session = CreateSession(lungSoother);
            session.SetSlotA(herbId == 1 ? echinacea : peppermint);
            session.SetSlotB(ginger);

            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing));
            Assert.That(session.LastPreview.isValidRecipe, Is.False);
            Assert.That(session.LastPreview.potency, Is.Zero);
            Assert.That(session.StartBrew(Timing), Is.False);
        }

        [Test]
        public void SameHerbPairRequiresExplicitRecipeRegistration()
        {
            MixerSession unregistered = CreateSession(lungSoother);
            unregistered.SetSlotA(echinacea);
            unregistered.SetSlotB(echinacea);
            Assert.That(unregistered.LastPreview.isValidRecipe, Is.False);
            Assert.That(unregistered.StartBrew(Timing), Is.False);

            RemedyRecipeSO selfRecipe = CreateRecipe(echinacea, echinacea, "Echinacea Double", Color.magenta, 40f);
            MixerSession registered = CreateSession(selfRecipe);
            registered.SetSlotA(echinacea);
            registered.SetSlotB(echinacea);
            Assert.That(registered.LastPreview.isValidRecipe, Is.True);
            Assert.That(registered.LastPreview.recipe, Is.SameAs(selfRecipe));
        }

        [Test]
        public void LiveReplacementImmediatelyReevaluatesPair()
        {
            MixerSession session = CreateSession(lungSoother);
            session.SetSlotA(echinacea);
            session.SetSlotB(peppermint);
            Assert.That(session.HasValidRecipe, Is.True);

            session.SetSlotB(ginger);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing));
            Assert.That(session.HasValidRecipe, Is.False);
            Assert.That(session.LastPreview.recipe, Is.Null);

            session.SetSlotB(peppermint);
            Assert.That(session.HasValidRecipe, Is.True);
            Assert.That(session.LastPreview.recipe, Is.SameAs(lungSoother));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RemovingEitherPreviewIngredientClearsPreview(bool removeSlotA)
        {
            MixerSession session = CreateValidSession();
            int stateEvents = 0;
            int previewClearedEvents = 0;
            session.OnStateChanged += _ => stateEvents++;
            session.OnPreviewCleared += () => previewClearedEvents++;

            if (removeSlotA)
                session.SetSlotA(null);
            else
                session.SetSlotB(null);

            Assert.That(session.CurrentState, Is.EqualTo(MixerState.OneLoaded));
            Assert.That(session.LastPreview.recipe, Is.Null);
            Assert.That(session.HasValidRecipe, Is.False);
            Assert.That(stateEvents, Is.EqualTo(1));
            Assert.That(previewClearedEvents, Is.EqualTo(1));

            if (removeSlotA)
                session.SetSlotB(null);
            else
                session.SetSlotA(null);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Idle));
            Assert.That(session.LastPreview.recipe, Is.Null);
        }

        [TestCase(MixerState.Filling, true)]
        [TestCase(MixerState.Filling, false)]
        [TestCase(MixerState.Holding, true)]
        [TestCase(MixerState.Holding, false)]
        [TestCase(MixerState.Draining, true)]
        [TestCase(MixerState.Draining, false)]
        public void RemovingOneIngredientDuringAnyBusyPhaseAbortsAndCanRecover(
            MixerState phase, bool removeSlotA)
        {
            MixerSession session = StartAtPhase(phase);
            int aborts = 0;
            int completions = 0;
            MixerAbortReason abortReason = MixerAbortReason.None;
            float finalFill = -1f;
            session.OnBrewAborted += reason => { aborts++; abortReason = reason; };
            session.OnDrainCompleted += _ => completions++;
            session.OnLiquidFillChanged += (fill, _) => finalFill = fill;

            if (removeSlotA)
                session.TrySetSlotA(null);
            else
                session.TrySetSlotB(null);

            AssertAbort(session, aborts, abortReason, completions, finalFill, MixerState.OneLoaded);
            session.Tick(10f);
            Assert.That(completions, Is.Zero);
            Assert.That(aborts, Is.EqualTo(1));

            if (removeSlotA)
                session.SetSlotA(echinacea);
            else
                session.SetSlotB(peppermint);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing));
            Assert.That(session.StartBrew(Timing), Is.True);
        }

        [TestCase(MixerState.Filling)]
        [TestCase(MixerState.Holding)]
        [TestCase(MixerState.Draining)]
        public void RemovingBothIngredientsDuringBusyPhaseEndsIdleWithoutCompletion(MixerState phase)
        {
            MixerSession session = StartAtPhase(phase);
            int aborts = 0;
            int completions = 0;
            float finalFill = -1f;
            session.OnBrewAborted += _ => aborts++;
            session.OnDrainCompleted += _ => completions++;
            session.OnLiquidFillChanged += (fill, _) => finalFill = fill;

            session.TrySetSlotA(null);
            session.TrySetSlotB(null);

            Assert.That(aborts, Is.EqualTo(1));
            Assert.That(completions, Is.Zero);
            Assert.That(finalFill, Is.Zero);
            Assert.That(session.CurrentFill, Is.Zero);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Idle));
            Assert.That(session.LastPreview.recipe, Is.Null);
            session.Tick(100f);
            Assert.That(completions, Is.Zero);

            session.SetSlotA(echinacea);
            session.SetSlotB(peppermint);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing));
            Assert.That(session.StartBrew(Timing), Is.True);
        }

        [Test]
        public void FullTimedCyclePublishesFillThenHoldThenDrainBeforeCompletion()
        {
            MixerSession session = CreateValidSession();
            var fills = new List<float>();
            var states = new List<MixerState>();
            int completionCount = 0;
            bool completionSawZeroFill = false;
            session.OnLiquidFillChanged += (fill, _) => fills.Add(fill);
            session.OnStateChanged += state => states.Add(state);
            session.OnDrainCompleted += _ =>
            {
                completionCount++;
                completionSawZeroFill = session.CurrentFill == 0f && session.CurrentState == MixerState.Completed;
            };

            Assert.That(session.StartBrew(new MixerTimingConfig(2f, 0.5f, 1f)), Is.True);
            session.Tick(1f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Assert.That(session.CurrentFill, Is.EqualTo(0.5f).Within(0.00001f));
            session.Tick(1f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Holding));
            Assert.That(session.CurrentFill, Is.EqualTo(1f));
            session.Tick(0.49f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Holding));
            Assert.That(session.CurrentFill, Is.EqualTo(1f));
            Assert.That(completionCount, Is.Zero);
            session.Tick(0.01f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Draining));
            session.Tick(0.5f);
            Assert.That(session.CurrentFill, Is.EqualTo(0.5f).Within(0.00001f));
            Assert.That(completionCount, Is.Zero);
            session.Tick(0.5f);

            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Completed));
            Assert.That(session.CurrentFill, Is.Zero);
            Assert.That(completionCount, Is.EqualTo(1));
            Assert.That(completionSawZeroFill, Is.True);
            Assert.That(states, Does.Contain(MixerState.Filling));
            Assert.That(states, Does.Contain(MixerState.Holding));
            Assert.That(states, Does.Contain(MixerState.Draining));
            Assert.That(states, Does.Contain(MixerState.Completed));
            AssertMonotonicFill(fills);
        }

        [TestCase(0f, 1f, 1f)]
        [TestCase(1f, 0f, 1f)]
        [TestCase(1f, 1f, 0f)]
        [TestCase(0f, 0f, 0f)]
        public void ZeroDurationPhasesCompleteWithoutNaN(float fill, float hold, float drain)
        {
            MixerSession session = CreateValidSession();
            int completionCount = 0;
            session.OnDrainCompleted += _ => completionCount++;
            Assert.That(session.StartBrew(new MixerTimingConfig(fill, hold, drain)), Is.True);
            session.Tick(3f);
            Assert.That(float.IsNaN(session.CurrentFill), Is.False);
            Assert.That(float.IsInfinity(session.CurrentFill), Is.False);
            Assert.That(session.CurrentFill, Is.InRange(0f, 1f));
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Completed));
            Assert.That(completionCount, Is.EqualTo(1));
        }

        [Test]
        public void NonPositiveAndNonFiniteDeltaAreNoOps()
        {
            MixerSession session = CreateValidSession();
            Assert.That(session.StartBrew(Timing), Is.True);
            session.Tick(0f);
            session.Tick(-1f);
            session.Tick(float.NaN);
            session.Tick(float.PositiveInfinity);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Assert.That(session.CurrentFill, Is.Zero);
        }

        [Test]
        public void LargeDeltaCrossesAllPhasesWithoutOutOfRangeFill()
        {
            MixerSession session = CreateValidSession();
            int completions = 0;
            session.OnDrainCompleted += _ => completions++;
            var fills = new List<float>();
            session.OnLiquidFillChanged += (fill, _) => fills.Add(fill);
            Assert.That(session.StartBrew(new MixerTimingConfig(0.2f, 0.2f, 0.2f)), Is.True);
            session.Tick(0.5f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Draining));
            Assert.That(session.CurrentFill, Is.InRange(0f, 1f));
            session.Tick(10f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Completed));
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(fills, Has.All.InRange(0f, 1f));
        }

        [Test]
        public void NullDatabaseAndMalformedRecipesResolveAsInvalid()
        {
            var emptyResolver = new RecipeResolver(null);
            Assert.That(emptyResolver.TryResolve(echinacea, peppermint, out _, out float emptyPotency), Is.False);
            Assert.That(emptyPotency, Is.Zero);

            RemedyRecipeSO malformed = CreateRecipe(echinacea, null, "Missing herb", Color.white, 10f);
            var malformedResolver = new RecipeResolver(new[] { malformed, null });
            Assert.That(malformedResolver.TryResolve(echinacea, peppermint, out _, out float potency), Is.False);
            Assert.That(potency, Is.Zero);
        }

        [Test]
        public void DuplicateRecipePairUsesFirstValidEntryDeterministically()
        {
            RemedyRecipeSO duplicate = CreateRecipe(peppermint, echinacea, "Duplicate", Color.red, 5f);
            MixerSession session = CreateSession(lungSoother, duplicate, duplicate);
            session.SetSlotA(echinacea);
            session.SetSlotB(peppermint);
            Assert.That(session.LastPreview.isValidRecipe, Is.True);
            Assert.That(session.CurrentRecipe, Is.SameAs(lungSoother));
        }

        [Test]
        public void DuplicateHerbIdsAreRejectedAsAmbiguous()
        {
            HerbDataSO conflicting = CreateHerb(1, "Conflicting Echinacea", Color.red);
            RemedyRecipeSO conflictRecipe = CreateRecipe(conflicting, peppermint, "Conflict", Color.red, 50f);
            var resolver = new RecipeResolver(new[] { lungSoother, conflictRecipe });
            Assert.That(resolver.TryResolve(echinacea, peppermint, out _, out float potency), Is.False);
            Assert.That(potency, Is.Zero);
        }

        [Test]
        public void SessionCompletesBackToBackCycles()
        {
            MixerSession session = CreateValidSession();
            int completions = 0;
            session.OnDrainCompleted += _ => completions++;
            MixerTimingConfig quick = new MixerTimingConfig(0.1f, 0.1f, 0.1f);
            Assert.That(session.StartBrew(quick), Is.True);
            session.Tick(1f);
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(session.ReevaluateSlots(), Is.True);
            Assert.That(session.StartBrew(quick), Is.True);
            session.Tick(1f);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Completed));
            Assert.That(completions, Is.EqualTo(2));
        }

        [Test]
        public void WarmResolverAndTickCallsDoNotAllocateManagedMemory()
        {
            RecipeResolver resolver = new RecipeResolver(new[] { lungSoother });
            for (int i = 0; i < 64; i++)
                resolver.Evaluate(echinacea, peppermint);

            long beforeResolver = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 128; i++)
                resolver.Evaluate(echinacea, peppermint);
            long resolverBytes = GC.GetAllocatedBytesForCurrentThread() - beforeResolver;
            Assert.That(resolverBytes, Is.Zero, "Warm pair lookups should not allocate.");

            MixerSession session = CreateValidSession();
            session.OnLiquidFillChanged += DiscardFillChange;
            session.StartBrew(new MixerTimingConfig(10f, 10f, 10f));
            session.Tick(0.001f);
            long beforeTick = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 128; i++)
                session.Tick(0.001f);
            long tickBytes = GC.GetAllocatedBytesForCurrentThread() - beforeTick;
            Assert.That(tickBytes, Is.Zero, "Warm mixer ticks should not allocate.");
        }

        private static void DiscardFillChange(float normalizedFill, Color liquidColor)
        {
        }

        private static readonly MixerTimingConfig Timing = new MixerTimingConfig(1f, 1f, 1f);

        private MixerSession CreateValidSession()
        {
            MixerSession session = CreateSession(lungSoother);
            session.SetSlotA(echinacea);
            session.SetSlotB(peppermint);
            return session;
        }

        private MixerSession StartAtPhase(MixerState phase)
        {
            MixerSession session = CreateValidSession();
            Assert.That(session.StartBrew(Timing), Is.True);
            if (phase == MixerState.Holding)
                session.Tick(1f);
            else if (phase == MixerState.Draining)
                session.Tick(2f);
            Assert.That(session.CurrentState, Is.EqualTo(phase));
            return session;
        }

        private static void AssertAbort(
            MixerSession session, int aborts, MixerAbortReason reason, int completions,
            float fill, MixerState expectedState)
        {
            Assert.That(aborts, Is.EqualTo(1));
            Assert.That(reason, Is.EqualTo(MixerAbortReason.IngredientRemoved));
            Assert.That(completions, Is.Zero);
            Assert.That(fill, Is.Zero);
            Assert.That(session.CurrentFill, Is.Zero);
            Assert.That(session.CurrentState, Is.EqualTo(expectedState));
        }

        private static void AssertMonotonicFill(IReadOnlyList<float> fills)
        {
            Assert.That(fills.Count, Is.GreaterThan(1));
            int firstDecrease = fills.Count;
            for (int i = 1; i < fills.Count; i++)
            {
                Assert.That(fills[i], Is.InRange(0f, 1f));
                if (fills[i] < fills[i - 1])
                {
                    firstDecrease = i;
                    break;
                }
            }
            for (int i = 1; i < firstDecrease; i++)
                Assert.That(fills[i], Is.GreaterThanOrEqualTo(fills[i - 1]));
            for (int i = firstDecrease; i < fills.Count; i++)
                Assert.That(fills[i], Is.LessThanOrEqualTo(fills[i - 1]));
        }

        private MixerSession CreateSession(params RemedyRecipeSO[] recipes)
        {
            return new MixerSession(new RecipeResolver(recipes));
        }

        private HerbDataSO CreateHerb(int id, string name, Color tint, params CompoundEntry[] compounds)
        {
            HerbDataSO herb = ScriptableObject.CreateInstance<HerbDataSO>();
            transientAssets.Add(herb);
            SerializedObject serialized = new SerializedObject(herb);
            serialized.FindProperty("herbId").intValue = id;
            serialized.FindProperty("displayName").stringValue = name;
            serialized.FindProperty("tintColor").colorValue = tint;
            SerializedProperty entries = serialized.FindProperty("compounds");
            entries.arraySize = compounds.Length;
            for (int i = 0; i < compounds.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("compoundType").enumValueIndex = (int)compounds[i].Type;
                entry.FindPropertyRelative("strength").floatValue = compounds[i].Strength;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return herb;
        }

        private RemedyRecipeSO CreateRecipe(
            HerbDataSO first, HerbDataSO second, string name, Color color, float potency)
        {
            RemedyRecipeSO recipe = ScriptableObject.CreateInstance<RemedyRecipeSO>();
            transientAssets.Add(recipe);
            SerializedObject serialized = new SerializedObject(recipe);
            serialized.FindProperty("herbA").objectReferenceValue = first;
            serialized.FindProperty("herbB").objectReferenceValue = second;
            serialized.FindProperty("remedyName").stringValue = name;
            serialized.FindProperty("basePotency").floatValue = potency;
            serialized.FindProperty("liquidColor").colorValue = color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return recipe;
        }
    }
}
