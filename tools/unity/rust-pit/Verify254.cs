using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class Rust254
{
    // Test the reviewed asset again after mining and after losing each way out.
    public static void Verify()
    {
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "routes.txt"))
        {
            log.AutoFlush = true;
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/" + Id + ".prefab");
            root = ((GameObject)PrefabUtility.InstantiatePrefab(asset)).transform;
            bp = root.Find("Blueprint");
            InitWalk();
            Ground(grounds[0].Item2);
            Transform[] pieces = Pieces();
            foreach (Transform t in pieces.Where(t => t.name == "JVLmock_giant_sword1"))
                t.gameObject.SetActive(false);
            Transform[] wood = pieces.Where(t => t.name.Contains("wood_") || t.name.Contains("dvergr_pole") || t.name.Contains("groundtorch")).ToArray();
            foreach (Transform t in wood) t.gameObject.SetActive(false);
            Scan("mined-stone-only", .12f);
            foreach (Transform t in wood) t.gameObject.SetActive(true);
            // Close the main flight with a test wall from the front rim to the terraces.
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "test barrier";
            wall.transform.position = W(-9, -1, -9);
            wall.transform.localScale = V(.5f, 12, 6);
            Scan("mined-wood-only", .12f);
            UnityEngine.Object.DestroyImmediate(wall);
            foreach (Transform t in pieces) t.gameObject.SetActive(true);
            foreach (int index in new[]{4, 5, 6, 7})
            {
                Ground(grounds[index].Item2, grounds[index].Item3, grounds[index].Item4);
                Scan(grounds[index].Item1, .12f);
            }
        }
    }
}
