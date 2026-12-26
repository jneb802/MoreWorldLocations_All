using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Run in a disposable copy of the Unity project after replacing the four models.
// -batchmode -executeMethod BuildVendorNpc.Run -quit
public static class BuildVendorNpc
{
    public static void Run()
    {
        const string bundle = "vendornpc";
        string output = Environment.GetEnvironmentVariable("VENDOR_OUTPUT");
        if (string.IsNullOrEmpty(output) || !Path.IsPathRooted(output))
            throw new ArgumentException("Set VENDOR_OUTPUT to an absolute directory.");

        string[] paths = AssetDatabase.GetAssetPathsFromAssetBundle(bundle)
            .Where(p => p.StartsWith("Assets/WarpProjects/MoreWorldTraders/Vendors/MWL_") &&
                (p.EndsWith("_Vendor.prefab") || p.EndsWith("_Trainer.prefab")))
            .OrderBy(p => p, StringComparer.Ordinal).ToArray();
        if (paths.Length != 11 || paths.Count(p => p.Contains("Blacksmith")) != 4)
            throw new InvalidOperationException("Unexpected vendor set");

        foreach (string path in paths)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (path.Contains("Blacksmith") && !root.transform.Find("Blacksmith"))
                    throw new InvalidOperationException("Missing dwarf on " + path);
                SerializedObject trader = new SerializedObject(root.GetComponent("Trader"));
                SerializedProperty items = trader.FindProperty("m_items");
                Debug.Log(path + " stock removed " + items.arraySize);
                if (items.arraySize == 0) continue;
                items.ClearArray();
                trader.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) throw new IOException(path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        Directory.CreateDirectory(output);
        AssetBundleBuild build = new AssetBundleBuild { assetBundleName = bundle, assetNames = paths };
        AssetBundleManifest result = BuildPipeline.BuildAssetBundles(output, new[] { build },
            BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows);
        if (!result || result.GetAllDependencies(bundle).Length != 0)
            throw new InvalidOperationException("Expected a standalone vendor bundle");
    }
}
