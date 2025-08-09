// TileState.cs - Erweitert für Creature Attraction System
public enum TileState
{
    // === GRUND-TILES ===
    Wall_Intact,
    Wall_Marked,
    Wall_BeingDug,
    Wall_Gold,
    Wall_JewelVein,
    Wall_Rock,

    // === BODEN-TILES ===
    Floor_Dug,
    Floor_Neutral,    // Unbebaute Erde
    Floor_Conquered,  // Unter Kontrolle

    // === URSPRÜNGLICHE RÄUME ===
    Room_Treasury,    // Schatz-Kammer
    Room_Lair,        // Höhle für Kreaturen
    Room_Training,    // Trainingsraum

    // === NEUE RÄUME FÜR CREATURE SYSTEM ===

    // Magier & Wissen
    Room_Library,         // Bibliothek (Zauberin, Mentalist, Orakel, Baba, Pionier, Hexer)

    // Handwerk & Produktion  
    Room_Workshop,        // Werkstatt (Schildkämpfer, Zyklop, Pionier)
    Room_Hatchery,        // Brutstätte (Skorpid, Oger, alle brütenden Kreaturen)

    // Militär & Kampf
    Room_Barracks,        // Kaserne (Schildkämpfer, Champion, Minotaurus)

    // Gefangenschaft & Folter
    Room_Prison,          // Gefängnis (Ghoul-Spawning durch verhungernde Gefangene)
    Room_TortureChamber,  // Folterkammer (Mentalist, Dämonin, Baba, Banshee-Spawning)

    // Spirituell & Magisch
    Room_Temple,          // Tempel (Paladin, Orakel, Kleriker, Mönch, Opfer-Rituale)
    Room_Graveyard,       // Friedhof (Vampir - exakt 5x5 erforderlich)

    // === CONQUEST SYSTEM COMPATIBILITY ===
    // Neutral (feindliche/unbesetzte) Räume
    Room_Portal_Neutral,
    Room_Temple_Neutral,
    Room_Library_Neutral,
    Room_Armory_Neutral,

    // Player-controlled Räume
    Room_Portal_Player,
    Room_Temple_Player,
    Room_Library_Player,
    Room_Armory_Player
}