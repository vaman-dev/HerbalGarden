using UnityEngine;

namespace HerbalGarden.Mixing
{
    /// <summary>Coordinates the anatomy pointer and effect canvas for remedies and patient conditions.</summary>
    [DisallowMultipleComponent]
    public sealed class RemedyAnatomyDisplayRouter : MonoBehaviour
    {
        [SerializeField] private OrganPointerLineRenderer pointerLine;
        [SerializeField] private OrganEffectCanvasController effectCanvas;
        [SerializeField] private OrganEffectCatalogSO fallbackCatalog;

        /// <summary>Presents the profile authored directly on the remedy recipe.</summary>
        public void PresentRemedyEffect(RemedyPayload payload, string fallbackOrganId = null)
        {
            RemedyRecipeSO recipe = payload.Recipe;
            OrganEffectInfoSO info = recipe != null ? recipe.OrganEffectInfo : null;
            if (info == null)
            {
                // Keep the pointer aligned with the bridge's actual treatment target, but never
                // show unrelated recipe-specific copy when this recipe has no effect profile.
                if (pointerLine != null && !pointerLine.PointAtOrgan(fallbackOrganId))
                    pointerLine.HidePointer();
                if (effectCanvas != null)
                    effectCanvas.HideCanvas();
                return;
            }

            PresentEffect(info);
        }

        /// <summary>Presents a condition profile only when its organ maps to one unambiguous entry.</summary>
        public void PresentConditionOrgan(string organId)
        {
            if (pointerLine == null || !pointerLine.PointAtOrgan(organId))
            {
                ClearPresentation();
                return;
            }

            // A recipe catalog may contain several distinct effects for one organ. Without a
            // selected remedy, choosing the first would present arbitrary recipe-specific text.
            if (fallbackCatalog == null || !fallbackCatalog.TryGetUniqueByTargetOrganId(organId, out OrganEffectInfoSO info) || info == null)
            {
                if (effectCanvas != null)
                    effectCanvas.HideCanvas();
                return;
            }

            PresentEffect(info);
        }

        /// <summary>Presents an explicit case profile, avoiding recipe-profile selection by organ name.</summary>
        public bool PresentConditionEffect(ConditionDataSO condition)
        {
            if (condition == null)
            {
                ClearPresentation();
                return false;
            }

            string organId = condition.TargetOrganAnchorId;
            if (pointerLine == null || !pointerLine.PointAtOrgan(organId))
            {
                ClearPresentation();
                return false;
            }

            OrganEffectInfoSO info = condition.OrganEffectInfo;
            if (info == null || !string.Equals(info.TargetOrganId?.Trim(), organId?.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                if (effectCanvas != null)
                    effectCanvas.HideCanvas();
                return false;
            }

            if (effectCanvas != null)
                return effectCanvas.ShowEffect(info);

            return true;
        }

        /// <summary>Hides both anatomy presentation components.</summary>
        public void ClearPresentation()
        {
            if (pointerLine != null)
                pointerLine.HidePointer();

            if (effectCanvas != null)
                effectCanvas.HideCanvas();
        }

        private void PresentEffect(OrganEffectInfoSO info)
        {
            if (info == null)
            {
                ClearPresentation();
                return;
            }

            string targetOrganId = info.TargetOrganId;
            if (pointerLine != null && !pointerLine.PointAtOrgan(targetOrganId))
            {
                if (effectCanvas != null)
                    effectCanvas.HideCanvas();
                return;
            }

            if (effectCanvas != null)
                effectCanvas.ShowEffect(info);
        }
    }
}
