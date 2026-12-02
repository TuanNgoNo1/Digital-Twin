using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PDTwin.Guidance
{
    public sealed partial class TutorialManager
    {
        public enum WiringStage { Inactive, Introduction, SelectA, SelectB, Connected, PracticeIntroduction, PracticeStarted }
        public WiringStage DemoStage { get; private set; }
        public event Action PracticeStarted;
        static bool sessionOnboardingFinished;
        static bool sessionSkipped;
        static bool sessionOnboardingSeen;
        public static bool HasSeenOnboarding => sessionOnboardingSeen || sessionOnboardingFinished || sessionSkipped;
        Transform tutorialRig;
        GameObject demoRoot;
        Renderer socketA;
        Renderer socketB;
        XRSimpleInteractable selectA;
        XRSimpleInteractable selectB;
        LineRenderer demoWire;
        Material demoMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetGuidanceSession()
        {
            sessionOnboardingFinished = false;
            sessionSkipped = false;
            sessionOnboardingSeen = false;
        }

        public void ReplayOnboarding()
        {
            ResetGuidanceSession();
            Skipped = false;
            completed.Clear();
            WiringDemoReady = false;
        }

        public void RestoreSessionPreferences() => Skipped = sessionSkipped;

        // Navigation on returning to StartScene, not a replay of the tutorial.
        public void ShowPracticeReturn(Camera eye)
        {
            RestoreSessionPreferences();
            tutorialEye = eye;
            CenterIntroduction();
            introduction = Resources.Load<GuidanceContent>("Guidance/Navigation/Return");
            next = StartPractice;
            actionLabel = "Tiếp tục thực hành";
            allowHover = false;
            Refresh();
        }

        void BeginWiringDemo()
        {
            WiringDemoReady = true;
            WiringDemoRequested?.Invoke();
            if (practiceTarget != null) practiceTarget.gameObject.SetActive(false);
            var content = Resources.Load<GuidanceContent>("Guidance/WiringDemo/Introduction");
            if (content == null) { Debug.LogError("[Guidance] Missing wiring demo content."); Skip(); return; }
            var modelPrefab = Resources.Load<GameObject>("Guidance/WiringDemoModel");
            if (modelPrefab == null) { Debug.LogError("[Guidance] Missing model demo prefab."); Skip(); return; }
            demoRoot = Instantiate(modelPrefab);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(demoRoot, gameObject.scene);
            CenterIntroduction(0.48f);
            demoRoot.transform.SetPositionAndRotation(tutorialEye.transform.position + popup.transform.rotation * new Vector3(0, -0.3f, 1.6f), popup.transform.rotation);
            demoMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            demoMaterial.SetColor("_BaseColor", new Color(1f, 0.72f, 0.15f));
            socketA = CreateDemoSocket("A", -0.16f, out selectA);
            socketB = CreateDemoSocket("B", 0.16f, out selectB);            selectA.selectEntered.AddListener(SelectDemoA);
            selectB.selectEntered.AddListener(SelectDemoB);
            DemoStage = WiringStage.Introduction;
            Introduce(content, () => ShowWiringStage(WiringStage.SelectA), "Tiếp tục");
        }

        Renderer CreateDemoSocket(string label, float x, out XRSimpleInteractable interactable)
        {
            var go = demoRoot.transform.Find("Socket" + label).gameObject;
            // Register with XRI only after its explicit trigger colliders are configured.
            // Adding to colliders after OnEnable does not update the manager's collider map.
            go.SetActive(false);
            interactable = go.AddComponent<XRSimpleInteractable>();
            interactable.interactionManager = tutorialRig.GetComponent<XRInteractionManager>();
            interactable.colliders.Clear();
            interactable.colliders.AddRange(go.GetComponentsInChildren<Collider>());
            go.SetActive(true);
            var marker = new GameObject("Focus " + label);
            marker.transform.SetParent(demoRoot.transform, false);
            marker.transform.position = go.transform.position - demoRoot.transform.forward * 0.008f;
            var ring = marker.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = 40;
            ring.widthMultiplier = 0.002f;
            ring.sharedMaterial = demoMaterial;
            float scale = Mathf.Abs(demoRoot.transform.lossyScale.x);
            for (int i = 0; i < 40; i++)
            {
                float angle = i * Mathf.PI * 2 / 40;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (0.012f / scale));
            }
            var socket = (Renderer)ring;
            var textObject = new GameObject("Label " + label);
            textObject.transform.SetParent(demoRoot.transform, false);
            textObject.transform.position = go.transform.position + demoRoot.transform.up * 0.035f - demoRoot.transform.forward * 0.015f;
            var text = textObject.AddComponent<TMPro.TextMeshPro>();
            text.font = popup.body.font;
            text.text = label == "A" ? "A · 5VDC" : "B · +V0";
            text.fontSize = 0.18f / scale;
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(0.2f / scale, 0.04f / scale);            return socket;
        }

        void HighlightDemoSocket(Renderer socket, bool active)
        {
            if (socket == null) return;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", active ? new Color(1f, 0.72f, 0.15f) : new Color(0f, 0.32f, 0.88f));
            socket.SetPropertyBlock(block);
        }
        void SelectDemoA(SelectEnterEventArgs args) => SelectDemoSocket(true, args);
        void SelectDemoB(SelectEnterEventArgs args) => SelectDemoSocket(false, args);
        void SelectDemoSocket(bool isA, SelectEnterEventArgs args)
        {
            if (Time.frameCount <= transitionFrame || !handSources.ContainsKey(args.interactorObject)) return;
            if (DemoStage != WiringStage.SelectA && DemoStage != WiringStage.SelectB) return;
            if (isA != (DemoStage == WiringStage.SelectA))
            {
                popup.body.text = Resources.Load<GuidanceContent>("Guidance/WiringDemo/Retry").body;
                return;
            }
            if (DemoStage == WiringStage.SelectA) ShowWiringStage(WiringStage.SelectB);
            else
            {
                var wire = new GameObject("Demo connected wire");
                wire.transform.SetParent(demoRoot.transform, false);
                demoWire = wire.AddComponent<LineRenderer>();
                demoWire.useWorldSpace = false;
                demoWire.sharedMaterial = demoMaterial;
                demoWire.widthMultiplier = 0.009f;
                demoWire.positionCount = 25;
                for (int i = 0; i < 25; i++)
                {
                    float t = i / 24f;
                    var start = demoRoot.transform.InverseTransformPoint(selectA.transform.position);
                    var end = demoRoot.transform.InverseTransformPoint(selectB.transform.position);
                    demoWire.SetPosition(i, Vector3.Lerp(start, end, t) + new Vector3(0, -0.04f * 4 * t * (1 - t), -0.008f));
                }
                ShowWiringStage(WiringStage.Connected);
            }
        }

        void ShowWiringStage(WiringStage stage)
        {
            if (introduction != null) completed.Add(introduction.id);
            DemoStage = stage;
            transitionFrame = Time.frameCount;
            HighlightDemoSocket(socketA, stage == WiringStage.SelectA);
            HighlightDemoSocket(socketB, stage == WiringStage.SelectB);
            bool waiting = stage == WiringStage.SelectA || stage == WiringStage.SelectB;
            Introduce(Resources.Load<GuidanceContent>("Guidance/WiringDemo/" + stage),
                stage == WiringStage.Connected ? ShowPracticeIntroduction : (Action)null, waiting ? null : "Tiếp tục");
        }
        void ShowPracticeIntroduction()
        {
            CleanupWiringDemo();
            DemoStage = WiringStage.PracticeIntroduction;
            CenterIntroduction();
            Introduce(Resources.Load<GuidanceContent>("Guidance/WiringDemo/PracticeIntroduction"), StartPractice, "Bắt đầu thực hành");
        }
        void StartPractice()
        {
            sessionOnboardingFinished = true;
            DemoStage = WiringStage.PracticeStarted;
            EndControllerTutorial(false);
            Stage = ControllerStage.Completed;
            PracticeStarted?.Invoke();
        }
        void CleanupWiringDemo()
        {
            if (selectA != null) selectA.selectEntered.RemoveListener(SelectDemoA);
            if (selectB != null) selectB.selectEntered.RemoveListener(SelectDemoB);
            if (demoRoot != null) { demoRoot.SetActive(false); ReleaseTutorialObject(demoRoot); }
            if (demoMaterial != null) ReleaseTutorialObject(demoMaterial);
            demoRoot = null; socketA = null; socketB = null; selectA = null; selectB = null; demoWire = null;
        }
    }
}
