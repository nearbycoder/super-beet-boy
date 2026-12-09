using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>F3 toggles a small performance overlay: frame time, sim cost, GC allocations, batches, sprites.</summary>
    public class PerfHud : MonoBehaviour
    {
        public static float AvgFrameMs { get; private set; }
        public static float WorstFrameMs { get; private set; }

        private bool _show;
        private float _accum, _worst;
        private int _frames;
        private string _text = "";
        private readonly StringBuilder _sb = new StringBuilder(256);
        private ProfilerRecorder _gcAlloc, _batches, _setPass;
        private GUIStyle _style;

        private void OnEnable()
        {
            _gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        }

        private void OnDisable()
        {
            _gcAlloc.Dispose();
            _batches.Dispose();
            _setPass.Dispose();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F3)) _show = !_show;
            float ms = Time.unscaledDeltaTime * 1000f;
            _accum += ms;
            _worst = Mathf.Max(_worst, ms);
            _frames++;
            if (_accum < 500f) return;
            AvgFrameMs = _accum / _frames;
            WorstFrameMs = _worst;
            if (_show)
            {
                GameManager gm = GameManager.Instance;
                _sb.Clear();
                _sb.Append("FPS ").Append((1000f / AvgFrameMs).ToString("F0"))
                   .Append("  avg ").Append(AvgFrameMs.ToString("F1")).Append("ms  worst ").Append(_worst.ToString("F1")).Append("ms\n");
                if (gm != null)
                {
                    _sb.Append("sim ").Append(gm.SimMsLastFrame.ToString("F2")).Append("ms x").Append(gm.SimStepsLastFrame)
                       .Append("  sprites ").Append(gm.Entities != null ? gm.Entities.ActiveSpriteCount : 0)
                       .Append("  chunks ").Append(gm.Level != null ? gm.Level.ChunkCount : 0).Append('\n');
                }
                _sb.Append("GC/frame ").Append(_gcAlloc.Valid ? _gcAlloc.LastValue : -1).Append("B  batches ")
                   .Append(_batches.Valid ? _batches.LastValue : -1).Append("  setpass ").Append(_setPass.Valid ? _setPass.LastValue : -1);
                _text = _sb.ToString();
            }
            _accum = 0f;
            _worst = 0f;
            _frames = 0;
        }

        private void OnGUI()
        {
            if (!_show) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(8, 120, 470, 70), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(14, 122, 460, 70), _text, _style);
        }
    }
}
