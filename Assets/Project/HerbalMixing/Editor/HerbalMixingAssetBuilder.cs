using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace HerbalGarden.Mixing.Editor
{
    /// <summary>Creates and maintains the authored herb and remedy library.</summary>
    public static class HerbalMixingAssetBuilder
    {
        private const string Root = "Assets/Project/HerbalMixing";
        private const string DatabaseFolder = Root + "/Data/Database";
        private const string HerbFolder = Root + "/Data/Herbs";
        private const string RecipeFolder = Root + "/Data/Recipes";
        private const string HerbMaterialFolder = Root + "/Materials/Herbs";
        private const string MixtureMaterialFolder = Root + "/Materials/Mixtures";
        private const string HerbPrefabFolder = Root + "/Prefabs/Herbs";
        private const string MixturePrefabFolder = Root + "/Prefabs/Mixtures";

        private static readonly HerbDefinition[] HerbDefinitions =
        {
            new HerbDefinition("Herb_Echinacea", 1, "Echinacea", "Echinacea purpurea", "#8E44AD",
                new CompoundValue(CompoundType.AntiInflammatory, .6f), new CompoundValue(CompoundType.Antiseptic, .3f)),
            new HerbDefinition("Herb_Peppermint", 2, "Peppermint", "Mentha piperita", "#00C896",
                new CompoundValue(CompoundType.Bronchodilator, .5f), new CompoundValue(CompoundType.Soothing, .5f)),
            new HerbDefinition("Herb_Ginger", 3, "Ginger", "Zingiber officinale", "#E67E22",
                new CompoundValue(CompoundType.Analgesic, .5f), new CompoundValue(CompoundType.AntiInflammatory, .4f)),
            new HerbDefinition("Herb_Turmeric", 4, "Turmeric", "Curcuma longa", "#F4C430",
                new CompoundValue(CompoundType.AntiInflammatory, .7f), new CompoundValue(CompoundType.Antiseptic, .2f)),
            new HerbDefinition("Herb_Chamomile", 5, "Chamomile", "Matricaria chamomilla", "#F7E98E",
                new CompoundValue(CompoundType.Soothing, .7f), new CompoundValue(CompoundType.Analgesic, .3f)),
            new HerbDefinition("Herb_Tulsi", 6, "Tulsi", "Ocimum tenuiflorum", "#1F7A5C",
                new CompoundValue(CompoundType.Bronchodilator, .4f), new CompoundValue(CompoundType.Antiseptic, .6f))
        };

        private static readonly RecipeDefinition[] RecipeDefinitions =
        {
            new RecipeDefinition("Recipe_LungSoother", "Echinacea & Peppermint Extract", 0, 1, "#38F2FF", 85,
                "Soothes bronchial inflammation and clears airways.", "PF_Mixture_LungSoother", "MAT_Mix_LungSoother"),
            new RecipeDefinition("Recipe_AirwayPurifier", "Airway Purifier", 1, 5, "#4DFF9E", 90,
                "Supports clear breathing and airway comfort.", "PF_Mixture_AirwayPurifier", "MAT_Mix_AirwayPurifier"),
            new RecipeDefinition("Recipe_JointElixir", "Joint Elixir", 2, 3, "#FF9F1C", 88,
                "Eases joint discomfort and supports mobility.", "PF_Mixture_JointElixir", "MAT_Mix_JointElixir"),
            new RecipeDefinition("Recipe_CalmTincture", "Calm Tincture", 2, 4, "#FFE066", 84,
                "Promotes calm and relieves mild discomfort.", "PF_Mixture_CalmTincture", "MAT_Mix_CalmTincture"),
            new RecipeDefinition("Recipe_WoundAntiseptic", "Wound Antiseptic", 0, 5, "#A66CFF", 86,
                "Supports cleansing of minor wounds.", "PF_Mixture_WoundAntiseptic", "MAT_Mix_WoundAntiseptic")
        };

        [MenuItem("Tools/Herbal Garden/Build Centralized Herb & Mixture Library")]
        public static void BuildLibrary()
        {
            EnsureFolders();
            MoveLegacyAssets();

            HerbDataSO[] herbs = BuildHerbs();
            Material[] herbMaterials = BuildMaterials(HerbDefinitions, HerbMaterialFolder);
            Material[] mixtureMaterials = BuildMaterials(RecipeDefinitions, MixtureMaterialFolder);
            GameObject herbBase = BuildBasePrefab("PF_Herb_Base", HerbPrefabFolder, true, herbMaterials[0]);
            GameObject mixtureBase = BuildBasePrefab("PF_Mixture_Base", MixturePrefabFolder, false, mixtureMaterials[0]);
            GameObject[] herbPrefabs = BuildHerbVariants(herbBase, herbs, herbMaterials);

            for (int i = 0; i < herbs.Length; i++)
            {
                SetObject(herbs[i], "herbMaterial", herbMaterials[i]);
                SetObject(herbs[i], "herbPrefab", herbPrefabs[i]);
                EditorUtility.SetDirty(herbs[i]);
            }

            RemedyRecipeSO[] recipes = BuildRecipes(herbs);
            GameObject[] mixturePrefabs = BuildMixtureVariants(mixtureBase, recipes, mixtureMaterials);
            for (int i = 0; i < recipes.Length; i++)
            {
                SetObject(recipes[i], "outputMaterial", mixtureMaterials[i]);
                SetObject(recipes[i], "outputPrefab", mixturePrefabs[i]);
                EditorUtility.SetDirty(recipes[i]);
            }

            HerbCatalogSO catalog = GetOrCreate<HerbCatalogSO>(DatabaseFolder + "/MainHerbCatalog.asset");
            SetObjectArray(catalog, "herbs", herbs);
            RecipeDatabaseSO database = GetOrCreate<RecipeDatabaseSO>(DatabaseFolder + "/MainRecipeDatabase.asset");
            SetObjectArray(database, "recipes", recipes);
            EditorUtility.SetDirty(catalog);
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Herbal Garden library is built. Existing legacy ScriptableObject GUIDs were retained through AssetDatabase.MoveAsset.");
        }

        [MenuItem("Tools/Herbal Garden/Sync Authored Herbs & Recipes")]
        public static void SyncAuthoredEntries()
        {
            EnsureFolders();
            HerbDataSO[] herbs = LoadAssets<HerbDataSO>(HerbFolder);
            RemedyRecipeSO[] recipes = LoadAssets<RemedyRecipeSO>(RecipeFolder);
            if (herbs.Length == 0)
            {
                Debug.LogError("No HerbDataSO assets were found. Create and author herb assets in " + HerbFolder + " first.");
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Shader 'Universal Render Pipeline/Lit' is unavailable.");
            CollectSharedHerbReferences(herbs, out bool[] sharedHerbMaterials, out bool[] sharedHerbPrefabs);
            CollectSharedRecipeReferences(recipes, out bool[] sharedRecipeMaterials, out bool[] sharedRecipePrefabs);
            string[] herbTokens = GetHerbTokens(herbs);
            string[] recipeTokens = GetRecipeTokens(recipes);
            Material[] herbMaterials = new Material[herbs.Length];
            for (int i = 0; i < herbs.Length; i++)
            {
                HerbDataSO herb = herbs[i];
                string token = herbTokens[i];
                herbMaterials[i] = herb.HerbMaterial != null && !sharedHerbMaterials[i]
                    ? herb.HerbMaterial
                    : GetOrCreateMaterial(HerbMaterialFolder + "/MAT_Herb_" + token + ".mat", shader, herb.TintColor);
            }

            Material[] recipeMaterials = new Material[recipes.Length];
            for (int i = 0; i < recipes.Length; i++)
            {
                RemedyRecipeSO recipe = recipes[i];
                string token = recipeTokens[i];
                recipeMaterials[i] = recipe.OutputMaterial != null && !sharedRecipeMaterials[i]
                    ? recipe.OutputMaterial
                    : GetOrCreateMaterial(MixtureMaterialFolder + "/MAT_Mix_" + token + ".mat", shader, recipe.LiquidColor);
            }

            GameObject herbBase = BuildBasePrefab("PF_Herb_Base", HerbPrefabFolder, true,
                herbMaterials.Length > 0 ? herbMaterials[0] : null);
            GameObject mixtureBase = BuildBasePrefab("PF_Mixture_Base", MixturePrefabFolder, false,
                recipeMaterials.Length > 0 ? recipeMaterials[0] : null);
            for (int i = 0; i < herbs.Length; i++)
            {
                HerbDataSO herb = herbs[i];
                string token = herbTokens[i];
                GameObject prefab = CreateOrUpdateVariant(herbBase, HerbPrefabFolder + "/PF_Herb_" + token + ".prefab", root =>
                {
                    HerbItem item = root.GetComponent<HerbItem>();
                    MeshRenderer renderer = root.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = herbMaterials[i];
                    SetObject(item, "herbData", herb);
                    SetObject(item, "visualRenderer", renderer);
                });
                if (herb.HerbMaterial != herbMaterials[i]) SetObject(herb, "herbMaterial", herbMaterials[i]);
                if (herb.HerbPrefab == null || sharedHerbPrefabs[i]) SetObject(herb, "herbPrefab", prefab);
                EditorUtility.SetDirty(herb);
            }

            for (int i = 0; i < recipes.Length; i++)
            {
                RemedyRecipeSO recipe = recipes[i];
                string token = recipeTokens[i];
                GameObject prefab = CreateOrUpdateVariant(mixtureBase, MixturePrefabFolder + "/PF_Mixture_" + token + ".prefab",
                    root => root.GetComponent<MeshRenderer>().sharedMaterial = recipeMaterials[i]);
                if (recipe.OutputMaterial != recipeMaterials[i]) SetObject(recipe, "outputMaterial", recipeMaterials[i]);
                if (recipe.OutputPrefab == null || sharedRecipePrefabs[i]) SetObject(recipe, "outputPrefab", prefab);
                EditorUtility.SetDirty(recipe);
            }

            HerbCatalogSO catalog = GetOrCreate<HerbCatalogSO>(DatabaseFolder + "/MainHerbCatalog.asset");
            SetObjectArray(catalog, "herbs", herbs);
            RecipeDatabaseSO database = GetOrCreate<RecipeDatabaseSO>(DatabaseFolder + "/MainRecipeDatabase.asset");
            SetObjectArray(database, "recipes", recipes);
            EditorUtility.SetDirty(catalog);
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Synchronized {herbs.Length} authored herbs and {recipes.Length} authored recipes. Existing data/material assignments were preserved.");
        }

        [MenuItem("Tools/Herbal Garden/Place All Herb Cubes On Table.012")]
        public static void PlaceHerbsOnTable()
        {
            HerbCatalogSO catalog = AssetDatabase.LoadAssetAtPath<HerbCatalogSO>(DatabaseFolder + "/MainHerbCatalog.asset");
            if (catalog == null)
            {
                Debug.LogError("Build the Herbal Garden library first; MainHerbCatalog.asset was not found.");
                return;
            }

            GameObject table = FindSceneObject("Table.012");
            if (table == null)
            {
                Debug.LogError("Could not find Table.012 in the active scene.");
                return;
            }

            Renderer tableRenderer = table.GetComponent<Renderer>();
            if (tableRenderer == null)
            {
                Debug.LogError("Table.012 has no Renderer from which to calculate its top surface.", table);
                return;
            }

            Transform row = table.transform.Find("Herbs_Row");
            if (row == null)
            {
                var rowObject = new GameObject("Herbs_Row");
                Undo.RegisterCreatedObjectUndo(rowObject, "Create herb row");
                row = rowObject.transform;
                row.SetParent(table.transform, false);
            }

            Bounds tableBounds = tableRenderer.bounds;
            HerbItem[] sceneHerbs = UnityEngine.Object.FindObjectsByType<HerbItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var existing = new List<HerbItem>(sceneHerbs.Length);
            for (int i = 0; i < sceneHerbs.Length; i++)
                if (sceneHerbs[i] != null && sceneHerbs[i].gameObject.scene == table.scene)
                    existing.Add(sceneHerbs[i]);
            List<Bounds> blockedAreas = GetBlockedStationAreas();
            int herbCount = catalog.Herbs.Count;
            if (herbCount == 0)
            {
                Debug.LogWarning("MainHerbCatalog contains no herbs.", catalog);
                return;
            }

            const float herbHalfExtent = .06f;
            float top = tableBounds.max.y + herbHalfExtent;
            var openSpots = new List<Vector3>(herbCount);
            float minX = tableBounds.min.x + herbHalfExtent;
            float maxX = tableBounds.max.x - herbHalfExtent;
            float minZ = tableBounds.min.z + herbHalfExtent;
            float maxZ = tableBounds.max.z - herbHalfExtent;
            const float step = .16f;
            for (float z = minZ; z <= maxZ && openSpots.Count < herbCount; z += step)
            {
                for (float x = minX; x <= maxX && openSpots.Count < herbCount; x += step)
                {
                    Vector3 candidate = new Vector3(x, top, z);
                    if (!OverlapsBlockedArea(candidate, herbHalfExtent, blockedAreas))
                        openSpots.Add(candidate);
                }
            }

            if (openSpots.Count < herbCount)
                Debug.LogWarning($"Found {openSpots.Count} safe tabletop positions for {herbCount} herbs. Some herbs may not be placed; move station sockets/output or enlarge Table.012.", table);

            int nextSpot = 0;
            for (int i = 0; i < herbCount; i++)
            {
                HerbDataSO herb = catalog.Herbs[i];
                if (herb == null || herb.HerbPrefab == null)
                {
                    Debug.LogWarning($"Herb catalog entry {i} is missing its definition or prefab.", catalog);
                    continue;
                }

                if (FindExistingHerb(existing, herb) != null)
                    continue;

                if (nextSpot >= openSpots.Count)
                    break;

                Vector3 position = openSpots[nextSpot++];
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(herb.HerbPrefab, table.scene);
                if (instance == null)
                {
                    Debug.LogError($"Could not instantiate herb prefab '{herb.HerbPrefab.name}'.", herb);
                    continue;
                }

                Undo.RegisterCreatedObjectUndo(instance, "Place herb on Table.012");
                instance.transform.SetParent(row, true);
                instance.transform.SetPositionAndRotation(position, table.transform.rotation);
                HerbItem[] added = instance.GetComponentsInChildren<HerbItem>(true);
                existing.AddRange(added);
            }

            EditorSceneManager.MarkSceneDirty(table.scene);
            Selection.activeGameObject = row.gameObject;
            Debug.Log("Placed missing herb variants under Table.012/Herbs_Row without duplicating existing catalog entries.", row);
        }

        [MenuItem("Assets/Create/Herbal Garden/Herb Data (Centralized)", false, 210)]
        private static void CreateHerbAsset()
        {
            EnsureFolders();
            CreateAssetMenu<HerbDataSO>(HerbFolder + "/NewHerb.asset");
        }

        [MenuItem("Assets/Create/Herbal Garden/Remedy Recipe (Centralized)", false, 211)]
        private static void CreateRecipeAsset()
        {
            EnsureFolders();
            CreateAssetMenu<RemedyRecipeSO>(RecipeFolder + "/NewRemedyRecipe.asset");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Project");
            EnsureFolder(Root);
            EnsureFolder(Root + "/Data");
            EnsureFolder(DatabaseFolder);
            EnsureFolder(HerbFolder);
            EnsureFolder(RecipeFolder);
            EnsureFolder(Root + "/Materials");
            EnsureFolder(HerbMaterialFolder);
            EnsureFolder(MixtureMaterialFolder);
            EnsureFolder(Root + "/Prefabs");
            EnsureFolder(HerbPrefabFolder);
            EnsureFolder(MixturePrefabFolder);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            string name = path.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void MoveLegacyAssets()
        {
            MoveAssetPreservingGuid("Assets/Data/Mixing/Herb_Echinacea.asset", HerbFolder + "/Herb_Echinacea.asset");
            MoveAssetPreservingGuid("Assets/Data/Mixing/Herb_Peppermint.asset", HerbFolder + "/Herb_Peppermint.asset");
            MoveAssetPreservingGuid("Assets/Data/Mixing/Recipe_LungSoother.asset", RecipeFolder + "/Recipe_LungSoother.asset");
            MoveAssetPreservingGuid("Assets/Data/Mixing/MainRecipeDatabase.asset", DatabaseFolder + "/MainRecipeDatabase.asset");
        }

        private static void MoveAssetPreservingGuid(string oldPath, string newPath)
        {
            if (AssetDatabase.LoadMainAssetAtPath(newPath) != null) return;
            if (AssetDatabase.LoadMainAssetAtPath(oldPath) == null) return;
            string error = AssetDatabase.MoveAsset(oldPath, newPath);
            if (!string.IsNullOrEmpty(error))
                throw new InvalidOperationException($"Could not move '{oldPath}' to '{newPath}' while preserving its GUID: {error}");
        }

        private static HerbDataSO[] BuildHerbs()
        {
            var result = new HerbDataSO[HerbDefinitions.Length];
            for (int i = 0; i < result.Length; i++)
            {
                HerbDefinition definition = HerbDefinitions[i];
                string path = HerbFolder + "/" + definition.AssetName + ".asset";
                bool isNew = AssetDatabase.LoadAssetAtPath<HerbDataSO>(path) == null;
                HerbDataSO asset = GetOrCreate<HerbDataSO>(path);
                if (isNew)
                {
                    SetValue(asset, "herbId", definition.Id);
                    SetValue(asset, "displayName", definition.DisplayName);
                    SetValue(asset, "botanicalName", definition.BotanicalName);
                    SetValue(asset, "tintColor", ParseColor(definition.Hex));
                    SetCompoundArray(asset, "compounds", definition.Compounds);
                }
                EditorUtility.SetDirty(asset);
                result[i] = asset;
            }
            return result;
        }

        private static RemedyRecipeSO[] BuildRecipes(HerbDataSO[] herbs)
        {
            var result = new RemedyRecipeSO[RecipeDefinitions.Length];
            for (int i = 0; i < result.Length; i++)
            {
                RecipeDefinition definition = RecipeDefinitions[i];
                string path = RecipeFolder + "/" + definition.AssetName + ".asset";
                bool isNew = AssetDatabase.LoadAssetAtPath<RemedyRecipeSO>(path) == null;
                RemedyRecipeSO asset = GetOrCreate<RemedyRecipeSO>(path);
                if (isNew)
                {
                    SetObject(asset, "herbA", herbs[definition.HerbAIndex]);
                    SetObject(asset, "herbB", herbs[definition.HerbBIndex]);
                    SetValue(asset, "remedyName", definition.DisplayName);
                    SetValue(asset, "liquidColor", ParseColor(definition.Hex));
                    SetValue(asset, "basePotency", definition.Potency);
                    SetValue(asset, "brewDuration", 3f);
                    SetValue(asset, "clinicalEffect", definition.ClinicalEffect);
                }
                EditorUtility.SetDirty(asset);
                result[i] = asset;
            }
            return result;
        }

        private static Material[] BuildMaterials(HerbDefinition[] definitions, string folder)
        {
            var materials = new Material[definitions.Length];
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Shader 'Universal Render Pipeline/Lit' is unavailable.");
            for (int i = 0; i < definitions.Length; i++)
                materials[i] = GetOrCreateMaterial(folder + "/MAT_Herb_" + definitions[i].DisplayName + ".mat", shader, ParseColor(definitions[i].Hex));
            return materials;
        }

        private static Material[] BuildMaterials(RecipeDefinition[] definitions, string folder)
        {
            var materials = new Material[definitions.Length];
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Shader 'Universal Render Pipeline/Lit' is unavailable.");
            for (int i = 0; i < definitions.Length; i++)
                materials[i] = GetOrCreateMaterial(folder + "/" + definitions[i].MaterialName + ".mat", shader, ParseColor(definitions[i].Hex));
            return materials;
        }

        private static Material GetOrCreateMaterial(string path, Shader shader, Color color)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = material == null;
            if (material == null)
            {
                material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            if (isNew)
            {
                material.shader = shader;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .25f);
                material.enableInstancing = false;
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        private static GameObject BuildBasePrefab(string name, string folder, bool herb, Material defaultMaterial)
        {
            string path = folder + "/" + name + ".prefab";
            GameObject saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (saved != null)
            {
                bool valid = herb
                    ? saved.GetComponent<XRGrabInteractable>() != null && saved.GetComponent<Rigidbody>() != null && saved.GetComponent<HerbItem>() != null
                    : saved.GetComponent<OutputRemedyCube>() != null;
                if (!valid)
                    throw new InvalidOperationException($"Existing base prefab '{path}' is missing required {(herb ? "XRGrabInteractable, Rigidbody, or HerbItem" : "OutputRemedyCube")} components. Repair it before generating variants.");
                return saved;
            }

            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = name;
            root.transform.localScale = Vector3.one * .12f;
            MeshRenderer renderer = root.GetComponent<MeshRenderer>();
            if (defaultMaterial != null) renderer.sharedMaterial = defaultMaterial;
            if (herb)
            {
                root.AddComponent<Rigidbody>();
                XRGrabInteractable grab = root.AddComponent<XRGrabInteractable>();
                int mask = UnityEngine.XR.Interaction.Toolkit.InteractionLayerMask.GetMask("Herb");
                if (mask == 0)
                    Debug.LogWarning("XR Interaction Layer 'Herb' is missing; PF_Herb_Base uses the default interaction mask until configured.");
                else
                    grab.interactionLayers = mask;
                HerbItem item = root.AddComponent<HerbItem>();
                SetObject(item, "visualRenderer", renderer);
            }
            else
            {
                root.AddComponent<OutputRemedyCube>();
            }

            try
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject[] BuildHerbVariants(GameObject basePrefab, HerbDataSO[] herbs, Material[] materials)
        {
            var result = new GameObject[herbs.Length];
            for (int i = 0; i < result.Length; i++)
            {
                string path = HerbPrefabFolder + "/PF_Herb_" + HerbDefinitions[i].DisplayName + ".prefab";
                GameObject variant = CreateOrUpdateVariant(basePrefab, path, root =>
                {
                    HerbItem item = root.GetComponent<HerbItem>();
                    MeshRenderer renderer = root.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = materials[i];
                    SetObject(item, "herbData", herbs[i]);
                    SetObject(item, "visualRenderer", renderer);
                });
                result[i] = variant;
            }
            return result;
        }

        private static GameObject[] BuildMixtureVariants(GameObject basePrefab, RemedyRecipeSO[] recipes, Material[] materials)
        {
            var result = new GameObject[recipes.Length];
            for (int i = 0; i < result.Length; i++)
            {
                string path = MixturePrefabFolder + "/" + RecipeDefinitions[i].PrefabName + ".prefab";
                result[i] = CreateOrUpdateVariant(basePrefab, path, root => root.GetComponent<MeshRenderer>().sharedMaterial = materials[i]);
            }
            return result;
        }

        private static GameObject CreateOrUpdateVariant(GameObject basePrefab, string path, Action<GameObject> configure)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && PrefabUtility.GetPrefabAssetType(existing) != PrefabAssetType.Variant)
                throw new InvalidOperationException($"'{path}' exists but is not a prefab variant. It was left untouched.");

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;
            try
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, previewScene);
                if (instance == null) throw new InvalidOperationException($"Could not instantiate base prefab '{basePrefab.name}'.");
                configure(instance);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
                if (saved == null) throw new InvalidOperationException($"Could not save prefab variant '{path}'.");
                return saved;
            }
            finally
            {
                if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void SetCompoundArray(UnityEngine.Object target, string propertyName, CompoundValue[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty array = serialized.FindProperty(propertyName);
            if (array == null || !array.isArray) throw new InvalidOperationException($"Serialized array '{propertyName}' was not found on {target.name}.");
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("compoundType").enumValueIndex = (int)values[i].Type;
                element.FindPropertyRelative("strength").floatValue = values[i].Strength;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectArray(UnityEngine.Object target, string propertyName, UnityEngine.Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty array = serialized.FindProperty(propertyName);
            if (array == null || !array.isArray) throw new InvalidOperationException($"Serialized array '{propertyName}' was not found on {target.name}.");
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) throw new InvalidOperationException($"Serialized field '{propertyName}' was not found on {target.name}.");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetValue(UnityEngine.Object target, string propertyName, int value) => SetScalar(target, propertyName, property => property.intValue = value);
        private static void SetValue(UnityEngine.Object target, string propertyName, float value) => SetScalar(target, propertyName, property => property.floatValue = value);
        private static void SetValue(UnityEngine.Object target, string propertyName, string value) => SetScalar(target, propertyName, property => property.stringValue = value);
        private static void SetValue(UnityEngine.Object target, string propertyName, Color value) => SetScalar(target, propertyName, property => property.colorValue = value);

        private static void SetScalar(UnityEngine.Object target, string propertyName, Action<SerializedProperty> assign)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) throw new InvalidOperationException($"Serialized field '{propertyName}' was not found on {target.name}.");
            assign(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            asset.name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T[] LoadAssets<T>(string folder) where T : UnityEngine.Object
        {
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder });
            var result = new List<T>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null) result.Add(asset);
            }
            result.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
            return result.ToArray();
        }

        internal static bool IsSharedHerbMaterial(HerbDataSO target, HerbDataSO[] herbs)
        {
            if (target.HerbMaterial == null) return false;
            for (int i = 0; i < herbs.Length; i++)
                if (herbs[i] != null && herbs[i] != target && herbs[i].HerbMaterial == target.HerbMaterial)
                    return true;
            return false;
        }

        internal static bool IsSharedHerbPrefab(HerbDataSO target, HerbDataSO[] herbs)
        {
            if (target.HerbPrefab == null) return false;
            for (int i = 0; i < herbs.Length; i++)
                if (herbs[i] != null && herbs[i] != target && herbs[i].HerbPrefab == target.HerbPrefab)
                    return true;
            return false;
        }

        internal static bool IsSharedRecipeMaterial(RemedyRecipeSO target, RemedyRecipeSO[] recipes)
        {
            if (target.OutputMaterial == null) return false;
            for (int i = 0; i < recipes.Length; i++)
                if (recipes[i] != null && recipes[i] != target && recipes[i].OutputMaterial == target.OutputMaterial)
                    return true;
            return false;
        }

        internal static bool IsSharedRecipePrefab(RemedyRecipeSO target, RemedyRecipeSO[] recipes)
        {
            if (target.OutputPrefab == null) return false;
            for (int i = 0; i < recipes.Length; i++)
                if (recipes[i] != null && recipes[i] != target && recipes[i].OutputPrefab == target.OutputPrefab)
                    return true;
            return false;
        }

        internal static void CollectSharedRecipeReferences(
            RemedyRecipeSO[] recipes, out bool[] sharedMaterials, out bool[] sharedPrefabs)
        {
            sharedMaterials = new bool[recipes.Length];
            sharedPrefabs = new bool[recipes.Length];
            for (int i = 0; i < recipes.Length; i++)
            {
                if (recipes[i] == null) continue;
                sharedMaterials[i] = IsSharedRecipeMaterial(recipes[i], recipes);
                sharedPrefabs[i] = IsSharedRecipePrefab(recipes[i], recipes);
            }
        }

        internal static string[] MakeUniqueTokens(string[] preferredNames, string[] fallbackNames, string[] stableIds)
        {
            if (preferredNames == null || fallbackNames == null || stableIds == null ||
                preferredNames.Length != fallbackNames.Length || preferredNames.Length != stableIds.Length)
                throw new ArgumentException("Token name and stable ID arrays must be non-null and have matching lengths.");

            var tokens = new string[preferredNames.Length];
            var preferredTokens = new string[preferredNames.Length];
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < tokens.Length; i++)
            {
                preferredTokens[i] = MakeAssetToken(preferredNames[i], fallbackNames[i]);
                counts.TryGetValue(preferredTokens[i], out int count);
                counts[preferredTokens[i]] = count + 1;
            }

            var used = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < tokens.Length; i++)
            {
                if (counts[preferredTokens[i]] == 1)
                {
                    tokens[i] = preferredTokens[i];
                    used.Add(tokens[i]);
                }
            }

            for (int i = 0; i < tokens.Length; i++)
            {
                if (counts[preferredTokens[i]] == 1) continue;

                string token = preferredTokens[i] + "_" + MakeAssetToken(stableIds[i], "Entry_" + i);
                string uniqueToken = token;
                int collision = 2;
                while (!used.Add(uniqueToken))
                    uniqueToken = token + "_" + collision++;
                tokens[i] = uniqueToken;
            }
            return tokens;
        }

        private static string[] GetHerbTokens(HerbDataSO[] herbs)
        {
            var preferred = new string[herbs.Length];
            var fallback = new string[herbs.Length];
            var stableIds = new string[herbs.Length];
            for (int i = 0; i < herbs.Length; i++)
            {
                preferred[i] = herbs[i].DisplayName;
                fallback[i] = herbs[i].name.Replace("Herb_", string.Empty);
                stableIds[i] = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(herbs[i]));
            }
            return MakeUniqueTokens(preferred, fallback, stableIds);
        }

        private static string[] GetRecipeTokens(RemedyRecipeSO[] recipes)
        {
            var preferred = new string[recipes.Length];
            var fallback = new string[recipes.Length];
            var stableIds = new string[recipes.Length];
            for (int i = 0; i < recipes.Length; i++)
            {
                preferred[i] = recipes[i].RemedyName;
                fallback[i] = recipes[i].name.Replace("Recipe_", string.Empty);
                stableIds[i] = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(recipes[i]));
            }
            return MakeUniqueTokens(preferred, fallback, stableIds);
        }

        private static void CollectSharedHerbReferences(
            HerbDataSO[] herbs, out bool[] sharedMaterials, out bool[] sharedPrefabs)
        {
            sharedMaterials = new bool[herbs.Length];
            sharedPrefabs = new bool[herbs.Length];
            for (int i = 0; i < herbs.Length; i++)
            {
                if (herbs[i] == null) continue;
                sharedMaterials[i] = IsSharedHerbMaterial(herbs[i], herbs);
                sharedPrefabs[i] = IsSharedHerbPrefab(herbs[i], herbs);
            }
        }

        private static string MakeAssetToken(string preferred, string fallback)
        {
            string source = string.IsNullOrWhiteSpace(preferred) ? fallback : preferred;
            var token = new System.Text.StringBuilder(source.Length);
            for (int i = 0; i < source.Length; i++)
                if (char.IsLetterOrDigit(source[i])) token.Append(source[i]);
                else if (token.Length > 0 && token[token.Length - 1] != '_') token.Append('_');
            return token.ToString().Trim('_');
        }

        private static void CreateAssetMenu<T>(string path) where T : ScriptableObject
        {
            string uniquePath = AssetDatabase.GenerateUniqueAssetPath(path);
            T asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, uniquePath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        private static Color ParseColor(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color color))
                throw new InvalidOperationException($"Invalid color '{hex}'.");
            return color;
        }

        private static GameObject FindSceneObject(string objectName)
        {
            Scene scene = SceneManager.GetActiveScene();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == objectName) return roots[i];
                Transform[] descendants = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < descendants.Length; j++)
                    if (descendants[j].name == objectName) return descendants[j].gameObject;
            }
            return null;
        }

        private static HerbItem FindExistingHerb(List<HerbItem> items, HerbDataSO data)
        {
            for (int i = 0; i < items.Count; i++)
                if (items[i] != null && items[i].HerbData == data) return items[i];
            return null;
        }

        private static List<Bounds> GetBlockedStationAreas()
        {
            var result = new List<Bounds>();
            AddNamedObjectColliders("PlaceH1", result);
            AddNamedObjectColliders("Place H2", result);
            AddNamedObjectColliders("PlaceH2", result);
            AddNamedObjectColliders("Output1", result);
            AddNamedObjectColliders("output1", result);
            return result;
        }

        private static void AddNamedObjectColliders(string objectName, List<Bounds> result)
        {
            GameObject target = FindSceneObject(objectName);
            if (target == null) return;
            Collider[] colliders = target.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null && colliders[i].enabled)
                    result.Add(colliders[i].bounds);
        }

        private static bool OverlapsBlockedArea(Vector3 position, float halfExtent, List<Bounds> blockedAreas)
        {
            for (int i = 0; i < blockedAreas.Count; i++)
            {
                Bounds blocker = blockedAreas[i];
                if (position.x + halfExtent < blocker.min.x || position.x - halfExtent > blocker.max.x ||
                    position.z + halfExtent < blocker.min.z || position.z - halfExtent > blocker.max.z)
                    continue;
                return true;
            }
            return false;
        }

        private sealed class HerbDefinition
        {
            public readonly string AssetName; public readonly int Id; public readonly string DisplayName;
            public readonly string BotanicalName; public readonly string Hex; public readonly CompoundValue[] Compounds;
            public HerbDefinition(string assetName, int id, string displayName, string botanicalName, string hex, params CompoundValue[] compounds)
            { AssetName = assetName; Id = id; DisplayName = displayName; BotanicalName = botanicalName; Hex = hex; Compounds = compounds; }
        }

        private sealed class RecipeDefinition
        {
            public readonly string AssetName; public readonly string DisplayName; public readonly int HerbAIndex; public readonly int HerbBIndex;
            public readonly string Hex; public readonly float Potency; public readonly string ClinicalEffect; public readonly string PrefabName; public readonly string MaterialName;
            public RecipeDefinition(string assetName, string displayName, int herbAIndex, int herbBIndex, string hex, float potency, string clinicalEffect, string prefabName, string materialName)
            { AssetName = assetName; DisplayName = displayName; HerbAIndex = herbAIndex; HerbBIndex = herbBIndex; Hex = hex; Potency = potency; ClinicalEffect = clinicalEffect; PrefabName = prefabName; MaterialName = materialName; }
        }

        private readonly struct CompoundValue
        {
            public readonly CompoundType Type; public readonly float Strength;
            public CompoundValue(CompoundType type, float strength) { Type = type; Strength = strength; }
        }
    }
}
