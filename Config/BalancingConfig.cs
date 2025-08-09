using UnityEngine;

[CreateAssetMenu(fileName = "BalancingConfig", menuName = "Config/Balancing")]
public class BalancingConfig : ScriptableObject
{
    public static BalancingConfig Instance { get; private set; }

    private void OnEnable()
    {
        Instance = this;
    }

    [Header("Worker Settings")]
    public float digDuration = 1f;
    public float conquerDuration = 1f;
    public int carryCapacity = 10;
    public float combatCooldown = 1f;

    [Header("Idle / Sleep Settings")]
    public float idleDuration = 3f;
    public float sleepDuration = 5f;
}
