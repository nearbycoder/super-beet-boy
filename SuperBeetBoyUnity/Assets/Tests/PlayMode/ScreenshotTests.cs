using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SuperBeetBoy.Tests
{
    /// <summary>Boots the real game (title + attract-mode bot), then a live session, and saves full-frame screenshots
    /// (UI included) to assets/previews/unity_shots for visual review.</summary>
    public class ScreenshotTests
    {
        private static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../assets/previews/unity_shots"));

        private static IEnumerator Capture(string name)
        {
            yield return null;
            // batchmode never fires WaitForEndOfFrame, so render the camera (with the canvas in camera space) to a texture
            Camera cam = Camera.main;
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            RenderMode prevMode = canvas != null ? canvas.renderMode : RenderMode.ScreenSpaceOverlay;
            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
            }
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            if (canvas != null) canvas.renderMode = prevMode;
            rt.Release();
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Path.Combine(Dir, name), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        [UnityTest, Category("Screenshots")]
        public IEnumerator TitleAttractModeAndHud()
        {
            GameManager.TestHarnessRequested = false;
            if (GameManager.Instance != null) Object.DestroyImmediate(GameManager.Instance.gameObject);
            new GameObject("ShotGM").AddComponent<GameManager>();
            GameManager gm = GameManager.Instance;
            Assert.IsTrue(gm.DemoMode);
            float x0 = gm.Session.world.p.x;
            // wait on simulated time, not rendered frames: uncapped batchmode frames are far shorter than a sim step
            int f0 = gm.Session.world.frame;
            float t0 = Time.realtimeSinceStartup;
            while (gm.Session.world.frame - f0 < 360 && Time.realtimeSinceStartup - t0 < 30f) yield return null;
            Assert.Greater(gm.Session.world.p.x, x0 + 2f, "attract-mode bot should be playing");
            yield return Capture("ui_title.png");

            int world = int.TryParse(System.Environment.GetEnvironmentVariable("SBB_SHOT_WORLD"), out int w) ? w : 0;
            GameProgress pr = new GameProgress { seenIntro = true };
            gm.BeginSession(pr, false, world);
            gm.AutoPilot = new SuperBeetBoy.Bot.BotPilot(gm.Session, SuperBeetBoy.Bot.BotMode.Expert, 2) { completionist = false };
            gm.AutoPilot.AfterStep();
            for (int i = 0; i < 420; i++)
            {
                if (gm.State == GameState.Dialogue) gm.UI.AdvanceOrSkipDialogue(true);
                yield return null;
            }
            yield return Capture("ui_hud.png");
            GameManager.TestHarnessRequested = true;
        }
    }
}
