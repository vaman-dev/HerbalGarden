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
    public sealed class SoundInteractionTests
    {
        private readonly List<GameObject> gameObjects = new List<GameObject>();
        private readonly List<AudioClip> clips = new List<AudioClip>();
        private XRInteractionManager interactionManager;
        private XRDirectInteractor handInteractor;
        private XRSocketInteractor socketInteractor;
        private SoundManager soundManager;
        private AudioSource sfxSource;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Keep test objects out of DontDestroyOnLoad so teardown is deterministic.
            GameObject soundObject = CreateObject("Sound Manager Test Fixture");
            soundObject.SetActive(false);
            soundManager = soundObject.AddComponent<SoundManager>();
            SetField(soundManager, "persistAcrossScenes", false);
            SetField(soundManager, "playBgOnStart", false);
            SetField(soundManager, "sfxPitchJitter", 0f);
            soundObject.SetActive(true);
            sfxSource = GetField<AudioSource>(soundManager, "sfxAudioSource");

            GameObject managerObject = CreateObject("Sound Test Interaction Manager");
            interactionManager = managerObject.AddComponent<XRInteractionManager>();
            handInteractor = CreateDirectInteractor("Sound Test Hand");
            socketInteractor = CreateSocketInteractor("Sound Test Socket");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = gameObjects.Count - 1; i >= 0; i--)
            {
                if (gameObjects[i] != null)
                    Object.Destroy(gameObjects[i]);
            }
            gameObjects.Clear();

            for (int i = clips.Count - 1; i >= 0; i--)
            {
                if (clips[i] != null)
                    Object.Destroy(clips[i]);
            }
            clips.Clear();

            yield return null;
            Assert.That(SoundManager.Instance, Is.Null,
                "Destroying the owning SoundManager must clear the static instance.");
        }

        [UnityTest]
        public IEnumerator SingletonKeepsFirstInstanceDestroysDuplicateAndClearsOnOwnerDestroy()
        {
            Assert.That(SoundManager.Instance, Is.SameAs(soundManager));

            GameObject duplicateObject = CreateObject("Duplicate Sound Manager");
            duplicateObject.SetActive(false);
            duplicateObject.AddComponent<SoundManager>();
            duplicateObject.SetActive(true);

            Assert.That(SoundManager.Instance, Is.SameAs(soundManager),
                "A later manager must not replace the active singleton.");
            yield return null;
            Assert.That(duplicateObject == null, Is.True,
                "The duplicate manager GameObject should be destroyed by its Awake guard.");

            Object.Destroy(soundManager.gameObject);
            yield return null;
            Assert.That(SoundManager.Instance, Is.Null,
                "The owning manager must clear Instance in OnDestroy.");
        }

        [UnityTest]
        public IEnumerator BackgroundChannelUsesLoopAndSoothingPitchDefaults()
        {
            AudioClip background = CreateClip("Background Test Clip");
            SetField(soundManager, "bgMusicClip", background);
            SetField(soundManager, "playBgOnStart", true);
            soundManager.PlayBackgroundMusic();
            yield return null;

            AudioSource bgSource = GetField<AudioSource>(soundManager, "bgAudioSource");
            Assert.That(bgSource, Is.Not.Null);
            Assert.That(bgSource.loop, Is.True);
            Assert.That(bgSource.pitch, Is.EqualTo(0.88f).Within(0.001f));
            Assert.That(bgSource.spatialBlend, Is.Zero,
                "Background ambience should use the shared 2D channel.");
            Assert.That(bgSource.clip, Is.SameAs(background));
            Assert.That(bgSource.isPlaying, Is.True,
                "The configured background clip should start when PlayBackgroundMusic is called.");
        }

        [UnityTest]
        public IEnumerator PickupUsesHerbOrRemedyPitchAndSocketSelectionIsIgnored()
        {
            CreateClip("Silent Pickup Test Clip");
            SetField(soundManager, "herbGrabClip", clips[0]);
            SetField(soundManager, "remedyGrabClip", clips[0]);
            SetField(soundManager, "herbGrabBasePitch", 0.74f);
            SetField(soundManager, "remedyGrabBasePitch", 1.26f);

            XRGrabInteractable herb = CreateGrabbable("Sound Test Herb", true);
            sfxSource.pitch = 1.11f;
            interactionManager.SelectEnterUnconditionally(handInteractor, herb);
            Assert.That(sfxSource.pitch, Is.EqualTo(0.74f).Within(0.001f),
                "HerbItem presence should select the herb pickup sound.");
            interactionManager.SelectExit((IXRSelectInteractor)handInteractor, (IXRSelectInteractable)herb);

            XRGrabInteractable remedy = CreateGrabbable("Sound Test Remedy", false);
            interactionManager.SelectEnterUnconditionally(handInteractor, remedy);
            Assert.That(sfxSource.pitch, Is.EqualTo(1.26f).Within(0.001f),
                "OutputRemedyCube presence should select the remedy pickup sound.");
            interactionManager.SelectExit((IXRSelectInteractor)handInteractor, (IXRSelectInteractable)remedy);

            sfxSource.pitch = 1.11f;
            interactionManager.SelectEnterUnconditionally(socketInteractor, herb);
            Assert.That(sfxSource.pitch, Is.EqualTo(1.11f).Within(0.001f),
                "Socket selection must not start a hand-grab one-shot or alter its channel pitch.");
            interactionManager.SelectExit((IXRSelectInteractor)socketInteractor, (IXRSelectInteractable)herb);
            yield return null;
        }

        private XRGrabInteractable CreateGrabbable(string objectName, bool isHerb)
        {
            GameObject item = CreateObject(objectName);
            item.SetActive(false);
            item.AddComponent<BoxCollider>();
            XRGrabInteractable grab = item.AddComponent<XRGrabInteractable>();
            grab.interactionManager = interactionManager;
            if (isHerb)
                item.AddComponent<HerbItem>();
            else
                item.AddComponent<OutputRemedyCube>();
            item.AddComponent<GrabSoundTrigger>();
            item.SetActive(true);
            return grab;
        }

        private XRDirectInteractor CreateDirectInteractor(string objectName)
        {
            GameObject interactorObject = CreateObject(objectName);
            SphereCollider collider = interactorObject.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            XRDirectInteractor interactor = interactorObject.AddComponent<XRDirectInteractor>();
            interactor.interactionManager = interactionManager;
            return interactor;
        }

        private XRSocketInteractor CreateSocketInteractor(string objectName)
        {
            GameObject interactorObject = CreateObject(objectName);
            SphereCollider collider = interactorObject.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            XRSocketInteractor interactor = interactorObject.AddComponent<XRSocketInteractor>();
            interactor.interactionManager = interactionManager;
            return interactor;
        }

        private GameObject CreateObject(string objectName)
        {
            GameObject created = new GameObject(objectName);
            gameObjects.Add(created);
            return created;
        }

        private AudioClip CreateClip(string clipName)
        {
            AudioClip clip = AudioClip.Create(clipName, 256, 1, 44100, false);
            clips.Add(clip);
            return clip;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find serialized field '{fieldName}'.");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find serialized field '{fieldName}'.");
            return (T)field.GetValue(target);
        }
    }
}
