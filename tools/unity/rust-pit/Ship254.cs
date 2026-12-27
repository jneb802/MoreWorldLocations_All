using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using U = UnityEngine.Object;

// Build the test bundle from the reviewed prefab. Keep the game references as Jotunn mocks.
public static class Ship254
{
    public static void Run()
    {
        Rust254.Verify();
        const string id = "MWL_RustPit1";
        const string address = "Assets/WarpProjects/More World Locations/Mistlands/" + id + ".prefab";
        string output = Environment.GetEnvironmentVariable("RUST_OUT") + "bundles";
        Directory.CreateDirectory(output);
        GameObject instance = U.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(address));
        instance.name = id;
        Location location = instance.GetComponent<Location>();
        location.m_interiorPrefab = null;
        if (location.m_hasInterior || location.m_exteriorRadius != 22 || !string.IsNullOrEmpty(location.m_discoverLabel))
            throw new Exception("Unexpected location settings");
        Transform[] mocks = instance.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("JVLmock_")).ToArray();
        if (mocks.Count(t => t.name.StartsWith("JVLmock_Spawner_")) != 6 || mocks.Count(t => t.name == "JVLmock_giant_sword1") != 1)
            throw new Exception("Check the sword and spawners");
        foreach (Transform original in mocks)
        {
            Transform mock = new GameObject(original.name).transform;
            mock.SetParent(original.parent, false);
            mock.localPosition = original.localPosition;
            mock.localRotation = original.localRotation;
            mock.localScale = original.localScale;
            mock.SetSiblingIndex(original.GetSiblingIndex());
            U.DestroyImmediate(original.gameObject);
        }
        if (instance.GetComponentsInChildren<Component>(true).Any(c => !(c is Transform || c is Location || c is TerrainModifier)))
            throw new Exception("Unexpected component");
        const string path = "Assets/Ship254/MWL_RustPit1.prefab";
        if (!AssetDatabase.IsValidFolder("Assets/Ship254")) AssetDatabase.CreateFolder("Assets", "Ship254");
        PrefabUtility.SaveAsPrefabAsset(instance, path);
        U.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        AssetBundleBuild build = new AssetBundleBuild { assetBundleName = "mwl_rustpit1", assetNames = new[]{path}, addressableNames = new[]{address} };
        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(output, new[]{build}, BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows);
        if (!manifest || manifest.GetAllDependencies(build.assetBundleName).Length != 0) throw new Exception("Bundle failed");
        File.WriteAllText(Environment.GetEnvironmentVariable("RUST_OUT") + "audit.txt", mocks.Length + " mocks, no dependencies");
    }
}
