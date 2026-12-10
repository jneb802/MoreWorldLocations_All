# Prefab rules for MWL locations and dungeon rooms

These rules apply to every location and dungeon room prefab that MWL ships in an asset bundle.

## RandomSpawn off objects must not point at a JVLmock_ object

`RandomSpawn` has a field `m_OffObject`. When the roll succeeds, Valheim turns the off object off. After the location or room spawns, `RandomSpawn.Reset()` turns the off object off again.

Do not set `m_OffObject` to a `JVLmock_` object or to an object inside one.

- Cause: when MWL registers a prefab, Jotunn changes every reference to a `JVLmock_` object into a reference to the registered prefab with the same name. Then it replaces the mock with a copy of that prefab. `m_OffObject` then points at the registered prefab, not at the copy in the location.
- Effect: after every spawn, `RandomSpawn.Reset()` turns the registered prefab off. Every later copy of that prefab is created inactive. For `MWL_StoneCircle1` the registered `MWL_Waystone` went off. Locations with a waystone then failed in `ZoneSystem.SpawnLocation` and spawned again on each zone load (issue #173).

### What to do

1. Make a plain empty GameObject at the position of the mock. Give it the same parent as the mock.
2. Name it `Random<Thing>`, for example `RandomWaystone` or `RandomFloor`. Do not start the name with `JVLmock_`.
3. Do not add a `RandomSpawn` or any other component to it.
4. Move the mock into it. Set the mock's local position to zero.
5. Set `m_OffObject` to the new parent object.

Example from `MWL_StoneCircle1`:

```
MWL_StoneCircle1
├── RandomShrine            RandomSpawn, m_OffObject = RandomWaystone
│   └── JVLmock_MWL_Shrine
└── RandomWaystone          no components except Transform
    └── JVLmock_MWL_Waystone
```

### Limit: an inactive parent does not stop a network object

`ZoneSystem.SpawnLocation` and `DungeonGenerator` spawn each object that has a `ZNetView` when that object's own `activeSelf` is true. They do not check the parent. When the off object is a parent of a network prefab (a waystone, a chest), the network prefab still spawns when the roll turns the parent off.

- The parent does hide objects that have no `ZNetView`, for example floor pieces in a dungeon room.
- For `MWL_StoneCircle1` the waystone spawns every time. The shrine still spawns on its roll.

### A RandomSpawn on a mock does nothing

Jotunn replaces a `JVLmock_` object with a copy of the registered prefab. A `RandomSpawn` on the mock object, and its `m_OffObject` value, are removed with it. The copy uses the settings of the registered prefab. Put a `RandomSpawn` that a room needs on a plain object, not on a mock.

## Check the bundles

Run this check after you build bundles and before a release. It fails when a `RandomSpawn.m_OffObject` points at a `JVLmock_` object.

```
uv run --with UnityPy python tools/check_mock_off_objects.py plugins/Bundles "More World Locations_AIO/assets"
```

Exit code 0 means no findings. Exit code 1 lists each bundle, the `RandomSpawn` object and its off object.
