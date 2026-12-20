using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace Threadbound
{
    public enum Btn { Jump, Attack, Dash, Bind, Throw, Pause, Up, Down, Restart, Confirm }

    // Keyboard + gamepad input. Works with the new Input System (Unity 6 default)
    // and falls back to the old Input Manager if that is what the project uses.
    public static class GameInput
    {
        const float Dead = 0.4f;
        static int cachedFrame = -1;
        static float stickY, prevStickY;

        public static float X
        {
            get
            {
                float x = 0f;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
                }
                var g = Gamepad.current;
                if (g != null)
                {
                    float sx = g.leftStick.ReadValue().x + g.dpad.ReadValue().x;
                    if (Mathf.Abs(sx) > Dead) x += Mathf.Sign(sx);
                }
#else
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
#endif
                return Mathf.Clamp(x, -1f, 1f);
            }
        }

        public static float Y
        {
            get
            {
                float y = 0f;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;
                }
                y += RawStickY();
#else
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
#endif
                return Mathf.Clamp(y, -1f, 1f);
            }
        }

        public static bool Held(Btn b) { return Query(b, false); }
        public static bool Down(Btn b) { return Query(b, true); }

#if ENABLE_INPUT_SYSTEM
        static float RawStickY()
        {
            var g = Gamepad.current;
            if (g == null) return 0f;
            float sy = g.leftStick.ReadValue().y + g.dpad.ReadValue().y;
            return Mathf.Abs(sy) > Dead ? Mathf.Sign(sy) : 0f;
        }

        static void CacheStick()
        {
            if (cachedFrame == Time.frameCount) return;
            cachedFrame = Time.frameCount;
            prevStickY = stickY;
            stickY = RawStickY();
        }

        static bool K(Key key, bool down)
        {
            var k = Keyboard.current;
            if (k == null) return false;
            KeyControl c = k[key];
            return down ? c.wasPressedThisFrame : c.isPressed;
        }

        static bool G(ButtonControl c, bool down)
        {
            if (c == null) return false;
            return down ? c.wasPressedThisFrame : c.isPressed;
        }

        static bool Query(Btn b, bool down)
        {
            var g = Gamepad.current;
            bool pad = g != null;
            switch (b)
            {
                case Btn.Jump: return K(Key.Space, down) || K(Key.Z, down) || K(Key.K, down) || (pad && G(g.buttonSouth, down));
                case Btn.Attack: return K(Key.J, down) || K(Key.X, down) || (pad && G(g.buttonWest, down));
                case Btn.Dash: return K(Key.LeftShift, down) || K(Key.C, down) || K(Key.L, down) || (pad && (G(g.rightTrigger, down) || G(g.rightShoulder, down)));
                case Btn.Bind: return K(Key.F, down) || K(Key.V, down) || (pad && G(g.buttonNorth, down));
                case Btn.Throw: return K(Key.E, down) || K(Key.U, down) || (pad && (G(g.buttonEast, down) || G(g.leftShoulder, down)));
                case Btn.Pause: return K(Key.Escape, down) || K(Key.P, down) || (pad && G(g.startButton, down));
                case Btn.Restart: return K(Key.R, down) || (pad && G(g.selectButton, down));
                case Btn.Confirm: return K(Key.Enter, down) || K(Key.Space, down) || K(Key.Z, down) || K(Key.J, down) || (pad && G(g.buttonSouth, down));
                case Btn.Up:
                    CacheStick();
                    return K(Key.W, down) || K(Key.UpArrow, down) || (down ? (stickY > 0f && prevStickY <= 0f) : stickY > 0f);
                case Btn.Down:
                    CacheStick();
                    return K(Key.S, down) || K(Key.DownArrow, down) || (down ? (stickY < 0f && prevStickY >= 0f) : stickY < 0f);
            }
            return false;
        }
#else
        static bool K(KeyCode key, bool down) { return down ? Input.GetKeyDown(key) : Input.GetKey(key); }

        static bool Query(Btn b, bool down)
        {
            switch (b)
            {
                case Btn.Jump: return K(KeyCode.Space, down) || K(KeyCode.Z, down) || K(KeyCode.K, down) || K(KeyCode.JoystickButton0, down);
                case Btn.Attack: return K(KeyCode.J, down) || K(KeyCode.X, down) || K(KeyCode.JoystickButton2, down);
                case Btn.Dash: return K(KeyCode.LeftShift, down) || K(KeyCode.C, down) || K(KeyCode.L, down) || K(KeyCode.JoystickButton5, down);
                case Btn.Bind: return K(KeyCode.F, down) || K(KeyCode.V, down) || K(KeyCode.JoystickButton3, down);
                case Btn.Throw: return K(KeyCode.E, down) || K(KeyCode.U, down) || K(KeyCode.JoystickButton1, down);
                case Btn.Pause: return K(KeyCode.Escape, down) || K(KeyCode.P, down) || K(KeyCode.JoystickButton7, down);
                case Btn.Restart: return K(KeyCode.R, down) || K(KeyCode.JoystickButton6, down);
                case Btn.Confirm: return K(KeyCode.Return, down) || K(KeyCode.Space, down) || K(KeyCode.Z, down) || K(KeyCode.J, down) || K(KeyCode.JoystickButton0, down);
                case Btn.Up: return K(KeyCode.W, down) || K(KeyCode.UpArrow, down);
                case Btn.Down: return K(KeyCode.S, down) || K(KeyCode.DownArrow, down);
            }
            return false;
        }
#endif
    }
}
