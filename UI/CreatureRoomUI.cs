// CreatureRoomUI.cs - UI für die neuen Raum-Typen
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CreatureRoomUI : MonoBehaviour
{
    [Header("UI References")]
    public Button libraryButton;
    public Button hatcheryButton;
    public Button workshopButton;
    public Button prisonButton;
    public Button tortureChamberButton;
    public Button templeButton;
    public Button graveyardButton;
    public Button barracksButton;

    [Header("Room Info Panel")]
    public GameObject roomInfoPanel;
    public TextMeshProUGUI roomNameText;
    public TextMeshProUGUI roomDescriptionText;
    public TextMeshProUGUI creatureInfoText;
    public Button closeInfoButton;

    [Header("Tooltip System")]
    public GameObject tooltipPanel;
    public TextMeshProUGUI tooltipText;

    private RoomPlacer roomPlacer;

    void Start()
    {
        roomPlacer = FindObjectOfType<RoomPlacer>();
        SetupButtonEvents();

        if (roomInfoPanel != null)
            roomInfoPanel.SetActive(false);
        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    void SetupButtonEvents()
    {
        // Room Placement Buttons
        if (libraryButton != null)
        {
            libraryButton.onClick.AddListener(() => roomPlacer.StartPlacement_Library());
            SetupTooltip(libraryButton, "Library", "Attracts Warlock\nRequired: ≥9 tiles");
        }

        if (hatcheryButton != null)
        {
            hatcheryButton.onClick.AddListener(() => roomPlacer.StartPlacement_Hatchery());
            SetupTooltip(hatcheryButton, "Hatchery", "Attracts Spider (≥9) & Bile Demon (≥25)\nBreeding ground for creatures");
        }

        if (workshopButton != null)
        {
            workshopButton.onClick.AddListener(() => roomPlacer.StartPlacement_Workshop());
            SetupTooltip(workshopButton, "Workshop", "Attracts Troll\nRequired: ≥9 tiles\nCrafting and manufacturing");
        }

        if (prisonButton != null)
        {
            prisonButton.onClick.AddListener(() => roomPlacer.StartPlacement_Prison());
            SetupTooltip(prisonButton, "Prison", "Spawns Skeleton when prisoners starve\nHold captured enemies");
        }

        if (tortureChamberButton != null)
        {
            tortureChamberButton.onClick.AddListener(() => roomPlacer.StartPlacement_TortureChamber());
            SetupTooltip(tortureChamberButton, "Torture Chamber", "Attracts Dark Mistress (≥9)\nSpawns Ghost when creatures die\nExtract information from prisoners");
        }

        if (templeButton != null)
        {
            templeButton.onClick.AddListener(() => roomPlacer.StartPlacement_Temple());
            SetupTooltip(templeButton, "Temple", "Sacrifice creatures for powerful summons:\n• Hell Hound (Dragon + Fly)\n• Tentakel (Troll + Spider)\n• Horned Reaper (Bile Demon + Dark Mistress + Troll)");
        }

        if (graveyardButton != null)
        {
            graveyardButton.onClick.AddListener(() => roomPlacer.StartPlacement_Graveyard());
            SetupTooltip(graveyardButton, "Graveyard", "Attracts Vampir\nRequired: Exactly 5x5 tiles\nRaise undead creatures");
        }

        if (barracksButton != null)
        {
            barracksButton.onClick.AddListener(() => roomPlacer.StartPlacement_Barracks());
            SetupTooltip(barracksButton, "Barracks", "Attracts Orc (requires Training Room ≥9)\nHousing for warrior creatures");
        }

        // Info Panel
        if (closeInfoButton != null)
        {
            closeInfoButton.onClick.AddListener(() => roomInfoPanel.SetActive(false));
        }
    }

    void SetupTooltip(Button button, string title, string description)
    {
        var eventTrigger = button.gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>();
        if (eventTrigger == null)
            eventTrigger = button.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();

        // Mouse Enter
        var enterEntry = new UnityEngine.EventSystems.EventTrigger.Entry();
        enterEntry.eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter;
        enterEntry.callback.AddListener((data) => ShowTooltip(title, description));
        eventTrigger.triggers.Add(enterEntry);

        // Mouse Exit
        var exitEntry = new UnityEngine.EventSystems.EventTrigger.Entry();
        exitEntry.eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit;
        exitEntry.callback.AddListener((data) => HideTooltip());
        eventTrigger.triggers.Add(exitEntry);

        // Click for detailed info
        button.onClick.AddListener(() => ShowDetailedRoomInfo(title, description));
    }

    void ShowTooltip(string title, string description)
    {
        if (tooltipPanel == null) return;

        tooltipText.text = $"<b>{title}</b>\n{description}";
        tooltipPanel.SetActive(true);

        // Position tooltip near mouse
        Vector3 mousePos = Input.mousePosition;
        tooltipPanel.transform.position = mousePos + new Vector3(20, -20, 0);
    }

    void HideTooltip()
    {
        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    void ShowDetailedRoomInfo(string roomName, string description)
    {
        if (roomInfoPanel == null) return;

        roomNameText.text = roomName;
        roomDescriptionText.text = description;

        // Add creature attraction info
        string creatureInfo = GetCreatureAttractionInfo(roomName);
        creatureInfoText.text = creatureInfo;

        roomInfoPanel.SetActive(true);
    }

    string GetCreatureAttractionInfo(string roomName)
    {
        return roomName switch
        {
            "Library" => GetLibraryInfo(),
            "Hatchery" => GetHatcheryInfo(),
            "Workshop" => GetWorkshopInfo(),
            "Prison" => GetPrisonInfo(),
            "Torture Chamber" => GetTortureChamberInfo(),
            "Temple" => GetTempleInfo(),
            "Graveyard" => GetGraveyardInfo(),
            "Barracks" => GetBarracksInfo(),
            _ => "No creature attraction info available."
        };
    }

    string GetLibraryInfo()
    {
        return "<b>Attracts:</b> Warlock\n" +
               "<b>Requirements:</b> ≥9 tiles\n" +
               "<b>Function:</b> Research and spell development\n" +
               "<b>Tip:</b> Warlocks are powerful spellcasters";
    }

    string GetHatcheryInfo()
    {
        return "<b>Attracts:</b>\n" +
               "• Spider (≥9 tiles)\n" +
               "• Bile Demon (≥25 tiles)\n" +
               "<b>Function:</b> Creature breeding and development\n" +
               "<b>Tip:</b> Larger hatcheries attract more powerful creatures";
    }

    string GetWorkshopInfo()
    {
        return "<b>Attracts:</b> Troll\n" +
               "<b>Requirements:</b> ≥9 tiles\n" +
               "<b>Function:</b> Crafting weapons and traps\n" +
               "<b>Tip:</b> Trolls are excellent craftsmen and fighters";
    }

    string GetPrisonInfo()
    {
        return "<b>Spawns:</b> Skeleton (when prisoners starve)\n" +
               "<b>Function:</b> Hold captured enemies\n" +
               "<b>Tip:</b> Let prisoners starve to create undead servants";
    }

    string GetTortureChamberInfo()
    {
        return "<b>Attracts:</b> Dark Mistress (≥9 tiles)\n" +
               "<b>Spawns:</b> Ghost (when creatures die from torture)\n" +
               "<b>Function:</b> Extract information and weaken enemies\n" +
               "<b>Tip:</b> Both attraction and death-spawning work here";
    }

    string GetTempleInfo()
    {
        return "<b>Sacrifice Combinations:</b>\n" +
               "• <color=red>Hell Hound</color>: Dragon + Fly\n" +
               "• <color=purple>Tentakel</color>: Troll + Spider\n" +
               "• <color=orange>Horned Reaper</color>: Bile Demon + Dark Mistress + Troll\n" +
               "<b>Function:</b> Summon powerful creatures through sacrifice\n" +
               "<b>Tip:</b> Most powerful creatures require multiple sacrifices";
    }

    string GetGraveyardInfo()
    {
        return "<b>Attracts:</b> Vampir\n" +
               "<b>Requirements:</b> Exactly 5x5 tiles\n" +
               "<b>Function:</b> Raise undead creatures\n" +
               "<b>Tip:</b> Must be precise 5x5 size, no more, no less";
    }

    string GetBarracksInfo()
    {
        return "<b>Attracts:</b> Orc\n" +
               "<b>Requirements:</b> Any size + Training Room ≥9 tiles\n" +
               "<b>Function:</b> House warrior creatures\n" +
               "<b>Tip:</b> Very rare spawn, mostly appears as hero enemy";
    }

    // Public methods for external access
    public void ShowCreatureAttractionStatus()
    {
        if (CreatureAttractionManager.Instance != null)
        {
            CreatureAttractionManager.Instance.DebugRoomSizes();
        }
    }

    public void ForceCreatureCheck()
    {
        if (CreatureAttractionManager.Instance != null)
        {
            CreatureAttractionManager.Instance.TriggerCreatureAttractionCheck();
            Debug.Log("Manual creature attraction check triggered");
        }
    }

    void Update()
    {
        // Update button availability based on resources, research, etc.
        UpdateButtonAvailability();
    }

    void UpdateButtonAvailability()
    {
        // Example: Disable expensive rooms if not enough gold
        int playerGold = GameModeManager.Instance?.PlayerGold ?? 0;

        // Expensive rooms
        if (templeButton != null)
            templeButton.interactable = playerGold >= 1000;

        if (graveyardButton != null)
            graveyardButton.interactable = playerGold >= 800;

        // Medium cost rooms
        if (tortureChamberButton != null)
            tortureChamberButton.interactable = playerGold >= 500;

        if (workshopButton != null)
            workshopButton.interactable = playerGold >= 400;

        // Basic rooms
        if (libraryButton != null)
            libraryButton.interactable = playerGold >= 200;

        if (hatcheryButton != null)
            hatcheryButton.interactable = playerGold >= 300;

        if (prisonButton != null)
            prisonButton.interactable = playerGold >= 150;

        if (barracksButton != null)
            barracksButton.interactable = playerGold >= 250;
    }
}