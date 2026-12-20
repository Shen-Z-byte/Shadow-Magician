using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ShadowRepairer.Editor
{
    // Profiles are authored in metres on the projection screen, relative to its centre.
    // Each row gives a station along the shape and the two edges of its cross-section.
    internal static class SwallowGeometry
    {
        private static readonly Vector3[] Wing =
        {
            new(.095f, -.13f, .32f), new(.30f, -.095f, .44f),
            new(.54f, -.085f, .59f), new(.68f, -.11f, .68f),
            new(.82f, .07f, .76f), new(.86f, .055f, .785f),
            new(1.02f, .30f, .87f), new(1.06f, .295f, .89f),
            new(1.24f, .57f, .965f), new(1.42f, .81f, 1.015f),
            new(1.60f, 1.035f, 1.045f)
        };

        private static readonly Vector3[] Body =
        {
            new(.855f, .116f, .126f), new(.72f, -.068f, .11f),
            new(.65f, -.136f, .155f), new(.54f, -.155f, .16f),
            new(.43f, -.145f, .14f), new(.29f, -.205f, .205f),
            new(.07f, -.22f, .22f), new(-.14f, -.195f, .195f),
            new(-.29f, -.145f, .145f), new(-.48f, -.10f, .10f)
        };

        private static readonly Vector3[] Streamer =
        {
            new(-.34f, -.005f, .117f), new(-.49f, -.005f, .168f),
            new(-.73f, -.005f, .288f), new(-.80f, .090f, .325f),
            new(-.96f, .27f, .41f), new(-1.15f, .46f, .509f),
            new(-1.32f, .575f, .585f)
        };

        // Scale both the pivot and the profile by their distance from the lamp.
        // Moving a part to another depth preserves the outline of the solved pose.
        internal static Vector3 Pivot(Vector2 centre, float z)
        {
            float scale = (z + 5f) / 10f;
            return new Vector3(centre.x * scale, 2.5f + centre.y * scale, z);
        }

        internal static Mesh Create(int part, Vector3 pivot)
        {
            var sections = new List<EnamelLoft.Section[]>();
            void Profile(Vector3[] rows, bool horizontal, bool mirror)
            {
                var strip = new EnamelLoft.Section[rows.Length];
                for (int i = 0; i < rows.Length; i++)
                {
                    Vector3 row = rows[i];
                    Vector2 Point(float v)
                    {
                        Vector2 p = horizontal ? new Vector2(row.x, v) : new Vector2(v, row.x);
                        if (mirror) p.x = -p.x;
                        return p;
                    }
                    strip[i] = new EnamelLoft.Section(Point(row.y), Point(row.z),
                        Mathf.InverseLerp(rows[0].x, rows[rows.Length-1].x, row.x), mirror);
                }
                sections.Add(strip);
            }
            if (part == 1)
            {
                Profile(Streamer, false, true);
                Profile(Streamer, false, false);
            }
            else if (part == 2) Profile(Body, false, false);
            else Profile(Wing, true, part == 0);
            return EnamelLoft.Create("Swallow", part, pivot, sections);
        }
    }

    internal static class EnamelLoft
    {
        internal readonly struct Section
        {
            internal readonly Vector2 a, b;
            internal readonly float t;
            internal readonly bool mirror;
            internal Section(Vector2 a, Vector2 b, float t, bool mirror = false)
            {
                this.a = a; this.b = b; this.t = t; this.mirror = mirror;
            }
        }

        internal static Mesh Create(string name, int part, Vector3 pivot, List<Section[]> strips, float maxDepth = .054f)
        {
            string path = $"Assets/ShadowRepairer/Art/Meshes/{name}_{part + 1}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = name + " " + (part + 1) };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvA, Vector2 uvB,
                Vector2 uvC, Vector2 uvD, bool mirror)
            {
                int k = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC); uvs.Add(uvD);
                triangles.Add(k); triangles.Add(mirror ? k + 2 : k + 1); triangles.Add(mirror ? k + 1 : k + 2);
                triangles.Add(k); triangles.Add(mirror ? k + 3 : k + 2); triangles.Add(mirror ? k + 2 : k + 3);
            }

            // Join six-sided sections to form two enamel faces with a raised central ridge.
            foreach (var profile in strips)
            {
                bool mirror = profile[0].mirror;
                var rings = new Vector3[profile.Length, 6];
                var uv = new Vector2[profile.Length, 6];
                for (int i = 0; i < profile.Length; i++)
                {
                    Section row = profile[i];
                    float depth = Mathf.Min(maxDepth, .018f + Vector2.Distance(row.a, row.b) * .12f);
                    for (int j = 0; j < 6; j++)
                    {
                        int edge = j < 3 ? j : 5 - j;
                        Vector2 pos = Vector2.Lerp(row.a, row.b, edge * .5f);
                        Vector3 local = SwallowGeometry.Pivot(pos, pivot.z) - pivot;
                        local.z = depth * (edge == 1 ? 1f : .61f) * (j < 3 ? -1f : 1f);
                        rings[i, j] = local;
                        uv[i, j] = new Vector2(edge * .5f, row.t);
                    }
                }
                for (int i = 1; i < profile.Length; i++)
                {
                    for (int j = 0; j < 6; j++)
                    {
                        int n = (j + 1) % 6;
                        Quad(rings[i-1,j], rings[i-1,n], rings[i,n], rings[i,j],
                            uv[i-1,j], uv[i-1,n], uv[i,n], uv[i,j], mirror);
                    }
                }
                for (int end = 0; end <= 1; end++)
                {
                    int i = end * (profile.Length - 1);
                    for (int j = 0; j < 2; j++)
                        Quad(rings[i,j], rings[i,5-j], rings[i,4-j], rings[i,j+1],
                            Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, mirror ^ (end == 1));
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
