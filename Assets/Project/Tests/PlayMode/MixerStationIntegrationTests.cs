using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HerbalGarden.Mixing.Tests
{
    public sealed class MixerStationIntegrationTests
    {
        private readonly List<GameObject> objects = new List<GameObject>();
        private readonly List<ScriptableObject> assets = new List<ScriptableObject>();
        private HerbDataSO herbA;
        private HerbDataSO herbB;
        private RemedyRecipeSO recipe;
        private RecipeDatabaseSO database;
        private MixerStationBridge bridge;
        private MixerSession session;
        private XRDirectInteractor handInteractor;
        private HerbItem herbItemA;
        private HerbItem herbItemB;
        private LiquidFillController liquidA;
        private LiquidFillController liquidB;
        private GameObject resultPrefab;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            herbA = CreateHerb(1, "Test Herb A", Color.magenta);
            herbB = CreateHerb(2, "Test Herb B", Color.green);
            recipe = CreateRecipe(herbA, herbB, Color.cyan);
            database = ScriptableObject.CreateInstance<RecipeDatabaseSO>();
            assets.Add(database);
            SetField(database, "recipes", new List<RemedyRecipeSO> { recipe });

            int herbMask = InteractionLayerMask.GetMask("Herb");
            Assert.That(herbMask, Is.Not.Zero, "The project must define the Herb interaction layer.");
            NewObject("Test XR Interaction Manager").AddComponent<XRInteractionManager>();
            GameObject handObject = NewObject("Test XR Direct Interactor");
            SphereCollider handCollider = handObject.AddComponent<SphereCollider>();
            handCollider.isTrigger = true;
            handInteractor = handObject.AddComponent<XRDirectInteractor>();
            handInteractor.interactionLayers = InteractionLayerMask.GetMask("Default", "Herb");

            herbItemA = CreateHerbItem("Slotted Herb A", herbA);
            herbItemB = CreateHerbItem("Slotted Herb B", herbB);
            resultPrefab = NewObject("Result Cube Test Prefab");
            resultPrefab.AddComponent<BoxCollider>();
            resultPrefab.AddComponent<MeshRenderer>();
            OutputRemedyCube outputVisual = resultPrefab.AddComponent<OutputRemedyCube>();
            SetField(outputVisual, "riseHeight", 0f);
            SetField(outputVisual, "riseDuration", 0f);

            GameObject spawnObject = NewObject("output1 test spawn point");
            liquidA = CreateLiquidController("Slot A liquid test mesh");
            liquidB = CreateLiquidController("Slot B liquid test mesh");
            GameObject stationObject = new GameObject("MixerStationBridge Test Rig");
            stationObject.SetActive(false);
            objects.Add(stationObject);
            bridge = stationObject.AddComponent<MixerStationBridge>();
            SetField(bridge, "recipeDatabase", database);
            SetField(bridge, "resultCubePrefab", resultPrefab);
            SetField(bridge, "resultSpawnPoint", spawnObject.transform);
            SetField(bridge, "fillDuration", 0.12f);
            SetField(bridge, "holdDuration", 0.12f);
            SetField(bridge, "drainDuration", 0.12f);
            SetField(bridge, "slotALiquidFillController", liquidA);
            SetField(bridge, "slotBLiquidFillController", liquidB);
            stationObject.SetActive(true);

            session = (MixerSession)GetField(bridge, "session");
            Assert.That(session, Is.Not.Null);
            session.SetSlotA(herbA);
            session.SetSlotB(herbB);
            SetField(bridge, "herbInSlotA", herbItemA);
            SetField(bridge, "herbInSlotB", herbItemB);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            OutputRemedyCube[] outputs = Object.FindObjectsByType<OutputRemedyCube>(FindObjectsSortMode.None);
            for (int i = 0; i < outputs.Length; i++)
            {
                if (outputs[i] != null && outputs[i].IsInitialized && outputs[i].Payload.Recipe == recipe)
                    Object.Destroy(outputs[i].gameObject);
            }
            for (int i = objects.Count - 1; i >= 0; i--)
            {
                if (objects[i] != null)
                    Object.Destroy(objects[i]);
            }
            objects.Clear();
            for (int i = assets.Count - 1; i >= 0; i--)
            {
                if (assets[i] != null)
                    Object.Destroy(assets[i]);
            }
            assets.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator OutputAppearsOnlyAfterDrainAndCarriesRecipeColor()
        {
            bridge.TryStartBrew();
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Assert.That(CountInitializedResults(), Is.Zero);

            yield return UntilState(MixerState.Holding);
            Assert.That(CountInitializedResults(), Is.Zero);
            yield return UntilState(MixerState.Draining);
            Assert.That(CountInitializedResults(), Is.Zero);
            yield return UntilOutputSpawned();

            OutputRemedyCube output = FindInitializedResult();
            Assert.That(output, Is.Not.Null);
            Assert.That(output.Payload.Recipe, Is.SameAs(recipe));
            Assert.That(output.Payload.LiquidColor, Is.EqualTo(Color.cyan));
            Assert.That(output.transform.position, Is.EqualTo(GetField<Transform>(bridge, "resultSpawnPoint").position));
        }

        [UnityTest]
        public IEnumerator ForcedRemovalDuringBrewAbortsResetsAndRestoresHerbLayer()
        {
            int herbMask = InteractionLayerMask.GetMask("Herb");
            int originalMask = handInteractor.interactionLayers;
            bridge.TryStartBrew();
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Assert.That(((int)handInteractor.interactionLayers & herbMask), Is.Zero,
                "The hand interactor must exclude Herb while the brew is busy.");
            Assert.That(CountInitializedResults(), Is.Zero);
            yield return UntilLiquidFillGreaterThan(0.1f);
            Assert.That(GetField<float>(liquidA, "normalizedFill"), Is.GreaterThan(0.1f));

            Assert.That(session.TrySetSlotA(null), Is.True);
            Assert.That(session.IsBusy, Is.False);
            Assert.That(session.CurrentFill, Is.Zero);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.OneLoaded));
            Assert.That(GetField<float>(liquidA, "normalizedFill"), Is.Zero);
            Assert.That(GetField<float>(liquidB, "normalizedFill"), Is.Zero);
            Assert.That((int)handInteractor.interactionLayers, Is.EqualTo(originalMask),
                "Abort must restore the hand's original interaction mask.");
            Assert.That(CountInitializedResults(), Is.Zero);

            for (int i = 0; i < 8; i++)
                yield return null;
            Assert.That(CountInitializedResults(), Is.Zero,
                "An aborted cycle must not create an output after more frames.");
        }

        [UnityTest]
        public IEnumerator DestroyedSlottedHerbAbortsWithoutSpawningOutput()
        {
            bridge.TryStartBrew();
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Object.Destroy(herbItemA.gameObject);
            yield return null;

            Assert.That(session.IsBusy, Is.False);
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.OneLoaded));
            Assert.That(session.CurrentFill, Is.Zero);
            Assert.That(GetField<float>(liquidA, "normalizedFill"), Is.Zero);
            Assert.That(CountInitializedResults(), Is.Zero,
                "Destroying a slotted herb during brewing must abort instead of completing the recipe.");
        }

        private IEnumerator UntilState(MixerState target)
        {
            const int frameLimit = 180;
            for (int i = 0; i < frameLimit && session.CurrentState != target; i++)
                yield return null;
            Assert.That(session.CurrentState, Is.EqualTo(target),
                $"Mixer did not reach {target} within {frameLimit} frames.");
        }

        private IEnumerator UntilLiquidFillGreaterThan(float threshold)
        {
            const int frameLimit = 180;
            for (int i = 0; i < frameLimit && GetField<float>(liquidA, "normalizedFill") <= threshold; i++)
                yield return null;
            Assert.That(GetField<float>(liquidA, "normalizedFill"), Is.GreaterThan(threshold),
                $"Liquid did not reach fill {threshold} within {frameLimit} frames.");
        }

        private IEnumerator UntilOutputSpawned()
        {
            const int frameLimit = 180;
            for (int i = 0; i < frameLimit && CountInitializedResults() == 0; i++)
                yield return null;
            Assert.That(CountInitializedResults(), Is.EqualTo(1),
                $"No output cube spawned within {frameLimit} frames after draining.");
        }

        private int CountInitializedResults()
        {
            OutputRemedyCube[] all = Object.FindObjectsByType<OutputRemedyCube>(FindObjectsSortMode.None);
            int count = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].IsInitialized && all[i].Payload.Recipe == recipe)
                    count++;
            }
            return count;
        }

        private OutputRemedyCube FindInitializedResult()
        {
            OutputRemedyCube[] all = Object.FindObjectsByType<OutputRemedyCube>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].IsInitialized && all[i].Payload.Recipe == recipe)
                    return all[i];
            }
            return null;
        }

        private HerbItem CreateHerbItem(string objectName, HerbDataSO data)
        {
            GameObject herbObject = NewObject(objectName);
            herbObject.AddComponent<BoxCollider>();
            herbObject.AddComponent<XRGrabInteractable>();
            HerbItem item = herbObject.AddComponent<HerbItem>();
            SetField(item, "herbData", data);
            return item;
        }

        private LiquidFillController CreateLiquidController(string objectName)
        {
            GameObject vessel = NewObject(objectName);
            vessel.AddComponent<MeshRenderer>();
            return vessel.AddComponent<LiquidFillController>();
        }

        private GameObject NewObject(string objectName)
        {
            GameObject created = new GameObject(objectName);
            objects.Add(created);
            return created;
        }

        private HerbDataSO CreateHerb(int id, string displayName, Color color)
        {
            HerbDataSO herb = ScriptableObject.CreateInstance<HerbDataSO>();
            assets.Add(herb);
            SetField(herb, "herbId", id);
            SetField(herb, "displayName", displayName);
            SetField(herb, "tintColor", color);
            return herb;
        }

        private RemedyRecipeSO CreateRecipe(HerbDataSO first, HerbDataSO second, Color color)
        {
            RemedyRecipeSO created = ScriptableObject.CreateInstance<RemedyRecipeSO>();
            assets.Add(created);
            SetField(created, "herbA", first);
            SetField(created, "herbB", second);
            SetField(created, "remedyName", "Integration Test Remedy");
            SetField(created, "basePotency", 50f);
            SetField(created, "liquidColor", color);
            return created;
        }

        private static object GetField(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find private fixture field {fieldName}.");
            return field.GetValue(target);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            return (T)GetField(target, fieldName);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find private fixture field {fieldName}.");
            field.SetValue(target, value);
        }
    }
}
