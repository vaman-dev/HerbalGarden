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
        private readonly List<Material> materials = new List<Material>();
        private readonly List<AudioClip> audioClips = new List<AudioClip>();
        private HerbDataSO herbA;
        private HerbDataSO herbB;
        private HerbDataSO herbC;
        private RemedyRecipeSO recipe;
        private RemedyRecipeSO secondRecipe;
        private RecipeDatabaseSO database;
        private MixerStationBridge bridge;
        private MixerSession session;
        private XRDirectInteractor handInteractor;
        private HerbItem herbItemA;
        private HerbItem herbItemB;
        private LiquidFillController liquidA;
        private LiquidFillController liquidB;
        private GameObject resultPrefab;
        private SoundManager soundManager;
        private AudioSource brewingAudioSource;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameObject soundObject = NewObject("Mixer Integration Sound Manager");
            soundObject.SetActive(false);
            brewingAudioSource = soundObject.AddComponent<AudioSource>();
            soundManager = soundObject.AddComponent<SoundManager>();
            SetField(soundManager, "persistAcrossScenes", false);
            SetField(soundManager, "playBgOnStart", false);
            SetField(soundManager, "brewingAudioSource", brewingAudioSource);
            SetField(soundManager, "brewingClip", CreateAudioClip("Mixer Integration Brewing Clip"));
            SetField(soundManager, "minBrewDurationForSound", 0.75f);
            SetField(soundManager, "brewingFadeInDuration", 0.02f);
            SetField(soundManager, "brewingFadeOutDuration", 0.05f);
            soundObject.SetActive(true);

            herbA = CreateHerb(1, "Test Herb A", Color.magenta);
            herbB = CreateHerb(2, "Test Herb B", Color.green);
            herbC = CreateHerb(3, "Test Herb C", Color.yellow);
            recipe = CreateRecipe(herbA, herbB, Color.cyan);
            SetField(recipe, "outputMaterial", CreateMaterial("Recipe Specific Material", Color.cyan));
            secondRecipe = CreateRecipe(herbA, herbC, Color.yellow);
            SetField(secondRecipe, "outputMaterial", CreateMaterial("Second Recipe Material", Color.yellow));
            SetField(secondRecipe, "outputPrefab", CreateOutputPrefab("PF_Mixture_Second"));
            database = ScriptableObject.CreateInstance<RecipeDatabaseSO>();
            assets.Add(database);
            SetField(database, "recipes", new List<RemedyRecipeSO> { recipe, secondRecipe });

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
                if (outputs[i] != null && outputs[i].IsInitialized && assets.Contains(outputs[i].Payload.Recipe))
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
            for (int i = materials.Count - 1; i >= 0; i--)
                if (materials[i] != null) Object.Destroy(materials[i]);
            materials.Clear();
            for (int i = audioClips.Count - 1; i >= 0; i--)
                if (audioClips[i] != null) Object.Destroy(audioClips[i]);
            audioClips.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BrewingSoundStaysIdleOnRejectedBrewThenStartsAndStopsForCycleLifecycle()
        {
            // Make the authoritative slot data invalid and confirm the bridge rejection does
            // not notify the SoundManager or start its AudioSource.
            Assert.That(session.TrySetSlotB(null), Is.True);
            bridge.TryStartBrew();
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.OneLoaded));
            Assert.That(soundManager.IsBrewingSoundActive, Is.False,
                "A rejected brew must leave the brewing sound idle.");
            Assert.That(brewingAudioSource.isPlaying, Is.False);

            Assert.That(session.TrySetSlotB(herbB), Is.True);
            SetField(bridge, "fillDuration", 0.45f);
            SetField(bridge, "holdDuration", 0.45f);
            SetField(bridge, "drainDuration", 0.45f);

            bridge.TryStartBrew();
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Assert.That(soundManager.IsBrewingSoundActive, Is.True,
                "A validated brew above the duration threshold should start its sound.");
            Assert.That(brewingAudioSource.pitch, Is.EqualTo(1f).Within(0.001f),
                "The bridge must not accelerate the clip to match the brew duration.");

            // Ingredient removal aborts the active cycle. The SoundManager fades to idle.
            Assert.That(session.TrySetSlotA(null), Is.True);
            Assert.That(session.IsBusy, Is.False);
            yield return UntilBrewingSoundIdle();
            Assert.That(soundManager.IsBrewingSoundActive, Is.False,
                "An aborted brew must stop its associated sound.");

            // Restore the valid pair, start another accepted cycle, and verify completion
            // after the drain event also returns the audio state to idle.
            Assert.That(session.TrySetSlotA(herbA), Is.True);
            bridge.TryStartBrew();
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Assert.That(soundManager.IsBrewingSoundActive, Is.True);

            yield return UntilOutputSpawned();
            yield return UntilBrewingSoundIdle();

            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing),
                "After spawning the output, the station returns to its recipe preview state.");
            Assert.That(soundManager.IsBrewingSoundActive, Is.False,
                "Successful drain completion must stop its associated sound.");
            Assert.That(brewingAudioSource.volume, Is.EqualTo(0f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator AcceptedShortBrewKeepsBrewingSoundIdleThroughOutputCompletion()
        {
            // The fixture defaults to 0.12s per phase, or 0.36s total. This is a valid
            // recipe/start, but remains below the SoundManager's 0.75s audio threshold.
            bridge.TryStartBrew();

            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling),
                "The valid short brew should still be accepted by the station.");
            Assert.That(soundManager.IsBrewingSoundActive, Is.False,
                "An accepted brew below the threshold must not start brewing audio.");
            Assert.That(brewingAudioSource.isPlaying, Is.False,
                "The dedicated brewing AudioSource must remain idle during the short brew.");

            yield return UntilOutputSpawned();

            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Previewing),
                "The output spawn confirms the short brew completed successfully.");
            Assert.That(soundManager.IsBrewingSoundActive, Is.False,
                "The brewing sound must remain idle through successful completion.");
            Assert.That(brewingAudioSource.isPlaying, Is.False);
        }

        [UnityTest]
        public IEnumerator OutputAppearsOnlyAfterDrainAndCarriesRecipeColor()
        {
            bridge.TryStartBrew();
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            Assert.That(soundManager.IsBrewingSoundActive, Is.False,
                "The accepted 0.36-second fixture brew is below the 0.75-second audio threshold and should remain silent.");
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
            Assert.That(output.GetComponent<Renderer>().sharedMaterial, Is.SameAs(recipe.OutputMaterial),
                "The recipe's authored shared material should be applied without cloning.");
            Assert.That(output.transform.position, Is.EqualTo(GetField<Transform>(bridge, "resultSpawnPoint").position));
        }

        [UnityTest]
        public IEnumerator ConsecutiveRecipesSpawnTheirOwnPrefabAndMaterial()
        {
            GameObject firstRecipePrefab = CreateOutputPrefab("PF_Mixture_First");
            SetField(recipe, "outputPrefab", firstRecipePrefab);
            bridge.TryStartBrew();
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            yield return UntilOutputSpawned();
            OutputRemedyCube firstOutput = FindInitializedResult();
            Assert.That(firstOutput.transform.Find("PrefabIdentity_First"), Is.Not.Null);
            Assert.That(firstOutput.GetComponent<Renderer>().sharedMaterial, Is.SameAs(recipe.OutputMaterial));
            firstOutput.transform.position += Vector3.right * 2f;

            session.SetSlotB(herbC);
            Assert.That(session.HasValidRecipe, Is.True, "Replacing the ingredient should resolve the second recipe.");

            bridge.TryStartBrew();
            Assert.That(session.CurrentState, Is.EqualTo(MixerState.Filling));
            for (int i = 0; i < 180 && FindOutputFor(secondRecipe) == null; i++)
                yield return null;
            OutputRemedyCube secondOutput = FindOutputFor(secondRecipe);
            Assert.That(secondOutput, Is.Not.Null, "The second remedy should spawn after its drain completes.");
            Assert.That(secondOutput.transform.Find("PrefabIdentity_Second"), Is.Not.Null);
            Assert.That(secondOutput.GetComponent<Renderer>().sharedMaterial, Is.SameAs(secondRecipe.OutputMaterial));
            Assert.That(secondOutput.transform.position, Is.EqualTo(GetField<Transform>(bridge, "resultSpawnPoint").position));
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

        private IEnumerator UntilBrewingSoundIdle()
        {
            const int frameLimit = 120;
            for (int i = 0; i < frameLimit && soundManager.IsBrewingSoundActive; i++)
                yield return null;

            Assert.That(soundManager.IsBrewingSoundActive, Is.False,
                $"Brewing sound did not return to idle within {frameLimit} frames.");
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

        private OutputRemedyCube FindOutputFor(RemedyRecipeSO target)
        {
            OutputRemedyCube[] all = Object.FindObjectsByType<OutputRemedyCube>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].IsInitialized && all[i].Payload.Recipe == target)
                    return all[i];
            return null;
        }

        private GameObject CreateOutputPrefab(string objectName)
        {
            GameObject prefab = NewObject(objectName);
            prefab.AddComponent<BoxCollider>();
            prefab.AddComponent<MeshRenderer>();
            OutputRemedyCube visual = prefab.AddComponent<OutputRemedyCube>();
            SetField(visual, "riseHeight", 0f);
            SetField(visual, "riseDuration", 0f);
            GameObject identity = new GameObject(objectName.EndsWith("First") ? "PrefabIdentity_First" : "PrefabIdentity_Second");
            identity.transform.SetParent(prefab.transform, false);
            return prefab;
        }

        private Material CreateMaterial(string objectName, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader) { name = objectName };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            materials.Add(material);
            return material;
        }

        private AudioClip CreateAudioClip(string clipName)
        {
            AudioClip clip = AudioClip.Create(clipName, 44100, 1, 44100, false);
            audioClips.Add(clip);
            return clip;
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
