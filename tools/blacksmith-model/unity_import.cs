// Unity CLI eval_file script for the Valheim rip project.
// Sets import settings for the blacksmith model and textures, builds the Humanoid
// Avatar with Haldor's bone mapping, and creates the body and hammer materials.
// unity command eval_file --project-path <rip> --file unity_import.cs --json
string dir = "Assets/WarpProjects/MoreWorldTraders/VendorModel/Blacksmith";
System.Text.StringBuilder log = new System.Text.StringBuilder();
UnityEditor.AssetDatabase.Refresh();

// Textures: keep the small, low-poly textures sharp and uncompressed.
foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new string[] { dir + "/Textures" }))
{
    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
    UnityEditor.TextureImporter ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
    ti.textureType = path.EndsWith("_Normal.png") ? UnityEditor.TextureImporterType.NormalMap : UnityEditor.TextureImporterType.Default;
    ti.sRGBTexture = path.EndsWith("_BaseColor.png");
    ti.filterMode = UnityEngine.FilterMode.Point;
    ti.mipmapEnabled = true;
    ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
    ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    ti.SaveAndReimport();
}

// Model: Humanoid Avatar from the T-pose rest pose, Haldor's bone mapping.
string fbx = dir + "/Blacksmith.fbx";
UnityEditor.ModelImporter mi = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(fbx);
mi.materialImportMode = UnityEditor.ModelImporterMaterialImportMode.None;
mi.importAnimation = false;
mi.importCameras = false;
mi.importLights = false;
mi.animationType = UnityEditor.ModelImporterAnimationType.Human;
mi.avatarSetup = UnityEditor.ModelImporterAvatarSetup.CreateFromThisModel;
mi.SaveAndReimport();

string[][] map = new string[][] {
    new string[]{"Hips","Hip"}, new string[]{"Spine","Spine0"}, new string[]{"Chest","Spine1"}, new string[]{"UpperChest","Spine2"},
    new string[]{"Head","Head"}, new string[]{"Jaw","Jaw"}, new string[]{"LeftEye","Cheak_l"}, new string[]{"RightEye","Cheak_r"},
    new string[]{"LeftUpperLeg","UpperLeg_l"}, new string[]{"RightUpperLeg","UpperLeg_r"}, new string[]{"LeftLowerLeg","LowerLeg_l"}, new string[]{"RightLowerLeg","LowerLeg_r"},
    new string[]{"LeftFoot","Foot_l"}, new string[]{"RightFoot","Foot_r"}, new string[]{"LeftToes","Foot2_l"}, new string[]{"RightToes","Foot2_r"},
    new string[]{"LeftShoulder","Shoulder_l"}, new string[]{"RightShoulder","Shoulder_r"}, new string[]{"LeftUpperArm","Upperarm_l"}, new string[]{"RightUpperArm","Upperarm_r"},
    new string[]{"LeftLowerArm","Underarm_l"}, new string[]{"RightLowerArm","Underarm_r"}, new string[]{"LeftHand","Wrist_l"}, new string[]{"RightHand","Wrist_r"},
};
System.Collections.Generic.List<UnityEngine.HumanBone> human = new System.Collections.Generic.List<UnityEngine.HumanBone>();
foreach (string[] m in map) { UnityEngine.HumanBone hb = new UnityEngine.HumanBone(); hb.humanName = m[0]; hb.boneName = m[1]; hb.limit = new UnityEngine.HumanLimit(); hb.limit.useDefaultValues = true; human.Add(hb); }
string[] sides = new string[] { "Left", "Right" };
string[][] fingers = new string[][] { new string[]{"Thumb","Thumb"}, new string[]{"Index","Index"}, new string[]{"Middle","Middle"}, new string[]{"Ring","Ring"}, new string[]{"Little","Pinky"} };
string[] parts = new string[] { "Proximal", "Intermediate", "Distal" };
foreach (string side in sides) foreach (string[] f in fingers) for (int i = 0; i < 3; i++)
{
    UnityEngine.HumanBone hb = new UnityEngine.HumanBone();
    hb.humanName = side + " " + f[0] + " " + parts[i];
    hb.boneName = f[1] + (i + 1) + (side == "Left" ? "_l" : "_r");
    hb.limit = new UnityEngine.HumanLimit(); hb.limit.useDefaultValues = true;
    human.Add(hb);
}
UnityEngine.HumanDescription hd = mi.humanDescription;
hd.human = human.ToArray();
mi.humanDescription = hd;
mi.autoGenerateAvatarMappingIfUnspecified = false;
mi.SaveAndReimport();

UnityEngine.Avatar avatar = null;
foreach (UnityEngine.Object o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbx)) if (o is UnityEngine.Avatar) avatar = (UnityEngine.Avatar)o;
log.Append("avatar=").Append(avatar ? avatar.name : "null").Append(" human=").Append(avatar && avatar.isHuman).Append(" valid=").Append(avatar && avatar.isValid).Append(" skeleton=").Append(hd.skeleton.Length).Append("\n");

// Materials: same shader setup as Haldor (Jotunn mock of Valheim's Custom/Creature).
UnityEngine.Material haldor = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Characters/TraderHaldor/Model/JVLmock_Haldor_mat.mat");
string matDir = dir + "/Materials";
if (!UnityEditor.AssetDatabase.IsValidFolder(matDir)) UnityEditor.AssetDatabase.CreateFolder(dir, "Materials");
string[] sets = new string[] { "Red", "Gray", "White", "Black", "Hammer" };
foreach (string set in sets)
{
    string prefix = set == "Hammer" ? "Hammer" : "Blacksmith_" + set;
    string matPath = matDir + "/" + (set == "Hammer" ? "MWL_Blacksmith_Hammer_mat" : "MWL_Blacksmith_" + set + "_mat") + ".mat";
    UnityEngine.Material mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
    if (mat == null) { mat = new UnityEngine.Material(haldor); UnityEditor.AssetDatabase.CreateAsset(mat, matPath); }
    else { mat.shader = haldor.shader; mat.CopyPropertiesFromMaterial(haldor); }
    mat.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dir + "/Textures/" + prefix + "_BaseColor.png"));
    mat.SetTexture("_BumpMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dir + "/Textures/" + prefix + "_Normal.png"));
    mat.SetTexture("_MetallicGlossMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(dir + "/Textures/" + prefix + "_Metallic.png"));
    mat.SetTexture("_EmissionMap", null);
    mat.SetColor("_EmissionColor", UnityEngine.Color.black);
    mat.DisableKeyword("_EMISSION");
    mat.DisableKeyword("_ALPHATEST_ON");
    mat.SetFloat("_Cutoff", 0f);
    UnityEditor.EditorUtility.SetDirty(mat);
    log.Append(matPath).Append(" main=").Append(mat.GetTexture("_MainTex")).Append(" kw=").Append(string.Join(",", mat.shaderKeywords)).Append("\n");
}
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
