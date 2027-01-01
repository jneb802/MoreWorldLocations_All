using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace More_World_Locations_AIO;

[HarmonyPatch]
internal static class InitialSnow
{
    private static readonly HashSet<ZoneSystem.ZoneLocation> Sites = new();
    private static readonly HashSet<DungeonDB.RoomData> Rooms = new();
    [ThreadStatic] private static DungeonGenerator? generator;

    internal static void Register(CustomLocation location)
    {
        if (ZoneManager.Instance.AddCustomLocation(location))
            Sites.Add(location.ZoneLocation);
    }

    internal static void Register(CustomRoom room)
    {
        if (DungeonManager.Instance.AddCustomRoom(room))
            Rooms.Add(room.RoomData);
    }

    private static bool KeepSnow(ZoneSystem.ZoneLocation location) =>
        !Sites.Contains(location) || (location.m_biome & Heightmap.Biome.DeepNorth) != 0;

    // A room can also be used outside its own location. Limit the change to
    // this exact generator during the synchronous call from SpawnLocation.
    private static void Generate(DungeonGenerator current, ZoneSystem.SpawnMode mode, ZoneSystem.ZoneLocation location)
    {
        DungeonGenerator? previous = generator;
        generator = KeepSnow(location) ? null : current;
        try { current.Generate(mode); }
        finally { generator = previous; }
    }

    private static bool KeepRoomSnow(DungeonGenerator current, DungeonDB.RoomData room) =>
        generator is null || !ReferenceEquals(current, generator) || !Rooms.Contains(room);

    [HarmonyTranspiler, HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
    private static IEnumerable<CodeInstruction> Exterior(IEnumerable<CodeInstruction> instructions) =>
        ReplaceInitialFlag(instructions, false);

    [HarmonyTranspiler, HarmonyPatch(typeof(DungeonGenerator), "PlaceRoom", new[] {
        typeof(DungeonDB.RoomData), typeof(Vector3), typeof(Quaternion), typeof(RoomConnection), typeof(ZoneSystem.SpawnMode) })]
    private static IEnumerable<CodeInstruction> Interior(IEnumerable<CodeInstruction> instructions) =>
        ReplaceInitialFlag(instructions, true);

    // Change only the boolean in the game's own preSnow write. An instance
    // list can also contain unrelated pieces created by another spawn hook.
    private static IEnumerable<CodeInstruction> ReplaceInitialFlag(IEnumerable<CodeInstruction> instructions, bool room)
    {
        List<CodeInstruction> code = new(instructions);
        FieldInfo flag = AccessTools.Field(typeof(ZDOVars), nameof(ZDOVars.s_preSnow));
        MethodInfo set = AccessTools.Method(typeof(ZDO), nameof(ZDO.Set), new[] { typeof(int), typeof(bool) });
        MethodInfo generate = AccessTools.Method(typeof(DungeonGenerator), nameof(DungeonGenerator.Generate),
            new[] { typeof(ZoneSystem.SpawnMode) });
        int write = code.FindIndex(instruction => instruction.LoadsField(flag)) + 1;
        int call = room ? -1 : code.FindIndex(instruction => instruction.Calls(generate));
        if (write == 0 || write + 1 >= code.Count || code[write].opcode != OpCodes.Ldc_I4_1 ||
            !code[write + 1].Calls(set) || (!room && (call < 0 || call >= write)))
        {
            Debug.LogWarning("MWL could not locate the initial snow flag. Keeping the game's snow behaviour.");
            return code;
        }

        // Argument 1 is the location or room. PlaceRoom also needs its generator.
        code[write] = new CodeInstruction(OpCodes.Ldarg_1);
        code.Insert(write + 1, CodeInstruction.Call(typeof(InitialSnow), room ? nameof(KeepRoomSnow) : nameof(KeepSnow)));
        if (room)
            code.Insert(write, new CodeInstruction(OpCodes.Ldarg_0));
        else
        {
            code[call] = CodeInstruction.Call(typeof(InitialSnow), nameof(Generate));
            code.Insert(call, new CodeInstruction(OpCodes.Ldarg_1));
        }
        return code;
    }
}
