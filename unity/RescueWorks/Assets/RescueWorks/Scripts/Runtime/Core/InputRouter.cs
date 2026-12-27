using System;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>
    /// Unifies keyboard, mouse and on-screen touch buttons into one input state. UI and
    /// tests can hold virtual buttons through <see cref="SetVirtual"/>.
    /// </summary>
    public sealed class InputRouter : MonoBehaviour
    {
        [Flags]
        public enum VButton
        {
            None = 0,
            Up = 1,
            Down = 2,
            Left = 4,
            Right = 8,
            Brake = 16,
            WinchIn = 32,
            WinchOut = 64,
            Build = 128,
            Retry = 256,
            Undo = 512
        }

        private int _held;
        private int _edge;

        public float Throttle { get; private set; }
        public float Steer { get; private set; }
        public float Brake { get; private set; }
        public bool WinchIn { get; private set; }
        public bool WinchOut { get; private set; }
        /// <summary>False while engineering mode owns the WASD keys.</summary>
        public bool KeyboardDriveEnabled = true;

        public event Action ToggleBuild;
        public event Action Retry;
        public event Action Undo;
        public event Action Cancel;
        public event Action Pause;
        public event Action<int> SelectTool;

        public void SetVirtual(VButton button, bool held)
        {
            if (held)
            {
                _held |= (int)button;
                _edge |= (int)button;
            }
            else
            {
                _held &= ~(int)button;
            }
        }

        public bool VirtualHeld(VButton button)
        {
            return (_held & (int)button) != 0;
        }

        public void Reset()
        {
            _held = 0;
            _edge = 0;
            Throttle = Steer = Brake = 0f;
            WinchIn = WinchOut = false;
        }

        // A window that loses focus never delivers the key-up events of the keys that were held, and a
        // finger lifted outside a button leaves that button held. Everything is released here, so nothing
        // goes on driving or winching when the player comes back and unpauses.
        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                Reset();
            }
        }

        void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                Reset();
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool up = Held(VButton.Up, KeyCode.W, KeyCode.UpArrow);
            bool down = Held(VButton.Down, KeyCode.S, KeyCode.DownArrow);
            bool left = Held(VButton.Left, KeyCode.A, KeyCode.LeftArrow);
            bool right = Held(VButton.Right, KeyCode.D, KeyCode.RightArrow);
            bool brake = Held(VButton.Brake, KeyCode.Space);

            if (KeyboardDriveEnabled)
            {
                float throttleTarget = (up ? 1f : 0f) - (down ? 1f : 0f);
                Throttle = Mathf.MoveTowards(Throttle, throttleTarget, 5f * dt);
                float steerTarget = (right ? 1f : 0f) - (left ? 1f : 0f);
                Steer = Mathf.MoveTowards(Steer, steerTarget, (Mathf.Abs(steerTarget) > 0.01f ? 3.2f : 6.5f) * dt);
                Brake = brake ? 1f : 0f;
                WinchIn = Input.GetKey(KeyCode.E) || VirtualHeld(VButton.WinchIn);
                WinchOut = Input.GetKey(KeyCode.Q) || VirtualHeld(VButton.WinchOut);
            }
            else
            {
                Throttle = Mathf.MoveTowards(Throttle, 0f, 8f * dt);
                Steer = Mathf.MoveTowards(Steer, 0f, 8f * dt);
                Brake = 0f;
                WinchIn = WinchOut = false;
            }

            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Tab) || Edge(VButton.Build))
            {
                if (ToggleBuild != null)
                {
                    ToggleBuild();
                }
            }
            if (Input.GetKeyDown(KeyCode.R) || Edge(VButton.Retry))
            {
                if (Retry != null)
                {
                    Retry();
                }
            }
            if (Input.GetKeyDown(KeyCode.Z)
                || ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)
                     || Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand))
                    && Input.GetKeyDown(KeyCode.Y))
                || Edge(VButton.Undo))
            {
                if (Undo != null)
                {
                    Undo();
                }
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Cancel != null)
                {
                    Cancel();
                }
            }
            // P pauses explicitly; Escape also works but browsers may claim it (pointer lock, fullscreen)
            if (Input.GetKeyDown(KeyCode.P))
            {
                if (Pause != null)
                {
                    Pause();
                }
            }
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                if (SelectTool != null)
                {
                    SelectTool(0);
                }
            }
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                if (SelectTool != null)
                {
                    SelectTool(1);
                }
            }
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            {
                if (SelectTool != null)
                {
                    SelectTool(2);
                }
            }
            if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
            {
                if (SelectTool != null)
                {
                    SelectTool(3);
                }
            }
            _edge = 0;
        }

        private bool Held(VButton button, params KeyCode[] keys)
        {
            if (VirtualHeld(button))
            {
                return true;
            }
            foreach (var k in keys)
            {
                if (Input.GetKey(k))
                {
                    return true;
                }
            }
            return false;
        }

        private bool Edge(VButton button)
        {
            return (_edge & (int)button) != 0;
        }
    }
}
