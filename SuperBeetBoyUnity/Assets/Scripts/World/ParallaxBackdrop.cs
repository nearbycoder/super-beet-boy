using System.Collections.Generic;
using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Pass 7 & 9 Polished Multi-Layer Parallax Environment:
    /// - Cached per-world 3-stop gradient skyboxes (zero texture allocation/churn across transitions!)
    /// - Celestial centerpiece (Sun / Harvest Moon / Cosmic Starlight Nebula)
    /// - Drifting clouds / twinkling starfield parallax layer
    /// - Dual depth-tinted silhouette hill ridges
    /// - 32 zero-GC biome weather motes (petals, fireflies, spores, snow, embers, bubbles, leaves, stars)
    /// </summary>
    public class ParallaxBackdrop : MonoBehaviour
    {
        private sealed class WeatherMote
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Vector2 offset;
            public Vector2 vel;
            public float phase;
            public float scale;
        }

        private Camera _cam;
        private AssetRegistry _assets;
        private SpriteRenderer _skySr;
        private SpriteRenderer _celestialSr;
        private SpriteRenderer _celestialHaloSr;
        private readonly Sprite[] _cachedSkySprites = new Sprite[20];
        private readonly List<Transform> _hillLayers = new List<Transform>();
        private readonly List<Transform> _skyAccents = new List<Transform>(14);
        private readonly List<SpriteRenderer> _skyAccentSrs = new List<SpriteRenderer>(14);
        private readonly List<WeatherMote> _motes = new List<WeatherMote>(40);

        public int CachedSkyTextureCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _cachedSkySprites.Length; i++)
                    if (_cachedSkySprites[i] != null) n++;
                return n;
            }
        }

        public void Initialize(AssetRegistry assets, Camera cam)
        {
            _assets = assets;
            _cam = cam;

            GameObject skyGo = new GameObject("SkyGradient");
            skyGo.transform.SetParent(transform, false);
            _skySr = skyGo.AddComponent<SpriteRenderer>();
            _skySr.sortingOrder = -100;
            _skySr.transform.localScale = new Vector3(44f, 0.72f, 1f);

            // Celestial Orb + soft atmospheric halo (Sun / Moon / Starlight Core)
            GameObject haloGo = new GameObject("CelestialHalo");
            haloGo.transform.SetParent(transform, false);
            _celestialHaloSr = haloGo.AddComponent<SpriteRenderer>();
            _celestialHaloSr.sprite = assets.SoftCircleSprite;
            _celestialHaloSr.sortingOrder = -96;
            haloGo.transform.localScale = new Vector3(6.8f, 6.8f, 1f);

            GameObject orbGo = new GameObject("CelestialOrb");
            orbGo.transform.SetParent(transform, false);
            _celestialSr = orbGo.AddComponent<SpriteRenderer>();
            _celestialSr.sprite = assets.SoftCircleSprite;
            _celestialSr.sortingOrder = -95;
            orbGo.transform.localScale = new Vector3(2.8f, 2.8f, 1f);

            // 12 reusable drifting clouds / distant stars
            for (int i = 0; i < 12; i++)
            {
                GameObject acc = new GameObject($"SkyAccent_{i}");
                acc.transform.SetParent(transform, false);
                SpriteRenderer sr = acc.AddComponent<SpriteRenderer>();
                sr.sprite = assets.SoftCircleSprite;
                sr.sortingOrder = -90;
                _skyAccents.Add(acc.transform);
                _skyAccentSrs.Add(sr);
            }

            // 32 reusable weather motes (zero runtime allocations)
            for (int i = 0; i < 32; i++)
            {
                GameObject m = new GameObject($"WeatherMote_{i}");
                m.transform.SetParent(transform, false);
                SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
                sr.sprite = assets.SoftCircleSprite;
                sr.sortingOrder = -20;
                _motes.Add(new WeatherMote
                {
                    tr = m.transform,
                    sr = sr,
                    offset = new Vector2(Random.Range(-16f, 16f), Random.Range(-9f, 9f)),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    scale = Random.Range(0.14f, 0.34f)
                });
            }
        }

        public void ConfigureForWorld(WorldInfo world)
        {
            WorldPalette.Entry pal = WorldPalette.Get(world.index);
            // Cached 3-stop vertical sky gradient (zero Texture2D churn on repeat visits!)
            if (_cachedSkySprites[world.index] == null)
            {
                Texture2D gradTex = new Texture2D(2, 64, TextureFormat.RGBA32, false);
                gradTex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < 64; y++)
                {
                    float u = y / 63f;
                    Color c = u < 0.48f
                        ? Color.Lerp(pal.skyHorizon, pal.skyMid, u / 0.48f)
                        : Color.Lerp(pal.skyMid, pal.skyTop, (u - 0.48f) / 0.52f);
                    gradTex.SetPixel(0, y, c);
                    gradTex.SetPixel(1, y, c);
                }
                gradTex.Apply();
                _cachedSkySprites[world.index] = Sprite.Create(gradTex, new Rect(0, 0, 2, 64), new Vector2(0.5f, 0.5f), 2f);
            }
            _skySr.sprite = _cachedSkySprites[world.index];

            // Configure celestial body mood
            bool darkSky = (pal.skyTop.r + pal.skyTop.g + pal.skyTop.b) < 0.55f;
            if (world.index == 19)
            {
                _celestialSr.color = new Color(0.95f, 0.72f, 1f, 0.92f);
                _celestialHaloSr.color = new Color(0.68f, 0.28f, 0.95f, 0.36f);
            }
            else if (darkSky)
            {
                _celestialSr.color = new Color(0.96f, 0.95f, 0.78f, 0.82f);
                _celestialHaloSr.color = new Color(0.62f, 0.72f, 1f, 0.22f);
            }
            else
            {
                _celestialSr.color = new Color(1f, 0.96f, 0.74f, 0.95f);
                _celestialHaloSr.color = new Color(1f, 0.88f, 0.45f, 0.32f);
            }

            // Clouds vs Starfield accent layer
            for (int i = 0; i < _skyAccents.Count; i++)
            {
                if (darkSky)
                {
                    float s = 0.14f + ((i * 7 + (world.index * 7 + 3)) % 3) * 0.08f;
                    _skyAccents[i].localScale = new Vector3(s, s, 1f);
                    _skyAccentSrs[i].color = new Color(1f, 0.98f, 0.85f, 0.72f);
                }
                else
                {
                    float w = 3.2f + ((i * 5 + (world.index * 7 + 3)) % 4) * 1.1f;
                    float h = 1.4f + ((i * 3) % 3) * 0.35f;
                    _skyAccents[i].localScale = new Vector3(w, h, 1f);
                    _skyAccentSrs[i].color = new Color(1f, 1f, 1f, 0.36f);
                }
            }

            // Rebuild distant silhouette hill ridges
            for (int i = 0; i < _hillLayers.Count; i++)
                if (_hillLayers[i] != null) Destroy(_hillLayers[i].gameObject);
            _hillLayers.Clear();

            for (int layer = 0; layer < 2; layer++)
            {
                GameObject ridge = new GameObject($"ParallaxRidge_{layer}");
                ridge.transform.SetParent(transform, false);
                Color tint = Color.Lerp(pal.hill, pal.skyHorizon, layer == 0 ? 0.42f : 0.14f);
                tint.a = layer == 0 ? 0.55f : 0.78f;

                int bumps = 14;
                for (int b = 0; b < bumps; b++)
                {
                    GameObject mound = new GameObject($"Mound_{b}");
                    mound.transform.SetParent(ridge.transform, false);
                    SpriteRenderer msr = mound.AddComponent<SpriteRenderer>();
                    msr.sprite = _assets.SoftCircleSprite;
                    msr.color = tint;
                    msr.sortingOrder = layer == 0 ? -80 : -60;
                    float w = (layer == 0 ? 12.5f : 8.5f) + ((b * 17 + (world.index * 7 + 3)) % 5);
                    float h = (layer == 0 ? 8.5f : 6.0f) + ((b * 13 + (world.index * 7 + 3)) % 4);
                    mound.transform.localPosition = new Vector3(b * 6.5f - 10f, (layer == 0 ? 1.8f : 0.4f), 0f);
                    mound.transform.localScale = new Vector3(w, h, 1f);
                }
                _hillLayers.Add(ridge.transform);
            }

            ConfigureWeatherMotes(world);
        }

        private void ConfigureWeatherMotes(WorldInfo world)
        {
            Color c;
            Vector2 vel;
            switch (world.weather)
            {
                case WeatherType.Petals: c = new Color(1f, 0.85f, 0.92f, 0.8f); vel = new Vector2(-1.4f, -1.2f); break;
                case WeatherType.Fireflies: c = new Color(0.88f, 1f, 0.38f, 0.85f); vel = new Vector2(0.5f, 0.4f); break;
                case WeatherType.GlowingSpores: c = new Color(0.35f, 0.95f, 1f, 0.75f); vel = new Vector2(0.3f, 0.9f); break;
                case WeatherType.HoneySparkles: c = new Color(1f, 0.86f, 0.25f, 0.8f); vel = new Vector2(-0.5f, -0.8f); break;
                case WeatherType.Bubbles: c = new Color(0.65f, 0.96f, 1f, 0.65f); vel = new Vector2(0.2f, 1.8f); break;
                case WeatherType.Snowfall: c = new Color(0.95f, 0.98f, 1f, 0.9f); vel = new Vector2(-1.2f, -2.6f); break;
                case WeatherType.RisingEmbers: c = new Color(1f, 0.45f, 0.1f, 0.85f); vel = new Vector2(0.7f, 2.8f); break;
                case WeatherType.HauntedMist: c = new Color(0.72f, 0.52f, 0.95f, 0.42f); vel = new Vector2(-0.9f, 0.3f); break;
                case WeatherType.SteamPuffs: c = new Color(0.92f, 0.92f, 0.88f, 0.45f); vel = new Vector2(0.6f, 2.0f); break;
                case WeatherType.CrystalSparkles: c = new Color(0.92f, 0.45f, 1f, 0.82f); vel = new Vector2(0.2f, 0.5f); break;
                case WeatherType.AutumnLeaves: c = new Color(1f, 0.52f, 0.14f, 0.85f); vel = new Vector2(-2.2f, -1.6f); break;
                case WeatherType.StormSparks: c = new Color(1f, 0.95f, 0.3f, 0.88f); vel = new Vector2(-3.2f, -2.5f); break;
                case WeatherType.SugarSprinkles: c = new Color(1f, 0.65f, 0.85f, 0.85f); vel = new Vector2(-0.8f, -1.5f); break;
                case WeatherType.CosmicStars: c = new Color(1f, 0.94f, 0.55f, 0.92f); vel = new Vector2(-0.4f, 0.15f); break;
                default: c = new Color(1f, 0.95f, 0.8f, 0.55f); vel = new Vector2(-0.6f, 0.3f); break;
            }

            for (int i = 0; i < _motes.Count; i++)
            {
                WeatherMote m = _motes[i];
                m.sr.color = c;
                m.vel = vel * Random.Range(0.7f, 1.3f);
                m.tr.localScale = Vector3.one * m.scale;
            }
        }

        private void LateUpdate()
        {
            if (_cam == null) return;
            Vector3 cp = _cam.transform.position;
            _skySr.transform.position = new Vector3(cp.x, cp.y, 0f);

            // Celestial orb drifts slowly in upper-right sky
            Vector3 orbPos = new Vector3(cp.x + 6.5f - cp.x * 0.04f, cp.y + 4.3f, 0f);
            _celestialSr.transform.position = orbPos;
            _celestialHaloSr.transform.position = orbPos;

            float t = Time.time;
            for (int i = 0; i < _skyAccents.Count; i++)
            {
                float x = Mathf.Repeat(i * 3.1f - t * 0.25f - cp.x * 0.12f, 28f) - 14f;
                float y = 0.8f + ((i * 7 + 3) % 11) * 0.56f;
                _skyAccents[i].position = new Vector3(cp.x + x, cp.y + y, 0f);
            }

            for (int i = 0; i < _hillLayers.Count; i++)
            {
                float parallax = i == 0 ? 0.72f : 0.48f;
                _hillLayers[i].position = new Vector3(cp.x * parallax, cp.y * 0.25f, 0f);
            }

            float dt = Time.deltaTime;
            for (int i = 0; i < _motes.Count; i++)
            {
                WeatherMote m = _motes[i];
                m.offset.x += (m.vel.x + Mathf.Sin(t * 1.8f + m.phase) * 0.45f) * dt;
                m.offset.y += m.vel.y * dt;

                if (m.offset.x < -16f) m.offset.x += 32f;
                else if (m.offset.x > 16f) m.offset.x -= 32f;
                if (m.offset.y < -9f) m.offset.y += 18f;
                else if (m.offset.y > 9f) m.offset.y -= 18f;

                m.tr.position = new Vector3(cp.x + m.offset.x, cp.y + m.offset.y, 0f);
            }
        }
    }
}
