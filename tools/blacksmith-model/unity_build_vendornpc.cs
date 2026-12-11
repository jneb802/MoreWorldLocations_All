// Unity CLI eval_file script: builds only the vendornpc bundle with the
// AssetBundle Browser's Build button method (single-bundle mode).
string target = "vendornpc";
System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
System.Type mainType = null;
foreach (System.Reflection.Assembly a in System.AppDomain.CurrentDomain.GetAssemblies()) { System.Type t = a.GetType("AssetBundleBrowser.AssetBundleBrowserMain"); if (t != null) mainType = t; }
UnityEditor.EditorWindow win = UnityEditor.EditorWindow.GetWindow(mainType);
object buildTab = mainType.GetField("m_BuildTab", F).GetValue(win);
object userData = buildTab.GetType().GetField("m_UserData", F).GetValue(buildTab);
System.Type dsType = null;
foreach (System.Reflection.Assembly a in System.AppDomain.CurrentDomain.GetAssemblies()) { System.Type t = a.GetType("AssetBundleBrowser.AssetBundleModel.Model"); if (t != null) dsType = t; }
object ds = dsType.GetProperty("DataSource", F).GetValue(null);
string[] names = (string[])ds.GetType().GetMethod("GetAllAssetBundleNames").Invoke(ds, null);
int idx = System.Array.IndexOf(names, target);
if (idx < 0) return "unknown bundle " + target;
System.Reflection.FieldInfo sel = userData.GetType().GetField("m_SelectedBundleIndex", F);
sel.SetValue(userData, idx + 1);
string settings = "target=" + userData.GetType().GetField("m_BuildTarget", F).GetValue(userData) + " compression=" + userData.GetType().GetField("m_Compression", F).GetValue(userData) + " out=" + userData.GetType().GetField("m_OutputPath", F).GetValue(userData) + " toggles=" + string.Join(",", (System.Collections.Generic.List<string>)userData.GetType().GetField("m_OnToggles", F).GetValue(userData));
if (names[(int)sel.GetValue(userData) - 1] != target) return "index mismatch";
// Assets assigned to vendornpc in the rip that MWL does not use yet (not referenced
// by any MWL code). Leave them out of this build and restore their assignment after.
string[] exclude = new string[] {
    "Assets/WarpProjects/MoreWorldTraders/Items/Scroll/MWL_Scroll.prefab",
    "Assets/WarpProjects/MoreWorldTraders/Items/Scroll/Scroll.png",
    "Assets/WarpProjects/MoreWorldTraders/Vendors/MWL_Cartographer_NPC1.prefab",
};
System.Collections.Generic.List<UnityEditor.AssetImporter> cleared = new System.Collections.Generic.List<UnityEditor.AssetImporter>();
foreach (string ex in exclude)
{
    UnityEditor.AssetImporter ai = UnityEditor.AssetImporter.GetAtPath(ex);
    if (ai != null && ai.assetBundleName == target) { ai.SetAssetBundleNameAndVariant("", ""); cleared.Add(ai); }
}
try { buildTab.GetType().GetMethod("ExecuteBuild", F).Invoke(buildTab, null); }
finally { foreach (UnityEditor.AssetImporter ai in cleared) ai.SetAssetBundleNameAndVariant(target, ""); UnityEditor.AssetDatabase.SaveAssets(); }
return "built " + target + " index=" + (idx + 1) + " " + settings + " excluded=" + cleared.Count;
