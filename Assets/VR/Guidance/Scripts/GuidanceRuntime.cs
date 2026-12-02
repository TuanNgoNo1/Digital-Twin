using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PDTwin.Guidance
{
    public sealed class GuidanceRuntime : MonoBehaviour
    {
        readonly List<Component> additions = new();
        TutorialManager manager;
        GameObject instance;
        Graphic guideGraphic;
        bool originalRaycastTarget;
        readonly Dictionary<Renderer, bool> hiddenRenderers = new();
        readonly Dictionary<Canvas, bool> hiddenCanvases = new();
        bool loadingPractice;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Sy_scene" && scene.name != "StartScene") return;
            if (scene.name == "StartScene")
            {
                bool vr = Application.platform == RuntimePlatform.Android || System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-vr") || PlayerPrefs.GetInt("DigitalTwin.M1.EnableVR", 0) == 1;
                if (!vr && FindFirstObjectByType<StartScreenController>() == null)
                {
                    var legacy = Resources.Load<GameObject>("Guidance/LegacyStartScreen");
                    if (legacy != null) SceneManager.MoveGameObjectToScene(Instantiate(legacy), scene);
                }
                var host = new GameObject("VR Guidance");
                SceneManager.MoveGameObjectToScene(host, scene);
                host.AddComponent<GuidanceRuntime>();
                return;
            }
            MonoBehaviour owner = scene.name == "StartScene"
                ? FindFirstObjectByType<StartScreenController>() : FindFirstObjectByType<CircuitManager>();
            if (owner != null && owner.GetComponent<GuidanceRuntime>() == null)
                owner.gameObject.AddComponent<GuidanceRuntime>();
        }
        IEnumerator Start()
        {
            VRPracticeLayout layout;
            do
            {
                yield return null;
                layout = FindFirstObjectByType<VRPracticeLayout>();
                var session = FindFirstObjectByType<XRM1Session>();
                if (layout == null && session != null && session.InitializationFinished)
                {
                    if (gameObject.scene.name == "StartScene" && FindFirstObjectByType<StartScreenController>() == null)
                    {
                        var legacy = Resources.Load<GameObject>("Guidance/LegacyStartScreen");
                        if (legacy != null) SceneManager.MoveGameObjectToScene(Instantiate(legacy), gameObject.scene);
                    }
                    yield break;
                }
            } while (layout == null);
            yield return null;
            var prefab = Resources.Load<GuidancePopup>("Guidance/GuidancePopup");
            if (prefab == null) { Debug.LogError("[Guidance] Missing popup prefab."); yield break; }
            instance = Instantiate(prefab.gameObject);
            SceneManager.MoveGameObjectToScene(instance, gameObject.scene);
            instance.SetActive(false);
            manager = gameObject.AddComponent<TutorialManager>();
            additions.Add(manager);
            manager.popup = instance.GetComponent<GuidancePopup>();
            var eye = layout.GetComponentInChildren<Camera>();
            instance.GetComponent<Canvas>().worldCamera = eye;
            // Reserve a scene-fixed area below the central model, away from HMI at +35 degrees.
            instance.transform.rotation = Quaternion.Euler(0, eye.transform.eulerAngles.y, 0);
            instance.transform.position = eye.transform.position + instance.transform.rotation * new Vector3(0, -0.62f, 1.15f);
            instance.transform.localScale = Vector3.one * 0.0012f;
            if (gameObject.scene.name == "StartScene")
            {
                foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (renderer.gameObject.scene != gameObject.scene || renderer.transform.IsChildOf(layout.transform) || renderer.transform.IsChildOf(instance.transform)) continue;
                    hiddenRenderers[renderer] = renderer.enabled;
                    renderer.enabled = false;
                }
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (canvas.gameObject.scene != gameObject.scene || canvas.transform.IsChildOf(instance.transform)) continue;
                    hiddenCanvases[canvas] = canvas.enabled;
                    canvas.enabled = false;
                }
                manager.PracticeStarted += LoadPractice;
                manager.GuidanceSkipped += LoadPractice;
                if (TutorialManager.HasSeenOnboarding) manager.ShowPracticeReturn(eye);
                else manager.BeginControllerTutorial(layout.transform, eye);
                yield break;
            }
            manager.RestoreSessionPreferences();
            var wiringBindings = gameObject.AddComponent<WiringHoverBindings>();
            wiringBindings.manager = manager;
            additions.Add(wiringBindings);
            var hmiBindings = gameObject.AddComponent<HmiHoverBindings>();
            hmiBindings.manager = manager;
            additions.Add(hmiBindings);
            foreach (var adapter in FindObjectsByType<VRComponentAdapter>(FindObjectsSortMode.None))
                if (adapter.Index == 0) Attach(adapter.gameObject, "PLC");
            foreach (var text in FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (text.gameObject.scene == gameObject.scene && text.name == "WireGuide")
                {
                    guideGraphic = text.transform.parent.GetComponent<Graphic>();
                    if (guideGraphic != null)
                    {
                        originalRaycastTarget = guideGraphic.raycastTarget;
                        guideGraphic.raycastTarget = true;
                    }
                    Attach(text.transform.parent.gameObject, "WiringBoard");
                    break;
                }
            foreach (var item in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (item.gameObject.scene != gameObject.scene) continue;
                if (item.name != "StepResultPopup_Canvas" && item.name != "SubmitConfirmation") continue;
                var blocker = item.gameObject.AddComponent<GuidancePriorityBlocker>();
                blocker.manager = manager;
                additions.Add(blocker);
                manager.SetBlocked(blocker, item.gameObject.activeInHierarchy);
            }
        }
        void LoadPractice()
        {
            if (loadingPractice) return;
            loadingPractice = true;
            StartScreenController.ContinuePracticeFromGuide = true;
            SceneManager.LoadScene("Sy_scene");
        }
        void Attach(GameObject target, string content)
        {
            var hover = target.AddComponent<GuidanceHoverTarget>();
            hover.manager = manager;
            hover.content = Resources.Load<GuidanceContent>("Guidance/" + content);
            additions.Add(hover);
        }
        void OnDestroy()
        {
            if (manager != null)
            {
                manager.PracticeStarted -= LoadPractice;
                manager.GuidanceSkipped -= LoadPractice;
            }
            foreach (var entry in hiddenRenderers) if (entry.Key != null) entry.Key.enabled = entry.Value;
            foreach (var entry in hiddenCanvases) if (entry.Key != null) entry.Key.enabled = entry.Value;
            if (guideGraphic != null) guideGraphic.raycastTarget = originalRaycastTarget;
            foreach (var addition in additions) if (addition != null) Destroy(addition);
            if (instance != null) Destroy(instance);
        }
    }
}
