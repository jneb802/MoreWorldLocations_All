using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace More_World_Locations_AIO;

// Each world has its own file. Reopening a crossing clears assignments only.
internal sealed class BridgeLedger
{
    public Dictionary<long, string> Active = new();
    public Dictionary<string, Dictionary<long, int>> Helpers = new();
    public Dictionary<string, HashSet<long>> Paid = new();
    public Dictionary<string, Dictionary<long, int>> Due = new();

    internal static int Pay(float span) => 100 + 25 * (int)Math.Round(span, MidpointRounding.AwayFromZero);

    internal bool Assigned(long player, string id) => Active.TryGetValue(player, out string job) && job == id;

    internal void Clear(string id)
    {
        foreach (long player in Active.Keys.Where(p => Assigned(p, id)).ToList()) Active.Remove(player);
    }

    internal void Complete(string id, int pay, List<long> builders)
    {
        Clear(id);
        Helpers[id] = builders.GroupBy(p => p).ToDictionary(g => g.Key, g => g.Count());
        if (!Paid.ContainsKey(id)) Paid[id] = new();
        if (!Due.ContainsKey(id)) Due[id] = new();
        foreach (KeyValuePair<long, int> helper in Helpers[id])
            if (helper.Key != 0 && helper.Value * 5 >= builders.Count && !Paid[id].Contains(helper.Key))
                Due[id][helper.Key] = pay;
    }

    internal void Receipt(string id, long player)
    {
        if (Due.TryGetValue(id, out Dictionary<long, int> pending) && pending.Remove(player))
            Paid[id].Add(player);
    }

    internal static BridgeLedger Load(string path) => File.Exists(path)
        ? JsonConvert.DeserializeObject<BridgeLedger>(File.ReadAllText(path)) ?? throw new InvalidDataException(path)
        : new BridgeLedger();

    internal void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + ".new";
        File.WriteAllText(temp, JsonConvert.SerializeObject(this));
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }
}
