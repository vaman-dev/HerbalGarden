using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HerbalGarden.Mixing
{
    public enum GrabSoundTarget
    {
        AutoDetect = 0,
        Herb = 1,
        Remedy = 2
    }

    /// <summary>Plays the matching pickup sound when a grabbable is selected by a non-socket interactor.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class GrabSoundTrigger : MonoBehaviour
    {
        [SerializeField] private XRGrabInteractable grabInteractable;
        [SerializeField] private GrabSoundTarget soundTarget = GrabSoundTarget.AutoDetect;
        [SerializeField] private bool ignoreSocketSnaps = true;

        private GrabSoundTarget resolvedTarget;

        private void Reset()
        {
            grabInteractable = GetComponent<XRGrabInteractable>();
            ResolveTargetType();
        }

        private void Awake()
        {
            if (grabInteractable == null)
                grabInteractable = GetComponent<XRGrabInteractable>();

            ResolveTargetType();
        }

        private void OnEnable()
        {
            if (grabInteractable != null)
                grabInteractable.selectEntered.AddListener(HandleSelectEntered);
        }

        private void OnDisable()
        {
            if (grabInteractable != null)
                grabInteractable.selectEntered.RemoveListener(HandleSelectEntered);
        }

        private void HandleSelectEntered(SelectEnterEventArgs args)
        {
            if (ignoreSocketSnaps && args.interactorObject is XRSocketInteractor)
                return;

            SoundManager manager = SoundManager.Instance;
            if (manager == null)
                return;

            if (resolvedTarget == GrabSoundTarget.Remedy)
                manager.PlayRemedyGrabSound();
            else
                manager.PlayHerbGrabSound();
        }

        private void ResolveTargetType()
        {
            if (soundTarget != GrabSoundTarget.AutoDetect)
            {
                resolvedTarget = soundTarget;
                return;
            }

            if (GetComponent<HerbItem>() != null)
                resolvedTarget = GrabSoundTarget.Herb;
            else if (GetComponent<OutputRemedyCube>() != null)
                resolvedTarget = GrabSoundTarget.Remedy;
            else
                resolvedTarget = GrabSoundTarget.Herb;
        }
    }
}
