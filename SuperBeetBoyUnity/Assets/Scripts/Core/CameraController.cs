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
        private float _shakeTrauma;

        public Camera UnityCamera => _cam;

        public void Initialize(Camera cam)
        {
            _cam = cam;
            _cam.orthographic = true;
            _cam.orthographicSize = 7.2f;
            _cam.nearClipPlane = -20f;
            _cam.farClipPlane = 50f;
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
            Vector3 desired = ComputeClampedTarget(_target.position + new Vector3(1.5f, 1.4f, -10f));
            transform.position = desired;
            _smoothVel = Vector3.zero;
        }

        public void AddShake(float amount)
        {
            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + amount);
        }

        private void LateUpdate()
        {
            if (_target == null || _cam == null) return;

            float dt = Time.deltaTime;
            float facing = _facing != null ? _facing() : 1f;
            float desiredLook = facing * 2.1f;
            _lookAheadX = Mathf.MoveTowards(_lookAheadX, desiredLook, dt * 6.5f);

            Vector3 targetPos = new Vector3(_target.position.x + _lookAheadX, _target.position.y + 1.35f, -10f);
            if (_arena)
            {
                float halfW = _cam.orthographicSize * Mathf.Max(1f, _cam.aspect);
                float mid = (_arenaMin + _arenaMax) * 0.5f;
                float span = (_arenaMax - _arenaMin) * 0.5f - halfW;
                targetPos.x = span > 0f ? Mathf.Clamp(_target.position.x, mid - span, mid + span) : mid;
            }
            Vector3 clamped = ComputeClampedTarget(targetPos);

            Vector3 pos = Vector3.SmoothDamp(transform.position, clamped, ref _smoothVel, 0.14f, 45f, dt);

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
            float halfW = halfH * Mathf.Max(1.0f, _cam.aspect);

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
