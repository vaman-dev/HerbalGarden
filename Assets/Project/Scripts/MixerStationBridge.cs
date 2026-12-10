using System;
using System.Collections;
using MikeNspired.XRIStarterKit;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace HerbalGarden.Mixing
{
    /// <summary>Adapts XR socket events on the table to the mixer session and recipe resolver.</summary>
    [DisallowMultipleComponent]
    public sealed class MixerStationBridge : MonoBehaviour
    {
        [SerializeField] private RecipeDatabaseSO recipeDatabase;
        [SerializeField] private UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor socketA;
        [SerializeField] private UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor socketB;
        [SerializeField] private XRPushButton brewButton;
        [SerializeField] private GameObject resultCubePrefab;
        [SerializeField] private Transform resultSpawnPoint;

        private MixerSession session;
        private HerbItem herbInSlotA;
        private HerbItem herbInSlotB;
        private Coroutine brewRoutine;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        public event Action PreviewChanged;

        public MixerState State => session != null ? session.State : MixerState.Idle;
        public bool HasValidRecipe => session != null && session.HasValidRecipe;
        public RemedyRecipeSO CurrentRecipe => session != null ? session.CurrentRecipe : null;
        public float CurrentPotency => session != null ? session.CurrentPotency : 0f;
        public bool IsSlotAOccupied => herbInSlotA != null;
        public bool IsSlotBOccupied => herbInSlotB != null;

        private void Awake()
        {
            InitializeSession();
        }

        private void OnEnable()
        {
            if (session == null)
                InitializeSession();

            if (socketA != null)
            {
                socketA.selectEntered.AddListener(OnSocketASelectEntered);
                socketA.selectExited.AddListener(OnSocketASelectExited);
            }

            if (socketB != null)
            {
                socketB.selectEntered.AddListener(OnSocketBSelectEntered);
                socketB.selectExited.AddListener(OnSocketBSelectExited);
            }

            if (brewButton != null && brewButton.OnPress != null)
                brewButton.OnPress.AddListener(OnBrewPressed);

            UpdateSession();
            PreviewChanged?.Invoke();
        }

        private void OnDisable()
        {
            if (socketA != null)
            {
                socketA.selectEntered.RemoveListener(OnSocketASelectEntered);
                socketA.selectExited.RemoveListener(OnSocketASelectExited);
            }

            if (socketB != null)
            {
                socketB.selectEntered.RemoveListener(OnSocketBSelectEntered);
                socketB.selectExited.RemoveListener(OnSocketBSelectExited);
            }

            if (brewButton != null && brewButton.OnPress != null)
                brewButton.OnPress.RemoveListener(OnBrewPressed);

            CancelBrew();
        }

        private void InitializeSession()
        {
            if (recipeDatabase == null)
            {
                Debug.LogError("MixerStationBridge requires a recipe database.", this);
                return;
            }

            try
            {
                var resolver = new RecipeResolver(recipeDatabase.Recipes);
                session = new MixerSession(resolver);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Could not initialize the mixer recipe resolver: {exception.Message}", this);
            }
        }

        private void OnSocketASelectEntered(SelectEnterEventArgs args)
        {
            CancelBrew();
            herbInSlotA = GetHerb(args);
            UpdateSession();
        }

        private void OnSocketASelectExited(SelectExitEventArgs args)
        {
            HerbItem exitedHerb = GetHerb(args);
            if (herbInSlotA == exitedHerb)
            {
                CancelBrew();
                herbInSlotA = null;
                UpdateSession();
            }
        }

        private void OnSocketBSelectEntered(SelectEnterEventArgs args)
        {
            CancelBrew();
            herbInSlotB = GetHerb(args);
            UpdateSession();
        }

        private void OnSocketBSelectExited(SelectExitEventArgs args)
        {
            HerbItem exitedHerb = GetHerb(args);
            if (herbInSlotB == exitedHerb)
            {
                CancelBrew();
                herbInSlotB = null;
                UpdateSession();
            }
        }

        private void OnBrewPressed()
        {
            if (brewRoutine != null || session == null || !HasValidRecipe ||
                session.State != MixerState.ReadyToBrew)
                return;

            if (brewButton == null || resultCubePrefab == null || resultSpawnPoint == null)
            {
                Debug.LogError("MixerStationBridge requires a brew button, result cube prefab, and result spawn point.", this);
                return;
            }

            if (!session.BeginBrew())
                return;

            PreviewChanged?.Invoke();
            brewRoutine = StartCoroutine(BrewRoutine(herbInSlotA, herbInSlotB, CurrentRecipe, CurrentPotency));
        }

        private IEnumerator BrewRoutine(HerbItem expectedHerbA, HerbItem expectedHerbB,
            RemedyRecipeSO recipe, float potency)
        {
            yield return new WaitForSeconds(recipe.BrewDuration);

            if (!isActiveAndEnabled || session == null ||
                herbInSlotA != expectedHerbA || herbInSlotB != expectedHerbB)
            {
                CancelBrew();
                UpdateSession();
                yield break;
            }

            brewRoutine = null;
            if (!session.CompleteBrew())
            {
                session.Reset();
                UpdateSession();
                yield break;
            }

            GameObject resultCube = Instantiate(resultCubePrefab, resultSpawnPoint.position,
                resultSpawnPoint.rotation);
            resultCube.name = $"Remedy_{recipe.RemedyName.Replace(' ', '_')}";
            ApplyResultTint(resultCube, recipe.LiquidColor);

            Debug.Log($"[Mixer] Brew complete: {recipe.RemedyName} | Potency: {(int)Math.Round(potency, MidpointRounding.AwayFromZero)}%", this);
            PreviewChanged?.Invoke();
        }

        private void CancelBrew()
        {
            if (brewRoutine == null)
                return;

            StopCoroutine(brewRoutine);
            brewRoutine = null;
            if (session != null)
                session.Reset();
        }

        private static void ApplyResultTint(GameObject resultCube, Color color)
        {
            Renderer[] renderers = resultCube.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer targetRenderer = renderers[i];
                Material material = targetRenderer.sharedMaterial;
                if (material == null)
                    continue;

                int colorPropertyId = material.HasProperty(BaseColorId) ? BaseColorId :
                    material.HasProperty(LegacyColorId) ? LegacyColorId : -1;
                if (colorPropertyId == -1)
                    continue;

                var propertyBlock = new MaterialPropertyBlock();
                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(colorPropertyId, color);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }
        }

        private static HerbItem GetHerb(SelectEnterEventArgs args)
        {
            return args.interactableObject != null
                ? args.interactableObject.transform.GetComponentInParent<HerbItem>()
                : null;
        }

        private static HerbItem GetHerb(SelectExitEventArgs args)
        {
            return args.interactableObject != null
                ? args.interactableObject.transform.GetComponentInParent<HerbItem>()
                : null;
        }

        private void UpdateSession()
        {
            if (session == null)
                return;

            session.SetSlotA(herbInSlotA != null ? herbInSlotA.HerbData : null);
            session.SetSlotB(herbInSlotB != null ? herbInSlotB.HerbData : null);
            PreviewChanged?.Invoke();

            if (herbInSlotA == null || herbInSlotB == null)
                return;

            string resultName = HasValidRecipe ? CurrentRecipe.RemedyName : "No Reaction / Unstable Mixture";
            int potency = HasValidRecipe ? (int)Math.Round(CurrentPotency, MidpointRounding.AwayFromZero) : 0;
            Debug.Log($"[Mixer] {resultName} | Valid: {HasValidRecipe} | Potency: {potency}%", this);
        }
    }
}
