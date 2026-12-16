using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HerbalGarden.Mixing
{
    /// <summary>Adapts XR socket and button events to the data-driven mixer session.</summary>
    [DisallowMultipleComponent]
    public sealed class MixerStationBridge : MonoBehaviour
    {
        private const float OutputOccupancyRadius = 0.25f;

        [SerializeField] private RecipeDatabaseSO recipeDatabase;
        [SerializeField] private XRSocketInteractor socketA;
        [SerializeField] private XRSocketInteractor socketB;
        [SerializeField] private XRBaseInteractable brewButton;
        [SerializeField] private GameObject resultCubePrefab;
        [SerializeField] private Transform resultSpawnPoint;
        [SerializeField, Min(0f)] private float fillDuration = 2f;
        [SerializeField, Min(0f)] private float holdDuration = 3f;
        [SerializeField, Min(0f)] private float drainDuration = 1.5f;
        [SerializeField] private LiquidFillController slotALiquidFillController;
        [SerializeField] private LiquidFillController slotBLiquidFillController;
        [SerializeField] private bool allowOverwriteExistingOutput;
        [SerializeField] private bool consumeHerbsOnComplete;

        private MixerSession session;
        private HerbItem herbInSlotA;
        private HerbItem herbInSlotB;
        private GameObject currentOutput;
        private XRGrabInteractable lockedGrabA;
        private XRGrabInteractable lockedGrabB;
        private readonly List<XRBaseInteractor> lockedHandInteractors = new List<XRBaseInteractor>();
        private readonly List<int> originalHandInteractionMasks = new List<int>();
        private bool isSubscribedToSession;
        private bool suppressSocketEvents;
        private bool isCompletingDrain;
        private bool areHandInteractorsLocked;
        private UnityEvent starterKitPressEvent;

        public event Action PreviewChanged;

        public MixerState State => session != null ? session.CurrentState : MixerState.Idle;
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

            if (brewButton != null)
            {
                starterKitPressEvent = GetStarterKitPressEvent(brewButton);
                if (starterKitPressEvent != null)
                    starterKitPressEvent.AddListener(OnBrewPressed);
                else
                    brewButton.selectEntered.AddListener(OnBrewButtonSelected);
            }

            SubscribeToSession();
            ReadSocketContents();
            UpdateSessionFromSlots();
        }

        private void Update()
        {
            if (session != null && session.IsBusy)
            {
                ReconcileBusySlots();
                if (session == null || !session.IsBusy)
                {
                    RefreshOutputOccupancy();
                    return;
                }

                session.Tick(Time.deltaTime);
                return;
            }

            RefreshOutputOccupancy();
        }

        private void OnDisable()
        {
            // A disabled bridge cannot keep ticking. Cancel the in-flight cycle and restore
            // presentation and interactable state before dropping event subscriptions.
            StopBrewingSoundIfAvailable();
            if (session != null)
                session.Reset();

            UnlockSlottedHerbs();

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

            if (brewButton != null && starterKitPressEvent == null)
                brewButton.selectEntered.RemoveListener(OnBrewButtonSelected);
            if (starterKitPressEvent != null)
            {
                starterKitPressEvent.RemoveListener(OnBrewPressed);
                starterKitPressEvent = null;
            }

            UnsubscribeFromSession();
        }

        private void OnValidate()
        {
            fillDuration = ClampDuration(fillDuration);
            holdDuration = ClampDuration(holdDuration);
            drainDuration = ClampDuration(drainDuration);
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
                session = new MixerSession(new RecipeResolver(recipeDatabase.Recipes));
            }
            catch (Exception exception)
            {
                Debug.LogError($"Could not initialize the mixer recipe resolver: {exception.Message}", this);
            }
        }

        private void SubscribeToSession()
        {
            if (session == null || isSubscribedToSession)
                return;

            session.OnStateChanged += OnSessionStateChanged;
            session.OnLiquidFillChanged += OnLiquidFillChanged;
            session.OnDrainCompleted += OnDrainCompleted;
            session.OnBrewAborted += OnBrewAborted;
            isSubscribedToSession = true;
        }

        private void UnsubscribeFromSession()
        {
            if (session == null || !isSubscribedToSession)
                return;

            session.OnStateChanged -= OnSessionStateChanged;
            session.OnLiquidFillChanged -= OnLiquidFillChanged;
            session.OnDrainCompleted -= OnDrainCompleted;
            session.OnBrewAborted -= OnBrewAborted;
            isSubscribedToSession = false;
        }

        private void OnSocketASelectEntered(SelectEnterEventArgs args)
        {
            if (suppressSocketEvents || session == null || session.IsBusy)
                return;

            herbInSlotA = GetHerb(args);
            UpdateSessionFromSlots();
        }

        private void OnSocketASelectExited(SelectExitEventArgs args)
        {
            if (suppressSocketEvents || session == null || isCompletingDrain)
                return;

            HerbItem exitedHerb = GetHerb(args);
            if (session.IsBusy)
            {
                if (exitedHerb == null || herbInSlotA == exitedHerb)
                    ClearBusySlotA();
                return;
            }

            if (herbInSlotA == exitedHerb)
            {
                herbInSlotA = null;
                UpdateSessionFromSlots();
            }
        }

        private void OnSocketBSelectEntered(SelectEnterEventArgs args)
        {
            if (suppressSocketEvents || session == null || session.IsBusy)
                return;

            herbInSlotB = GetHerb(args);
            UpdateSessionFromSlots();
        }

        private void OnSocketBSelectExited(SelectExitEventArgs args)
        {
            if (suppressSocketEvents || session == null || isCompletingDrain)
                return;

            HerbItem exitedHerb = GetHerb(args);
            if (session.IsBusy)
            {
                if (exitedHerb == null || herbInSlotB == exitedHerb)
                    ClearBusySlotB();
                return;
            }

            if (herbInSlotB == exitedHerb)
            {
                herbInSlotB = null;
                UpdateSessionFromSlots();
            }
        }

        private void OnBrewButtonSelected(SelectEnterEventArgs args)
        {
            OnBrewPressed();
        }

        private void OnBrewPressed()
        {
            TryBeginBrew();
        }

        private static UnityEvent GetStarterKitPressEvent(XRBaseInteractable interactable)
        {
            // Resolve the optional push button's public UnityEvent adapter at bind time so this runtime assembly does
            // not need a dependency on that optional project assembly.
            PropertyInfo pressProperty = interactable.GetType().GetProperty(
                "OnPress", BindingFlags.Instance | BindingFlags.Public);
            return pressProperty != null && typeof(UnityEvent).IsAssignableFrom(pressProperty.PropertyType)
                ? pressProperty.GetValue(interactable) as UnityEvent
                : null;
        }

        /// <summary>Public callback for a Unity UI Button or other greybox test control.</summary>
        public void TryStartBrew()
        {
            TryBeginBrew();
        }

        [ContextMenu("Test Start Brew")]
        private void TestStartBrew()
        {
            TryBeginBrew();
        }

        private bool TryBeginBrew()
        {
            if (session == null || session.CurrentState != MixerState.Previewing ||
                !session.HasValidRecipe || session.IsBusy)
                return false;

            GameObject recipeOutputPrefab = session.CurrentRecipe != null
                ? session.CurrentRecipe.OutputPrefab
                : null;
            if ((recipeOutputPrefab == null && resultCubePrefab == null) || resultSpawnPoint == null)
            {
                Debug.LogError(
                    "MixerStationBridge requires a recipe output prefab or fallback result cube prefab, and a result spawn point.",
                    this);
                return false;
            }

            bool outputStillAtSpawnPoint = currentOutput != null &&
                (currentOutput.transform.position - resultSpawnPoint.position).sqrMagnitude <=
                OutputOccupancyRadius * OutputOccupancyRadius;

            if (outputStillAtSpawnPoint && !allowOverwriteExistingOutput)
            {
                Debug.LogWarning("Collect the existing remedy output before brewing another batch.", this);
                return false;
            }

            if (currentOutput != null && allowOverwriteExistingOutput)
            {
                Destroy(currentOutput);
                currentOutput = null;
            }
            else if (!outputStillAtSpawnPoint)
            {
                // A moved output has been collected from the station; leave the held cube intact.
                currentOutput = null;
            }

            var timing = new MixerTimingConfig(fillDuration, holdDuration, drainDuration);
            if (!session.StartBrew(timing))
                return false;

            // Start audio only after the session has accepted the brew. Re-check IsBusy
            // because synchronous session listeners can cancel the cycle during StartBrew.
            if (session.IsBusy)
            {
                SoundManager soundManager = SoundManager.Instance;
                if (soundManager != null)
                {
                    float brewDuration = timing.FillDuration + timing.HoldDuration + timing.DrainDuration;
                    soundManager.StartBrewingSound(brewDuration);
                }
            }

            PreviewChanged?.Invoke();
            return true;
        }

        private void OnSessionStateChanged(MixerState state)
        {
            if (state == MixerState.Filling || state == MixerState.Holding || state == MixerState.Draining)
                LockSlottedHerbs();
            else if (state == MixerState.Idle || state == MixerState.OneLoaded ||
                     state == MixerState.Previewing || state == MixerState.Completed)
                UnlockSlottedHerbs();

            PreviewChanged?.Invoke();
        }

        private void OnLiquidFillChanged(float normalizedFill, Color liquidColor)
        {
            Color herbAColor = herbInSlotA != null && herbInSlotA.HerbData != null
                ? herbInSlotA.HerbData.TintColor
                : liquidColor;
            Color herbBColor = herbInSlotB != null && herbInSlotB.HerbData != null
                ? herbInSlotB.HerbData.TintColor
                : liquidColor;

            if (slotALiquidFillController != null)
                slotALiquidFillController.SetFill(normalizedFill, herbAColor);
            if (slotBLiquidFillController != null)
                slotBLiquidFillController.SetFill(normalizedFill, herbBColor);
        }

        private void OnDrainCompleted(RemedyPayload payload)
        {
            StopBrewingSoundIfAvailable();
            isCompletingDrain = true;
            try
            {
                // Core publishes completion only after its drain fill has reached zero.
                // Keep spawning exclusively on this event; entering Draining is too early.
                SpawnOutput(payload);

                if (consumeHerbsOnComplete)
                {
                    HerbItem consumedA = herbInSlotA;
                    HerbItem consumedB = herbInSlotB;
                    herbInSlotA = null;
                    herbInSlotB = null;
                    UnlockSlottedHerbs();

                    suppressSocketEvents = true;
                    if (consumedA != null)
                        consumedA.gameObject.SetActive(false);
                    if (consumedB != null && consumedB != consumedA)
                        consumedB.gameObject.SetActive(false);
                    suppressSocketEvents = false;

                    session.Reset();
                }
                else
                {
                    UnlockSlottedHerbs();
                    session.ReevaluateSlots();
                }
            }
            finally
            {
                suppressSocketEvents = false;
                isCompletingDrain = false;
            }

            PreviewChanged?.Invoke();
        }

        private void OnBrewAborted(MixerAbortReason reason)
        {
            StopBrewingSoundIfAvailable();
            UnlockSlottedHerbs();

            Color colorA = herbInSlotA != null && herbInSlotA.HerbData != null
                ? herbInSlotA.HerbData.TintColor
                : Color.black;
            Color colorB = herbInSlotB != null && herbInSlotB.HerbData != null
                ? herbInSlotB.HerbData.TintColor
                : Color.black;
            if (slotALiquidFillController != null)
                slotALiquidFillController.SetFill(0f, colorA);
            if (slotBLiquidFillController != null)
                slotBLiquidFillController.SetFill(0f, colorB);

            // An abort is not a successful completion: deliberately do not spawn here.
            PreviewChanged?.Invoke();
        }

        private static void StopBrewingSoundIfAvailable()
        {
            // UnityEngine.Object's overloaded null check also handles a destroyed manager.
            SoundManager soundManager = SoundManager.Instance;
            if (soundManager != null)
                soundManager.StopBrewingSound();
        }

        private void SpawnOutput(RemedyPayload payload)
        {
            GameObject prefabToSpawn = payload.Recipe != null && payload.Recipe.OutputPrefab != null
                ? payload.Recipe.OutputPrefab
                : resultCubePrefab;
            if (prefabToSpawn == null || resultSpawnPoint == null)
            {
                Debug.LogError(
                    "Cannot spawn remedy output: the recipe and fallback prefabs are unassigned, or the spawn point is missing.",
                    this);
                return;
            }

            Vector3 spawnPosition = resultSpawnPoint.position;
            Quaternion spawnRotation = resultSpawnPoint.rotation;

            GameObject output = Instantiate(prefabToSpawn, spawnPosition, spawnRotation);
            output.name = payload.Recipe != null ? $"Remedy_{payload.Recipe.RemedyName}" : "Remedy_Output";

            OutputRemedyCube outputComponent = output.GetComponent<OutputRemedyCube>();
            if (outputComponent == null)
                outputComponent = output.GetComponentInChildren<OutputRemedyCube>(true);
            if (outputComponent == null)
                outputComponent = output.AddComponent<OutputRemedyCube>();
            outputComponent.Initialize(payload);

            currentOutput = output;
            string remedyName = payload.Recipe != null ? payload.Recipe.RemedyName : "Unknown remedy";
            Debug.Log($"[Mixer] Drain complete: {remedyName} | Potency: {(int)Math.Round(payload.PotencyPercent, MidpointRounding.AwayFromZero)}%", this);
        }

        private void RefreshOutputOccupancy()
        {
            if (currentOutput == null)
                return;

            bool outputStillAtSpawnPoint = resultSpawnPoint != null &&
                (currentOutput.transform.position - resultSpawnPoint.position).sqrMagnitude <=
                OutputOccupancyRadius * OutputOccupancyRadius;
            if (outputStillAtSpawnPoint)
                return;

            currentOutput = null;
        }

        private void LockSlottedHerbs()
        {
            LockHerb(herbInSlotA, ref lockedGrabA);
            LockHerb(herbInSlotB, ref lockedGrabB);
            LockHandInteractorsForHerbLayer();
        }

        private void LockHerb(HerbItem herb, ref XRGrabInteractable lockedGrab)
        {
            if (herb == null)
                return;

            XRGrabInteractable grab = herb.GetComponent<XRGrabInteractable>();
            if (grab == null || grab == lockedGrab)
                return;

            lockedGrab = null;

            lockedGrab = grab;

            // Keep the socket's existing selection so the herb remains docked. Release any
            // non-socket selector already holding it; direct/ray masks are then filtered below.
            List<IXRSelectInteractor> selectors = grab.interactorsSelecting;
            XRInteractionManager manager = grab.interactionManager;
            if (manager == null)
                return;

            for (int i = selectors.Count - 1; i >= 0; i--)
            {
                IXRSelectInteractor selector = selectors[i];
                if (selector != null && !(selector is XRSocketInteractor))
                    manager.SelectExit(selector, grab);
            }
        }

        private void LockHandInteractorsForHerbLayer()
        {
            if (areHandInteractorsLocked)
                return;

            int herbLayerMask = InteractionLayerMask.GetMask("Herb");
            if (herbLayerMask == 0)
                return;

            XRDirectInteractor[] directInteractors = FindObjectsByType<XRDirectInteractor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < directInteractors.Length; i++)
                ExcludeHerbLayer(directInteractors[i], herbLayerMask);

            XRRayInteractor[] rayInteractors = FindObjectsByType<XRRayInteractor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < rayInteractors.Length; i++)
                ExcludeHerbLayer(rayInteractors[i], herbLayerMask);

            areHandInteractorsLocked = true;
        }

        private void ExcludeHerbLayer(XRBaseInteractor interactor, int herbLayerMask)
        {
            if (interactor == null)
                return;

            int originalMask = interactor.interactionLayers;
            lockedHandInteractors.Add(interactor);
            originalHandInteractionMasks.Add(originalMask);
            interactor.interactionLayers = originalMask & ~herbLayerMask;
        }

        private void UnlockSlottedHerbs()
        {
            lockedGrabA = null;
            lockedGrabB = null;

            for (int i = lockedHandInteractors.Count - 1; i >= 0; i--)
            {
                XRBaseInteractor interactor = lockedHandInteractors[i];
                if (interactor != null)
                    interactor.interactionLayers = originalHandInteractionMasks[i];
            }

            lockedHandInteractors.Clear();
            originalHandInteractionMasks.Clear();
            areHandInteractorsLocked = false;
        }

        private void ClearBusySlotA()
        {
            herbInSlotA = null;
            session.TrySetSlotA(null);
            PreviewChanged?.Invoke();
        }

        private void ClearBusySlotB()
        {
            herbInSlotB = null;
            session.TrySetSlotB(null);
            PreviewChanged?.Invoke();
        }

        private void ReconcileBusySlots()
        {
            // An unassigned socket is not evidence that its cached slot was emptied. This also
            // permits a lightweight test rig to exercise the session without XR socket objects.
            HerbItem actualA = socketA != null ? GetHerbInSocket(socketA) : herbInSlotA;
            HerbItem actualB = socketB != null ? GetHerbInSocket(socketB) : herbInSlotB;

            if (!IsUsableSocketHerb(actualA))
                actualA = null;
            if (!IsUsableSocketHerb(actualB))
                actualB = null;

            if (!ReferenceEquals(actualA, herbInSlotA))
            {
                herbInSlotA = actualA;
                session.TrySetSlotA(null);
            }

            if (session.IsBusy && !ReferenceEquals(actualB, herbInSlotB))
            {
                herbInSlotB = actualB;
                session.TrySetSlotB(null);
            }

            // A first slot change aborts synchronously. Reconcile both current socket values
            // after that transition so the next preview reflects the physical station.
            if (!session.IsBusy)
            {
                herbInSlotA = actualA;
                herbInSlotB = actualB;
                UpdateSessionFromSlots();
            }
        }

        private void ReadSocketContents()
        {
            herbInSlotA = GetHerbInSocket(socketA);
            herbInSlotB = GetHerbInSocket(socketB);
        }

        private static HerbItem GetHerbInSocket(XRSocketInteractor socket)
        {
            if (socket == null)
                return null;

            List<IXRSelectInteractable> selected = socket.interactablesSelected;
            for (int i = 0; i < selected.Count; i++)
            {
                Component interactableComponent = selected[i] as Component;
                if (interactableComponent == null)
                    continue;

                HerbItem herb = interactableComponent.GetComponentInParent<HerbItem>();
                if (herb != null)
                    return herb;
            }

            return null;
        }

        private static bool IsUsableSocketHerb(HerbItem herb)
        {
            if (herb == null || !herb.isActiveAndEnabled || herb.HerbData == null)
                return false;

            XRGrabInteractable grab = herb.GetComponent<XRGrabInteractable>();
            return grab != null && grab.isActiveAndEnabled;
        }

        private void UpdateSessionFromSlots()
        {
            if (session == null)
                return;

            session.TrySetSlotA(herbInSlotA != null ? herbInSlotA.HerbData : null);
            session.TrySetSlotB(herbInSlotB != null ? herbInSlotB.HerbData : null);
            PreviewChanged?.Invoke();

            if (herbInSlotA == null || herbInSlotB == null)
                return;

            string resultName = HasValidRecipe ? CurrentRecipe.RemedyName : "No Reaction / Unstable Mixture";
            int potency = HasValidRecipe
                ? (int)Math.Round(CurrentPotency, MidpointRounding.AwayFromZero)
                : 0;
            Debug.Log($"[Mixer] {resultName} | Valid: {HasValidRecipe} | Potency: {potency}%", this);
        }

        private static HerbItem GetHerb(SelectEnterEventArgs args)
        {
            Component interactable = args.interactableObject as Component;
            return interactable != null
                ? interactable.GetComponentInParent<HerbItem>()
                : null;
        }

        private static HerbItem GetHerb(SelectExitEventArgs args)
        {
            Component interactable = args.interactableObject as Component;
            return interactable != null
                ? interactable.GetComponentInParent<HerbItem>()
                : null;
        }

        private static float ClampDuration(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Max(0f, value);
        }
    }
}
