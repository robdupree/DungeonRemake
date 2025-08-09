// CreatureAssetSetup.cs - DEINE KREATUREN
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public static class CreatureAssetSetup
{
    // === HELDEN & KÄMPFER ===

    public static CreatureDefinition CreatePaladinDefinition()
    {
        var paladin = ScriptableObject.CreateInstance<CreatureDefinition>();
        paladin.creatureName = "Paladin";
        paladin.creatureType = CreatureType.Paladin;
        paladin.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Temple, minSize = 15 },
                new RoomRequirement { roomType = TileState.Room_Training, minSize = 20 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        paladin.spawnChance = 0.05f;
        paladin.maxInstances = 1;
        return paladin;
    }

    public static CreatureDefinition CreateSchildkämpferDefinition()
    {
        var schildkämpfer = ScriptableObject.CreateInstance<CreatureDefinition>();
        schildkämpfer.creatureName = "Schildkämpfer";
        schildkämpfer.creatureType = CreatureType.Schildkämpfer;
        schildkämpfer.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Barracks, minSize = 12 },
                new RoomRequirement { roomType = TileState.Room_Workshop, minSize = 8 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        schildkämpfer.spawnChance = 0.12f;
        schildkämpfer.maxInstances = 3;
        return schildkämpfer;
    }

    public static CreatureDefinition CreateAmazoninDefinition()
    {
        var amazonin = ScriptableObject.CreateInstance<CreatureDefinition>();
        amazonin.creatureName = "Amazonin";
        amazonin.creatureType = CreatureType.Amazonin;
        amazonin.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Training, minSize = 15 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        amazonin.spawnChance = 0.08f;
        amazonin.maxInstances = 2;
        return amazonin;
    }

    public static CreatureDefinition CreateChampionDefinition()
    {
        var champion = ScriptableObject.CreateInstance<CreatureDefinition>();
        champion.creatureName = "Champion";
        champion.creatureType = CreatureType.Champion;
        champion.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Training, minSize = 25 },
                new RoomRequirement { roomType = TileState.Room_Barracks, minSize = 20 }
            },
            requiredCreaturesPresent = new CreatureType[] { CreatureType.Schildkämpfer },
            spawnMethod = SpawnMethod.Training,
            specialSpawnType = SpecialSpawnType.Training
        };
        champion.canSpawnFromPortal = false;
        champion.spawnChance = 1f;
        champion.maxInstances = 1;
        return champion;
    }

    // === MAGIER & MYSTIKER ===

    public static CreatureDefinition CreateZauberinDefinition()
    {
        var zauberin = ScriptableObject.CreateInstance<CreatureDefinition>();
        zauberin.creatureName = "Zauberin";
        zauberin.creatureType = CreatureType.Zauberin;
        zauberin.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Library, minSize = 12 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        zauberin.spawnChance = 0.1f;
        zauberin.maxInstances = 3;
        return zauberin;
    }

    public static CreatureDefinition CreateMentalistDefinition()
    {
        var mentalist = ScriptableObject.CreateInstance<CreatureDefinition>();
        mentalist.creatureName = "Mentalist";
        mentalist.creatureType = CreatureType.Mentalist;
        mentalist.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Library, minSize = 20 },
                new RoomRequirement { roomType = TileState.Room_TortureChamber, minSize = 10 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        mentalist.spawnChance = 0.06f;
        mentalist.maxInstances = 2;
        return mentalist;
    }

    public static CreatureDefinition CreateOrakelDefinition()
    {
        var orakel = ScriptableObject.CreateInstance<CreatureDefinition>();
        orakel.creatureName = "Orakel";
        orakel.creatureType = CreatureType.Orakel;
        orakel.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Temple, minSize = 25 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        orakel.spawnChance = 0.04f;
        orakel.maxInstances = 1;
        return orakel;
    }

    public static CreatureDefinition CreateDruideDefinition()
    {
        var druide = ScriptableObject.CreateInstance<CreatureDefinition>();
        druide.creatureName = "Druide";
        druide.creatureType = CreatureType.Druide;
        druide.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Wilderness,
            specialSpawnType = SpecialSpawnType.Wilderness
        };
        druide.canSpawnFromPortal = false;
        druide.spawnChance = 0.15f;
        druide.maxInstances = 2;
        return druide;
    }

    // === SCHWACHE KREATUREN ===

    public static CreatureDefinition CreateGoblinDefinition()
    {
        var goblin = ScriptableObject.CreateInstance<CreatureDefinition>();
        goblin.creatureName = "Goblin";
        goblin.creatureType = CreatureType.Goblin;
        goblin.requirements = new CreatureRequirement
        {
            requiresPortal = true,
            minControlledPortals = 1,
            spawnMethod = SpawnMethod.Portal
        };
        goblin.spawnChance = 0.3f;
        goblin.maxInstances = 8;
        return goblin;
    }

    public static CreatureDefinition CreateTenguDefinition()
    {
        var tengu = ScriptableObject.CreateInstance<CreatureDefinition>();
        tengu.creatureName = "Tengu";
        tengu.creatureType = CreatureType.Tengu;
        tengu.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Lair, minSize = 8 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        tengu.spawnChance = 0.2f;
        tengu.maxInstances = 5;
        return tengu;
    }

    public static CreatureDefinition CreateFledermausDefinition()
    {
        var fledermaus = ScriptableObject.CreateInstance<CreatureDefinition>();
        fledermaus.creatureName = "Fledermaus";
        fledermaus.creatureType = CreatureType.Fledermaus;
        fledermaus.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Lair, minSize = 6 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        fledermaus.spawnChance = 0.25f;
        fledermaus.maxInstances = 10;
        return fledermaus;
    }

    public static CreatureDefinition CreateIrrlichtDefinition()
    {
        var irrlicht = ScriptableObject.CreateInstance<CreatureDefinition>();
        irrlicht.creatureName = "Irrlicht";
        irrlicht.creatureType = CreatureType.Irrlicht;
        irrlicht.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Wilderness,
            specialSpawnType = SpecialSpawnType.Wilderness
        };
        irrlicht.canSpawnFromPortal = false;
        irrlicht.spawnChance = 0.2f;
        irrlicht.maxInstances = 6;
        return irrlicht;
    }

    // === MITTLERE KREATUREN ===

    public static CreatureDefinition CreateOgerDefinition()
    {
        var oger = ScriptableObject.CreateInstance<CreatureDefinition>();
        oger.creatureName = "Oger";
        oger.creatureType = CreatureType.Oger;
        oger.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Lair, minSize = 15 },
                new RoomRequirement { roomType = TileState.Room_Hatchery, minSize = 12 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        oger.spawnChance = 0.1f;
        oger.maxInstances = 3;
        return oger;
    }

    public static CreatureDefinition CreateZyklopDefinition()
    {
        var zyklop = ScriptableObject.CreateInstance<CreatureDefinition>();
        zyklop.creatureName = "Zyklop";
        zyklop.creatureType = CreatureType.Zyklop;
        zyklop.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Workshop, minSize = 20 }
            },
            requiredCreaturesPresent = new CreatureType[] { CreatureType.Oger },
            spawnMethod = SpawnMethod.Portal
        };
        zyklop.spawnChance = 0.05f;
        zyklop.maxInstances = 2;
        return zyklop;
    }

    public static CreatureDefinition CreateDämoninDefinition()
    {
        var dämonin = ScriptableObject.CreateInstance<CreatureDefinition>();
        dämonin.creatureName = "Dämonin";
        dämonin.creatureType = CreatureType.Dämonin;
        dämonin.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_TortureChamber, minSize = 15 },
                new RoomRequirement { roomType = TileState.Room_Temple, minSize = 10 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        dämonin.spawnChance = 0.08f;
        dämonin.maxInstances = 2;
        return dämonin;
    }

    // === UNTOTE ===

    public static CreatureDefinition CreateVampirDefinition()
    {
        var vampir = ScriptableObject.CreateInstance<CreatureDefinition>();
        vampir.creatureName = "Vampir";
        vampir.creatureType = CreatureType.Vampir;
        vampir.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement
                {
                    roomType = TileState.Room_Graveyard,
                    isExactSize = true,
                    exactDimensions = new Vector2Int(5, 5)
                }
            },
            spawnMethod = SpawnMethod.Graveyard,
            specialSpawnType = SpecialSpawnType.Graveyard
        };
        vampir.canSpawnFromPortal = false;
        vampir.spawnChance = 0.3f;
        vampir.maxInstances = 2;
        return vampir;
    }

    public static CreatureDefinition CreateGhoulDefinition()
    {
        var ghoul = ScriptableObject.CreateInstance<CreatureDefinition>();
        ghoul.creatureName = "Ghoul";
        ghoul.creatureType = CreatureType.Ghoul;
        ghoul.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Prison,
            specialSpawnType = SpecialSpawnType.PrisonerStarvation
        };
        ghoul.canSpawnFromPortal = false;
        ghoul.spawnChance = 1f;
        ghoul.maxInstances = 8;
        return ghoul;
    }

    public static CreatureDefinition CreateBansheeDefinition()
    {
        var banshee = ScriptableObject.CreateInstance<CreatureDefinition>();
        banshee.creatureName = "Banshee";
        banshee.creatureType = CreatureType.Banshee;
        banshee.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.TortureChamber,
            specialSpawnType = SpecialSpawnType.TortureDeath
        };
        banshee.canSpawnFromPortal = false;
        banshee.spawnChance = 1f;
        banshee.maxInstances = 4;
        return banshee;
    }

    // === MÄCHTIGE KREATUREN ===

    public static CreatureDefinition CreateBasiliskDefinition()
    {
        var basilisk = ScriptableObject.CreateInstance<CreatureDefinition>();
        basilisk.creatureName = "Basilisk";
        basilisk.creatureType = CreatureType.Basilisk;
        basilisk.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Temple,
            specialSpawnType = SpecialSpawnType.Sacrifice,
            requiredCreaturesSacrifice = new CreatureType[] { CreatureType.Zauberin, CreatureType.Skorpid }
        };
        basilisk.canSpawnFromPortal = false;
        basilisk.spawnChance = 1f;
        basilisk.maxInstances = 1;
        return basilisk;
    }

    public static CreatureDefinition CreateCerberusDefinition()
    {
        var cerberus = ScriptableObject.CreateInstance<CreatureDefinition>();
        cerberus.creatureName = "Cerberus";
        cerberus.creatureType = CreatureType.Cerberus;
        cerberus.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Temple,
            specialSpawnType = SpecialSpawnType.Sacrifice,
            requiredCreaturesSacrifice = new CreatureType[] { CreatureType.Oger, CreatureType.Dämonin }
        };
        cerberus.canSpawnFromPortal = false;
        cerberus.spawnChance = 1f;
        cerberus.maxInstances = 1;
        return cerberus;
    }

    public static CreatureDefinition CreateWyvernDefinition()
    {
        var wyvern = ScriptableObject.CreateInstance<CreatureDefinition>();
        wyvern.creatureName = "Wyvern";
        wyvern.creatureType = CreatureType.Wyvern;
        wyvern.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Training,
            specialSpawnType = SpecialSpawnType.Training,
            requiredCreaturesPresent = new CreatureType[] { CreatureType.Tengu },
            minCreatureLevel = 8
        };
        wyvern.canSpawnFromPortal = false;
        wyvern.spawnChance = 1f;
        wyvern.maxInstances = 2;
        return wyvern;
    }

    public static CreatureDefinition CreateAbolethDefinition()
    {
        var aboleth = ScriptableObject.CreateInstance<CreatureDefinition>();
        aboleth.creatureName = "Aboleth";
        aboleth.creatureType = CreatureType.Aboleth;
        aboleth.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Summoning,
            specialSpawnType = SpecialSpawnType.MagicalSummoning,
            requiredCreaturesPresent = new CreatureType[] { CreatureType.Mentalist, CreatureType.Orakel }
        };
        aboleth.canSpawnFromPortal = false;
        aboleth.spawnChance = 1f;
        aboleth.maxInstances = 1;
        return aboleth;
    }

    public static CreatureDefinition CreateDschinnDefinition()
    {
        var dschinn = ScriptableObject.CreateInstance<CreatureDefinition>();
        dschinn.creatureName = "Dschinn";
        dschinn.creatureType = CreatureType.Dschinn;
        dschinn.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Temple,
            specialSpawnType = SpecialSpawnType.Sacrifice,
            requiredCreaturesSacrifice = new CreatureType[] { CreatureType.Zauberin, CreatureType.Mentalist, CreatureType.Orakel }
        };
        dschinn.canSpawnFromPortal = false;
        dschinn.spawnChance = 1f;
        dschinn.maxInstances = 1;
        return dschinn;
    }

    public static CreatureDefinition CreateLamiaDefinition()
    {
        var lamia = ScriptableObject.CreateInstance<CreatureDefinition>();
        lamia.creatureName = "Lamia";
        lamia.creatureType = CreatureType.Lamia;
        lamia.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Temple,
            specialSpawnType = SpecialSpawnType.Sacrifice,
            requiredCreaturesSacrifice = new CreatureType[] { CreatureType.Vampir, CreatureType.Banshee }
        };
        lamia.canSpawnFromPortal = false;
        lamia.spawnChance = 1f;
        lamia.maxInstances = 1;
        return lamia;
    }

    // === RESTLICHE KREATUREN ===

    public static CreatureDefinition CreateWilderDefinition()
    {
        var wilder = ScriptableObject.CreateInstance<CreatureDefinition>();
        wilder.creatureName = "Wilder";
        wilder.creatureType = CreatureType.Wilder;
        wilder.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Wilderness,
            specialSpawnType = SpecialSpawnType.Wilderness
        };
        wilder.canSpawnFromPortal = false;
        wilder.spawnChance = 0.12f;
        wilder.maxInstances = 3;
        return wilder;
    }

    public static CreatureDefinition CreateAssassineDefinition()
    {
        var assassine = ScriptableObject.CreateInstance<CreatureDefinition>();
        assassine.creatureName = "Assassine";
        assassine.creatureType = CreatureType.Assassine;
        assassine.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_TortureChamber, minSize = 12 },
                new RoomRequirement { roomType = TileState.Room_Training, minSize = 15 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        assassine.spawnChance = 0.06f;
        assassine.maxInstances = 2;
        return assassine;
    }

    public static CreatureDefinition CreateHuntressDefinition()
    {
        var huntress = ScriptableObject.CreateInstance<CreatureDefinition>();
        huntress.creatureName = "Huntress";
        huntress.creatureType = CreatureType.Huntress;
        huntress.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Training, minSize = 12 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        huntress.spawnChance = 0.1f;
        huntress.maxInstances = 3;
        return huntress;
    }

    public static CreatureDefinition CreateTitanDefinition()
    {
        var titan = ScriptableObject.CreateInstance<CreatureDefinition>();
        titan.creatureName = "Titan";
        titan.creatureType = CreatureType.Titan;
        titan.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Training, minSize = 30 },
                new RoomRequirement { roomType = TileState.Room_Barracks, minSize = 25 }
            },
            requiredCreaturesPresent = new CreatureType[] { CreatureType.Champion },
            spawnMethod = SpawnMethod.Portal
        };
        titan.spawnChance = 0.03f;
        titan.maxInstances = 1;
        return titan;
    }

    public static CreatureDefinition CreateKlerikerDefinition()
    {
        var kleriker = ScriptableObject.CreateInstance<CreatureDefinition>();
        kleriker.creatureName = "Kleriker";
        kleriker.creatureType = CreatureType.Kleriker;
        kleriker.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Temple, minSize = 10 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        kleriker.spawnChance = 0.08f;
        kleriker.maxInstances = 2;
        return kleriker;
    }

    public static CreatureDefinition CreateMönchDefinition()
    {
        var mönch = ScriptableObject.CreateInstance<CreatureDefinition>();
        mönch.creatureName = "Mönch";
        mönch.creatureType = CreatureType.Mönch;
        mönch.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Training, minSize = 8 },
                new RoomRequirement { roomType = TileState.Room_Temple, minSize = 8 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        mönch.spawnChance = 0.1f;
        mönch.maxInstances = 3;
        return mönch;
    }

    public static CreatureDefinition CreateBabaDefinition()
    {
        var baba = ScriptableObject.CreateInstance<CreatureDefinition>();
        baba.creatureName = "Baba";
        baba.creatureType = CreatureType.Baba;
        baba.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Library, minSize = 15 },
                new RoomRequirement { roomType = TileState.Room_TortureChamber, minSize = 8 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        baba.spawnChance = 0.07f;
        baba.maxInstances = 2;
        return baba;
    }

    public static CreatureDefinition CreatePionierDefinition()
    {
        var pionier = ScriptableObject.CreateInstance<CreatureDefinition>();
        pionier.creatureName = "Pionier";
        pionier.creatureType = CreatureType.Pionier;
        pionier.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Library, minSize = 5 },
                new RoomRequirement { roomType = TileState.Room_Workshop, minSize = 5 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        pionier.spawnChance = 0.15f;
        pionier.maxInstances = 4;
        return pionier;
    }

    public static CreatureDefinition CreateSkorpidDefinition()
    {
        var skorpid = ScriptableObject.CreateInstance<CreatureDefinition>();
        skorpid.creatureName = "Skorpid";
        skorpid.creatureType = CreatureType.Skorpid;
        skorpid.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Lair, minSize = 10 },
                new RoomRequirement { roomType = TileState.Room_Hatchery, minSize = 8 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        skorpid.spawnChance = 0.18f;
        skorpid.maxInstances = 6;
        return skorpid;
    }

    public static CreatureDefinition CreateHarpyieDefinition()
    {
        var harpyie = ScriptableObject.CreateInstance<CreatureDefinition>();
        harpyie.creatureName = "Harpyie";
        harpyie.creatureType = CreatureType.Harpyie;
        harpyie.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Lair, minSize = 12 },
                new RoomRequirement { roomType = TileState.Room_Training, minSize = 6 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        harpyie.spawnChance = 0.12f;
        harpyie.maxInstances = 4;
        return harpyie;
    }

    public static CreatureDefinition CreateMinotaurusDefinition()
    {
        var minotaurus = ScriptableObject.CreateInstance<CreatureDefinition>();
        minotaurus.creatureName = "Minotaurus";
        minotaurus.creatureType = CreatureType.Minotaurus;
        minotaurus.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Barracks, minSize = 15 },
                new RoomRequirement { roomType = TileState.Room_Lair, minSize = 20 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        minotaurus.spawnChance = 0.07f;
        minotaurus.maxInstances = 2;
        return minotaurus;
    }

    public static CreatureDefinition CreateWendigoDefinition()
    {
        var wendigo = ScriptableObject.CreateInstance<CreatureDefinition>();
        wendigo.creatureName = "Wendigo";
        wendigo.creatureType = CreatureType.Wendigo;
        wendigo.requirements = new CreatureRequirement
        {
            spawnMethod = SpawnMethod.Wilderness,
            specialSpawnType = SpecialSpawnType.Wilderness
        };
        wendigo.canSpawnFromPortal = false;
        wendigo.spawnChance = 0.1f;
        wendigo.maxInstances = 2;
        return wendigo;
    }

    public static CreatureDefinition CreateHexerDefinition()
    {
        var hexer = ScriptableObject.CreateInstance<CreatureDefinition>();
        hexer.creatureName = "Hexer";
        hexer.creatureType = CreatureType.Hexer;
        hexer.requirements = new CreatureRequirement
        {
            roomRequirements = new RoomRequirement[]
            {
                new RoomRequirement { roomType = TileState.Room_Library, minSize = 30 },
                new RoomRequirement { roomType = TileState.Room_TortureChamber, minSize = 20 },
                new RoomRequirement { roomType = TileState.Room_Temple, minSize = 15 }
            },
            spawnMethod = SpawnMethod.Portal
        };
        hexer.spawnChance = 0.03f;
        hexer.maxInstances = 1;
        return hexer;
    }
}

