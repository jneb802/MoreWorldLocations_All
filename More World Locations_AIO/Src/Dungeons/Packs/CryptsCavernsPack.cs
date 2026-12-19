namespace More_World_Locations_AIO.Dungeons.Packs;

public static class CryptsCavernsPack
{
    public static readonly MWLDungeonPack Pack = new MWLDungeonPack
    {
        Name = "CryptsCaverns",
        ThemeName = CryptsCavernsDungeon.ThemeName,
        ExteriorLocationName = "MC_Exterior1",
        Bundle = () => Prefabs.dungeonCryptsCaverns,

        // MC_Exterior1 holds JVLmock_DG_CryptsCavernsDungeon under its Interior.
        DungeonGeneratorPrefab = new CustomPrefabSpec
        {
            Name = "DG_CryptsCavernsDungeon",
            Source = CustomPrefabSource.Bundled,
        },
    };
}
