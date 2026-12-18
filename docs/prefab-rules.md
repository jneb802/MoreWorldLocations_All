# Prefab rules for MWL locations and dungeon rooms

These rules apply to every location and dungeon room prefab that MWL ships in an asset bundle.

## RandomSpawn off objects must not point at a JVLmock_ object

`RandomSpawn` has a field `m_OffObject`. When the roll succeeds, Valheim turns the off object off. After the location or room spawns, `RandomSpawn.Reset()` turns the off object off again.

Do not set `m_OffObject` to a `JVLmock_` object or to an object inside one.

- Cause: when MWL registers a prefab, Jotunn changes every reference to a `JVLmock_` object into a reference to the registered prefab with the same name. Then it replaces the mock with a copy of that prefab. `m_OffObject` then points at the registered prefab, not at the copy in the location.
- Effect: after every spawn, `RandomSpawn.Reset()` turns the registered prefab off. Every later copy of that prefab is created inactive. In MWL 5.2.5, `MWL_StoneCircle1` turned the registered `MWL_Waystone` off. Locations with a waystone then failed in `ZoneSystem.SpawnLocation` and spawned again on each zone load (issue #173).

What to do depends on the object that the roll must hide.

### Room parts with no ZNetView: put the mock in a plain parent

Use this for floor pieces, walls and other objects that have no `ZNetView`.

1. Make a plain empty GameObject at the position of the mock. Give it the same parent as the mock.
2. Name it `Random<Thing>`, for example `RandomFloor`. Do not start the name with `JVLmock_`.
3. Do not add a `RandomSpawn` or any other component to it.
4. Move the mock into it. Set the mock's local position to zero.
5. Set `m_OffObject` to the new parent object.

Example from `CD_Lower_Cell1`:

```
Blueprint
├── Random1                 RandomSpawn 50 %, m_OffObject = RandomFloor
│   ├── JVLmock_CD_kit_iron_floor_2x2
│   └── JVLmock_SunkenKit_int_floor_4x4
└── RandomFloor             no components except Transform
    └── JVLmock_SunkenKit_int_floor_4x4
```

### Network objects (with a ZNetView): do not use an off object

A parent object does not work for an object that has a `ZNetView`, for example a waystone, a shrine or a chest.

- Cause: `ZoneSystem.SpawnLocation` (`ZoneSystem.cs`, line 1689) and `DungeonGenerator` (`DungeonGenerator.cs`, line 698) spawn each object that has a `ZNetView` when that object's own `activeSelf` is true. They do not check its parents. An inactive parent does not stop the spawn.
- Effect: the network object spawns every time, whatever the roll.

Do not make an either/or choice between two network objects. Keep one of them, or give each its own `RandomSpawn` with no off object.

Changes made for issue #173:

- `MWL_StoneCircle1` keeps the shrine (`RandomShrine`, 50 %) and has no waystone.
- Underground Ruins rooms had a trap chest (`BFD_chest_spawner1`, it breaks open and leaves a TentaRoot spawner) and a loot chest at the same spot. Each spot now keeps one chest. The choice was random: Python `random.Random(173).choice(["trap", "loot"])` per spot, in this order.

| Room | Spot (local position) | Kept chest |
|---|---|---|
| `BFD_Modular2` | (0, -3, -2.25) | Loot (`TreasureChest_forestcrypt`) |
| `BFD_Modular5` | (2, -3, 3) | Loot (`BFD_chest_loot`) |
| `BFD_Modular5` | (2, -3, -3) | Loot (`BFD_chest_loot`) |
| `BFD_ModularEnd4` | (-1, -3, 0) | Trap (`BFD_chest_spawner1`) |
| `BFD_ModularEnd6` | (-1, -3, 0) | Loot (`BFD_chest_loot`) |
| `BFD_ModularEnd9` | (-1, -3, 0) | Trap (`BFD_chest_spawner1`) |
| `BFD_ModularEnd7` | (-1, -3, 0) | Loot (`BFD_chest_loot`) |

`BFD_ModularEnd7` is the seventh draw from the same sequence. Its `RandomSpawn` was on the trap chest mock, so both chests always spawned (see the next section).

### A RandomSpawn on a mock does nothing

Jotunn replaces a `JVLmock_` object with a copy of the registered prefab. A `RandomSpawn` on the mock object, and its `m_OffObject` value, are removed with it. The copy uses the settings of the registered prefab. Put a `RandomSpawn` that a location or room needs on a plain object, not on a mock.

- Effect: the roll never happens, and the off object always spawns. In MWL 5.2.5, `BFD_ModularEnd7` had a `RandomSpawn` (75 %) on `JVLmock_BFD_chest_spawner1` with `m_OffObject` = `BFD_chest_loot`. Every copy of the room had both chests at the same spot.

## Check the bundles

Run this check after you build bundles and before a release. It fails in two cases:

- A `RandomSpawn.m_OffObject` points at a `JVLmock_` object or at an object inside one.
- A `RandomSpawn` on a `JVLmock_` object, or inside one, has an `m_OffObject`.

```
uv run --with UnityPy python tools/check_mock_off_objects.py plugins/Bundles "More World Locations_AIO/assets"
```

Exit code 0 means no findings. Exit code 1 lists each bundle, the `RandomSpawn` object and its off object.
