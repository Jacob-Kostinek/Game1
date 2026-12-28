#if UNITY_EDITOR || DEBUG
using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// Dev-only PNG capture of the 3D view at an exact resolution (Task V1.1).
    /// End = 1920x1080, Shift+End = 1280x720, Ctrl+End = both. Files go to StyleLab/Captures/ in the project
    /// root (outside Assets, git-ignored). Name: scenario_style_camera_WxH_timestamp.png.
    /// UI is not part of the capture (UI boards are captured in V1.3). Keep the Game view still while capturing.
    /// </summary>
    public class CaptureTool : MonoBehaviour
    {
        public static string CaptureFolder
        {
            get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "StyleLab", "Captures"); }
        }

        private string status = "";
        private float statusUntil;

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null || !k.endKey.wasPressedThisFrame) return;
            if (k.ctrlKey.isPressed)
            {
                Capture(1920, 1080);
                Capture(1280, 720);
            }
            else if (k.shiftKey.isPressed) Capture(1280, 720);
            else Capture(1920, 1080);
        }

        public void Capture(int width, int height)
        {
            Camera cam = Camera.main;
            if (cam == null) cam = FindAnyObjectByType<Camera>();
            if (cam == null) { SetStatus("Capture failed: no camera"); return; }

            RenderTexture rt = null;
            Texture2D tex = null;
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            Rect prevRect = cam.rect;   // Camera Lab may letterbox/split the camera; capture always renders the full frame
            try
            {
                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                cam.rect = new Rect(0f, 0f, 1f, 1f);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply(false);

                Directory.CreateDirectory(CaptureFolder);
                string file = Path.Combine(CaptureFolder, BuildFileName(width, height));
                File.WriteAllBytes(file, tex.EncodeToPNG());
                SetStatus("Saved " + Path.GetFileName(file));
                Debug.Log("[StyleLab] Capture saved: " + file);
            }
            catch (Exception e)
            {
                SetStatus("Capture failed: " + e.Message);
                Debug.LogWarning("[StyleLab] Capture failed: " + e);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                cam.rect = prevRect;
                RenderTexture.active = prevActive;
                if (rt != null) Destroy(rt);
                if (tex != null) Destroy(tex);
            }
        }

        private static string BuildFileName(int w, int h)
        {
            string scenario = SceneManager.GetActiveScene().name;
            string style = "NoLab";
            string camera = "C0-current";
            StyleLabController lab = FindAnyObjectByType<StyleLabController>();
            if (lab != null)
            {
                scenario = lab.Scenario;
                style = lab.StyleName;
                camera = lab.CameraPreset;
            }
            return Sanitize(scenario) + "_" + Sanitize(style) + "_" + Sanitize(camera) + "_" + w + "x" + h + "_"
                + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png";
        }

        private static string Sanitize(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s)
                sb.Append(char.IsLetterOrDigit(c) || c == '-' ? c : '-');
            return sb.ToString();
        }

        private void SetStatus(string text)
        {
            status = text;
            statusUntil = Time.unscaledTime + 4f;
        }

        private void OnGUI()
        {
            if (Time.unscaledTime < statusUntil)
                GUI.Label(new Rect(10, Screen.height - 52, 900, 24), status);
        }
    }
}
#endif
