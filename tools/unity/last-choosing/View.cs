using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
public static partial class Choosing258
{
    static Camera cam;
    static void Shot(string n, Vector3 from, Vector3 to, float fov = 60, float ortho = 0)
    {
        cam.transform.position = V(from.x, from.y, from.z);
        cam.transform.rotation = ortho > 0 ? Quaternion.LookRotation(Vector3.down, Vector3.forward)
                                           : Quaternion.LookRotation(V(to.x, to.y, to.z) - cam.transform.position);
        cam.orthographic = ortho > 0;
        cam.orthographicSize = ortho > 0 ? ortho : 5;
        cam.fieldOfView = fov;
        if (n == "plan")
            RenderSettings.ambientLight = Color.gray;
        RenderSettings.fog = ortho <= 0;
        for (int i = 0; i < 3; i++)
            cam.Render();
        RenderTexture.active = cam.targetTexture;
        Texture2D t = new Texture2D(width, heightPx, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, width, heightPx), 0, 0);
        t.Apply();
        File.WriteAllBytes(D + n + ".jpg", t.EncodeToJPG(90));
        log.WriteLine("light in " + n + ": " + Ore47Game.Burn(t));
        U.DestroyImmediate(t);
        RenderTexture.active = null;
    }
}
