// CreatureDefinition.cs
using UnityEngine;

[CreateAssetMenu(menuName = "Dungeon/CreatureDefinition")]
public class CreatureDefinition : ScriptableObject
{
    [Header("Basic Info")]
    public string creatureName;
    public CreatureType creatureType;
    public GameObject prefab;

    [Header("Attraction Requirements")]
    public CreatureRequirement requirements;

    [Header("Spawn Settings")]
    public float spawnChance = 0.1f;
    public float checkInterval = 5f;
    public int maxInstances = 10;

    [Header("Portal Settings")]
    public bool canSpawnFromPortal = true;
    public float portalSpawnWeight = 1f;
}