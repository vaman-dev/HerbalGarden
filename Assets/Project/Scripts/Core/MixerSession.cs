using System;

namespace HerbalGarden.Mixing
{
    public enum MixerState
    {
        Idle,
        OneLoaded,
        Previewing,
        Filling,
        Holding,
        Draining,
        Completed
    }

    public enum MixerAbortReason
    {
        None,
        IngredientRemoved,
        ManualCancel
    }

    /// <summary>Immutable result of resolving the herbs currently in the mixer slots.</summary>
    public readonly struct MixerPreview
    {
        public readonly bool isValidRecipe;
        public readonly RemedyRecipeSO recipe;
        public readonly float potency;

        public MixerPreview(bool isValidRecipe, RemedyRecipeSO recipe, float potency)
        {
            this.isValidRecipe = isValidRecipe;
            this.recipe = recipe;
            this.potency = potency;
        }
    }

    /// <summary>Pure runtime state and deterministic timed progression for one mixer station.</summary>
    public sealed class MixerSession
    {
        private readonly RecipeResolver recipeResolver;
        private MixerTimingConfig timing;
        private RemedyPayload activePayload;
        private float phaseElapsed;
        private float currentFill;
        private bool hasActivePayload;

        public HerbDataSO HerbA { get; private set; }
        public HerbDataSO HerbB { get; private set; }
        public MixerPreview LastPreview { get; private set; }
        public RemedyRecipeSO CurrentRecipe => LastPreview.recipe;
        public float CurrentPotency => LastPreview.potency;
        public bool HasValidRecipe => LastPreview.isValidRecipe;
        public MixerState CurrentState { get; private set; }
        public MixerState State => CurrentState;
        public bool IsBusy => CurrentState == MixerState.Filling ||
                              CurrentState == MixerState.Holding ||
                              CurrentState == MixerState.Draining;
        public float CurrentFill => currentFill;

        public event Action<MixerState> OnStateChanged;
        public event Action OnPreviewCleared;
        public event Action<float, UnityEngine.Color> OnLiquidFillChanged;
        public event Action<RemedyPayload> OnDrainCompleted;
        public event Action<MixerAbortReason> OnBrewAborted;

        public MixerSession(RecipeResolver recipeResolver)
        {
            this.recipeResolver = recipeResolver;
            CurrentState = MixerState.Idle;
        }

        public bool TrySetSlotA(HerbDataSO herb)
        {
            if (IsBusy)
            {
                if (herb != null)
                    return false;

                HerbA = null;
                AbortBrew(MixerAbortReason.IngredientRemoved);
                return true;
            }

            if (HerbA == herb)
                return true;

            HerbA = herb;
            Reevaluate();
            return true;
        }

        public bool TrySetSlotB(HerbDataSO herb)
        {
            if (IsBusy)
            {
                if (herb != null)
                    return false;

                HerbB = null;
                AbortBrew(MixerAbortReason.IngredientRemoved);
                return true;
            }

            if (HerbB == herb)
                return true;

            HerbB = herb;
            Reevaluate();
            return true;
        }

        // Kept as simple adapters for existing scene bridges.
        public void SetSlotA(HerbDataSO herb) => TrySetSlotA(herb);
        public void SetSlotB(HerbDataSO herb) => TrySetSlotB(herb);

        /// <summary>Re-resolves the preserved slots after completion; busy cycles cannot be interrupted by a preview refresh.</summary>
        public bool ReevaluateSlots()
        {
            if (IsBusy)
                return false;

            Reevaluate();
            return true;
        }

        public bool StartBrew(MixerTimingConfig timingConfig)
        {
            if (CurrentState != MixerState.Previewing || !LastPreview.isValidRecipe ||
                LastPreview.recipe == null || IsBusy)
                return false;

            timing = timingConfig;
            activePayload = new RemedyPayload(LastPreview.recipe, LastPreview.potency,
                LastPreview.recipe.LiquidColor);
            hasActivePayload = true;
            phaseElapsed = 0f;
            currentFill = 0f;

            SetState(MixerState.Filling);
            OnLiquidFillChanged?.Invoke(0f, activePayload.liquidColor);
            return true;
        }

        /// <summary>Advances the active phase. Non-finite and non-positive delta times are ignored.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsBusy || !IsFinite(deltaTime) || deltaTime <= 0f)
                return;

