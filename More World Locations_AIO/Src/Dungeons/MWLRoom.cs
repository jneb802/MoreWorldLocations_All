using System.Collections.Generic;
using System.Reflection;
using Jotunn;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using SoftReferenceableAssets;
using UnityEngine;

namespace More_World_Locations_AIO.Dungeons;

public class MWLRoom
{
    public string Name { get; set; }
    public string AssetPath { get; set; }
    public int PlacementLimit { get; set; } = 0;
    public RoomConfig Config { get; set; }

    // A placeholder in the room bundle that has no JVLmock_ prefix, so Jotunn does not replace it.
    public string UnmarkedMock { get; set; }

    public void Register()
    {
        // Jotunn's AddCustomRoom rejects rooms whose ThemeName is neither a vanilla Room.Theme
        // value nor already in DungeonManager.themeList. The dungeon-exterior prefab's Theme
        // component is attached later when bfd_exterior resolves (too late for this check),
        // so we pre-register the theme name here to satisfy validation.
        EnsureThemeRegistered(Config.ThemeName);

        SoftReference<GameObject> softRef = AssetManager.Instance.GetSoftReference<GameObject>(Name);
        if (!softRef.IsValid)
        {
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogError(
                $"SoftReference invalid for room prefab: {Name}");
            return;
        }

        int placementLimit = PlacementLimit;
        string unmarkedMock = UnmarkedMock;
        AssetManager.Instance.ResolveMocksOnLoad<GameObject>(softRef, null, prefab =>
        {
            if (prefab == null) return;

            ResolveUnmarkedMock(prefab, unmarkedMock);

            if (placementLimit > 0 && prefab.GetComponent<RoomExtras>() == null)
            {
                RoomExtras extras = prefab.AddComponent<RoomExtras>();
                extras.PlacementLimit = placementLimit;
            }

        });

        CustomRoom customRoom = new CustomRoom(softRef, fixReference: true, Config);
        DungeonManager.Instance.AddCustomRoom(customRoom);
    }

    private static void ResolveUnmarkedMock(GameObject prefab, string mockName)
    {
        if (string.IsNullOrEmpty(mockName)) return;

        Transform mock = prefab.transform.Find(mockName);
        if (mock == null) return;

        mock.name = "JVLmock_" + mockName;
        prefab.FixReferences(recursive: true);
    }

    private static FieldInfo _themeListField;

    private static void EnsureThemeRegistered(string themeName)
    {
        if (string.IsNullOrEmpty(themeName)) return;
        if (CustomRoom.IsVanillaTheme(themeName)) return;

        if (_themeListField == null)
        {
            _themeListField = typeof(DungeonManager).GetField(
                "themeList", BindingFlags.Instance | BindingFlags.NonPublic);
        }
        if (_themeListField == null) return;

        List<string> themeList = _themeListField.GetValue(DungeonManager.Instance) as List<string>;
        if (themeList == null) return;

        if (!themeList.Contains(themeName)) themeList.Add(themeName);
    }
}
