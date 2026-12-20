using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ShadowRepairer.Editor
{
    public static partial class WorkshopBuilder
    {
        private const string Root = "Assets/ShadowRepairer";
        public const string ScenePath = Root + "/Scenes/Workshop.unity";
        private const string Materials = Root + "/Art/Materials/";
        private const string MaskPath = Root + "/Art/Masks/";
        private const int Resolution = 256;

        [MenuItem("Shadow Repairer/Rebuild Workshop...")]
        private static void Rebuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (EditorUtility.DisplayDialog("重建熄灯工坊",
                "将覆盖 Workshop 场景、目标遮罩和程序生成的美术资源。", "重建", "取消"))
                CreateWorkshop();
        }

        public static void CreateWorkshop()
        {
            Directory.CreateDirectory(Materials);
            Directory.CreateDirectory(MaskPath);
            Directory.CreateDirectory(Root + "/Art/Meshes");
            Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.56f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.30f, 0.34f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.29f, 0.20f, 0.18f);
            RenderSettings.fog = false;

            var systems = Group("Puzzle Systems", null, Vector3.zero);
            var puzzle = systems.gameObject.AddComponent<ShadowPuzzle>();
            puzzle.sampler = systems.gameObject.AddComponent<ShadowMaskSampler>();
            puzzle.unlock = systems.gameObject.AddComponent<UnlockSequence>();
            puzzle.hud = new GameObject("HUD").AddComponent<WorkshopHud>();
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();
            AddCameras(puzzle);
            puzzle.projector = AddLighting(puzzle.unlock);
            AddAudio(puzzle);

            Material brass = Surface("Burnished brass", "#BC884D", 0.58f, 0.48f);
            Material metal = Surface("Midnight lacquer", "#1E3443", 0.26f, 0.56f);
            Material signal = Luminous("Signal", new Color(3.4f, 1.7f, 0.38f));
            Material mask = MakeMaterial("Binary mask", "ShadowRepairer/MaskWhite");
            var key = Group("01  Workshop", null, Vector3.zero);
            var pieces = Group("Puzzle Pieces", key, Vector3.zero);
            var stands = Group("Projector Pedestals", key, Vector3.zero);
            puzzle.selectable = LayerMask.GetMask("PieceVisual");
            var keyPieces = new[]
            {
                Piece(pieces, "1  Bow", new Vector3(-0.49f, 2.56f, 0f), Vector3.right, 0),
                Piece(pieces, "2  Shaft", new Vector3(-0.012f, 2.572f, 1f), Vector3.forward, 5),
                Piece(pieces, "3  Bit", new Vector3(0.476f, 2.486f, 2f), Vector3.forward, 7)
            };
            var bow = Enamel("Honey", "#ECAD4D", true);
            var shaft = Enamel("Aquamarine", "#40BACB", false);
            var bit = Enamel("Vermilion", "#EE6240", false);
            keyPieces[0].surfaces = new[]
            {
                Part(keyPieces[0], "Disc", PrimitiveType.Cylinder, Vector3.zero,
                    new Vector3(0.46f, 0.065f, 0.46f), bow, mask)
            };
            keyPieces[1].surfaces = new[]
            {
                Part(keyPieces[1], "Bar", PrimitiveType.Cube, Vector3.zero,
                    new Vector3(0.70f, 0.15f, 0.1f), shaft, mask)
            };
            keyPieces[2].surfaces = new[]
            {
                Part(keyPieces[2], "Bridge", PrimitiveType.Cube, new Vector3(0f, 0.098f, 0f),
                    new Vector3(0.49f, 0.15f, 0.11f), bit, mask),
                Part(keyPieces[2], "Tooth", PrimitiveType.Cube, new Vector3(0.13f, -0.07f, 0f),
                    new Vector3(0.16f, 0.36f, 0.11f), bit, mask)
            };
            for (int i = 0; i < keyPieces.Length; i++)
                MakePedestal(stands, keyPieces[i], i, metal, brass, signal);

            AddLock(puzzle.unlock, key, brass, metal);
            var first = new ShadowPuzzle.Level
            {
                root = key.gameObject, pieces = keyPieces, threshold = .90f,
                target = BakeTarget(puzzle.sampler, "Key", keyPieces, 6, 0, 0)
            };
            first.root.SetActive(false);
            var second = CreateSwallow(puzzle.sampler, metal, brass, signal, mask);
            second.root.SetActive(false);
            var third = CreateMoonlit(puzzle.sampler, metal, brass, signal, mask);
            third.root.SetActive(false);
            var fourth = CreateBeacon(puzzle.sampler, metal, brass, signal, mask);
            fourth.root.SetActive(false);
            var fifth = CreateStarWhale(puzzle, metal, brass, signal);
            fifth.root.SetActive(false);
            first.root.SetActive(true);
            puzzle.levels = new[] { first, second, third, fourth, fifth };
            puzzle.unlock.whaleMask = fifth.target;
            puzzle.unlock.beaconMask = fourth.target;
            puzzle.unlock.keyMask = first.target;
            puzzle.unlock.boatMask = third.target;
            puzzle.unlock.swallowMask = second.target;
            var screenMaterial = MakeMaterial("Shadow panel", "ShadowRepairer/ShadowPanel");
            screenMaterial.SetTexture("_CurrentMask", puzzle.sampler.shadowMask);
            screenMaterial.SetTexture("_TargetMask", first.target);
            var screen = Geometry("WallPanel", null, PrimitiveType.Quad, new Vector3(0, 2.5f, 5),
                new Vector3(4, 4, 1), screenMaterial);
            puzzle.unlock.panel = screen;

            var room = Group("Workshop", null, Vector3.zero);
            WorkshopArt.Create(room, brass, signal);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Workshop scene could not be saved.");
            Debug.Log("Workshop ready: " + ScenePath);
        }

        private static ShadowPuzzle.Level CreateSwallow(ShadowMaskSampler sampler, Material metal,
            Material brass, Material signal, Material mask)
        {
            var root = Group("02  Swallow", null, Vector3.zero);
            var parent = Group("Puzzle Pieces", root, Vector3.zero);
            var stands = Group("Projector Pedestals", root, Vector3.zero);
            var pieces = new[]
            {
                Piece(parent, "1  Left wing", SwallowGeometry.Pivot(new Vector2(-.83f, .42f), -.90f), Vector3.forward, 5),
                Piece(parent, "2  Forked tail", SwallowGeometry.Pivot(new Vector2(0f, -.82f), -.14f), Vector3.forward, 17),
                // The oblique spindle changes both foreshortening and heading when the body tips.
                Piece(parent, "3  Body", SwallowGeometry.Pivot(new Vector2(0f, -.04f), .90f),
                    new Vector3(1f, 0f, .58f).normalized, 6),
                Piece(parent, "4  Right wing", SwallowGeometry.Pivot(new Vector2(.83f, .42f), 1.65f), Vector3.forward, 16)
            };
            var skylight = LightSource("Dawn through window", LightType.Point, new Vector3(-2.2f, 3.9f, .45f),
                new Color(.36f, .73f, 1f), 17f, 6.6f);
            skylight.transform.SetParent(root, true);
            AddEnamelPieces(pieces, stands, metal, brass, signal, mask, false, new[] { 0f, -.46f, -.1f, 0f });
            return new ShadowPuzzle.Level
            {
                root = root.gameObject, pieces = pieces, threshold = .94f,
                target = BakeTarget(sampler, "Swallow", pieces, 0, 0, 0, 0)
            };
        }

        private static ShadowPuzzle.Level CreateMoonlit(ShadowMaskSampler sampler, Material metal,
            Material brass, Material signal, Material mask)
        {
            var root = Group("03  Moonlit Sail", null, Vector3.zero);
            var parent = Group("Puzzle Pieces", root, Vector3.zero);
            var stands = Group("Projector Pedestals", root, Vector3.zero);
            var pieces = new[]
            {
                Piece(parent, "1  Moon wheel", MoonlitGeometry.Pivot(64.6f,58,-.85f), Vector3.forward, 18),
                Piece(parent, "2  Mainsail", MoonlitGeometry.Pivot(99,119,-.20f), new Vector3(0,1,.36f).normalized, 8),
                Piece(parent, "3  Hull", MoonlitGeometry.Pivot(128,199,.85f), Vector3.up, 20),
                Piece(parent, "4  Jib", MoonlitGeometry.Pivot(166,139,1.90f), Vector3.forward, 10)
            };
            AddEnamelPieces(pieces, stands, metal, brass, signal, mask, true, new[] { .42f, -.18f, -.5f, -.39f });
            var moonlight = LightSource("Moonlight", LightType.Point, new Vector3(-2.2f,3f,.4f),
                new Color(.22f,.52f,1), 27f, 7f);
            moonlight.transform.SetParent(root, true);
            return new ShadowPuzzle.Level
            {
                root = root.gameObject, pieces = pieces, threshold = .94f,
                target = BakeTarget(sampler, "Moonlit", pieces, 0, 0, 0, 0)
            };
        }

        private static ShadowPuzzle.Level CreateBeacon(ShadowMaskSampler sampler, Material metal,
            Material brass, Material signal, Material mask)
        {
            var root = Group("04  Harbor Beacon", null, Vector3.zero);
            var stands = Group("Depth tracks", root, Vector3.zero);
            RotatablePiece Slider(string name, float y, float start, float pitch, int initial, int solved)
            {
                var piece = Piece(root, name, BeaconGeometry.Pivot(y, start + pitch * solved), Vector3.forward, initial);
                piece.motion = RotatablePiece.Motion.Slide;
                piece.railStart = start;
                piece.railPitch = pitch;
                return piece;
            }
            var pieces = new[] {
                Slider("1  Lantern",71,-1.22f,.14f,7,1),
                Slider("2  Tower",140,0,.14f,0,6),
                Slider("3  Reef",206,1.32f,.18f,8,1),
                Piece(root,"4  Twin beams",BeaconGeometry.Pivot(71,1.22f),Vector3.forward,0)
            };
            pieces[3].motion = RotatablePiece.Motion.LimitedSpin;
            AddEnamelPieces(pieces, stands, metal, brass, signal, mask, false, new[]{1.87f,1.62f,1.16f,0f}, true);
            return new ShadowPuzzle.Level {
                root = root.gameObject, pieces = pieces, threshold = .97f,
                target = BakeTarget(sampler,"Beacon",pieces,1,6,1,5)
            };
        }

        // Track furniture stays on the visual layer, outside the mask camera.
        private static void MakeTrack(Transform stands, RotatablePiece piece, float y,
            Material metal, Material brass, Material signal)
        {
            var active = Group("Selected",piece.transform,Vector3.zero);
            piece.selectionLight = active.gameObject;
            active.gameObject.SetActive(false);
            if (!piece.Slides)
            {
                var dial = Group("Beam dial",stands,piece.transform.position);
                for (int i=-5; i<=5; i++)
                {
                    float a = i * 5f * Mathf.Deg2Rad;
                    var tick = Geometry("Degree",dial,PrimitiveType.Cube,
                        new Vector3(.29f*Mathf.Sin(a),-.29f*Mathf.Cos(a),0),
                        new Vector3(.011f,i==0 ? .056f : .03f,.022f),brass);
                    tick.transform.localRotation = Quaternion.Euler(0,0,i*5);
                }
                Geometry("Needle",active,PrimitiveType.Cube,new Vector3(0,-.215f,0),new Vector3(.017f,.103f,.02f),signal);
                Geometry("Axle",dial,PrimitiveType.Sphere,Vector3.zero,Vector3.one*.126f,brass);
                Geometry("Pilot",active,PrimitiveType.Sphere,Vector3.zero,Vector3.one*.134f,signal);
                return;
            }

            float length = piece.railPitch * piece.LastStep;
            var rail = Group("Rail", stands, new Vector3(0,y,piece.railStart+length*.5f));
            void Bar(string name, Transform t, Vector3 at, Vector3 scale, Material mat)
                => Geometry(name,t,PrimitiveType.Cube,at,scale,mat);
            Bar("Spine",rail,Vector3.down*.1f,new Vector3(.43f,.18f,length+.08f),metal);
            foreach (float sign in new[]{-1f,1f})
            {
                Bar("Guide",rail,new Vector3(.172f*sign,0,0),new Vector3(.033f,.035f,length+.07f),brass);
                Geometry("Leg",rail,PrimitiveType.Cylinder,new Vector3(0,-y/2,sign*length*.34f),
                    new Vector3(.20f,y/2,.20f),metal);
                Geometry("Cuff",rail,PrimitiveType.Cylinder,new Vector3(0,-.245f,sign*length*.34f),
                    new Vector3(.225f,.024f,.225f),brass);
            }
            for (int i=0; i<=piece.LastStep; i++)
                Bar("Notch",rail,new Vector3(.218f,-.08f,i*piece.railPitch-length/2),
                    new Vector3(.012f,i%4==0 ? .126f : .067f,.014f),brass);
            var offset = Vector3.up*(y-piece.transform.position.y);
            var carriage = Geometry("Carriage",piece.transform,PrimitiveType.Cube,offset+Vector3.up*.045f,
                new Vector3(.48f,.076f,.13f),brass,true);
            carriage.gameObject.layer = LayerMask.NameToLayer("PieceVisual");
            Bar("Marker",active,offset+new Vector3(.242f,-.024f,0),new Vector3(.02f,.16f,.064f),signal);
            Bar("Socket",piece.transform,offset+Vector3.up*.117f,new Vector3(.30f,.067f,.118f),metal);
            Bar("Lamp",active,offset+Vector3.up*.155f,new Vector3(.26f,.014f,.09f),signal);
        }

        private static void AddEnamelPieces(RotatablePiece[] pieces, Transform stands, Material metal,
            Material brass, Material signal, Material mask, bool moonlit, float[] heights, bool beacon = false)
        {
            string[] colors = { "#ECAD4D", "#40BACB", "#EE6240", "#B59AFA" };
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = pieces[i];
                var mesh = beacon ? BeaconGeometry.Create(i, piece.transform.position) :
                    moonlit ? MoonlitGeometry.Create(i, piece.transform.position) :
                    SwallowGeometry.Create(i, piece.transform.position);
                var visual = Group("Enamel", piece.transform, Vector3.zero).gameObject;
                visual.AddComponent<MeshFilter>().sharedMesh = mesh;
                var surface = visual.AddComponent<MeshRenderer>();
                var finish = Enamel("Feather " + (i + 1), colors[i], false);
                finish.SetFloat("_Feather", 1f);
                surface.sharedMaterial = finish;
                visual.AddComponent<MeshCollider>().sharedMesh = mesh;
                piece.surfaces = new[] { WithMask(surface, mask) };
                if (beacon) MakeTrack(stands, piece, heights[i], metal, brass, signal);
                else MakePedestal(stands, piece, i, metal, brass, signal, heights[i]);
            }
        }

        private static void AddCameras(ShadowPuzzle puzzle)
        {
            Camera main = new GameObject("Main Camera").AddComponent<Camera>();
            main.tag = "MainCamera";
            main.gameObject.AddComponent<AudioListener>();
            main.transform.position = new Vector3(6.1f, 3.9f, -3.25f);
            main.transform.LookAt(new Vector3(0.32f, 2.61f, 2.54f));
            main.fieldOfView = 36.5f;
            main.farClipPlane = 60f;
            main.cullingMask = ~LayerMask.GetMask("MaskCaster","ObserverMask");
            main.clearFlags = CameraClearFlags.SolidColor;
            main.backgroundColor = new Color(0.027f, 0.051f, 0.082f);
            main.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            puzzle.mainCamera = main;

            const string path = MaskPath + "RT_ShadowMask.renderTexture";
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt == null)
            {
                rt = new RenderTexture(Resolution, Resolution, 24, RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.Linear)
                {
                    name = "RT_ShadowMask", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                    useMipMap = false, antiAliasing = 1, useDynamicScale = false
                };
                AssetDatabase.CreateAsset(rt, path);
            }

            Camera mask = new GameObject("ShadowMaskCamera").AddComponent<Camera>();
            mask.transform.position = new Vector3(0, 2.5f, -5);
            mask.fieldOfView = Mathf.Atan(2f / 10f) * 2f * Mathf.Rad2Deg;
            mask.nearClipPlane = 0.1f;
            mask.farClipPlane = 9.99f;
            mask.clearFlags = CameraClearFlags.SolidColor;
            mask.backgroundColor = Color.black;
            mask.allowHDR = false;
            mask.allowMSAA = false;
            mask.allowDynamicResolution = false;
            mask.useOcclusionCulling = false;
            mask.depth = -10;
            mask.cullingMask = LayerMask.GetMask("MaskCaster");
            mask.targetTexture = rt;
            mask.aspect = 1f;
            var settings = mask.GetUniversalAdditionalCameraData();
            settings.renderPostProcessing = false;
            settings.renderShadows = false;
            settings.antialiasing = AntialiasingMode.None;
            puzzle.sampler.maskCamera = mask;
            puzzle.sampler.shadowMask = rt;
        }

        private static Texture2D BakeTarget(ShadowMaskSampler sampler, string name,
            RotatablePiece[] pieces, params int[] solution)
        {
            for (int i = 0; i < pieces.Length; i++)
                pieces[i].SetStep(solution[i]);
            var rt = sampler.ScoreMask;
            var readback = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, true);
            var previous = RenderTexture.active;
            string path = MaskPath + name + "_Target.png";
            try
            {
                rt.Create();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                if (sampler.ScoreCamera != sampler.maskCamera)
                {
                    var rear = new UniversalRenderPipeline.SingleCameraRequest { destination = sampler.shadowMask };
                    RenderPipeline.SubmitRenderRequest(sampler.maskCamera, rear);
                }
                RenderPipeline.SubmitRenderRequest(sampler.ScoreCamera, request);
                RenderTexture.active = rt;
                readback.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
                int whites = 0;
                foreach (var pixel in readback.GetPixels32())
                    if (MaskSimilarity.IsForeground(pixel)) whites++;
                if (whites < 100 || whites > rt.width * rt.height / 2)
                    throw new InvalidOperationException("Unexpected target coverage: " + whites);
                Debug.Log(name + " target pixels: " + whites);
                File.WriteAllBytes(path, readback.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(readback);
                foreach (var piece in pieces)
                    piece.SetStep(piece.initialStep);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Light AddLighting(UnlockSequence unlock)
        {
            var key = LightSource("Cool skylight", LightType.Directional, Vector3.zero,
                new Color(0.68f, 0.81f, 1f), 1.0f, 0);
            key.transform.rotation = Quaternion.Euler(46f, -34f, 0);
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.65f;
            RenderSettings.sun = key;
            var lamp = LightSource("WorkshopLamp", LightType.Spot, new Vector3(0, 2.5f, -5),
                new Color(1f, 0.76f, 0.5f), 30f, 15f);
            lamp.spotAngle = 35f;
            lamp.innerSpotAngle = 21f;
            unlock.overhead = LightSource("Restored light", LightType.Point, new Vector3(0.8f, 4.2f, 1.6f),
                new Color(1f, 0.68f, 0.36f), 1.2f, 9f);
            LightSource("Bench bounce", LightType.Point, new Vector3(1.3f, 3.1f, -0.3f),
                new Color(0.91f, 0.68f, 0.46f), 4.8f, 4.8f);
            var volume = new GameObject("Optics").AddComponent<Volume>();
            volume.isGlobal = true;
            const string profilePath = Root + "/Art/WorkshopOptics.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
                var bloom = profile.Add<Bloom>();
                bloom.threshold.Override(0.94f);
                bloom.intensity.Override(0.43f);
                bloom.scatter.Override(0.63f);
                AssetDatabase.AddObjectToAsset(bloom, profile);
                var vignette = profile.Add<Vignette>();
                vignette.intensity.Override(0.28f);
                vignette.smoothness.Override(0.64f);
                AssetDatabase.AddObjectToAsset(vignette, profile);
                EditorUtility.SetDirty(profile);
            }
            volume.sharedProfile = profile;
            return lamp;
        }

        private static Light LightSource(string name, LightType type, Vector3 position, Color color,
            float intensity, float range)
        {
            Light light = new GameObject(name).AddComponent<Light>();
            light.type = type;
            light.transform.position = position;
            light.color = color;
            light.intensity = intensity;
            if (range > 0) light.range = range;
            light.shadows = LightShadows.None;
            light.cullingMask = ~LayerMask.GetMask("MaskCaster");
            return light;
        }

        private static void AddAudio(ShadowPuzzle puzzle)
        {
            var sounds = puzzle.gameObject.AddComponent<AudioSource>();
            sounds.playOnAwake = false;
            puzzle.sounds = puzzle.unlock.sounds = sounds;
            puzzle.ratchet = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Ratchet.wav");
            puzzle.unlock.unlockChime = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Unlock.wav");
            puzzle.slide = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Slide.wav");
            puzzle.unlock.whaleChime = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/StarWhale.wav");
            puzzle.unlock.beaconChime = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Beacon.wav");
            puzzle.unlock.harborChime = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Harbor.wav");
            puzzle.unlock.flightChime = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Flight.wav");
            var music = new GameObject("Music Box").AddComponent<AudioSource>();
            music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Ambience.wav");
            music.loop = true;
            music.volume = 0.4f;
            music.playOnAwake = true;
        }

        private static RotatablePiece Piece(Transform parent, string name, Vector3 pivot, Vector3 axis, int step)
        {
            var piece = Group(name, parent, pivot).gameObject.AddComponent<RotatablePiece>();
            piece.localAxis = axis;
            piece.initialStep = step;
            return piece;
        }

        private static Renderer Part(RotatablePiece piece, string name, PrimitiveType type, Vector3 center,
            Vector3 scale, Material enamel, Material white)
        {
            var visual = Geometry(name, piece.transform, type, center, scale, enamel, true);
            return WithMask(visual, white);
        }

        private static Renderer WithMask(Renderer visual, Material white)
        {
            visual.gameObject.layer = LayerMask.NameToLayer("PieceVisual");
            var proxy = Group("Silhouette", visual.transform, Vector3.zero);
            proxy.gameObject.layer = LayerMask.NameToLayer("MaskCaster");
            proxy.gameObject.AddComponent<MeshFilter>().sharedMesh = visual.GetComponent<MeshFilter>().sharedMesh;
            var renderer = proxy.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = white;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return visual;
        }

        private static void MakePedestal(Transform parent, RotatablePiece piece, int index, Material metal,
            Material brass, Material signal, float heightOffset = 0f)
        {
            Vector3 position = piece.transform.position;
            position.y = heightOffset;
            Transform stand = Group("Plinth " + (index + 1), parent, position);
            void Disk(string name, float y, float radius, float height, Material material)
            {
                Geometry(name, stand, PrimitiveType.Cylinder, Vector3.up * y,
                    new Vector3(radius * 2, height / 2, radius * 2), material);
            }

            Disk("Shaft", 0.85f - heightOffset / 2f, 0.21f, 1.7f + heightOffset, metal);
            Disk("Collar", 1.55f, 0.25f, 0.085f, brass);
            Disk("Housing", 1.74f, 0.30f, 0.32f, metal);
            Disk("Inlay", 1.65f, 0.305f, 0.02f, brass);
            Disk("Lip", 1.90f, 0.33f, 0.07f, brass);
            Disk("Socket", 1.94f, 0.286f, 0.04f, metal);
            Disk("Lens", 1.963f, 0.18f, 0.01f, brass);
            Transform highlight = Group("Selected", stand, Vector3.zero);
            Geometry("Luminous collar", highlight, PrimitiveType.Cylinder, Vector3.up * 1.81f,
                new Vector3(0.608f, 0.016f, 0.608f), signal);
            Geometry("Active lens", highlight, PrimitiveType.Cylinder, Vector3.up * 1.974f,
                new Vector3(0.35f, 0.007f, 0.35f), signal);
            piece.selectionLight = highlight.gameObject;
            highlight.gameObject.SetActive(index == 0);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30 * Mathf.Deg2Rad;
                var tick = Geometry("Index", stand, PrimitiveType.Cube,
                    new Vector3(Mathf.Sin(angle) * 0.24f, 1.962f, Mathf.Cos(angle) * 0.24f),
                    new Vector3(0.012f, 0.005f, 0.05f), brass);
                tick.transform.localRotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0);
            }
        }

        private static void AddLock(UnlockSequence sequence, Transform parent, Material brass, Material metal)
        {
            var mount = Group("Lock", parent, new Vector3(1.2f, 1.5f, 4.99f));
            void Round(Transform parent, string name, Vector3 pos, float radius, float thickness, Material material)
            {
                var disc = Geometry(name, parent, PrimitiveType.Cylinder, pos,
                    new Vector3(radius * 2f, thickness * 0.5f, radius * 2f), material);
                disc.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }

            Round(mount, "Bezel", new Vector3(0, 0, -0.01f), 0.236f, 0.034f, metal);
            Round(mount, "Brass face", new Vector3(0, 0, -0.04f), 0.205f, 0.043f, brass);
            var keyhole = Group("Keyway", mount, new Vector3(0, 0, -0.068f));
            Round(keyhole, "Bore", new Vector3(0, 0.045f, 0), 0.062f, 0.018f, metal);
            Geometry("Slot", keyhole, PrimitiveType.Cube, new Vector3(0, -0.048f, -0.002f),
                new Vector3(0.067f, 0.14f, 0.015f), metal);
            sequence.keyhole = keyhole;
            sequence.lockLight = LightSource("Lock glow", LightType.Point, mount.position + Vector3.back * 0.4f,
                new Color(1, 0.66f, 0.16f), 0, 1.5f);
            sequence.lockLight.transform.SetParent(mount, true);
        }

        private static Transform Group(string name, Transform parent, Vector3 position)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        private static Renderer Geometry(string name, Transform parent, PrimitiveType type, Vector3 position,
            Vector3 scale, Material material, bool pickable = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            if (!pickable)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Material MakeMaterial(string name, string shaderName)
        {
            string path = Materials + name + ".mat";
            var shader = Shader.Find(shaderName);
            if (!shader)
                throw new InvalidOperationException("Could not find shader " + shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Surface(string name, string hex, float metallic, float smoothness)
        {
            Material material = MakeMaterial(name, "Universal Render Pipeline/Lit");
            ColorUtility.TryParseHtmlString(hex, out Color color);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        private static Material Luminous(string name, Color color)
        {
            Material material = MakeMaterial(name, "Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", color);
            return material;
        }

        private static Material Enamel(string name, string hex, bool cylinder)
        {
            Material material = MakeMaterial(name, "ShadowRepairer/Enamel");
            ColorUtility.TryParseHtmlString(hex, out Color color);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Cylinder", cylinder ? 1f : 0f);
            return material;
        }
    }
}
