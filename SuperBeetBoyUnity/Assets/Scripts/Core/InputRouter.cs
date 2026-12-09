using UnityEngine;

namespace SuperBeetBoy
{
    public enum InputDeviceMode
    {
        Keyboard,
        Gamepad,
        Touch
    }

    /// <summary>
    /// Unified zero-GC input router combining Keyboard, Xbox/PlayStation/Switch Gamepads,
    /// Multi-Touch virtual controls, and automated PlayMode test injection.
    /// Automatically detects active input device mode for dynamic HUD hints & touch overlay visibility.
    /// </summary>
    public class InputRouter : MonoBehaviour
    {
        public const float StickDeadzone = 0.22f;

        public InputDeviceMode ActiveMode { get; private set; } = InputDeviceMode.Keyboard;
        public bool ForceShowTouchControls { get; set; }

        // Per-frame sampled gameplay inputs
        public float MoveX { get; private set; }
        public float MoveY { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool ActionPressed { get; private set; }
        public bool SprintHeld { get; private set; }
        public int PowerCycleDelta { get; private set; }
        public int DirectPowerSlot { get; private set; } // -1 none, 0..6 direct slot
        public bool MapPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool ConfirmPressed { get; private set; }
        public bool CancelPressed { get; private set; }
        public int MenuNavX { get; private set; }
        public int MenuNavY { get; private set; }

        // Multi-touch state driven by TouchControlsOverlay (multi-finger simultaneous safe!)
        private float _touchMoveX;
        private float _touchMoveY;
        private bool _touchJumpHeld;
        private bool _touchJumpPressedQueued;
        private bool _touchActionPressedQueued;
        private bool _touchSprintHeld;
        private int _touchPowerCycleQueued;
        private bool _touchMapQueued;
        private bool _touchPauseQueued;

        // Test injection state
        private bool _testOverride;
        private float _testMoveX;
        private float _testMoveY;
        private bool _testJumpHeld;
        private bool _testJumpPressed;
        private bool _testActionPressed;

        // Gamepad menu-navigation repeat cooldown
        private float _navCooldown;
        private bool _hasGamepadConnected;
        private float _gamepadPollTimer;

        public bool HasGamepadConnected => _hasGamepadConnected;
        public bool ShouldDisplayTouchControls =>
            ForceShowTouchControls || ActiveMode == InputDeviceMode.Touch || (Input.touchSupported && Application.isMobilePlatform);

        public static Vector2 ApplyRadialDeadzone(Vector2 raw, float deadzone = StickDeadzone)
        {
            float mag = raw.magnitude;
            if (mag < deadzone) return Vector2.zero;
            float scaled = Mathf.Clamp01((mag - deadzone) / (1f - deadzone));
            return (raw / mag) * scaled;
        }

        public void SetTouchMove(float x, float y)
        {
            _touchMoveX = Mathf.Clamp(x, -1f, 1f);
            _touchMoveY = Mathf.Clamp(y, -1f, 1f);
            if (Mathf.Abs(x) > 0.05f || Mathf.Abs(y) > 0.05f)
                ActiveMode = InputDeviceMode.Touch;
        }

        public void SetTouchJump(bool held, bool pressedThisEvent)
        {
            _touchJumpHeld = held;
            if (pressedThisEvent)
            {
                _touchJumpPressedQueued = true;
                ActiveMode = InputDeviceMode.Touch;
            }
        }

        public void TriggerTouchAction()
        {
            _touchActionPressedQueued = true;
            ActiveMode = InputDeviceMode.Touch;
        }

        public void SetTouchSprint(bool held)
        {
            _touchSprintHeld = held;
            if (held) ActiveMode = InputDeviceMode.Touch;
        }

        public void TriggerTouchPowerCycle(int delta)
        {
            _touchPowerCycleQueued = delta;
            ActiveMode = InputDeviceMode.Touch;
        }

        public void TriggerTouchMap()
        {
            _touchMapQueued = true;
            ActiveMode = InputDeviceMode.Touch;
        }

        public void TriggerTouchPause()
        {
            _touchPauseQueued = true;
            ActiveMode = InputDeviceMode.Touch;
        }

        public void SetTestInput(float mx, float my, bool jumpHeld, bool jumpPressed, bool actionPressed)
        {
            _testOverride = true;
            _testMoveX = mx;
            _testMoveY = my;
            _testJumpHeld = jumpHeld;
            if (jumpPressed) _testJumpPressed = true;
            if (actionPressed) _testActionPressed = true;
        }

        public void ClearTestInput()
        {
            _testOverride = false;
            _testJumpPressed = false;
            _testActionPressed = false;
        }

        public void SetModeForTest(InputDeviceMode mode) => ActiveMode = mode;

        public void ResetTouchInputs()
        {
            _touchMoveX = 0f;
            _touchMoveY = 0f;
            _touchJumpHeld = false;
            _touchJumpPressedQueued = false;
            _touchActionPressedQueued = false;
            _touchSprintHeld = false;
            _touchPowerCycleQueued = 0;
            _touchMapQueued = false;
            _touchPauseQueued = false;
        }

        private void Update()
        {
            // Periodically check connected joystick list (low frequency so zero per-frame alloc!)
            _gamepadPollTimer -= Time.unscaledDeltaTime;
            if (_gamepadPollTimer <= 0f)
            {
                _gamepadPollTimer = 1.5f;
                string[] names = Input.GetJoystickNames();
                bool any = false;
                if (names != null)
                {
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (!string.IsNullOrEmpty(names[i])) { any = true; break; }
                    }
                }
                _hasGamepadConnected = any;
            }

            if (_testOverride)
            {
                MoveX = _testMoveX;
                MoveY = _testMoveY;
                JumpHeld = _testJumpHeld;
                JumpPressed = _testJumpPressed;
                ActionPressed = _testActionPressed;
                _testJumpPressed = false;
                _testActionPressed = false;
                SprintHeld = false;
                PowerCycleDelta = 0;
                DirectPowerSlot = -1;
                MapPressed = false;
                PausePressed = false;
                ConfirmPressed = JumpPressed;
                CancelPressed = false;
                MenuNavX = 0;
                MenuNavY = 0;
                return;
            }

            SampleLiveInputs();
        }

