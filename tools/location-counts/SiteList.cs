using System;
using System.IO;
using System.Linq;
using BepInEx;
using UnityEngine;

// Test server plugin for count_sites.py. It writes every site of a new world to the file in SITE_LIST.
[BepInPlugin("warpalicious.SiteList", "SiteList", "1.0.0")]
public class SiteList : BaseUnityPlugin
{
    private readonly string path = Environment.GetEnvironmentVariable("SITE_LIST") ?? "";

    private void Update()
    {
        ZoneSystem zones = ZoneSystem.instance;
        if (path.Length == 0 || zones == null || !zones.LocationsGenerated || ZNet.World == null) return;
        string[] sites = zones.m_locationInstances.Values.Select(s => FormattableString.Invariant(
            $"{s.m_location.m_prefabName}\t{s.m_position.x:0.#}\t{s.m_position.z:0.#}")).ToArray();
        File.WriteAllLines(path + ".part", new[] { "seed\t" + ZNet.World.m_seedName }.Concat(sites));
        File.Move(path + ".part", path);
        enabled = false;
    }
}
