# MWL location list

Hey friends, this is every location More World Locations (MWL) adds, sorted by biome. People ask for this a lot, mostly to use with Upgrade World or the `find` command.

The name in the first column is the exact name the game uses. Copy it from here into your commands.

This list is for MWL 5.2.5. It has 194 locations.

## What the columns mean

- **Name**: the location name for commands. Almost all start with `MWL_`. The two dungeons are `BFD_Exterior` (Underground Ruins) and `CD_Exterior1` (Forbidden Catacombs).
- **Type**:
  - Dungeon: an entrance that leads to a generated interior dungeon.
  - Port: a shipment port with a map icon.
  - Trader: a tavern or camp with a vendor NPC.
  - Blacksmith: a blacksmith NPC.
  - Trainer: an NPC that sells skill books.
  - Location: everything else (ruins, towers, houses, altars, forts and so on).
- **Per world**: how many the game tries to place in a new world. The real number is often lower because not every spot fits. You can change it in `warpalicious.More_World_Locations_LocationConfigs.yml` in your config folder. 0 turns a location off.
- **Notes**: the NPC's name, Shrine if the location has an Odin's Shrine, and Waystone if it has an Odin's Waystone. 14 locations have a waystone.

Ports, traders, blacksmiths and trainers can also be turned off in the MWL BepInEx config (`Enable Port Locations`, `Enable Traders`, `Enable Trainers`). When they are off they don't spawn.

## Commands that use these names

The vanilla `find` command needs `devcommands` on. It matches any part of the name and ignores upper and lower case. The number at the end is how many of the closest matches it pins on your map:

```
find MWL_Port 10
```

`findtp MWL_SwampTower1` teleports you to the closest one.

