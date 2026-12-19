namespace More_World_Locations_AIO.Dungeons.Packs;

public static class DungeonPackDB
{
    public static readonly MWLDungeonPack[] All =
    {
        UndergroundRuinsPack.Pack,
        ForbiddenCatacombsPack.Pack,
        CryptsCavernsPack.Pack,
    };

    public static bool IsPackGenerator(string prefabName)
    {
        foreach (MWLDungeonPack pack in All)
        {
            if (pack.DungeonGeneratorPrefab?.Name == prefabName)
            {
                return true;
            }
        }

        return false;
    }

    public static void RegisterAll()
    {
        foreach (MWLDungeonPack pack in All)
        {
            DungeonPackRegistrar.Register(pack);
        }
    }
}
