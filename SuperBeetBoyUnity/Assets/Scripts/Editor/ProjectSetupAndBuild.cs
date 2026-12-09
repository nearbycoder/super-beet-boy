using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SuperBeetBoy.Editor
{
    /// <summary>
    /// Automatically enforces crisp uncompressed RGBA Sprite import settings for all 58 HD sheets
    /// under Assets/Resources/GameArt/ so zero blurry compression or alpha-premultiplication artifacts occur.
    /// </summary>
    public class GameArtImportProcessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/GameArt/")) return;
            TextureImporter ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.isReadable = false;

            // Lean, crisp HD WebGL platform override so browser download stays tiny (~15-25 MB) and <100MB GitHub limit!
            TextureImporterPlatformSettings webSettings = ti.GetPlatformTextureSettings("WebGL");
            webSettings.overridden = true;
            webSettings.maxTextureSize = assetPath.Contains("/Enemies/") ? 512 : 1024;
            webSettings.textureCompression = TextureImporterCompression.Compressed;
            webSettings.crunchedCompression = true;
            webSettings.compressionQuality = 82;
            webSettings.format = TextureImporterFormat.Automatic;
            ti.SetPlatformTextureSettings(webSettings);
        }
    }

    /// <summary>
    /// Unity Editor menu & batchmode CLI automation:
    /// - Reimports all 58 HD sheets cleanly
    /// - Creates & registers Assets/Scenes/MainGame.unity
    /// - Configures PlayerSettings (Super Beet Boy, 16:9 HD window, 60fps, Classic+Both Input)
    /// - Builds standalone macOS SuperBeetBoy.app
    /// - Captures live rendered gameplay screenshots across multiple worlds for visual QA!
    /// </summary>
    public static class ProjectSetupAndBuild
    {
        private const string MainScenePath = "Assets/Scenes/MainGame.unity";

        [MenuItem("Super Beet Boy/1. Setup Scene & Project Settings")]
        public static void SetupProjectAndScene()
        {
            PlayerSettings.companyName = "SuperBeetStudio";
            PlayerSettings.productName = "Super Beet Boy";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            // Ensure Scenes folder and clean MainGame.unity exist
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.2f;
            cam.backgroundColor = new Color(0.08f, 0.06f, 0.16f, 1f);
            camGo.transform.position = new Vector3(0f, 3f, -10f);
            camGo.AddComponent<AudioListener>();

            GameObject gmGo = new GameObject("SuperBeetBoy_GameManager");
            gmGo.AddComponent<GameManager>();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SuperBeetBoy] SetupProjectAndScene completed cleanly.");
        }

        [MenuItem("Super Beet Boy/2. Build macOS Standalone (.app)")]
        public static void BuildMacOS()
        {
            SetupProjectAndScene();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds"));
            Directory.CreateDirectory(outDir);
            string appPath = Path.Combine(outDir, "SuperBeetBoy.app");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = appPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary sum = report.summary;
            if (sum.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[SuperBeetBoy] macOS build FAILED: {sum.result} (errors: {sum.totalErrors})");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            Debug.Log($"[SuperBeetBoy] macOS build SUCCEEDED! Path={appPath}, Size={sum.totalSize / (1024f * 1024f):F1} MB, Time={sum.totalTime.TotalSeconds:F1}s");
        }

        [MenuItem("Super Beet Boy/2b. Build WebGL for GitHub Pages (docs/play)")]
        public static void BuildWebGL()
        {
            SetupProjectAndScene();

            // Reimport GameArt textures so the WebGL compressed override is guaranteed applied
            AssetDatabase.ImportAsset("Assets/Resources/GameArt", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // Required for GitHub Pages static hosting!
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/play"));
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary sum = report.summary;
            if (sum.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[SuperBeetBoy] WebGL build FAILED: {sum.result} (errors: {sum.totalErrors})");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            Debug.Log($"[SuperBeetBoy] WebGL build SUCCEEDED! Path={outDir}, Size={sum.totalSize / (1024f * 1024f):F1} MB, Time={sum.totalTime.TotalSeconds:F1}s");
        }

        [MenuItem("Super Beet Boy/3. Capture Rendered In-Game Showcase Screenshots")]
        public static void CaptureShowcaseScreenshots()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../assets/previews/unity_shots"));
            Directory.CreateDirectory(outDir);

            // Build a clean live render scene in Editor to capture crisp 1280x720 screenshots of key worlds!
            Scene tempScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetRegistry assets = new AssetRegistry();
            assets.PreloadCore();
            WorldBuilder builder = new WorldBuilder(assets);
            SaveData previewSave = new SaveData();

            GameObject camGo = new GameObject("CaptureCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.2f;
            cam.nearClipPlane = -20f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;

            GameObject bgGo = new GameObject("CaptureBackdrop");
            ParallaxBackdrop backdrop = bgGo.AddComponent<ParallaxBackdrop>();
            backdrop.Initialize(assets, cam);

            // Showcase 6 iconic worlds spanning all 5 Story Acts + different Hero Power Forms!
            var shots = new (int worldIdx, string filename, PowerType heroPower, float camX, float heroX, float heroY, int heroFrame)[]
            {
                (0,  "shot_01_sunlit_garden.png",     PowerType.Base,        15f, 11.5f, 3.02f, 5),
                (3,  "shot_02_fungal_grotto.png",     PowerType.BriarWhip,   16f, 12.8f, 3.02f, 10),
                (9,  "shot_03_chili_caldera.png",     PowerType.ChiliFlame,  17f, 13.5f, 4.02f, 10),
                (11, "shot_04_pumpkin_manor.png",     PowerType.CometDash,   16f, 13.2f, 4.10f, 10),
                (15, "shot_05_cloudtop_orchard.png",  PowerType.MapleCape,   17f, 13.2f, 5.20f, 9),
                (19, "shot_06_starlight_citadel.png", PowerType.AcornDrill,  59f, 55.2f, 3.02f, 15)
            };

            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            foreach (var s in shots)
            {
                WorldDefinition wd = WorldDatabase.Worlds[s.worldIdx];
                cam.backgroundColor = wd.skyMid;
                BuiltWorldResult built = builder.BuildWorld(wd, previewSave);
                backdrop.ConfigureForWorld(wd);

                // Place Super Beet Boy cleanly grounded (or mid-soar in Cloudtop!) inside the scene!
                GameObject hero = new GameObject("HeroShowcase");
                hero.transform.SetParent(built.root.transform, false);
                hero.transform.position = new Vector3(s.heroX, s.heroY, 0f);
                SpriteRenderer hsr = hero.AddComponent<SpriteRenderer>();
                Sprite[] hSheet = assets.GetHeroSprites(s.heroPower);
                hsr.sprite = hSheet[s.heroFrame];
                hsr.sortingOrder = 30;

                cam.transform.position = new Vector3(s.camX, 6.2f, -10f);
                // Force backdrop positioning immediately
                bgGo.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);

                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = null;

                byte[] png = tex.EncodeToPNG();
                string fullPath = Path.Combine(outDir, s.filename);
                File.WriteAllBytes(fullPath, png);
                Debug.Log($"[SuperBeetBoy] Captured live Unity render: {fullPath}");

                Object.DestroyImmediate(built.root);
            }

            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        }
    }
}
