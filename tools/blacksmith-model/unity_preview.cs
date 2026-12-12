// Unity CLI eval_file script: renders the blacksmith vendors with Haldor's clips
// sampled at a few times, from four sides, into one contact sheet PNG.
// Output: ~/Downloads/mwl-blacksmith-models/unity-preview/<vendor>.png
string outDir = System.Environment.GetEnvironmentVariable("HOME") + "/Downloads/mwl-blacksmith-models/unity-preview";
System.IO.Directory.CreateDirectory(outDir);
string[] vendors = new string[] { "MWL_BlackForestBlacksmith1_Vendor", "MWL_BlackForestBlacksmith2_Vendor", "MWL_MountainsBlacksmith1_Vendor", "MWL_MistlandsBlacksmith1_Vendor" };
string[][] poses = new string[][] { new string[]{"Idle","0"}, new string[]{"Idle","1.5"}, new string[]{"Greet","0.6"}, new string[]{"Greet","1.0"}, new string[]{"Greet","1.6"}, new string[]{"Talk","1.0"}, new string[]{"Trade","1.0"}, new string[]{"Deal","1.0"} };
float[] angles = new float[] { 0f, 90f, 180f, 270f };
int cell = 320;
System.Text.StringBuilder log = new System.Text.StringBuilder();
UnityEngine.SceneManagement.Scene scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
UnityEngine.GameObject lightGo = new UnityEngine.GameObject("light"); UnityEngine.Light light = lightGo.AddComponent<UnityEngine.Light>(); light.type = UnityEngine.LightType.Directional; light.intensity = 1.2f; lightGo.transform.rotation = UnityEngine.Quaternion.Euler(40f, 150f, 0f);
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);
UnityEngine.GameObject camGo = new UnityEngine.GameObject("cam"); UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.55f, 0.57f, 0.6f); cam.fieldOfView = 30f;
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
UnityEngine.RenderTexture rt = new UnityEngine.RenderTexture(cell, cell, 24); cam.targetTexture = rt;
foreach (string vn in vendors)
{
    UnityEngine.GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/WarpProjects/MoreWorldTraders/Vendors/" + vn + ".prefab");
    UnityEngine.GameObject go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(prefab);
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    UnityEngine.Transform smith = go.transform.Find("Blacksmith");
    UnityEngine.Animator anim = smith.GetComponent<UnityEngine.Animator>();
    // Preview only: swap the Jotunn mock shader for Standard so it draws in the Editor.
    foreach (UnityEngine.Renderer r in smith.GetComponentsInChildren<UnityEngine.Renderer>()) { UnityEngine.Material[] ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { UnityEngine.Material m = new UnityEngine.Material(UnityEngine.Shader.Find("Standard")); m.mainTexture = ms[i].GetTexture("_MainTex"); m.SetFloat("_Glossiness", 0.1f); ms[i] = m; } r.sharedMaterials = ms; }
    UnityEngine.SkinnedMeshRenderer body = smith.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>();
    UnityEngine.Mesh baked = new UnityEngine.Mesh();
    UnityEngine.GameObject bakedGo = new UnityEngine.GameObject("baked");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(bakedGo, scene);
    bakedGo.AddComponent<UnityEngine.MeshFilter>().sharedMesh = baked;
    bakedGo.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials = body.sharedMaterials;
    body.enabled = false;
    UnityEngine.Texture2D sheet = new UnityEngine.Texture2D(cell * angles.Length, cell * poses.Length, UnityEngine.TextureFormat.RGB24, false);
    UnityEditor.Animations.AnimatorController ctrl = (UnityEditor.Animations.AnimatorController)anim.runtimeAnimatorController;
    for (int p = 0; p < poses.Length; p++)
    {
        UnityEngine.AnimationClip clip = null;
        foreach (UnityEngine.AnimationClip c in ctrl.animationClips) if (c.name == poses[p][0]) clip = c;
        clip.SampleAnimation(smith.gameObject, float.Parse(poses[p][1], System.Globalization.CultureInfo.InvariantCulture));
        smith.localPosition = UnityEngine.Vector3.zero; smith.localRotation = UnityEngine.Quaternion.identity;
        // The Editor does not re-skin a SkinnedMeshRenderer between renders in one call,
        // so draw a baked copy of the sampled pose instead.
        body.BakeMesh(baked, true);
        bakedGo.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
        UnityEngine.Bounds b = new UnityEngine.Bounds(go.transform.position + UnityEngine.Vector3.up * 0.85f, UnityEngine.Vector3.one);
        for (int a = 0; a < angles.Length; a++)
        {
            UnityEngine.Quaternion q = UnityEngine.Quaternion.Euler(8f, angles[a] + 180f, 0f);
            cam.transform.position = b.center - q * UnityEngine.Vector3.forward * 4.2f;
            cam.transform.rotation = q;
            cam.Render();
            UnityEngine.RenderTexture.active = rt;
            sheet.ReadPixels(new UnityEngine.Rect(0, 0, cell, cell), a * cell, (poses.Length - 1 - p) * cell);
        }
        UnityEngine.Transform hand = smith.GetComponentInChildren<UnityEngine.MeshRenderer>().transform.parent;
        log.Append(vn).Append(" ").Append(poses[p][0]).Append("@").Append(poses[p][1]).Append(" hand=").Append(hand.position.ToString("F2")).Append(" head=").Append(anim.GetBoneTransform(UnityEngine.HumanBodyBones.Head).position.ToString("F2")).Append("\n");
    }
    UnityEngine.RenderTexture.active = null;
    sheet.Apply();
    System.IO.File.WriteAllBytes(outDir + "/" + vn + ".png", sheet.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(go);
    UnityEngine.Object.DestroyImmediate(bakedGo);
}
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
rt.Release();
return log.ToString();
