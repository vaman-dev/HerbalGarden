namespace HerbalGarden.Mixing
{
    public enum MixerState
    {
        Idle,
        OneHerbLoaded,
        NoReaction,
        ReadyToBrew,
        Brewing,
        ReadyToTransfer
    }

    /// <summary>Pure runtime state for the two mixer slots and the current recipe result.</summary>
    public sealed class MixerSession
    {
        private readonly RecipeResolver recipeResolver;

        public HerbDataSO HerbA { get; private set; }
        public HerbDataSO HerbB { get; private set; }
        public RemedyRecipeSO CurrentRecipe { get; private set; }
        public float CurrentPotency { get; private set; }
        public bool HasValidRecipe { get; private set; }
        public MixerState State { get; private set; }

        public MixerSession(RecipeResolver recipeResolver)
        {
            this.recipeResolver = recipeResolver;
            State = MixerState.Idle;
        }

        public void SetSlotA(HerbDataSO herb)
        {
            HerbA = herb;
            Reevaluate();
        }

        public void SetSlotB(HerbDataSO herb)
        {
            HerbB = herb;
            Reevaluate();
        }

        public bool BeginBrew()
        {
            if (State != MixerState.ReadyToBrew || !HasValidRecipe)
                return false;

            State = MixerState.Brewing;
            return true;
        }

        public bool CompleteBrew()
        {
            if (State != MixerState.Brewing)
                return false;

            State = MixerState.ReadyToTransfer;
            return true;
        }

        public void Reset()
        {
            HerbA = null;
            HerbB = null;
            CurrentRecipe = null;
            CurrentPotency = 0f;
            HasValidRecipe = false;
            State = MixerState.Idle;
        }

        private void Reevaluate()
        {
            CurrentRecipe = null;
            CurrentPotency = 0f;
            HasValidRecipe = false;

            if (HerbA == null && HerbB == null)
            {
                State = MixerState.Idle;
                return;
            }

            if (HerbA == null || HerbB == null)
            {
                State = MixerState.OneHerbLoaded;
                return;
            }

            RemedyRecipeSO recipe = null;
            float potency = 0f;
            HasValidRecipe = recipeResolver != null &&
                recipeResolver.TryResolve(HerbA, HerbB, out recipe, out potency);
            if (HasValidRecipe)
            {
                CurrentRecipe = recipe;
                CurrentPotency = potency;
                State = MixerState.ReadyToBrew;
            }
            else
            {
                State = MixerState.NoReaction;
            }
        }
    }
}
