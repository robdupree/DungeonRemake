// CreatureRequirement.cs (Mit deinen eigenen Kreaturen)
using UnityEngine;

[System.Serializable]
public class CreatureRequirement
{
    [Header("Room Requirements")]
    public RoomRequirement[] roomRequirements = new RoomRequirement[0];

    [Header("Special Requirements")]
    public bool requiresPortal = false;
    public int minControlledPortals = 0;

    [Header("Spawn Method")]
    public SpawnMethod spawnMethod = SpawnMethod.Portal;
    public SpecialSpawnType specialSpawnType = SpecialSpawnType.None;

    [Header("Additional Conditions")]
    public CreatureType[] requiredCreaturesSacrifice = new CreatureType[0];
    public CreatureType[] requiredCreaturesPresent = new CreatureType[0];
    public int minCreatureLevel = 1;
    public int maxCreatureLevel = 10;
}

[System.Serializable]
public class RoomRequirement
{
    public TileState roomType;
    public int minSize = 1;
    public bool isExactSize = false;
    public Vector2Int exactDimensions = Vector2Int.zero;
}

public enum SpawnMethod
{
    Portal,
    Prison,
    TortureChamber,
    Temple,
    Graveyard,
    Training,
    Wilderness,    // Für wilde Kreaturen
    Summoning      // Für magische Beschwörungen
}

public enum SpecialSpawnType
{
    None,
    PrisonerStarvation,  // Ghoul
    TortureDeath,        // Banshee
    Sacrifice,           // Mächtige Dämonen
    Training,            // Evolution/Aufstieg
    Graveyard,           // Untote
    Wilderness,          // Natürliche Spawns
    MagicalSummoning     // Magische Beschwörung
}

public enum CreatureType
{
    // === HELDEN & KÄMPFER ===
    Paladin,          // Heiliger Krieger
    Schildkämpfer,    // Defensiver Kämpfer
    Amazonin,         // Kriegerin
    Champion,         // Elite-Kämpfer
    Wilder,           // Barbar
    Assassine,        // Meuchelmörder
    Huntress,         // Jägerin
    Titan,            // Riesiger Krieger

    // === MAGIER & MYSTIKER ===
    Zauberin,         // Magierin
    Mentalist,        // Gedankenleser
    Orakel,           // Wahrsagerin
    Kleriker,         // Priester
    Mönch,            // Kampfmönch
    Druide,           // Naturmagier
    Baba,             // Hexe
    Pionier,          // Forscher/Entdecker

    // === SCHWACHE KREATUREN ===
    Goblin,           // Schwache Kreatur
    Tengu,            // Vogelwesen
    Fledermaus,       // Fliegende Kreatur
    Irrlicht,         // Geist
    Skorpid,          // Insektoid
    Harpyie,          // Fliegender Hybrid

    // === MITTLERE KREATUREN ===
    Oger,             // Großer Kämpfer
    Zyklop,           // Einäugiger Riese
    Dämonin,          // Dämonische Kriegerin
    Minotaurus,       // Stiermensch
    Wendigo,          // Waldgeist

    // === UNTOTE ===
    Vampir,           // Blutsauger
    Ghoul,            // Fleischfresser
    Banshee,          // Heulender Geist

    // === MÄCHTIGE KREATUREN ===
    Basilisk,         // Schlangenmonster
    Cerberus,         // Höllenhund
    Wyvern,           // Drachenähnlich
    Aboleth,          // Tentakelwesen
    Dschinn,          // Flaschengeist
    Hexer,            // Dunkler Magier
    Lamia             // Schlangenfrau
}