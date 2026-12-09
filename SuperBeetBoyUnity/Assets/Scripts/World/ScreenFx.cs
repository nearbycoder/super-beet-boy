using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Camera-space atmosphere: a lantern-light vignette that follows the hero in dark worlds (Pumpkin Manor),
    /// a softer vignette in caves, a deep-water tint underwater, and a red pulse at low health.
    /// One textured quad + one tint quad; no post-processing stack required (cheap on WebGL).
    /// </summary>
    public class ScreenFx : MonoBehaviour
    {
        private Camera _cam;
        private SpriteRenderer _vignette, _tint;
        private float _strength, _targetStrength, _radius = 1f;
        private Color _tintColor, _targetTint;

        public void Initialize(Camera cam)
        {
            _cam = cam;
            const int N = 256;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color32[] px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / (N * 0.5f) - 1f, dy = (y + 0.5f) / (N * 0.5f) - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    // falloff lives in the inner quarter so the 4x-oversized quad always covers the screen
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.045f, 0.24f, d));
                    px[y * N + x] = new Color32(4, 2, 12, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            _vignette = Make("Vignette", Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N), 90);

            Texture2D white = new Texture2D(2, 2);
            white.SetPixels32(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) });
            white.Apply();
            _tint = Make("Tint", Sprite.Create(white, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f), 89);
        }

        private SpriteRenderer Make(string name, Sprite s, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            go.SetActive(false);
            return sr;
        }

        public void Configure(WorldInfo info)
        {
            int i = info.index;
            bool cave = i == 1 || i == 3 || i == 13 || i == 18;
            _targetStrength = info.dark ? 1f : cave ? 0.45f : 0f;
            _radius = info.dark ? 0.55f : 1.15f;
            _targetTint = info.underwater ? new Color(0.05f, 0.25f, 0.55f, 0.22f)
                : i == 9 ? new Color(0.9f, 0.25f, 0.05f, 0.08f)
                : i == 8 ? new Color(0.7f, 0.9f, 1f, 0.06f)
                : new Color(0f, 0f, 0f, 0f);
        }

        public void Sync(Vector2 hero, int hearts, float dt, float time)
        {
            if (_cam == null) return;
            _strength = Mathf.MoveTowards(_strength, _targetStrength, dt * 1.5f);
            _tintColor = Color.Lerp(_tintColor, _targetTint, 1f - Mathf.Exp(-3f * dt));
            float halfH = _cam.orthographicSize, halfW = halfH * _cam.aspect;
            Vector3 camPos = _cam.transform.position;

            Color tint = _tintColor;
            if (hearts == 1)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
                tint = Color.Lerp(tint, new Color(0.8f, 0f, 0.1f, 0.12f + 0.06f * pulse), 0.7f);
            }
            bool tintOn = tint.a > 0.005f;
            if (_tint.gameObject.activeSelf != tintOn) _tint.gameObject.SetActive(tintOn);
            if (tintOn)
            {
                _tint.transform.position = new Vector3(camPos.x, camPos.y, 0f);
                _tint.transform.localScale = new Vector3(halfW * 2.2f, halfH * 2.2f, 1f);
                _tint.color = tint;
            }

            bool vigOn = _strength > 0.01f;
            if (_vignette.gameObject.activeSelf != vigOn) _vignette.gameObject.SetActive(vigOn);
            if (!vigOn) return;
            // Centre on the hero (lantern) in dark worlds, on the camera otherwise; flicker slightly.
            Vector2 c = _radius < 1f ? hero + new Vector2(0f, 0.8f) : new Vector2(camPos.x, camPos.y);
            float flicker = _radius < 1f ? 1f + Mathf.Sin(time * 11f) * 0.015f + Mathf.Sin(time * 3.7f) * 0.02f : 1f;
            float size = Mathf.Max(halfW, halfH) * 2f * _radius * flicker * (_radius < 1f ? 1f : 1.25f);
            _vignette.transform.position = new Vector3(c.x, c.y, 0f);
            _vignette.transform.localScale = new Vector3(size * 8f, size * 8f, 1f);
            _vignette.color = new Color(1f, 1f, 1f, _strength);
        }
    }
}