With [Upgrade World](https://thunderstore.io/c/valheim/p/JereKuusela/Upgrade_World/):

```
locations_list MWL_SwampTower1
locations_count MWL_*
locations_add MWL_Port1 explored=false start
```

`*` matches anything, so `MWL_Port*` means every port and `MWL_*` means every MWL location except the two dungeons.

If your world lost its MWL locations after a Valheim update, follow [Fix a world with missing MWL locations](fix-missing-locations.md) first.

## Summary

| Biome | Dungeons | Ports | Traders | Blacksmiths | Trainers | Locations | Total |
|---|---:|---:|---:|---:|---:|---:|---:|
| [Meadows](#meadows) |  | 1 |  |  | 1 | 29 | 31 |
| [Black Forest](#black-forest) | 1 | 1 |  | 2 |  | 39 | 43 |
| [Swamp](#swamp) | 1 | 1 |  |  | 1 | 33 | 36 |
| [Mountains](#mountains) |  |  |  | 1 |  | 21 | 22 |
| [Plains](#plains) |  | 1 | 2 |  | 1 | 26 | 30 |
| [Mistlands](#mistlands) |  | 1 |  | 1 | 1 | 21 | 24 |
| [Ashlands](#ashlands) |  | 1 |  |  |  | 6 | 7 |
| [Ocean](#ocean) |  |  | 1 |  |  |  | 1 |
| **Total** | 2 | 6 | 3 | 4 | 4 | 175 | 194 |

## Meadows

| Name | Type | Per world | Notes |
|---|---|---:|---|
| `MWL_Port1` | Port | 8 |  |
| `MWL_MeadowsTrainer1` | Trainer | 5 | Eirik |
| `MWL_DeerShrine1` | Location | 10 | Shrine |
| `MWL_DeerShrine2` | Location | 10 | Shrine |
| `MWL_MaypoleHut1` | Location | 10 |  |
| `MWL_MeadowsBarn1` | Location | 5 |  |
| `MWL_MeadowsFarm1` | Location | 10 |  |
| `MWL_MeadowsHouse2` | Location | 20 |  |
| `MWL_MeadowsLighthouse1` | Location | 10 |  |
| `MWL_MeadowsRuin1` | Location | 5 |  |
| `MWL_MeadowsSawmill1` | Location | 10 |  |
| `MWL_MeadowsTavern1` | Location | 10 |  |
| `MWL_MeadowsTomb4` | Location | 10 |  |
| `MWL_MeadowsTower1` | Location | 15 |  |
| `MWL_MeadowsWall1` | Location | 10 | Shrine |
| `MWL_OakHut1` | Location | 15 |  |
| `MWL_Ruins1` | Location | 5 |  |
| `MWL_Ruins2` | Location | 10 |  |
| `MWL_Ruins3` | Location | 25 |  |
| `MWL_Ruins6` | Location | 5 |  |
| `MWL_Ruins7` | Location | 2 |  |
| `MWL_Ruins8` | Location | 5 |  |
| `MWL_RuinsArena1` | Location | 25 |  |
| `MWL_RuinsArena3` | Location | 25 |  |
| `MWL_RuinsChurch1` | Location | 25 |  |
| `MWL_RuinsWell1` | Location | 5 |  |
| `MWL_SmallHouse1` | Location | 20 |  |
| `MWL_SmallMeadowHouse1` | Location | 20 |  |
| `MWL_StoneShrine2` | Location | 15 |  |
| `MWL_StoreHouseStone1` | Location | 15 |  |
| `MWL_VikingSacrifice1` | Location | 10 |  |

## Black Forest

| Name | Type | Per world | Notes |
|---|---|---:|---|
| `BFD_Exterior` | Dungeon | 30 |  |
| `MWL_Port4` | Port | 10 |  |
| `MWL_BlackForestBlacksmith1` | Blacksmith | 5 | Volund |
| `MWL_BlackForestBlacksmith2` | Blacksmith | 5 | Sindri |
| `MWL_CoastTower1` | Location | 15 | Shrine, Waystone |
| `MWL_CrookedHut1` | Location | 20 |  |
| `MWL_ForestCamp1` | Location | 20 |  |
| `MWL_ForestForge1` | Location | 20 |  |
| `MWL_ForestForge2` | Location | 20 |  |
| `MWL_ForestGreatHouse2` | Location | 20 |  |
| `MWL_ForestGrove1` | Location | 15 | Waystone |
| `MWL_ForestHouse2` | Location | 20 |  |
| `MWL_ForestPillar1` | Location | 15 |  |
| `MWL_ForestRuin1` | Location | 20 |  |
| `MWL_ForestRuin2` | Location | 15 | Shrine |
| `MWL_ForestRuin3` | Location | 15 |  |
| `MWL_ForestSkull1` | Location | 15 | Shrine |
| `MWL_ForestTower2` | Location | 20 |  |
| `MWL_ForestTower3` | Location | 20 | Shrine, Waystone |
| `MWL_ForestTower4` | Location | 15 |  |
| `MWL_ForestTower5` | Location | 15 |  |
| `MWL_GuardTower1` | Location | 5 | Shrine, Waystone |
| `MWL_MassGrave1` | Location | 15 |  |
| `MWL_RockShrine1` | Location | 15 |  |
| `MWL_RootRuins1` | Location | 15 |  |
| `MWL_RootsTower1` | Location | 20 | Shrine |
| `MWL_RootsTower2` | Location | 10 |  |
| `MWL_RuinedRootTower5` | Location | 10 |  |
| `MWL_RuinedTower1` | Location | 15 |  |
| `MWL_RuinsArena2` | Location | 5 |  |
| `MWL_RuinsCastle1` | Location | 15 |  |
| `MWL_RuinsCastle3` | Location | 5 |  |
| `MWL_RuinsTower3` | Location | 15 |  |
| `MWL_RuinsTower6` | Location | 15 |  |
| `MWL_RuinsTower8` | Location | 10 |  |
| `MWL_StoneFormation1` | Location | 15 |  |
| `MWL_StoneTower3` | Location | 15 | Shrine |
| `MWL_StoneTowerRuins1` | Location | 20 |  |
| `MWL_SupplyBarn1` | Location | 10 |  |
| `MWL_Tavern1` | Location | 15 |  |
| `MWL_WoodTower1` | Location | 10 |  |
| `MWL_WoodTower2` | Location | 10 |  |
| `MWL_WoodTower3` | Location | 10 |  |

## Swamp

| Name | Type | Per world | Notes |
|---|---|---:|---|
| `CD_Exterior1` | Dungeon | 30 |  |
| `MWL_Port6` | Port | 10 |  |
| `MWL_SwampTrainer1` | Trainer | 5 | Grimhild |
| `MWL_AbandonedHouse1` | Location | 15 |  |
| `MWL_Belmont1` | Location | 5 |  |
| `MWL_CastleCorner1` | Location | 15 |  |
| `MWL_FortBakkarhalt1` | Location | 5 |  |
| `MWL_GuckPit1` | Location | 15 |  |
| `MWL_Shipyard1` | Location | 20 |  |
| `MWL_StoneBeacon1` | Location | 15 |  |
| `MWL_StoneCircle1` | Location | 10 | Shrine, Waystone |
| `MWL_SwampAltar1` | Location | 15 | Shrine |
| `MWL_SwampAltar2` | Location | 10 | Shrine |
| `MWL_SwampAltar3` | Location | 10 | Shrine |
| `MWL_SwampAltar4` | Location | 10 | Shrine |
| `MWL_SwampBrokenTower1` | Location | 15 |  |
| `MWL_SwampBrokenTower3` | Location | 10 |  |
| `MWL_SwampCastle2` | Location | 10 | Shrine |
| `MWL_SwampComplex1` | Location | 10 |  |
| `MWL_SwampCourtyard1` | Location | 5 | Shrine |
| `MWL_SwampGrave1` | Location | 25 |  |
| `MWL_SwampHouse1` | Location | 20 |  |
| `MWL_SwampRuin1` | Location | 25 |  |
| `MWL_SwampSanctuary1` | Location | 10 |  |
| `MWL_SwampShrine1` | Location | 10 |  |
| `MWL_SwampStakeFort1` | Location | 10 |  |
| `MWL_SwampTemple1` | Location | 10 |  |
| `MWL_SwampTemple2` | Location | 10 |  |
| `MWL_SwampTempleSmall1` | Location | 10 |  |
| `MWL_SwampTower1` | Location | 20 | Waystone |
| `MWL_SwampTower2` | Location | 25 |  |
| `MWL_SwampTower3` | Location | 25 |  |
| `MWL_SwampTreeHut1` | Location | 20 |  |
| `MWL_SwampWell1` | Location | 20 |  |
| `MWL_Treehouse1` | Location | 20 | Waystone |
| `MWL_TreeTowers1` | Location | 20 |  |

## Mountains

| Name | Type | Per world | Notes |
|---|---|---:|---|
| `MWL_MountainsBlacksmith1` | Blacksmith | 5 | Thorgrim |
| `MWL_MountainCultShrine1` | Location | 15 |  |
| `MWL_MountainDvergrShrine1` | Location | 15 |  |
| `MWL_MountainDvergrShrine2` | Location | 15 |  |
| `MWL_MountainOverlook1` | Location | 15 | Waystone |
| `MWL_MountainsAedicule1` | Location | 15 | Shrine |
| `MWL_MountainsHogan1` | Location | 10 | Shrine |
| `MWL_MountainShrine1` | Location | 20 |  |
| `MWL_MountainsPagota1` | Location | 10 | Shrine |
| `MWL_MountainsTower1` | Location | 10 | Shrine |
| `MWL_RuinsChurch2` | Location | 15 |  |
| `MWL_StoneAltar1` | Location | 15 | Shrine |
| `MWL_StoneCastle1` | Location | 5 |  |
| `MWL_StoneFort1` | Location | 10 | Shrine, Waystone |
| `MWL_StoneHall1` | Location | 10 | Shrine |
| `MWL_StoneTavern1` | Location | 10 |  |
| `MWL_StoneTower1` | Location | 10 | Waystone |
| `MWL_StoneTower2` | Location | 10 | Shrine |
| `MWL_TempleShrine1` | Location | 5 | Shrine |
| `MWL_WoodBarn1` | Location | 10 |  |
| `MWL_WoodFarm1` | Location | 10 |  |
| `MWL_WoodHouse1` | Location | 5 | Waystone |

## Plains

| Name | Type | Per world | Notes |
|---|---|---:|---|
| `MWL_Port2` | Port | 10 |  |
| `MWL_PlainsCamp1` | Trader | 5 | Ragnir |
| `MWL_PlainsTavern1` | Trader | 5 | Torvin |
| `MWL_PlainsTrainer1` | Trainer | 5 | Asmund |
| `MWL_FulingRock1` | Location | 15 |  |
| `MWL_FulingStoneHouse1` | Location | 15 |  |
| `MWL_FulingStoneHouse2` | Location | 15 |  |
| `MWL_FulingStoneHouse3` | Location | 15 |  |
| `MWL_FulingStoneHouse4` | Location | 15 |  |
| `MWL_FulingStoneHouse5` | Location | 15 |  |
| `MWL_FulingStoneOpen1` | Location | 15 |  |
| `MWL_FulingStoneOpen2` | Location | 15 |  |
| `MWL_FulingTarPit1` | Location | 15 | Shrine |
| `MWL_FulingTemple1` | Location | 15 | Shrine |
| `MWL_FulingTemple2` | Location | 10 | Shrine |
| `MWL_FulingTemple3` | Location | 20 | Shrine |
| `MWL_FulingTemple4` | Location | 10 |  |
| `MWL_FulingTemple5` | Location | 15 |  |
| `MWL_FulingTempleBroken1` | Location | 10 |  |
| `MWL_FulingTower1` | Location | 20 | Shrine |
| `MWL_FulingVillage1` | Location | 15 |  |
| `MWL_FulingVillage2` | Location | 15 |  |
| `MWL_FulingWall1` | Location | 20 |  |
| `MWL_GoblinFort1` | Location | 10 |  |
| `MWL_MinddripHallow1` | Location | 15 |  |
| `MWL_PlainsArena2` | Location | 10 | Shrine |
| `MWL_PlainsOracle1` | Location | 10 | Shrine |
| `MWL_PlainsPillar1` | Location | 15 |  |
| `MWL_RockGarden1` | Location | 15 | Shrine |
| `MWL_StoneTopHouse1` | Location | 15 |  |

## Mistlands

| Name | Type | Per world | Notes |
|---|---|---:|---|
| `MWL_Port3` | Port | 10 |  |
| `MWL_MistlandsBlacksmith1` | Blacksmith | 5 | Dvalin |
| `MWL_MistTrainer1` | Trainer | 5 | Sigrun |
| `MWL_AncientShrine1` | Location | 15 | Shrine, Waystone |
| `MWL_DvergrEitrSingularity1` | Location | 25 |  |
| `MWL_DvergrHouse1` | Location | 20 | Shrine, Waystone |
| `MWL_DvergrHouseWood1` | Location | 10 |  |
| `MWL_DvergrHouseWood2` | Location | 10 |  |
| `MWL_DvergrKnowledgeExtractor1` | Location | 15 |  |
| `MWL_MarbleCage1` | Location | 10 |  |
| `MWL_MarbleCliffAltar1` | Location | 10 |  |
| `MWL_MarbleHome1` | Location | 10 |  |
| `MWL_MarbleHome2` | Location | 10 |  |
| `MWL_MarbleJail1` | Location | 10 |  |
| `MWL_MistFort2` | Location | 20 |  |
| `MWL_MistHut1` | Location | 25 |  |
| `MWL_MistHut2` | Location | 15 |  |
| `MWL_MistPond1` | Location | 10 | Waystone |
| `MWL_MistShrine1` | Location | 15 | Shrine |
| `MWL_MistTower1` | Location | 20 | Shrine |
| `MWL_MistTower2` | Location | 25 | Shrine |
| `MWL_MistWall1` | Location | 15 |  |
| `MWL_MistWorkshop1` | Location | 25 | Shrine |
| `MWL_SecretRoom1` | Location | 15 |  |

## Ashlands

| Name | Type | Per world | Notes |
|---|---|---:|---|
| `MWL_Port5` | Port | 3 |  |
| `MWL_AshlandsFort1` | Location | 5 |  |
| `MWL_AshlandsFort2` | Location | 5 |  |
| `MWL_AshlandsFort3` | Location | 5 |  |
| `MWL_AshlandsFort4` | Location | 5 |  |
| `MWL_AshTower1` | Location | 5 |  |
| `MWL_AshWallPost1` | Location | 5 |  |

## Ocean

| Name | Type | Per world | Notes |
|---|---|---:|---|
| `MWL_OceanTavern1` | Trader | 5 | Bjorn |

