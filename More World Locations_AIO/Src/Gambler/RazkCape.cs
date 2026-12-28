using System.IO;
using UnityEngine;

namespace More_World_Locations_AIO;

// The fitted cape is a custom cloth grid with fur tufts, weighted to chest and floor.
// Only the material comes from the Lox cape. Share the generated shape across all tables.
internal static class RazkCape
{
    private static Mesh? shape;

    internal static void Dress(Transform model)
    {
        Animator animator = model.GetComponentInChildren<Animator>(true);
        animator.avatar = ZNetScene.instance.GetPrefab("Goblin").GetComponentInChildren<Animator>(true).avatar;
        if (!shape) shape = Create();
        animator.transform.Find("Cape").GetComponent<SkinnedMeshRenderer>().sharedMesh = shape;
    }

    private static Mesh Create()
    {
        using BinaryReader data = new(typeof(RazkCape).Assembly.GetManifestResourceStream("RazkCape.bin")!);
        int count = data.ReadInt32();
        Vector3[] positions = new Vector3[count];
        Vector2[] uv = new Vector2[count];
        BoneWeight[] weights = new BoneWeight[count];
        for (int i = 0; i < count; ++i)
            positions[i] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
        for (int i = 0; i < count; ++i)
            uv[i] = new Vector2(data.ReadSingle(), data.ReadSingle());
        for (int i = 0; i < count; ++i)
        {
            float chest = data.ReadSingle();
            weights[i] = new BoneWeight { weight0 = chest, boneIndex1 = 1, weight1 = 1 - chest };
        }
        Matrix4x4[] bind = new Matrix4x4[2];
        for (int i = 0; i < bind.Length; ++i)
            for (int j = 0; j < 16; ++j)
                bind[i][j] = data.ReadSingle();
        int[] indices = new int[data.ReadInt32()];
        for (int i = 0; i < indices.Length; ++i) indices[i] = data.ReadUInt16();
        Mesh mesh = new() { name = "RazkCape", vertices = positions, uv = uv, triangles = indices,
            bindposes = bind, boneWeights = weights };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }
}
