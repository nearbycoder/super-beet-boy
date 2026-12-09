using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>
    /// Crisp 2D platformer camera with horizontal look-ahead, soft vertical tracking,
    /// hard world-bounds clamping, and decaying trauma screen-shake.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        private Camera _cam;
        private Transform _target;
        private System.Func<float> _facing;
        private bool _arena;
        private float _arenaMin, _arenaMax;

        private float _minX = 0f;
        private float _maxX = 80f;
        private float _minY = -2f;
        private float _maxY = 24f;

        private float _lookAheadX;
        private Vector3 _smoothVel;
        private float _velX, _velY;
        private bool _grounded = true;
        private float _heroVy;
        private float _anchorY = float.NaN;
        private float _fallLook;
        private float _shakeTrauma;

        /// <summary>Half the visible height in world tiles (about 10 tiles on screen). Smaller = more zoomed in.</summary>
        public const float ViewHalfHeight = 5.0f;
        /// <summary>Minimum half-width kept visible on narrow/portrait screens so the path ahead stays readable.</summary>
        public const float MinHalfWidth = 6.5f;
        /// <summary>Upper bound on zoom-out for very tall screens.</summary>
        public const float MaxHalfHeight = 9f;

        public Camera UnityCamera => _cam;

        /// <summary>Widest zoom used to frame a locked boss arena.</summary>
        public const float ArenaMaxHalfHeight = 7.2f;

        private bool _snapZoom = true;

        private float TargetZoom()
        {
            float aspect = Mathf.Max(0.1f, _cam.aspect);
            float size = Mathf.Clamp(MinHalfWidth / aspect, ViewHalfHeight, MaxHalfHeight);
            if (_arena)
            {
                float arenaHalf = (_arenaMax - _arenaMin) * 0.5f;
                size = Mathf.Max(size, Mathf.Min(arenaHalf / aspect, ArenaMaxHalfHeight));
            }
            return size;
        }

        /// <summary>Eases the ortho size toward the target: fixed height on landscape, widened on portrait, framed for boss arenas.</summary>
        private void FitZoom(float dt)
        {
            float target = TargetZoom();
            if (_snapZoom || dt <= 0f) { _cam.orthographicSize = target; _snapZoom = false; return; }
            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, target, 1f - Mathf.Exp(-dt * 4f));
        }

        public void Initialize(Camera cam)
        {
            _cam = cam;
            _cam.orthographic = true;
            _snapZoom = true;
            FitZoom(0f);
            _cam.nearClipPlane = -20f;
            _cam.farClipPlane = 50f;
        }

        /// <summary>Feeds hero motion so the camera can hold its height during ordinary jumps.</summary>
        public void SetHeroMotion(bool grounded, float vy)
        {
            _grounded = grounded;
            _heroVy = vy;
        }

        public void SetTarget(Transform target, System.Func<float> facing)
        {
            _target = target;
            _facing = facing;
        }

        /// <summary>While a boss arena is locked, frame the whole arena instead of following the hero.</summary>
        public void SetArena(bool locked, float minX, float maxX)
        {
            _arena = locked && minX >= 0f && maxX > minX;
            _arenaMin = minX;
            _arenaMax = maxX;
        }

        public void SetBounds(float minX, float maxX, float minY, float maxY)
        {
            _minX = minX;
            _maxX = maxX;
            _minY = minY;
            _maxY = maxY;
        }

        public void SnapToTarget()
        {
            if (_target == null || _cam == null) return;
            _snapZoom = true;
            FitZoom(0f);
            Vector3 desired = ComputeClampedTarget(_target.position + new Vector3(1.5f, 1.4f, -10f));
            transform.position = desired;
            _smoothVel = Vector3.zero;
            _velX = _velY = 0f;
            _anchorY = _target.position.y;
            _fallLook = 0f;
        }

        public void AddShake(float amount)
        {
            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + amount);
        }

        private void LateUpdate()
        {
            if (_target == null || _cam == null) return;
            float dt = Time.deltaTime;
            FitZoom(dt);
            float facing = _facing != null ? _facing() : 1f;
            float desiredLook = facing * 2.4f;
            _lookAheadX = Mathf.MoveTowards(_lookAheadX, desiredLook, dt * 6.5f);

            // Platform-snapped vertical framing: follow the hero's height when grounded, but hold steady
            // through normal jumps; only chase upward once they climb well above, and immediately when falling below.
            float hy = _target.position.y;
            if (float.IsNaN(_anchorY) || _grounded) _anchorY = hy;
            else if (hy < _anchorY) _anchorY = hy;
            else if (hy > _anchorY + 3.4f) _anchorY = hy - 3.4f;
            float wantFall = (!_grounded && _heroVy < -10f) ? Mathf.Clamp((-_heroVy - 10f) * 0.18f, 0f, 2.4f) : 0f;
            _fallLook = Mathf.MoveTowards(_fallLook, wantFall, dt * 5f);

            Vector3 targetPos = new Vector3(_target.position.x + _lookAheadX, _anchorY + 1.1f - _fallLook, -10f);
            if (_arena)
            {
                float halfW = _cam.orthographicSize * _cam.aspect;
                float mid = (_arenaMin + _arenaMax) * 0.5f;
                float span = (_arenaMax - _arenaMin) * 0.5f - halfW;
                targetPos.x = span > 0f ? Mathf.Clamp(_target.position.x, mid - span, mid + span) : mid;
            }
            Vector3 clamped = ComputeClampedTarget(targetPos);

            Vector3 cur = transform.position;
            Vector3 pos = new Vector3(
                Mathf.SmoothDamp(cur.x, clamped.x, ref _velX, 0.12f, 60f, dt),
                Mathf.SmoothDamp(cur.y, clamped.y, ref _velY, _grounded ? 0.16f : 0.22f, 60f, dt),
                -10f);

            if (_shakeTrauma > 0.001f)
            {
                float mag = _shakeTrauma * _shakeTrauma * 0.42f;
                pos.x += (Mathf.PerlinNoise(Time.unscaledTime * 35f, 1.1f) - 0.5f) * 2f * mag;
                pos.y += (Mathf.PerlinNoise(2.3f, Time.unscaledTime * 35f) - 0.5f) * 2f * mag;
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - dt * 2.4f);
            }

            pos.z = -10f;
            transform.position = pos;
        }

        private Vector3 ComputeClampedTarget(Vector3 raw)
        {
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;

            float loX = _minX + halfW;
            float hiX = _maxX - halfW;
            float loY = _minY + halfH;
            float hiY = _maxY - halfH;

            raw.x = (loX <= hiX) ? Mathf.Clamp(raw.x, loX, hiX) : (_minX + _maxX) * 0.5f;
            raw.y = (loY <= hiY) ? Mathf.Clamp(raw.y, loY, hiY) : (_minY + _maxY) * 0.5f;
            raw.z = -10f;
            return raw;
        }
    }
}
