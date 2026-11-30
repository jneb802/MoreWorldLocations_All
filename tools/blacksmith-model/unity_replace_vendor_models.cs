// Unity CLI eval_file script for the Valheim rip project.
// Replaces the active HaldorTheTrader model on the four MWL blacksmith vendor
// prefabs with the dwarf blacksmith model in that vendor's colour. Keeps the
// Animator controller (Jotunn mock of Haldor's), LookAt and LOD settings, and
// leaves the Trader, ZNetView, collider and the inactive child untouched.
string dir = "Assets/WarpProjects/MoreWorldTraders/VendorModel/Blacksmith";
string[][] vendors = new string[][] {
    new string[] { "MWL_BlackForestBlacksmith1_Vendor", "Red" },   // Volund
    new string[] { "MWL_BlackForestBlacksmith2_Vendor", "Gray" },  // Sindri
    new string[] { "MWL_MountainsBlacksmith1_Vendor", "White" },   // Thorgrim
    new string[] { "MWL_MistlandsBlacksmith1_Vendor", "Black" },   // Dvalin
};
System.Text.StringBuilder log = new System.Text.StringBuilder();
UnityEngine.GameObject model = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dir + "/Blacksmith.fbx");
UnityEngine.Avatar avatar = null;
foreach (UnityEngine.Object o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(dir + "/Blacksmith.fbx")) if (o is UnityEngine.Avatar) avatar = (UnityEngine.Avatar)o;
UnityEngine.Material hammerMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(dir + "/Materials/MWL_Blacksmith_Hammer_mat.mat");

foreach (string[] v in vendors)
{
    string path = "Assets/WarpProjects/MoreWorldTraders/Vendors/" + v[0] + ".prefab";
    UnityEngine.Material bodyMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(dir + "/Materials/MWL_Blacksmith_" + v[1] + "_mat.mat");
    UnityEngine.GameObject root = UnityEditor.PrefabUtility.LoadPrefabContents(path);

    UnityEngine.Transform existing = root.transform.Find("Blacksmith");
    UnityEngine.Transform old = null;
    foreach (UnityEngine.Transform t in root.transform) if (t.name == "HaldorTheTrader" && t.gameObject.activeSelf) old = t;
    if (existing != null || old == null) { log.Append(v[0]).Append(": skipped (already replaced or no active HaldorTheTrader)\n"); UnityEditor.PrefabUtility.UnloadPrefabContents(root); continue; }

    UnityEngine.GameObject smith = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(model, root.transform);
    smith.name = "Blacksmith";
    smith.transform.SetSiblingIndex(old.GetSiblingIndex());
    smith.transform.localPosition = old.localPosition;
    smith.transform.localRotation = old.localRotation;
    smith.transform.localScale = UnityEngine.Vector3.one;
    smith.layer = old.gameObject.layer;
    foreach (UnityEngine.Transform t in smith.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.layer = old.gameObject.layer;

    UnityEngine.Animator oldAnim = old.GetComponent<UnityEngine.Animator>();
    UnityEngine.Animator anim = smith.GetComponent<UnityEngine.Animator>();
    if (anim == null) anim = smith.AddComponent<UnityEngine.Animator>();
    anim.runtimeAnimatorController = oldAnim.runtimeAnimatorController;
    anim.avatar = avatar;
    anim.cullingMode = oldAnim.cullingMode;
    anim.updateMode = oldAnim.updateMode;
    anim.applyRootMotion = oldAnim.applyRootMotion;

    UnityEngine.Component oldLook = old.GetComponent("LookAt");
    UnityEngine.Component look = smith.AddComponent(oldLook.GetType());
    UnityEditor.EditorUtility.CopySerialized(oldLook, look);

    UnityEngine.SkinnedMeshRenderer body = null; UnityEngine.MeshRenderer hammer = null;
    foreach (UnityEngine.SkinnedMeshRenderer s in smith.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) body = s;
    foreach (UnityEngine.MeshRenderer m in smith.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) hammer = m;
    UnityEngine.SkinnedMeshRenderer oldBody = null;
    foreach (UnityEngine.SkinnedMeshRenderer s in old.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true)) if (s.name == "Haldor") oldBody = s;
    UnityEngine.Material[] bodyMats = new UnityEngine.Material[body.sharedMaterials.Length];
    for (int i = 0; i < bodyMats.Length; i++) bodyMats[i] = bodyMat;
    body.sharedMaterials = bodyMats;
    body.updateWhenOffscreen = oldBody.updateWhenOffscreen;
    body.quality = oldBody.quality;
    body.shadowCastingMode = oldBody.shadowCastingMode;
    body.receiveShadows = oldBody.receiveShadows;
    hammer.sharedMaterial = hammerMat;
    hammer.shadowCastingMode = oldBody.shadowCastingMode;
    hammer.receiveShadows = oldBody.receiveShadows;

    UnityEngine.LODGroup oldLod = old.GetComponent<UnityEngine.LODGroup>();
    UnityEngine.LOD[] oldLods = oldLod.GetLODs();
    UnityEngine.LODGroup lod = smith.AddComponent<UnityEngine.LODGroup>();
    lod.fadeMode = oldLod.fadeMode;
    lod.SetLODs(new UnityEngine.LOD[] { new UnityEngine.LOD(oldLods[oldLods.Length - 1].screenRelativeTransitionHeight, new UnityEngine.Renderer[] { body, hammer }) });
    lod.RecalculateBounds();

    log.Append(v[0]).Append(": ").Append(v[1]).Append(" oldLODs=").Append(oldLods.Length).Append(" cull=").Append(oldLods[oldLods.Length - 1].screenRelativeTransitionHeight)
       .Append(" bodyBones=").Append(body.bones.Length).Append(" hammerParent=").Append(hammer.transform.parent.name).Append("\n");

    UnityEngine.Object.DestroyImmediate(old.gameObject);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
