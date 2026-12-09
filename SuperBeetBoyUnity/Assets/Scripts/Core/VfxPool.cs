using System.Collections.Generic;
using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Lightweight zero-allocation VFX & transient sprite burst pool for crisp platformer game-feel:
    /// stomp dust puffs, power sparkles, hit flashes, dash afterimages, and floating burst particles.
    /// </summary>
    public class VfxPool : MonoBehaviour
    {
        private sealed class ActiveParticle
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Vector2 velocity;
            public float gravity;
            public float age;
            public float lifetime;
            public float startScale;
            public float endScale;
            public Color startColor;
            public Color endColor;
            public float spinSpeed;
            public bool active;
        }

        private sealed class ActivePopup
        {
            public Transform tr;
            public TextMesh tm;
            public float age;
            public float lifetime;
            public Color color;
            public bool active;
        }

        private readonly List<ActiveParticle> _pool = new List<ActiveParticle>(160);
        private readonly List<ActivePopup> _popups = new List<ActivePopup>(24);
        private AssetRegistry _assets;
        private int _nextCursor;
        private int _popupCursor;

        public void Initialize(AssetRegistry assets, int prewarmCount = 96)
        {
            _assets = assets;
            for (int i = 0; i < prewarmCount; i++)
            {
                _pool.Add(CreateSlot(i));
            }
            for (int i = 0; i < 16; i++)
            {
                _popups.Add(CreatePopupSlot(i));
            }
        }

        private ActivePopup CreatePopupSlot(int index)
        {
            GameObject go = new GameObject($"Popup_{index}");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 36;
            tm.characterSize = 0.085f;
            tm.fontStyle = FontStyle.Bold;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 60;
            return new ActivePopup { tr = go.transform, tm = tm };
        }

        public void SpawnPopupText(Vector2 pos, string text, Color color)
        {
            if (_popups.Count == 0) return;
            ActivePopup slot = _popups[_popupCursor];
            _popupCursor = (_popupCursor + 1) % _popups.Count;
            slot.active = true;
            slot.age = 0f;
            slot.lifetime = 0.85f;
            slot.color = color;
            slot.tm.text = text;
            slot.tm.color = color;
            slot.tr.position = new Vector3(pos.x, pos.y + 0.9f, 0f);
            slot.tr.localScale = Vector3.one * 0.9f;
            slot.tr.gameObject.SetActive(true);
        }

        private ActiveParticle CreateSlot(int index)
        {
            GameObject go = new GameObject($"Vfx_{index}");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _assets.SoftCircleSprite;
            sr.sortingOrder = 45;
            return new ActiveParticle
            {
                tr = go.transform,
                sr = sr,
                active = false
            };
        }

        private ActiveParticle Acquire()
        {
            int count = _pool.Count;
            for (int i = 0; i < count; i++)
            {
                int idx = (_nextCursor + i) % count;
                if (!_pool[idx].active)
                {
                    _nextCursor = (idx + 1) % count;
                    return _pool[idx];
                }
            }
            if (count < 220)
            {
                ActiveParticle extra = CreateSlot(count);
                _pool.Add(extra);
                return extra;
            }
            // Recycle oldest cursor slot cleanly without allocating
            ActiveParticle recycled = _pool[_nextCursor];
            _nextCursor = (_nextCursor + 1) % count;
            return recycled;
        }

        public void SpawnBurst(Vector2 pos, Color color, int count = 8, float speed = 4.5f, float scale = 0.28f, float lifetime = 0.35f, float gravity = 6f)
        {
            if (_assets == null) return;
            for (int i = 0; i < count; i++)
            {
                float angle = (Mathf.PI * 2f * i / count) + Random.Range(-0.28f, 0.28f);
                float spd = speed * Random.Range(0.55f, 1.25f);
                SpawnSingle(
                    pos,
                    new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd + 1.2f),
                    _assets.SoftCircleSprite,
                    color,
                    new Color(color.r, color.g, color.b, 0f),
                    scale * Random.Range(0.75f, 1.25f),
                    scale * 0.1f,
                    lifetime * Random.Range(0.75f, 1.2f),
                    gravity,
                    false
                );
            }
        }

        public void SpawnDustPuff(Vector2 footPos, int count = 5)
        {
            if (_assets == null) return;
            Color dust = new Color(0.95f, 0.92f, 0.84f, 0.72f);
            for (int i = 0; i < count; i++)
            {
                float vx = Random.Range(-2.2f, 2.2f);
                float vy = Random.Range(0.6f, 2.0f);
                SpawnSingle(
                    footPos + new Vector2(Random.Range(-0.25f, 0.25f), 0.05f),
                    new Vector2(vx, vy),
                    _assets.SoftCircleSprite,
                    dust,
                    new Color(dust.r, dust.g, dust.b, 0f),
                    0.26f,
                    0.52f,
                    0.28f,
                    -0.5f,
                    false
                );
            }
        }

        public void SpawnAfterimage(Vector2 pos, Sprite sprite, bool flipX, Color tint, float lifetime = 0.22f)
        {
            if (sprite == null) return;
            SpawnSingle(
                pos,
                Vector2.zero,
                sprite,
                new Color(tint.r, tint.g, tint.b, 0.58f),
                new Color(tint.r, tint.g, tint.b, 0f),
                1.0f,
                1.0f,
                lifetime,
                0f,
                flipX,
                sortingOrder: 24
            );
        }

        private void SpawnSingle(
            Vector2 pos,
            Vector2 velocity,
            Sprite sprite,
            Color startColor,
            Color endColor,
            float startScale,
            float endScale,
            float lifetime,
            float gravity,
            bool flipX,
            int sortingOrder = 45)
        {
            ActiveParticle p = Acquire();
            p.active = true;
            p.age = 0f;
            p.lifetime = Mathf.Max(0.05f, lifetime);
            p.velocity = velocity;
            p.gravity = gravity;
            p.startScale = startScale;
            p.endScale = endScale;
            p.startColor = startColor;
            p.endColor = endColor;
            p.spinSpeed = flipX ? 0f : Random.Range(-120f, 120f);
            p.tr.position = new Vector3(pos.x, pos.y, 0f);
            p.tr.localScale = new Vector3(startScale, startScale, 1f);
            p.tr.rotation = Quaternion.identity;
            p.sr.sprite = sprite;
            p.sr.flipX = flipX;
            p.sr.color = startColor;
            p.sr.sortingOrder = sortingOrder;
            p.tr.gameObject.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            int count = _pool.Count;
            for (int i = 0; i < count; i++)
            {
                ActiveParticle p = _pool[i];
                if (!p.active) continue;

                p.age += dt;
                if (p.age >= p.lifetime)
                {
                    p.active = false;
                    p.tr.gameObject.SetActive(false);
                    continue;
                }

                float t = p.age / p.lifetime;
                p.velocity.y -= p.gravity * dt;
                Vector3 pos = p.tr.position;
                pos.x += p.velocity.x * dt;
                pos.y += p.velocity.y * dt;
                p.tr.position = pos;

                float s = Mathf.Lerp(p.startScale, p.endScale, t);
                p.tr.localScale = new Vector3(s, s, 1f);
                if (p.spinSpeed != 0f)
                    p.tr.Rotate(0f, 0f, p.spinSpeed * dt);
                p.sr.color = Color.Lerp(p.startColor, p.endColor, t);
            }

            int pCount = _popups.Count;
            for (int i = 0; i < pCount; i++)
            {
                ActivePopup pop = _popups[i];
                if (!pop.active) continue;
                pop.age += dt;
                if (pop.age >= pop.lifetime)
                {
                    pop.active = false;
                    pop.tr.gameObject.SetActive(false);
                    continue;
                }
                float t = pop.age / pop.lifetime;
                pop.tr.position += Vector3.up * (1.85f * dt * (1f - t * 0.5f));
                Color c = pop.color;
                c.a = 1f - t * t;
                pop.tm.color = c;
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                _pool[i].active = false;
                _pool[i].tr.gameObject.SetActive(false);
            }
            for (int i = 0; i < _popups.Count; i++)
            {
                _popups[i].active = false;
                _popups[i].tr.gameObject.SetActive(false);
            }
        }

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _pool.Count; i++)
                    if (_pool[i].active) n++;
                return n;
            }
        }
    }
}
