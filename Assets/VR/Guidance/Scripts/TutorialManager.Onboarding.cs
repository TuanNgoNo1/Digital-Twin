using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PDTwin.Guidance
{
    public sealed partial class TutorialManager
    {
        public enum ControllerStage { Inactive, Welcome, Environment, ControllerIntroduction, Aim, Trigger, SecondController, Completed, Skipped }
        public ControllerStage Stage { get; private set; }
        public event Action WiringDemoRequested;
        public bool WiringDemoReady { get; private set; }
        readonly Dictionary<Behaviour, bool> suspended = new();
        readonly Dictionary<IXRInteractor, int> handSources = new();
        readonly Dictionary<ControllerStage, GuidanceContent> onboardingContent = new();
        XRSimpleInteractable practiceTarget;
        Material targetMaterial;
        int firstHand;
        int transitionFrame = -1;
        Vector3 previousPopupPosition;
        Quaternion previousPopupRotation;
        bool tutorialRunning;
        Camera tutorialEye;

        void CenterIntroduction(float height = 0f)
        {
            if (tutorialEye == null) return;
            popup.PlaceTooltip(null);
            displayed = null;
            var facing = Quaternion.LookRotation(tutorialEye.transform.forward, Vector3.up);
            popup.transform.SetPositionAndRotation(tutorialEye.transform.position + facing * new Vector3(0, height, 1.6f), facing);
        }

        public void BeginControllerTutorial(Transform rig, Camera eye)
        {
            Skipped = sessionSkipped;
            if (sessionOnboardingFinished || sessionOnboardingSeen) return;
            if (Skipped || tutorialRunning || WiringDemoReady || popup == null || eye == null) return;
            foreach (ControllerStage stage in new[] { ControllerStage.Welcome, ControllerStage.Environment, ControllerStage.ControllerIntroduction, ControllerStage.Aim, ControllerStage.Trigger, ControllerStage.SecondController, ControllerStage.Completed })
            {
                var content = Resources.Load<GuidanceContent>("Guidance/Onboarding/" + stage);
                if (content == null) { Debug.LogError("[Guidance] Missing onboarding content: " + stage); return; }
                onboardingContent[stage] = content;
            }
            foreach (var ray in rig.GetComponentsInChildren<XRRayInteractor>(true))
            {
                string map = ray.selectInput.inputActionReferencePerformed?.action?.actionMap?.name;
                if (map == "XRI Left Interaction") handSources[ray] = 1;
                if (map == "XRI Right Interaction") handSources[ray] = 2;
            }
            if (!handSources.ContainsValue(1) || !handSources.ContainsValue(2))
            {
                Debug.LogError("[Guidance] Cannot resolve both controller input sources.");
                return;
            }
            tutorialRunning = true;
            sessionOnboardingSeen = true;
            tutorialRig = rig;
            tutorialEye = eye;
            previousPopupPosition = popup.transform.position;
            previousPopupRotation = popup.transform.rotation;
            var facing = Quaternion.Euler(0, eye.transform.eulerAngles.y, 0);
            popup.transform.SetPositionAndRotation(eye.transform.position + facing * new Vector3(-0.42f, -0.05f, 1.3f), facing);
            var target = new GameObject("Controller tutorial target");
            target.SetActive(false);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(target, gameObject.scene);
            target.transform.position = eye.transform.position + facing * new Vector3(0.43f, 0, 1.3f);
            target.transform.rotation = facing;
            target.AddComponent<SphereCollider>().radius = 0.17f;
            var ring = target.AddComponent<LineRenderer>();
            ring.useWorldSpace = false; ring.loop = true; ring.positionCount = 64; ring.widthMultiplier = 0.018f;
            targetMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            targetMaterial.SetColor("_BaseColor", new Color(0.1f, 1f, 0.7f));
            ring.sharedMaterial = targetMaterial;
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI * 2 / 64;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.15f);
            }
            practiceTarget = target.AddComponent<XRSimpleInteractable>();
            practiceTarget.interactionManager = rig.GetComponent<XRInteractionManager>();
            practiceTarget.hoverEntered.AddListener(OnPracticeHover);
            practiceTarget.selectEntered.AddListener(OnPracticeSelect);
            SuspendPractice();
            ShowControllerStage(ControllerStage.Welcome);
        }

        void SuspendPractice()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var interactable in root.GetComponentsInChildren<XRBaseInteractable>(true))
                    if (interactable != practiceTarget && (demoRoot == null || !interactable.transform.IsChildOf(demoRoot.transform))) Suspend(interactable);
                foreach (var raycaster in root.GetComponentsInChildren<BaseRaycaster>(true))
                    if (!raycaster.transform.IsChildOf(popup.transform)) Suspend(raycaster);
            }
        }
        void Suspend(Behaviour item)
        {
            if (!suspended.ContainsKey(item)) suspended.Add(item, item.enabled);
            item.enabled = false;
        }
        void LateUpdate()
        {
            if (tutorialRunning) SuspendPractice();
        }
        void ShowControllerStage(ControllerStage stage)
        {
            Stage = stage;
            transitionFrame = Time.frameCount;
            bool exercise = stage == ControllerStage.Aim || stage == ControllerStage.Trigger || stage == ControllerStage.SecondController;
            if (!exercise) CenterIntroduction();
            else if (stage == ControllerStage.Aim)
            {
                CenterIntroduction(0.25f);
                practiceTarget.transform.SetPositionAndRotation(tutorialEye.transform.position + popup.transform.rotation * new Vector3(0, -0.25f, 1.6f), popup.transform.rotation);
            }
            practiceTarget.gameObject.SetActive(exercise);
            string label = stage == ControllerStage.Welcome ? "Bắt đầu hướng dẫn" : exercise ? null : "Tiếp tục";
            Introduce(onboardingContent[stage], AdvanceControllerTutorial, label);
        }
        void AdvanceControllerTutorial()
        {
            switch (Stage)
            {
                case ControllerStage.Welcome: ShowControllerStage(ControllerStage.Environment); break;
                case ControllerStage.Environment: ShowControllerStage(ControllerStage.ControllerIntroduction); break;
                case ControllerStage.ControllerIntroduction: ShowControllerStage(ControllerStage.Aim); break;
                case ControllerStage.Completed: BeginWiringDemo(); break;
            }
        }
        void OnPracticeHover(HoverEnterEventArgs args)
        {
            if (Stage != ControllerStage.Aim || !handSources.ContainsKey(args.interactorObject)) return;
            CompleteExercise(ControllerStage.Trigger);
        }
        void OnPracticeSelect(SelectEnterEventArgs args)
        {
            if (Time.frameCount <= transitionFrame || !handSources.TryGetValue(args.interactorObject, out int hand)) return;
            if (Stage == ControllerStage.Trigger)
            {
                firstHand = hand;
                CompleteExercise(ControllerStage.SecondController);
            }
            else if (Stage == ControllerStage.SecondController && hand != firstHand)
                CompleteExercise(ControllerStage.Completed);
        }
        void CompleteExercise(ControllerStage nextStage)
        {
            if (introduction != null) completed.Add(introduction.id);
            ShowControllerStage(nextStage);
        }
        void EndControllerTutorial(bool finished)
        {
            if (!tutorialRunning) return;
            CleanupWiringDemo();
            tutorialRunning = false;
            Stage = finished ? ControllerStage.Completed : ControllerStage.Skipped;
            foreach (var entry in suspended) if (entry.Key != null) entry.Key.enabled = entry.Value;
            suspended.Clear();
            handSources.Clear();
            if (practiceTarget != null)
            {
                practiceTarget.gameObject.SetActive(false);
                ReleaseTutorialObject(practiceTarget.gameObject);
            }
            if (targetMaterial != null) ReleaseTutorialObject(targetMaterial);
            if (popup != null) popup.transform.SetPositionAndRotation(previousPopupPosition, previousPopupRotation);
            if (finished) { WiringDemoReady = true; WiringDemoRequested?.Invoke(); }
        }
        static void ReleaseTutorialObject(UnityEngine.Object value)
        {
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }
    }
}
