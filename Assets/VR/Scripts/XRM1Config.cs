using UnityEngine;
public sealed class XRM1Config : ScriptableObject
{
 public GameObject rigPrefab;
 [Min(0f)] public float viewingDistanceBack = 0.3f;
}