        private void SampleLiveInputs()
        {
            // 1. Keyboard directional input
            float kx = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kx -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kx += 1f;

            float ky = 0f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) ky -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) ky += 1f;

            bool keyMoved = Mathf.Abs(kx) > 0.01f || Mathf.Abs(ky) > 0.01f;

            // 2. Gamepad analog stick / D-pad via Unity Horizontal & Vertical axes with radial deadzone
            Vector2 axisRaw = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Vector2 stick = ApplyRadialDeadzone(axisRaw, StickDeadzone);
            bool padMoved = !keyMoved && (stick.sqrMagnitude > 0.01f);

            // Detect gamepad button activity (Xbox A/B/X/Y/LB/RB/Back/Start, DualSense, Switch Pro)
            bool padJumpDown = Input.GetKeyDown(KeyCode.JoystickButton0);
            bool padJumpHeld = Input.GetKey(KeyCode.JoystickButton0);
            bool padActionDown = Input.GetKeyDown(KeyCode.JoystickButton2) || Input.GetKeyDown(KeyCode.JoystickButton1);
            bool padSprintHeld = Input.GetKey(KeyCode.JoystickButton3) || Input.GetKey(KeyCode.JoystickButton5);
            bool padPrevPower = Input.GetKeyDown(KeyCode.JoystickButton4);
            bool padNextPower = Input.GetKeyDown(KeyCode.JoystickButton5);
            bool padMapDown = Input.GetKeyDown(KeyCode.JoystickButton6) || Input.GetKeyDown(KeyCode.JoystickButton8);
            bool padPauseDown = Input.GetKeyDown(KeyCode.JoystickButton7) || Input.GetKeyDown(KeyCode.JoystickButton9);
            bool padCancelDown = Input.GetKeyDown(KeyCode.JoystickButton1);

            bool anyPadBtn = padJumpDown || padActionDown || padPrevPower || padNextPower || padMapDown || padPauseDown;
            if (padMoved || anyPadBtn) ActiveMode = InputDeviceMode.Gamepad;

