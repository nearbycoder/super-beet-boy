using System.IO;
using UnityEditor;
using UnityEditor.Build;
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
    /// - Captures rendered gameplay screenshots (the bot plays into each world first) for visual QA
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
            cam.orthographicSize = CameraController.ViewHalfHeight;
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

            // Stage 4 (build size): SBB_WEBGL_OPT=0 reproduces the pre-optimisation settings for before/after numbers.
            bool optimise = System.Environment.GetEnvironmentVariable("SBB_WEBGL_OPT") != "0";
            NamedBuildTarget web = NamedBuildTarget.WebGL;
            PlayerSettings.WebGL.compressionFormat = optimise ? WebGLCompressionFormat.Brotli : WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // Required for GitHub Pages static hosting (no Content-Encoding headers)
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.SetManagedStrippingLevel(web, optimise ? ManagedStrippingLevel.Medium : ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCodeGeneration(web, optimise ? Il2CppCodeGeneration.OptimizeSize : Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.stripUnusedMeshComponents = optimise;

            string outEnv = System.Environment.GetEnvironmentVariable("SBB_WEBGL_OUT");
            string outDir = string.IsNullOrEmpty(outEnv) ? Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/play")) : Path.GetFullPath(outEnv);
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
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            AssetRegistry assets = new AssetRegistry();
            assets.PreloadCore();

            GameObject camGo = new GameObject("CaptureCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CameraController.ViewHalfHeight;
            cam.nearClipPlane = -20f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;

            ParallaxBackdrop backdrop = new GameObject("CaptureBackdrop").AddComponent<ParallaxBackdrop>();
            backdrop.Initialize(assets, cam);
            VfxPool vfx = new GameObject("Vfx").AddComponent<VfxPool>();
            vfx.Initialize(assets, 8);

            // (world index, frames of bot play before the shot)
            var shots = new (int world, int frames)[] { (0, 420), (2, 900), (3, 2200), (6, 700), (9, 900), (11, 1200), (13, 800), (15, 1500), (16, 900), (19, 2600) };
            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            foreach (var shot in shots)
            {
                GameProgress pr = ProgressBefore(shot.world);
                GameSession session = new GameSession(GameManager.LoadLevelText, pr);
                session.LoadWorld(shot.world, false, false);
                if (session.world.level.width < 4) continue; // level not authored yet
                SuperBeetBoy.Bot.BotPilot bot = new SuperBeetBoy.Bot.BotPilot(session, SuperBeetBoy.Bot.BotMode.Expert, 7) { completionist = false };
                bot.AfterStep();
                for (int f = 0; f < shot.frames && session.world.info.index == shot.world; f++)
                {
                    session.Step(bot.NextInput());
                    bot.AfterStep();
                }

                GameObject root = new GameObject("ShotRoot");
                LevelView level = new GameObject("Level").AddComponent<LevelView>();
                level.transform.SetParent(root.transform, false);
                level.Initialize(assets);
                EntityViews ents = new GameObject("Entities").AddComponent<EntityViews>();
                ents.transform.SetParent(root.transform, false);
                ents.Initialize(assets, vfx);

                WorldSim w = session.world;
                level.Build(w);
                level.Sync(w, 1f);
                ents.Sync(w, 0f, 1f / 60f, 1f);
                backdrop.ConfigureForWorld(w.info);
                cam.backgroundColor = WorldPalette.Get(w.info.index).skyMid;
                float halfW = cam.orthographicSize * 16f / 9f;
                float cx = Mathf.Clamp(w.p.x + 2f, halfW, Mathf.Max(halfW, w.width - halfW));
                float cy = Mathf.Clamp(w.p.y + 1.4f, cam.orthographicSize, Mathf.Max(cam.orthographicSize, w.height - cam.orthographicSize));
                cam.transform.position = new Vector3(cx, cy, -10f);
                backdrop.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);

                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                cam.targetTexture = null;
                RenderTexture.active = null;
                string path = Path.Combine(outDir, $"shot_w{shot.world + 1:00}.png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Debug.Log($"[SuperBeetBoy] Captured {path} (hero at {w.p.x:F1},{w.p.y:F1})");
                Object.DestroyImmediate(root);
            }

            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            if (File.Exists(MainScenePath)) EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        }

        /// <summary>Progress a player would plausibly have on first arriving at a world.</summary>
        public static GameProgress ProgressBefore(int world)
        {
            GameProgress pr = new GameProgress();
            for (int i = 0; i < world; i++)
            {
                WorldInfo w = WorldCatalog.Worlds[i];
                if (w.relic != PowerType.Base) pr.UnlockPower(w.relic);
                if (w.bossId > 0) pr.DefeatBoss(w.bossId);
                if (w.grantsRootKey) pr.hasRootKey = true;
                pr.Discover(i);
            }
            return pr;
        }
    }
}
