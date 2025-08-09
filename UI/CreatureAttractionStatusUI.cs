// CreatureAttractionStatusUI.cs (CLEAN VERSION)
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public class CreatureAttractionStatusUI : MonoBehaviour
{
    [Header("Status Display")]
    public Transform statusContainer;
    public GameObject statusEntryPrefab;

    [Header("Summary")]
    public TextMeshProUGUI totalCreaturesText;
    public TextMeshProUGUI availableSpawnsText;

    [Header("Debug Controls")]
    public Button refreshButton;
    public Button forceCheckButton;
    public Toggle autoRefreshToggle;

    private bool autoRefresh = true;

    void Start()
    {
        SetupButtons();

        if (autoRefreshToggle != null)
        {
            autoRefreshToggle.isOn = autoRefresh;
            autoRefreshToggle.onValueChanged.AddListener(SetAutoRefresh);
        }

        InvokeRepeating(nameof(UpdateStatus), 1f, 5f);
    }

    void SetupButtons()
    {
        if (refreshButton != null)
            refreshButton.onClick.AddListener(UpdateStatus);

        if (forceCheckButton != null)
            forceCheckButton.onClick.AddListener(ForceCreatureCheck);
    }

    void SetAutoRefresh(bool value)
    {
        autoRefresh = value;
    }

    void UpdateStatus()
    {
        if (!autoRefresh) return;
        if (CreatureAttractionManager.Instance == null) return;

        ClearStatusEntries();
        UpdateCreatureStatus();
        UpdateSummary();
    }

    void ClearStatusEntries()
    {
        if (statusContainer == null) return;

        foreach (Transform child in statusContainer)
        {
            Destroy(child.gameObject);
        }
    }

    void UpdateCreatureStatus()
    {
        if (statusEntryPrefab == null || statusContainer == null) return;

        var attractionManager = CreatureAttractionManager.Instance;

        foreach (var creatureDef in attractionManager.allCreatures)
        {
            bool canSpawn = attractionManager.CheckRequirements(creatureDef.requirements);
            int currentCount = attractionManager.GetCreatureCount(creatureDef.creatureType);

            CreateStatusEntry(creatureDef.creatureName, canSpawn, currentCount, creatureDef.maxInstances, creatureDef.requirements);
        }
    }

    void CreateStatusEntry(string creatureName, bool canSpawn, int current, int max, CreatureRequirement requirements)
    {
        GameObject entry = Instantiate(statusEntryPrefab, statusContainer);

        var nameText = entry.transform.Find("CreatureName")?.GetComponent<TextMeshProUGUI>();
        var statusText = entry.transform.Find("Status")?.GetComponent<TextMeshProUGUI>();
        var countText = entry.transform.Find("Count")?.GetComponent<TextMeshProUGUI>();
        var requirementsText = entry.transform.Find("Requirements")?.GetComponent<TextMeshProUGUI>();

        if (nameText != null) nameText.text = creatureName;

        if (statusText != null)
        {
            statusText.text = canSpawn ? "✓ Ready" : "✗ Not Ready";
            statusText.color = canSpawn ? Color.green : Color.red;
        }

        if (countText != null)
        {
            countText.text = $"{current}/{max}";
            if (current >= max)
                countText.color = Color.yellow;
        }

        if (requirementsText != null)
        {
            requirementsText.text = GetRequirementsText(requirements);
            requirementsText.fontSize = 12f;
        }
    }

    string GetRequirementsText(CreatureRequirement requirements)
    {
        var reqText = "";

        if (requirements.requiresPortal)
        {
            reqText += $"Portal (≥{requirements.minControlledPortals}) ";
        }

        foreach (var roomReq in requirements.roomRequirements)
        {
            string roomName = roomReq.roomType.ToString().Replace("Room_", "");
            if (roomReq.isExactSize)
            {
                reqText += $"{roomName} ({roomReq.exactDimensions.x}x{roomReq.exactDimensions.y}) ";
            }
            else
            {
                reqText += $"{roomName} (≥{roomReq.minSize}) ";
            }
        }

        if (requirements.spawnMethod != SpawnMethod.Portal)
        {
            reqText += $"[{requirements.spawnMethod}] ";
        }

        return reqText.Trim();
    }

    void UpdateSummary()
    {
        if (CreatureAttractionManager.Instance == null) return;

        var attractionManager = CreatureAttractionManager.Instance;
        int totalCreatures = 0;
        int readyToSpawn = 0;

        foreach (var creatureDef in attractionManager.allCreatures)
        {
            int currentCount = attractionManager.GetCreatureCount(creatureDef.creatureType);
            totalCreatures += currentCount;

            bool canSpawn = attractionManager.CheckRequirements(creatureDef.requirements);
            if (canSpawn && currentCount < creatureDef.maxInstances)
            {
                readyToSpawn++;
            }
        }

        if (totalCreaturesText != null)
            totalCreaturesText.text = $"Total Creatures: {totalCreatures}";

        if (availableSpawnsText != null)
            availableSpawnsText.text = $"Ready to Spawn: {readyToSpawn}";
    }

    void ForceCreatureCheck()
    {
        if (CreatureAttractionManager.Instance != null)
        {
            CreatureAttractionManager.Instance.TriggerCreatureAttractionCheck();
            Debug.Log("[CreatureStatusUI] Manual creature check triggered");

            // Update display immediately
            UpdateStatus();
        }
    }

    [ContextMenu("Debug All Creatures")]
    public void DebugAllCreatures()
    {
        if (CreatureAttractionManager.Instance == null)
        {
            Debug.LogWarning("CreatureAttractionManager not found!");
            return;
        }

        Debug.Log("=== CREATURE STATUS DEBUG ===");

        var attractionManager = CreatureAttractionManager.Instance;
        foreach (var creatureDef in attractionManager.allCreatures)
        {
            bool canSpawn = attractionManager.CheckRequirements(creatureDef.requirements);
            int currentCount = attractionManager.GetCreatureCount(creatureDef.creatureType);

            Debug.Log($"{creatureDef.creatureName}: " +
                     $"CanSpawn={canSpawn}, " +
                     $"Count={currentCount}/{creatureDef.maxInstances}, " +
                     $"SpawnChance={creatureDef.spawnChance:P1}");
        }

        Debug.Log("============================");
    }

    // Public method for external UI integration
    public void SetCreatureSpawnChance(CreatureType creatureType, float newChance)
    {
        if (CreatureAttractionManager.Instance == null) return;

        var creatureDef = CreatureAttractionManager.Instance.allCreatures
            .FirstOrDefault(c => c.creatureType == creatureType);

        if (creatureDef != null)
        {
            creatureDef.spawnChance = Mathf.Clamp01(newChance);
            Debug.Log($"Set {creatureType} spawn chance to {newChance:P1}");
        }
    }

    // Show detailed requirements for a specific creature
    public void ShowCreatureDetails(CreatureType creatureType)
    {
        if (CreatureAttractionManager.Instance == null) return;

        var creatureDef = CreatureAttractionManager.Instance.allCreatures
            .FirstOrDefault(c => c.creatureType == creatureType);

        if (creatureDef != null)
        {
            Debug.Log($"=== {creatureDef.creatureName.ToUpper()} DETAILS ===");
            Debug.Log($"Spawn Method: {creatureDef.requirements.spawnMethod}");
            Debug.Log($"Portal Required: {creatureDef.requirements.requiresPortal}");
            Debug.Log($"Min Portals: {creatureDef.requirements.minControlledPortals}");

            foreach (var roomReq in creatureDef.requirements.roomRequirements)
            {
                Debug.Log($"Room: {roomReq.roomType}, Min Size: {roomReq.minSize}");
            }

            Debug.Log($"Current Count: {CreatureAttractionManager.Instance.GetCreatureCount(creatureType)}/{creatureDef.maxInstances}");
            Debug.Log($"Can Spawn: {CreatureAttractionManager.Instance.CheckRequirements(creatureDef.requirements)}");
        }
    }
}