            // Keyboard buttons
            bool keyJumpDown = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.K);
            bool keyJumpHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.K);
            bool keyActionDown = Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.X);
            bool keySprintHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool keyPrevPower = Input.GetKeyDown(KeyCode.Q);
            bool keyNextPower = Input.GetKeyDown(KeyCode.E);
            bool keyMapDown = Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Tab);
            bool keyPauseDown = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            bool keyConfirmDown = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);

            if (keyMoved || keyJumpDown || keyActionDown || keyPrevPower || keyNextPower || keyMapDown || keyPauseDown)
                ActiveMode = InputDeviceMode.Keyboard;

            if (Input.touchCount > 0)
                ActiveMode = InputDeviceMode.Touch;

            // Combine MoveX / MoveY smoothly (Touch overrides if actively dragged, else Keyboard, else Gamepad Stick)
            if (Mathf.Abs(_touchMoveX) > 0.05f || Mathf.Abs(_touchMoveY) > 0.05f)
            {
                MoveX = _touchMoveX;
                MoveY = _touchMoveY;
            }
            else if (keyMoved)
            {
                MoveX = kx;
                MoveY = ky;
            }
            else
            {
                MoveX = stick.x;
                MoveY = stick.y;
            }

            JumpHeld = keyJumpHeld || padJumpHeld || _touchJumpHeld;
            JumpPressed = keyJumpDown || padJumpDown || _touchJumpPressedQueued;
            ActionPressed = keyActionDown || padActionDown || _touchActionPressedQueued || (Input.GetMouseButtonDown(0) && ActiveMode == InputDeviceMode.Keyboard && !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject());
            SprintHeld = keySprintHeld || padSprintHeld || _touchSprintHeld;

            PowerCycleDelta = 0;
            if (keyPrevPower || padPrevPower) PowerCycleDelta = -1;
            else if (keyNextPower || padNextPower) PowerCycleDelta = 1;
            else if (_touchPowerCycleQueued != 0) PowerCycleDelta = _touchPowerCycleQueued;

            DirectPowerSlot = -1;
            if (Input.GetKeyDown(KeyCode.Alpha0)) DirectPowerSlot = 0;
            else if (Input.GetKeyDown(KeyCode.Alpha1)) DirectPowerSlot = 1;
            else if (Input.GetKeyDown(KeyCode.Alpha2)) DirectPowerSlot = 2;
            else if (Input.GetKeyDown(KeyCode.Alpha3)) DirectPowerSlot = 3;
            else if (Input.GetKeyDown(KeyCode.Alpha4)) DirectPowerSlot = 4;
            else if (Input.GetKeyDown(KeyCode.Alpha5)) DirectPowerSlot = 5;
            else if (Input.GetKeyDown(KeyCode.Alpha6)) DirectPowerSlot = 6;

            MapPressed = keyMapDown || padMapDown || _touchMapQueued;
            PausePressed = keyPauseDown || padPauseDown || _touchPauseQueued;
            ConfirmPressed = keyConfirmDown || padJumpDown || _touchJumpPressedQueued;
            CancelPressed = Input.GetKeyDown(KeyCode.Escape) || padCancelDown;

            // Menu discrete directional navigation with clean repeat rate for Gamepad & Keyboard
            MenuNavX = 0;
            MenuNavY = 0;
            if (_navCooldown > 0f) _navCooldown -= Time.unscaledDeltaTime;
            if (_navCooldown <= 0f)
            {
                if (MoveX > 0.55f) { MenuNavX = 1; _navCooldown = 0.22f; }
                else if (MoveX < -0.55f) { MenuNavX = -1; _navCooldown = 0.22f; }
                else if (MoveY > 0.55f) { MenuNavY = 1; _navCooldown = 0.22f; }
                else if (MoveY < -0.55f) { MenuNavY = -1; _navCooldown = 0.22f; }
            }
            if (Mathf.Abs(MoveX) < 0.25f && Mathf.Abs(MoveY) < 0.25f)
                _navCooldown = 0f;

            // Consume single-frame queued touch triggers
            _touchJumpPressedQueued = false;
            _touchActionPressedQueued = false;
            _touchPowerCycleQueued = 0;
            _touchMapQueued = false;
            _touchPauseQueued = false;
        }
    }
}
