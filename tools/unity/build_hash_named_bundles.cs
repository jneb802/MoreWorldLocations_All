// Builds named MWL bundles so their dependencies use Valheim's own bundle names.
// The rip project assigns many vanilla assets to "valheimendgame_shared_<hash>" bundles.
// A normal build then makes MWL bundles depend on bundles that the game does not have.
// This script builds the targets plus their dependency bundles under the original
// "<hash>" names, into a separate output folder. It does not change bundle assignments.
// Ship only the target bundles; the dependency bundles are the game's own.
//
// Run in the open rip Editor:
//   unity command eval_file --project-path <rip> --file <this file> --json
// The call reports a 5 s main-thread timeout, but the build continues.
// Wait for AssetBundles/mwl-hashnames/build-done.txt.
// Set DRY to true to print the plan without building.
bool DRY = false;
string[] targets = new string[] { "mwl_stonetowerruins1", "mwl_ruinedroottower5", "bfd_modular12_solution", "bfd_modular14" };
string outDir = "AssetBundles/mwl-hashnames/StandaloneWindows";
const string prefix = "valheimendgame_shared_";
System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<string>> bundles = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<string>>();
System.Text.StringBuilder sb = new System.Text.StringBuilder();
System.Collections.Generic.HashSet<string> targetSet = new System.Collections.Generic.HashSet<string>(targets);
foreach (string t in targets) {
  string[] paths = UnityEditor.AssetDatabase.GetAssetPathsFromAssetBundle(t);
  if (paths.Length == 0) return "ERROR: empty or unknown bundle " + t;
  bundles[t] = new System.Collections.Generic.List<string>(paths);
  System.Collections.Generic.HashSet<string> depBundles = new System.Collections.Generic.HashSet<string>();
  foreach (string d in UnityEditor.AssetDatabase.GetDependencies(paths, true)) {
    string b = UnityEditor.AssetDatabase.GetImplicitAssetBundleName(d);
    if (string.IsNullOrEmpty(b) || b == t) continue;
    depBundles.Add(b);
  }
  sb.AppendLine("TARGET " + t + " assets=" + paths.Length + " deps=" + string.Join(",", depBundles));
  foreach (string b in depBundles) {
    if (targetSet.Contains(b)) continue;
    string name = b.StartsWith(prefix) ? b.Substring(prefix.Length) : b;
    if (!bundles.ContainsKey(name)) bundles[name] = new System.Collections.Generic.List<string>(UnityEditor.AssetDatabase.GetAssetPathsFromAssetBundle(b));
  }
}
System.Collections.Generic.List<UnityEditor.AssetBundleBuild> builds = new System.Collections.Generic.List<UnityEditor.AssetBundleBuild>();
foreach (System.Collections.Generic.KeyValuePair<string, System.Collections.Generic.List<string>> kv in bundles) {
  UnityEditor.AssetBundleBuild abb = new UnityEditor.AssetBundleBuild();
  abb.assetBundleName = kv.Key; abb.assetNames = kv.Value.ToArray();
  builds.Add(abb);
  sb.AppendLine("BUILD " + kv.Key + " assets=" + kv.Value.Count);
}
if (DRY) return sb.ToString();
System.IO.Directory.CreateDirectory(outDir);
System.IO.File.Delete(outDir + "/../build-done.txt");
UnityEngine.AssetBundleManifest m = UnityEditor.BuildPipeline.BuildAssetBundles(outDir, builds.ToArray(), UnityEditor.BuildAssetBundleOptions.None, UnityEditor.BuildTarget.StandaloneWindows);
System.IO.File.WriteAllText(outDir + "/../build-done.txt", (m == null ? "FAILED" : "OK") + " " + System.DateTime.Now.ToString("o") + "\n" + sb.ToString());
return m == null ? "FAILED" : "OK";