// Editor Script für Asset-Erstellung
#if UNITY_EDITOR
public class CreatureAssetCreator : EditorWindow
{
    [MenuItem("Dungeon/Create All Custom Creature Assets")]
    public static void CreateAllCustomCreatureAssets()
    {
        string assetPath = "Assets/CreatureDefinitions/";

        if (!AssetDatabase.IsValidFolder(assetPath))
        {
            AssetDatabase.CreateFolder("Assets", "CreatureDefinitions");
        }

        Debug.Log("=== ERSTELLE ALLE 37 BENUTZERDEFINIERTEN KREATUREN ===");

        // === HELDEN & KÄMPFER (8) ===
        CreateAndSaveAsset(CreatureAssetSetup.CreatePaladinDefinition(), assetPath + "Paladin.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateSchildkämpferDefinition(), assetPath + "Schildkämpfer.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateAmazoninDefinition(), assetPath + "Amazonin.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateChampionDefinition(), assetPath + "Champion.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateWilderDefinition(), assetPath + "Wilder.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateAssassineDefinition(), assetPath + "Assassine.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateHuntressDefinition(), assetPath + "Huntress.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateTitanDefinition(), assetPath + "Titan.asset");

        // === MAGIER & MYSTIKER (8) ===
        CreateAndSaveAsset(CreatureAssetSetup.CreateZauberinDefinition(), assetPath + "Zauberin.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateMentalistDefinition(), assetPath + "Mentalist.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateOrakelDefinition(), assetPath + "Orakel.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateKlerikerDefinition(), assetPath + "Kleriker.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateMönchDefinition(), assetPath + "Mönch.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateDruideDefinition(), assetPath + "Druide.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateBabaDefinition(), assetPath + "Baba.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreatePionierDefinition(), assetPath + "Pionier.asset");

        // === SCHWACHE KREATUREN (6) ===
        CreateAndSaveAsset(CreatureAssetSetup.CreateGoblinDefinition(), assetPath + "Goblin.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateTenguDefinition(), assetPath + "Tengu.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateFledermausDefinition(), assetPath + "Fledermaus.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateIrrlichtDefinition(), assetPath + "Irrlicht.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateSkorpidDefinition(), assetPath + "Skorpid.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateHarpyieDefinition(), assetPath + "Harpyie.asset");

        // === MITTLERE KREATUREN (5) ===
        CreateAndSaveAsset(CreatureAssetSetup.CreateOgerDefinition(), assetPath + "Oger.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateZyklopDefinition(), assetPath + "Zyklop.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateDämoninDefinition(), assetPath + "Dämonin.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateMinotaurusDefinition(), assetPath + "Minotaurus.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateWendigoDefinition(), assetPath + "Wendigo.asset");

        // === UNTOTE (3) ===
        CreateAndSaveAsset(CreatureAssetSetup.CreateVampirDefinition(), assetPath + "Vampir.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateGhoulDefinition(), assetPath + "Ghoul.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateBansheeDefinition(), assetPath + "Banshee.asset");

        // === MÄCHTIGE KREATUREN (7) ===
        CreateAndSaveAsset(CreatureAssetSetup.CreateBasiliskDefinition(), assetPath + "Basilisk.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateCerberusDefinition(), assetPath + "Cerberus.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateWyvernDefinition(), assetPath + "Wyvern.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateAbolethDefinition(), assetPath + "Aboleth.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateDschinnDefinition(), assetPath + "Dschinn.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateHexerDefinition(), assetPath + "Hexer.asset");
        CreateAndSaveAsset(CreatureAssetSetup.CreateLamiaDefinition(), assetPath + "Lamia.asset");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("🎉 ALLE 37 BENUTZERDEFINIERTEN KREATUR-ASSETS ERFOLGREICH ERSTELLT! 🎉");
        Debug.Log("📁 Prüfe den Ordner: Assets/CreatureDefinitions/");
        Debug.Log("✅ Nächster Schritt: Prefabs zu den CreatureDefinition Assets zuweisen");
    }

    private static void CreateAndSaveAsset(CreatureDefinition asset, string path)
    {
        AssetDatabase.CreateAsset(asset, path);
        Debug.Log($"Asset erstellt: {path}");
    }
}
#endif