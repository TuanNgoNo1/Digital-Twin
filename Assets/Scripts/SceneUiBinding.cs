using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Reconnects existing scene objects while the existing setup code binds UI events.</summary>
public static class SceneUiBinding
{
    static readonly Dictionary<string, int> ordinals = new Dictionary<string, int>();
    static Dictionary<string, GameObject> objects;
    static int boundSceneHandle = int.MinValue;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        ordinals.Clear();
        objects = null;
        boundSceneHandle = int.MinValue;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }
    static void OnSceneUnloaded(Scene scene)
    {
        if (scene.handle != boundSceneHandle) return;
        ordinals.Clear();
        objects = null;
        boundSceneHandle = int.MinValue;
    }
    public static GameObject Create(string name, params Type[] types)
    {
        // A new scene instance must bind from ordinal zero, including a return
        // to the same scene during the current Play session.
        var scene = SceneManager.GetActiveScene();
        if (boundSceneHandle != scene.handle)
        {
            ordinals.Clear();
            objects = null;
            boundSceneHandle = scene.handle;
        }
        var caller = new StackFrame(1).GetMethod();
        string prefix = caller.DeclaringType.FullName + "." + caller.Name + ":" + name;
        ordinals.TryGetValue(prefix, out int ordinal);
        ordinals[prefix] = ordinal + 1;
        string key = prefix + ":" + ordinal;
        if (objects == null)
        {
            objects = new Dictionary<string, GameObject>();
            foreach (var marker in UnityEngine.Object.FindObjectsByType<SceneUiObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (marker.gameObject.scene == scene && !string.IsNullOrEmpty(marker.bindingKey))
                    objects[marker.bindingKey] = marker.gameObject;
        }
        if (objects.TryGetValue(key, out var existing) && existing != null) return existing;
        var created = new GameObject(name, types);
        if (created.transform is RectTransform) created.AddComponent<SceneUiObject>().bindingKey = key;
        return created;
    }
    public static T EnsureUiComponent<T>(this GameObject target) where T : Component
    {
        var component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }
}
