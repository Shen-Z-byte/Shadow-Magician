using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowRepairer.Editor
{
    public static class WorkshopArt
    {
        private const string MaterialFolder = "Assets/ShadowRepairer/Art/Materials";
        private const string MeshFolder = "Assets/ShadowRepairer/Art/Meshes";
        private const string Prefix = "WorkshopEnv_";
        private static readonly Quaternion VerticalFace = Quaternion.Euler(90, 0, 0);

        public static void Create(Transform parent, Material litTemplate, Material unlitTemplate)
        {
            EnsureFolder(MaterialFolder);
            EnsureFolder(MeshFolder);

            Transform previous = parent.Find("Workshop Environment");
            if (previous != null)
                UnityEngine.Object.DestroyImmediate(previous.gameObject);

            var root = new GameObject("Workshop Environment");
            root.transform.SetParent(parent, false);
            Palette colors = new Palette(litTemplate, unlitTemplate);
            using (var parts = new Shapes())
            {
                BuildRoom(new Batch(root.transform, "Architecture", parts, false), colors);
                BuildPanelFrame(new Batch(root.transform, "Projection Cabinet", parts), colors);
                BuildArchive(new Batch(root.transform, "Archive Wall", parts), colors);
                BuildMechanism(new Batch(root.transform, "Regulator Wall", parts), colors);
                BuildLamps(new Batch(root.transform, "Wall Lamps", parts), root.transform, colors);
            }
        }

        private static void BuildRoom(Batch room, Palette colors)
        {
            room.Box(colors.Steel, -.80f, -.17f, -.2f, 16.1f, .3f, 13.2f);
            for (int row = 0; row < 19; row++)
            {
                float z = -6.43f + row * .70f;
                float jointA = -4.6f + (row % 3) * .66f;
                float jointB = -.17f + ((row + 1) % 3) * .91f;
                float[] ends = { -8.75f, jointA, jointB, 7.25f };
                for (int segment = 0; segment < 3; segment++)
                {
                    float start = ends[segment];
                    float end = ends[segment + 1];
                    Material wood = colors.Floor[(row * 5 + segment * 7) % colors.Floor.Length];
                    room.Box(wood, (start + end) * .5f, -.031f, z, end - start - .020f, .058f, .682f);
                }
            }

            room.Box(colors.Shadow, -1.34f, 3.257f, 5.68f, 14.1f, 6.55f, .55f);
            for (int board = 0; board < 25; board++)
            {
                float x = -8.00f + board * .565f;
                Material wood = colors.Wall[(board * 5 + board / 3) % colors.Wall.Length];
                room.Box(wood, x, 3.257f, 5.353f, .551f, 6.52f, .105f);
            }

            room.Box(colors.Wall[0], 5.64f, 3.28f, 3.65f, .32f, 6.58f, 3.86f);
            room.Box(colors.Shadow, -8.32f, 3.28f, .23f, .21f, 6.58f, 10.71f);
            for (int board = 0; board < 18; board++)
            {
                float z = -4.84f + board * .605f;
                room.Box(colors.Wall[board % colors.Wall.Length], -8.16f, 3.28f, z, .13f, 6.58f, .591f);
            }

            room.Box(colors.Timber, -1.34f, 5.14f, 5.30f, 14.08f, .28f, .45f, true);
            room.Box(colors.Timber, -1.34f, .23f, 5.25f, 14.08f, .45f, .18f, true);
            room.Box(colors.Rail, -1.34f, .42f, 5.135f, 14.08f, .045f, .05f);
            room.Box(colors.Timber, 5.45f, .18f, 3.65f, .10f, .34f, 3.85f, true);
            room.Box(colors.Timber, -8.06f, .18f, .22f, .10f, .34f, 10.6f, true);
            room.Box(colors.Timber, -8.06f, 5.14f, .22f, .24f, .28f, 10.6f, true);
            room.Box(colors.Shadow, -1.34f, 6.56f, .34f, 14.1f, .18f, 10.5f);
            room.Box(colors.Shadow, 4.48f, 3.26f, 5.24f, .30f, 6.53f, .37f, true);
            room.Box(colors.Rail, 4.49f, 2.56f, 5.037f, .034f, 5.04f, .042f);
            foreach (float x in new[] { -7.73f, -2.61f, 2.61f })
            {
                room.Box(colors.Timber, x, 3.25f, 5.24f, .22f, 6.51f, .27f, true);
                room.Box(colors.Rail, x, 2.55f, 5.091f, .035f, 4.89f, .030f);
            }

            for (int i = 0; i < 5; i++)
            {
                float x = -7.45f + i * 2.82f;
                room.Box(colors.Steel, x, .040f, 4.73f, .72f, .060f, .35f, true);
                for (int slot = 0; slot < 5; slot++)
                    room.Box(colors.Shadow, x - .24f + slot * .12f, .073f, 4.73f, .057f, .010f, .24f, true);
            }
            room.Save();
        }

        private static void BuildPanelFrame(Batch frame, Palette colors)
        {
            Frame(frame, colors.Shadow, 2.50f, 2.065f, .302f, 5.189f, .244f);
            Frame(frame, colors.Timber, 2.50f, 2.073f, .259f, 5.098f, .232f);
            Frame(frame, colors.Rail, 2.50f, 2.081f, .174f, 4.984f, .105f);
            Frame(frame, colors.Brass, 2.50f, 2.069f, .032f, 4.953f, .056f);
            Frame(frame, colors.BrassDark, 2.50f, 2.281f, .041f, 4.988f, .070f);
            Frame(frame, colors.Shadow, 2.50f, 2.189f, .024f, 4.930f, .018f);

            for (int tick = -13; tick <= 13; tick++)
            {
                float x = tick * .148f;
                bool major = tick % 4 == 0;
                float h = major ? .056f : .033f;
                Material mark = major ? colors.Brass : colors.BrassDark;
                frame.Box(mark, x, 4.625f, 4.919f, major ? .015f : .010f, h, .012f);
                frame.Box(mark, x, .372f, 4.919f, major ? .015f : .010f, h, .012f);
                if (tick % 2 == 0)
                {
                    float y = 2.50f + x;
                    frame.Box(mark, -2.125f, y, 4.919f, h, .012f, .012f);
                    frame.Box(mark, 2.125f, y, 4.919f, h, .012f, .012f);
                }
            }

            foreach (float signX in new[] { -1f, 1f })
            foreach (float signY in new[] { -1f, 1f })
            {
                float x = 2.194f * signX;
                float y = 2.50f + 2.194f * signY;
                frame.Box(colors.BrassDark, x, y, 4.920f, .240f, .240f, .045f, true);
                frame.Box(colors.Shadow, x, y, 4.893f, .148f, .148f, .012f, true, 45f);
                frame.Box(colors.Brass, x, y, 4.879f, .109f, .109f, .014f, true, 45f);
                Fastener(frame, colors, x, y, 4.870f, .036f);
                frame.Box(colors.BrassDark, x - signX * .252f, y, 4.919f, .36f, .032f, .027f, true);
                frame.Box(colors.BrassDark, x, y - signY * .252f, 4.919f, .032f, .36f, .027f, true);
            }

            foreach (float y in new[] { 1.11f, 1.76f, 2.50f, 3.24f, 3.89f })
            {
                Fastener(frame, colors, -2.257f, y, 4.920f, .024f);
                Fastener(frame, colors, 2.257f, y, 4.920f, .024f);
            }

            frame.Box(colors.Steel, 0f, .174f, 5.006f, 1.82f, .18f, .13f, true);
            frame.Box(colors.BrassDark, 0f, .176f, 4.930f, .82f, .072f, .018f, true);
            frame.Box(colors.Rail, 0f, .175f, 4.915f, .681f, .028f, .011f, true);
            Fastener(frame, colors, -.55f, .173f, 4.927f, .032f);
            Fastener(frame, colors, .55f, .173f, 4.927f, .032f);
            frame.Save();
        }

        private static void BuildArchive(Batch archive, Palette colors)
        {
            archive.Box(colors.Shadow, -5.51f, 1.57f, 5.193f, 3.21f, 3.03f, .14f, true);
            archive.Box(colors.Timber, -5.51f, .42f, 4.95f, 3.24f, .72f, .59f, true);
            foreach (float x in new[] { -7.12f, -3.90f })
            {
                archive.Box(colors.Timber, x, 1.53f, 4.924f, .15f, 3.05f, .63f, true);
                archive.Box(colors.Rail, x, 1.61f, 4.588f, .025f, 2.57f, .021f);
            }

            foreach (float y in new[] { .84f, 1.45f, 2.11f, 2.79f })
            {
                archive.Box(colors.Timber, -5.51f, y, 4.886f, 3.24f, .087f, .69f, true);
                archive.Box(colors.Rail, -5.51f, y, 4.531f, 3.06f, .029f, .020f);
            }

            for (int drawer = 0; drawer < 4; drawer++)
            {
                float x = -6.67f + drawer * .775f;
                archive.Box(colors.Wall[2], x, .42f, 4.618f, .721f, .57f, .1f, true);
                archive.Box(colors.Rail, x, .49f, 4.553f, .154f, .073f, .020f, true);
                archive.Box(colors.BrassDark, x, .38f, 4.544f, .132f, .032f, .045f, true);
            }

            AddBooks(archive, colors, -6.85f, .885f, 4.868f, 8);
            AddBooks(archive, colors, -5.65f, 1.495f, 4.883f, 8);
            AddBooks(archive, colors, -6.86f, 2.155f, 4.858f, 6);

            archive.Box(colors.Steel, -4.65f, 1.04f, 4.833f, .68f, .30f, .41f, true);
            archive.Box(colors.Rail, -4.65f, 1.088f, 4.608f, .66f, .038f, .03f);
            archive.Box(colors.BrassDark, -4.65f, 1.045f, 4.597f, .104f, .074f, .032f, true);
            archive.Box(colors.Wall[2], -6.69f, 1.655f, 4.839f, .60f, .27f, .34f, true);
            archive.Box(colors.Rail, -6.69f, 1.78f, 4.83f, .65f, .046f, .39f, true);
            Fastener(archive, colors, -6.69f, 1.646f, 4.662f, .044f);

            for (int i = 0; i < 5; i++)
            {
                float x = -5.20f + i * .184f;
                float h = .20f + .034f * (i % 3);
                archive.Cylinder(i % 2 == 0 ? colors.BottleTeal : colors.BottleAmber,
                    new Vector3(x, 2.155f + h * .5f, 4.82f), Quaternion.identity, .125f, h);
                archive.Cylinder(colors.BrassDark, new Vector3(x, 2.17f + h, 4.82f), Quaternion.identity, .079f, .054f);
                archive.Box(colors.Rail, x, 2.255f, 4.755f, .070f, .052f, .009f);
            }

            AddDial(archive, colors, -4.05f, 3.70f, 5.18f, .54f, 12, false);
            archive.Box(colors.Steel, -7.00f, 3.41f, 5.23f, .18f, 1.31f, .19f, true);
            archive.Link(colors.BrassDark, new Vector3(-7f, 4.07f, 5.083f), new Vector3(-4.05f, 4.07f, 5.083f), .066f);

            archive.Box(colors.Timber, -4.82f, .87f, 1.85f, 1.47f, .13f, .69f, true);
            archive.Box(colors.Shadow, -4.82f, .50f, 1.85f, 1.24f, .64f, .56f, true);
            archive.Box(colors.Wall[2], -4.82f, .56f, 1.56f, 1.21f, .49f, .077f, true);
            archive.Box(colors.Rail, -4.82f, .72f, 1.512f, .32f, .041f, .028f, true);
            archive.Box(colors.Steel, -5.12f, 1.06f, 1.87f, .59f, .27f, .41f, true);
            archive.Box(colors.BrassDark, -5.12f, 1.181f, 1.84f, .63f, .062f, .43f, true);

            archive.Box(colors.Timber, -7.981f, 2.57f, 2.88f, .32f, 5.13f, .218f, true);
            archive.Box(colors.Rail, -7.81f, 2.57f, 2.88f, .041f, 4.79f, .032f);
            archive.Box(colors.Shadow, -7.928f, 2.81f, 1.66f, .32f, 2.75f, 1.82f, true);
            archive.Box(colors.Wall[2], -7.749f, 2.81f, 1.66f, .092f, 2.57f, 1.63f, true);
            foreach (float y in new[] { 2.03f, 2.59f, 3.19f, 3.74f })
                archive.Box(colors.Timber, -7.656f, y, 1.66f, .161f, .105f, 1.57f, true);
            Conduit(archive, colors, .103f, new Vector3(-7.90f, 4.36f, .16f),
                new Vector3(-7.90f, 4.36f, 4.64f), new Vector3(-7.90f, 4.08f, 4.93f),
                new Vector3(-7.90f, 3.12f, 4.93f));
            archive.Save();
        }

        private static void AddBooks(Batch archive, Palette colors, float startX, float y, float z, int count)
        {
            float x = startX;
            for (int i = 0; i < count; i++)
            {
                float width = .096f + ((i * 3 + count) % 5) * .018f;
                float height = .28f + ((i * 7 + count) % 6) * .035f;
                Material cover = colors.Books[(i * 5 + count) % colors.Books.Length];
                archive.Box(cover, x + width * .5f, y + height * .5f, z, width, height, .37f, true);
                archive.Box(colors.BrassDark, x + width * .5f, y + height - .073f, z - .187f,
                    width * .67f, .015f, .012f);
                if (i % 3 == 0)
                    archive.Box(colors.Rail, x + width * .5f, y + .064f, z - .188f,
                        width * .72f, .013f, .014f);
                x += width + .016f;
            }
        }

        private static void BuildMechanism(Batch machinery, Palette colors)
        {
            machinery.Box(colors.Shadow, 3.58f, 2.17f, 5.253f, 1.48f, 3.18f, .21f, true);
            machinery.Box(colors.Wall[1], 3.58f, 2.17f, 5.127f, 1.37f, 3.09f, .095f, true);
            machinery.Box(colors.Rail, 3.58f, .75f, 5.065f, 1.24f, .037f, .042f, true);
            machinery.Box(colors.Rail, 3.58f, 3.62f, 5.065f, 1.24f, .037f, .042f, true);
            AddGear(machinery, colors, 3.37f, 2.31f, 4.947f, .476f, 12f);
            AddGear(machinery, colors, 3.97f, 2.75f, 4.991f, .318f, 22f);
            AddGear(machinery, colors, 3.97f, 1.91f, 4.986f, .281f, -9f);
            AddDial(machinery, colors, 3.29f, 3.15f, 5.026f, .281f, 8, true);

            foreach (float x in new[] { 3.12f, 4.09f })
            {
                machinery.Box(colors.Rail, x, 1.03f, 5.057f, .17f, .31f, .045f, true);
                machinery.Box(colors.Shadow, x, 1.03f, 5.031f, .098f, .232f, .018f, true);
                machinery.Box(colors.BrassDark, x, 1.058f, 5.002f, .076f, .067f, .041f, true);
            }

            Conduit(machinery, colors, .073f, new Vector3(4.32f, 4.81f, 5.025f),
                new Vector3(4.32f, 3.54f, 5.025f), new Vector3(4.04f, 3.36f, 5.025f));
            Conduit(machinery, colors, .102f, new Vector3(4.38f, 3.14f, 5.019f),
                new Vector3(4.38f, .61f, 5.019f), new Vector3(4.15f, .39f, 5.019f),
                new Vector3(3.07f, .39f, 5.019f));
            Conduit(machinery, colors, .069f, new Vector3(2.84f, 2.924f, 5.014f),
                new Vector3(2.84f, 1.34f, 5.014f), new Vector3(3.08f, 1.21f, 5.014f));

            foreach (float y in new[] { .90f, 1.57f, 2.79f, 3.90f, 4.49f })
            {
                machinery.Box(colors.Steel, 4.35f, y, 5.083f, .26f, .127f, .16f, true);
                Fastener(machinery, colors, 4.445f, y, 4.994f, .024f);
            }
            machinery.Save();
        }

        private static void BuildLamps(Batch lamps, Transform parent, Palette colors)
        {
            WallLamp(lamps, parent, colors, new Vector3(-6.47f, 3.56f, 4.96f), false);
            WallLamp(lamps, parent, colors, new Vector3(3.67f, 3.95f, 4.98f), true);
            lamps.Save();
        }

        private static void WallLamp(Batch lamps, Transform parent, Palette colors, Vector3 center, bool teal)
        {
            float x = center.x;
            float y = center.y;
            float z = center.z;
            lamps.Box(colors.Steel, x, y, z + .219f, .33f, .59f, .13f, true);
            lamps.Box(colors.Rail, x, y - .178f, z + .064f, .252f, .081f, .35f, true);
            lamps.Box(colors.Rail, x, y + .178f, z + .064f, .252f, .081f, .35f, true);
            lamps.Box(teal ? colors.GlowTeal : colors.GlowAmber, x, y, z, .121f, .272f, .138f, true);
            lamps.Cylinder(colors.BrassDark, new Vector3(x, y + .185f, z), Quaternion.identity, .294f, .078f);
            lamps.Cylinder(colors.BrassDark, new Vector3(x, y - .185f, z), Quaternion.identity, .294f, .078f);
            lamps.Cylinder(colors.Steel, new Vector3(x, y + .253f, z), Quaternion.identity, .198f, .071f);
            lamps.Cylinder(colors.Steel, new Vector3(x, y - .240f, z), Quaternion.identity, .198f, .044f);
            foreach (float side in new[] { -1f, 1f })
            {
                lamps.Box(colors.BrassDark, x + side * .093f, y, z - .077f, .020f, .32f, .025f, true);
                lamps.Box(colors.BrassDark, x + side * .093f, y, z + .077f, .020f, .32f, .025f, true);
            }

            var fixture = new GameObject(teal ? "Regulator Lamp Glow" : "Archive Lamp Glow");
            fixture.transform.SetParent(parent, false);
            fixture.transform.localPosition = center - new Vector3(0f, .012f, .211f);
            Light light = fixture.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = teal ? ColorOf("55DACF") : ColorOf("FFBE76");
            light.range = teal ? 1.46f : 1.86f;
            light.intensity = teal ? 1.03f : 1.70f;
            light.shadows = LightShadows.None;
        }

        private static void Frame(Batch batch, Material material, float y, float inside, float width, float z, float depth)
        {
            float offset = inside + width * .5f;
            float length = (inside + width) * 2f;
            batch.Box(material, 0f, y + offset, z, length, width, depth, true);
            batch.Box(material, 0f, y - offset, z, length, width, depth, true);
            batch.Box(material, -offset, y, z, width, 2f * inside, depth, true);
            batch.Box(material, offset, y, z, width, 2f * inside, depth, true);
        }

        private static void Fastener(Batch batch, Palette colors, float x, float y, float z, float diameter)
        {
            batch.Cylinder(colors.Brass, new Vector3(x, y, z), VerticalFace, diameter, diameter * .27f);
            batch.Box(colors.Shadow, x, y, z - diameter * .15f, diameter * .594f, diameter * .118f,
                diameter * .055f, false, 31f);
        }

        private static void AddGear(Batch batch, Palette colors, float x, float y, float z, float radius, float angle)
        {
            Vector3 center = new Vector3(x, y, z);
            batch.Cylinder(colors.Shadow, center + Vector3.forward * .086f, VerticalFace, radius * 1.84f, .093f);
            batch.Radial(colors.BrassDark, center, radius, .089f, angle, true);
            batch.Radial(colors.Brass, center - Vector3.forward * .045f, radius * .78f, .016f, 0f, false);
            for (int i = 0; i < 6; i++)
            {
                float a = angle + i * 60f;
                float rad = a * Mathf.Deg2Rad;
                Vector3 spoke = center + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), -.02f) * radius * .46f;
                batch.Box(colors.BrassDark, spoke.x, spoke.y, spoke.z, radius * .51f, radius * .115f, .049f, true, a);
            }
            batch.Cylinder(colors.Rail, center - Vector3.forward * .031f, VerticalFace, radius * .64f, .11f);
            Fastener(batch, colors, x, y, z - .096f, radius * .350f);
        }

        private static void AddDial(Batch batch, Palette colors, float x, float y, float z, float radius, int scaleCount, bool small)
        {
            Vector3 center = new Vector3(x, y, z);
            batch.Cylinder(colors.Shadow, center, VerticalFace, radius * 2.14f, .13f);
            batch.Cylinder(colors.Wall[0], center - Vector3.forward * .074f, VerticalFace, radius * 1.79f, .051f);
            batch.Radial(colors.BrassDark, center - Vector3.forward * .091f, radius * 1.05f, .055f, 0f, false);
            batch.Radial(colors.Brass, center - Vector3.forward * .120f, radius * 1.05f, .016f, 0f, false);
            for (int i = 0; i < scaleCount; i++)
            {
                float a = i * 360f / scaleCount;
                float rad = a * Mathf.Deg2Rad;
                float length = i % 3 == 0 ? .129f : .079f;
                batch.Box(i % 3 == 0 ? colors.Brass : colors.BrassDark,
                    x + Mathf.Cos(rad) * radius * .750f, y + Mathf.Sin(rad) * radius * .750f,
                    z - .109f, radius * length, radius * .035f, .016f, false, a);
            }
            Needle(batch, colors.Brass, center - Vector3.forward * .127f, radius, 122f, .66f);
            if (!small)
                Needle(batch, colors.BrassDark, center - Vector3.forward * .135f, radius, 226f, .54f);
            Fastener(batch, colors, x, y, z - .146f, radius * .162f);
        }

        private static void Needle(Batch batch, Material material, Vector3 center, float radius, float angle, float length)
        {
            float radians = angle * Mathf.Deg2Rad;
            Vector3 tip = center + new Vector3(Mathf.Cos(radians), Mathf.Sin(radians)) * radius * length * .40f;
            batch.Box(material, tip.x, tip.y, tip.z, length * radius, .043f * radius, .018f, true, angle);
        }

        private static void Conduit(Batch batch, Palette colors, float diameter, params Vector3[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                batch.Link(colors.Rail, points[i - 1], points[i], diameter);
                batch.Sphere(colors.BrassDark, points[i], diameter * 1.26f);
            }
            batch.Sphere(colors.BrassDark, points[0], diameter * 1.26f);
        }

        private static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }

        private sealed class Palette
        {
            public readonly Material[] Wall;
            public readonly Material[] Floor;
            public readonly Material[] Books;
            public readonly Material Timber;
            public readonly Material Shadow;
            public readonly Material Steel;
            public readonly Material Rail;
            public readonly Material BrassDark;
            public readonly Material Brass;
            public readonly Material BottleTeal;
            public readonly Material BottleAmber;
            public readonly Material GlowTeal;
            public readonly Material GlowAmber;

            public Palette(Material lit, Material unlit)
            {
                Texture2D wood = Pattern("Ash Grain", true);
                Texture2D metal = Pattern("Patina", false);
                Wall = new[]
                {
                    Surface("Petrol Board", lit, "263940", .17f, .02f, wood),
                    Surface("Weathered Board", lit, "2D4247", .23f, .05f, wood),
                    Surface("Green Board", lit, "314547", .23f, .04f, wood)
                };
                Floor = new[]
                {
                    Surface("Nutwood", lit, "453536", .30f, .04f, wood),
                    Surface("Brown Plank", lit, "503B36", .27f, .02f, wood),
                    Surface("Smoked Plank", lit, "594137", .29f, .02f, wood),
                    Surface("Dark Plank", lit, "3D3234", .24f, .03f, wood)
                };
                Books = new[]
                {
                    Surface("Wine Cloth", lit, "713933", .27f),
                    Surface("Teal Cloth", lit, "366768", .24f),
                    Surface("Olive Cloth", lit, "626346", .23f),
                    Surface("Slate Cloth", lit, "435368", .25f),
                    Surface("Biscuit Cloth", lit, "846344", .21f)
                };
                Timber = Surface("Ebony Timber", lit, "374447", .32f, .06f, wood);
                Shadow = Surface("Recess", lit, "19282E", .22f);
                Steel = Surface("Blued Steel", lit, "3C515A", .34f, .35f, metal);
                Rail = Surface("Oxidized Bronze", lit, "776148", .36f, .34f, metal);
                BrassDark = Surface("Brass Patina", lit, "98754A", .42f, .45f, metal);
                Brass = Surface("Brass Highlights", lit, "D0A567", .42f, .41f, metal);
                BottleTeal = Surface("Teal Enamel", lit, "477C77", .55f, .17f, metal);
                BottleAmber = Surface("Ochre Enamel", lit, "9C6B47", .54f, .18f, metal);
                GlowTeal = Surface("Teal Lamp", unlit, "86D7CA", 0f);
                GlowAmber = Surface("Warm Lamp", unlit, "FFD6A2", 0f);
            }

            private static Material Surface(string name, Material template, string hex, float smoothness,
                float metallic = 0f, Texture2D map = null)
            {
                string path = MaterialFolder + "/" + Prefix + name + ".mat";
                Material asset = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (asset == null)
                {
                    asset = new Material(template) { name = Prefix + name };
                    AssetDatabase.CreateAsset(asset, path);
                }
                else
                {
                    asset.shader = template.shader;
                    asset.CopyPropertiesFromMaterial(template);
                }
                asset.color = ColorOf(hex);
                if (asset.HasProperty("_Smoothness"))
                    asset.SetFloat("_Smoothness", smoothness);
                if (asset.HasProperty("_Metallic"))
                    asset.SetFloat("_Metallic", metallic);
                if (asset.HasProperty("_BaseMap"))
                    asset.SetTexture("_BaseMap", map);
                EditorUtility.SetDirty(asset);
                return asset;
            }

            private static Texture2D Pattern(string name, bool wood)
            {
                string path = MaterialFolder + "/" + Prefix + name + ".asset";
                Texture2D current = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (current != null)
                    return current;

                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
                {
                    name = Prefix + name,
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Repeat,
                    anisoLevel = 4
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float broad = Mathf.PerlinNoise(wood ? u * 3f : u * 9f, v * 11f);
                    float fine = Mathf.PerlinNoise(u * 32f + 7.5f, v * 52f + 21f);
                    float grain = Mathf.Sin(v * 156f + broad * 7f);
                    float value = wood ? .86f + .092f * broad + .040f * grain + .051f * fine
                        : .80f + .14f * broad + .070f * fine;
                    byte grey = (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
                    pixels[y * size + x] = new Color32(grey, grey, grey, 255);
                }
                texture.SetPixels32(pixels);
                texture.Apply();
                AssetDatabase.CreateAsset(texture, path);
                return texture;
            }
        }

        private sealed class Shapes : IDisposable
        {
            public readonly Mesh Cube = PrimitiveMesh(PrimitiveType.Cube);
            public readonly Mesh Cylinder = PrimitiveMesh(PrimitiveType.Cylinder);
            public readonly Mesh Sphere = PrimitiveMesh(PrimitiveType.Sphere);
            public readonly Mesh Beveled = CreateBeveledCube();
            public readonly Mesh Gear = CreateRing(13);
            public readonly Mesh Ring = CreateRing(0);

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(Beveled);
                UnityEngine.Object.DestroyImmediate(Gear);
                UnityEngine.Object.DestroyImmediate(Ring);
            }

            private static Mesh PrimitiveMesh(PrimitiveType type)
            {
                GameObject shape = GameObject.CreatePrimitive(type);
                Mesh mesh = shape.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.DestroyImmediate(shape);
                return mesh;
            }

            private static Mesh CreateBeveledCube()
            {
                const float edge = .5f;
                const float cut = .435f;
                var faces = new Faces();
                float[] signs = { -1f, 1f };
                for (int i = 0; i < 3; i++)
                foreach (float a in signs)
                {
                    Vector3 normal = Axis(i) * a;
                    Vector3 u = Axis((i + 1) % 3) * cut;
                    Vector3 v = Axis((i + 2) % 3) * cut;
                    Vector3 center = normal * edge;
                    faces.Add(normal, center - u - v, center + u - v, center + u + v, center - u + v);
                }

                for (int i = 0; i < 3; i++)
                foreach (float a in signs)
                foreach (float b in signs)
                {
                    Vector3 longitudinal = Axis(i) * cut;
                    Vector3 u = Axis((i + 1) % 3) * a;
                    Vector3 v = Axis((i + 2) % 3) * b;
                    Vector3 sideA = u * edge + v * cut;
                    Vector3 sideB = u * cut + v * edge;
                    faces.Add(u + v, sideA - longitudinal, sideA + longitudinal, sideB + longitudinal, sideB - longitudinal);
                }

                foreach (float x in signs)
                foreach (float y in signs)
                foreach (float z in signs)
                {
                    faces.Add(new Vector3(x, y, z), new Vector3(x * edge, y * cut, z * cut),
                        new Vector3(x * cut, y * edge, z * cut), new Vector3(x * cut, y * cut, z * edge));
                }
                return faces.ToMesh();
            }

            private static Vector3 Axis(int index)
            {
                Vector3 axis = Vector3.zero;
                axis[index] = 1f;
                return axis;
            }

            private static Mesh CreateRing(int teeth)
            {
                int segments = teeth == 0 ? 44 : teeth * 6;
                float inner = teeth == 0 ? .875f : .652f;
                float[] toothRadii = { .846f, .846f, .986f, 1f, .986f, .846f };
                var faces = new Faces();
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    float b = (i + 1) * Mathf.PI * 2f / segments;
                    float ra = teeth == 0 ? 1f : toothRadii[i % toothRadii.Length];
                    float rb = teeth == 0 ? 1f : toothRadii[(i + 1) % toothRadii.Length];
                    Vector3 direction = Point((a + b) * .5f, 1f, 0f);
                    Vector3 innerA = Point(a, inner, -.5f);
                    Vector3 innerB = Point(b, inner, -.5f);
                    Vector3 outerA = Point(a, ra - .026f, -.5f);
                    Vector3 outerB = Point(b, rb - .026f, -.5f);
                    Vector3 ridgeA = Point(a, ra, -.31f);
                    Vector3 ridgeB = Point(b, rb, -.31f);
                    faces.Add(Vector3.back, outerA, innerA, innerB, outerB);
                    faces.Add(direction + Vector3.back, outerA, outerB, ridgeB, ridgeA);
                    faces.Add(direction, ridgeA, ridgeB, Point(b, rb, .5f), Point(a, ra, .5f));
                    faces.Add(Vector3.forward, Point(a, ra, .5f), Point(b, rb, .5f), Point(b, inner, .5f), Point(a, inner, .5f));
                    faces.Add(-direction, innerA, Point(a, inner, .5f), Point(b, inner, .5f), innerB);
                }
                return faces.ToMesh();
            }

            private static Vector3 Point(float angle, float radius, float z)
            {
                return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);
            }
        }

        private sealed class Faces
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> indices = new List<int>();

            public void Add(Vector3 facing, params Vector3[] points)
            {
                int first = vertices.Count;
                Vector3 normal = Vector3.Cross(points[1] - points[0], points[2] - points[0]);
                if (Vector3.Dot(normal, facing) < 0f)
                    Array.Reverse(points);

                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 p = points[i];
                    vertices.Add(p);
                    uvs.Add(Mathf.Abs(facing.z) > .35f ? new Vector2(p.x + .5f, p.y + .5f)
                        : new Vector2(p.x + p.z + .5f, p.y + p.z + .5f));
                }

                for (int i = 1; i < points.Length - 1; i++)
                {
                    indices.Add(first);
                    indices.Add(first + i);
                    indices.Add(first + i + 1);
                }
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private sealed class Batch
        {
            private readonly Dictionary<Material, List<CombineInstance>> instances = new Dictionary<Material, List<CombineInstance>>();
            private readonly Transform parent;
            private readonly string name;
            private readonly Shapes source;
            private readonly bool castShadows;

            public Batch(Transform parent, string name, Shapes source, bool castShadows = true)
            {
                this.parent = parent;
                this.name = name;
                this.source = source;
                this.castShadows = castShadows;
            }

            public void Box(Material material, float x, float y, float z, float w, float h, float d, bool beveled = false,
                float zAngle = 0f)
            {
                Add(material, beveled ? source.Beveled : source.Cube, new Vector3(x, y, z),
                    Quaternion.Euler(0f, 0f, zAngle), new Vector3(w, h, d));
            }

            public void Cylinder(Material material, Vector3 center, Quaternion rotation, float diameter, float length)
            {
                Add(material, source.Cylinder, center, rotation, new Vector3(diameter, length * .5f, diameter));
            }

            public void Sphere(Material material, Vector3 center, float diameter)
            {
                Add(material, source.Sphere, center, Quaternion.identity, Vector3.one * diameter);
            }

            public void Link(Material material, Vector3 start, Vector3 end, float diameter)
            {
                Vector3 delta = end - start;
                Cylinder(material, (start + end) * .5f, Quaternion.FromToRotation(Vector3.up, delta), diameter, delta.magnitude);
            }

            public void Radial(Material material, Vector3 center, float radius, float depth, float zAngle, bool gear)
            {
                Add(material, gear ? source.Gear : source.Ring, center,
                    Quaternion.Euler(0f, 0f, zAngle), new Vector3(radius, radius, depth));
            }

            public void Save()
            {
                var subMeshes = new List<CombineInstance>();
                var materials = new List<Material>();
                foreach (KeyValuePair<Material, List<CombineInstance>> entry in instances)
                {
                    var subMesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                    subMesh.CombineMeshes(entry.Value.ToArray());
                    subMeshes.Add(new CombineInstance { mesh = subMesh });
                    materials.Add(entry.Key);
                }

                var merged = new Mesh { name = Prefix + name, indexFormat = IndexFormat.UInt32 };
                merged.CombineMeshes(subMeshes.ToArray(), false, false);
                merged.RecalculateBounds();
                foreach (CombineInstance batch in subMeshes)
                    UnityEngine.Object.DestroyImmediate(batch.mesh);

                string path = MeshFolder + "/" + Prefix + name + ".asset";
                Mesh asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (asset == null)
                {
                    asset = merged;
                    AssetDatabase.CreateAsset(asset, path);
                }
                else
                {
                    EditorUtility.CopySerialized(merged, asset);
                    EditorUtility.SetDirty(asset);
                    UnityEngine.Object.DestroyImmediate(merged);
                }

                var group = new GameObject(name);
                group.transform.SetParent(parent, false);
                group.AddComponent<MeshFilter>().sharedMesh = asset;
                MeshRenderer renderer = group.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials.ToArray();
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }

            private void Add(Material material, Mesh mesh, Vector3 center, Quaternion rotation, Vector3 size)
            {
                if (!instances.TryGetValue(material, out List<CombineInstance> list))
                {
                    list = new List<CombineInstance>();
                    instances.Add(material, list);
                }

                list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(center, rotation, size) });
            }
        }
    }
}