            float remaining = deltaTime;
            while (IsBusy)
            {
                float duration = GetPhaseDuration();
                if (duration <= 0f)
                {
                    phaseElapsed = 0f;
                    if (!AdvancePhase())
                        return;

                    continue;
                }

                if (remaining <= 0f)
                    return;

                float phaseRemaining = duration - phaseElapsed;
                float step = remaining < phaseRemaining ? remaining : phaseRemaining;
                phaseElapsed += step;
                remaining -= step;

                if (CurrentState == MixerState.Filling)
                    SetFill(phaseElapsed / duration);
                else if (CurrentState == MixerState.Draining)
                    SetFill(1f - phaseElapsed / duration);

                if (phaseElapsed >= duration)
                {
                    phaseElapsed = 0f;
                    if (!AdvancePhase())
                        return;

                    continue;
                }

                return;
            }
        }

        /// <summary>Aborts the active brew without publishing completion or leaving a timer active.</summary>
        public bool AbortBrew(MixerAbortReason reason)
        {
            if (!IsBusy || reason == MixerAbortReason.None)
                return false;

            UnityEngine.Color resetColor = hasActivePayload
                ? activePayload.liquidColor
                : UnityEngine.Color.black;
            phaseElapsed = 0f;
            timing = default;
            hasActivePayload = false;
            activePayload = default;
            currentFill = 0f;

            // Always publish reset on abort, including aborts before the first positive fill tick.
            OnLiquidFillChanged?.Invoke(0f, resetColor);
            Reevaluate();
            OnBrewAborted?.Invoke(reason);
            return true;
        }

        /// <summary>Clears slot contents and all transient cycle state.</summary>
        public void Reset()
        {
            UnityEngine.Color resetColor = hasActivePayload
                ? activePayload.liquidColor
                : UnityEngine.Color.black;
            bool wasBusy = IsBusy;
            HerbA = null;
            HerbB = null;
            ClearPreview();
            phaseElapsed = 0f;
            hasActivePayload = false;
            activePayload = default;
            timing = default;

            if (currentFill != 0f || wasBusy)
            {
                currentFill = 0f;
                OnLiquidFillChanged?.Invoke(0f, resetColor);
            }

            SetState(MixerState.Idle);
        }

        private float GetPhaseDuration()
        {
            switch (CurrentState)
            {
                case MixerState.Filling: return timing.FillDuration;
                case MixerState.Holding: return timing.HoldDuration;
                case MixerState.Draining: return timing.DrainDuration;
                default: return 0f;
            }
        }

        private bool AdvancePhase()
        {
            switch (CurrentState)
            {
                case MixerState.Filling:
                    SetFill(1f);
                    SetState(MixerState.Holding);
                    return true;

                case MixerState.Holding:
                    SetState(MixerState.Draining);
                    return true;

                case MixerState.Draining:
                    SetFill(0f);
                    SetState(MixerState.Completed);
                    if (hasActivePayload)
                    {
                        RemedyPayload completedPayload = activePayload;
                        hasActivePayload = false;
                        activePayload = default;
                        timing = default;
                        OnDrainCompleted?.Invoke(completedPayload);
                    }
                    return false;

                default:
                    return false;
            }
        }

        private void SetFill(float normalizedFill)
        {
            if (normalizedFill < 0f) normalizedFill = 0f;
            else if (normalizedFill > 1f) normalizedFill = 1f;

            if (currentFill == normalizedFill)
                return;

            currentFill = normalizedFill;
            if (hasActivePayload)
                OnLiquidFillChanged?.Invoke(currentFill, activePayload.liquidColor);
        }

        private void Reevaluate()
        {
            if (HerbA == null && HerbB == null)
            {
                ClearPreview();
                SetState(MixerState.Idle);
                return;
            }

            if (HerbA == null || HerbB == null)
            {
                ClearPreview();
                SetState(MixerState.OneLoaded);
                return;
            }

            LastPreview = recipeResolver != null
                ? recipeResolver.Evaluate(HerbA, HerbB)
                : default;
            SetState(MixerState.Previewing);
        }

        private void ClearPreview()
        {
            bool hadPreview = CurrentState == MixerState.Previewing ||
                              LastPreview.isValidRecipe || LastPreview.recipe != null;
            LastPreview = default;
            if (hadPreview)
                OnPreviewCleared?.Invoke();
        }

        private void SetState(MixerState nextState)
        {
            if (CurrentState == nextState)
                return;

            CurrentState = nextState;
            OnStateChanged?.Invoke(nextState);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
