using MysteryHunt.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace MysteryHunt.Gameplay
{
    /// <summary>Convierte las piezas de los datos en mallas de Unity.</summary>
    public static class MeshAssembler
    {
        public static void AddPiece(MeshBuilder builder, string shape, float[] pos, float[] size, float[] rot, float radius, int maxSteps, int sides)
        {
            Vector3 p = GameContent.ToVector(pos);
            Vector3 s = GameContent.ToVector(size);
            Vector3 r = GameContent.ToVector(rot);
            builder.SetRotation(r.x, r.y, r.z);
            if (shape == "cyl")
            {
                builder.AddCylinder(p.x, p.y, p.z, s.x, s.z, s.y, sides);
            }
            else
            {
                int steps = Mathf.Min(maxSteps, MeshBuilder.StepsFor(radius));
                builder.AddBox(p.x, p.y, p.z, s.x, s.y, s.z, radius, steps);
            }
        }

        public static Mesh ToMesh(MeshBuilder builder, string name)
        {
            Vector3[] vertices = new Vector3[builder.VertexCount];
            Vector3[] normals = new Vector3[builder.VertexCount];
            Vector2[] uvs = new Vector2[builder.VertexCount];
            for (int i = 0; i < builder.VertexCount; i++)
            {
                vertices[i] = new Vector3(builder.Positions[i * 3], builder.Positions[i * 3 + 1], builder.Positions[i * 3 + 2]);
                normals[i] = new Vector3(builder.Normals[i * 3], builder.Normals[i * 3 + 1], builder.Normals[i * 3 + 2]);
                uvs[i] = new Vector2(builder.Uvs[i * 2], builder.Uvs[i * 2 + 1]);
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            if (builder.VertexCount > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = builder.Triangles.ToArray();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static MeshRenderer CreateRenderer(string name, Transform parent, Mesh mesh, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }
    }
}
