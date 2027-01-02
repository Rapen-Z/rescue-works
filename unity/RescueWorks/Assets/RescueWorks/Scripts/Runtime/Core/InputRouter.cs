using System;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>
    /// Unifies keyboard, mouse and on-screen touch buttons into one input state. The keys come from
    /// <see cref="ControlMap"/>; UI and tests can hold virtual buttons through <see cref="SetVirtual"/>.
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
        /// <summary>Loader arm: -1 lower / dump, +1 raise / curl, 0 hold (I/K and J/L).</summary>
        public float ArmBoom { get; private set; }
        public float ArmBucket { get; private set; }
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
            ArmBoom = ArmBucket = 0f;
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

        /// <summary>
        /// Throttle and steer approach their targets at a fixed rate per second, so the truck is driven
        /// the same way at any frame rate. Public: a test runs it at other frame rates than the Editor's.
        /// </summary>
        public static void ShapeDrive(float dt, bool up, bool down, bool left, bool right, bool brake,
            ref float throttle, ref float steer, ref float brakeAmount)
        {
            float throttleTarget = (up ? 1f : 0f) - (down ? 1f : 0f);
            throttle = Mathf.MoveTowards(throttle, throttleTarget, 5f * dt);
            float steerTarget = (right ? 1f : 0f) - (left ? 1f : 0f);
            steer = Mathf.MoveTowards(steer, steerTarget, (Mathf.Abs(steerTarget) > 0.01f ? 3.2f : 6.5f) * dt);
            brakeAmount = brake ? 1f : 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool up = Held(GameAction.ThrottleUp, VButton.Up);
            bool down = Held(GameAction.ThrottleDown, VButton.Down);
            bool left = Held(GameAction.SteerLeft, VButton.Left);
            bool right = Held(GameAction.SteerRight, VButton.Right);
            bool brake = Held(GameAction.Brake, VButton.Brake);

            if (KeyboardDriveEnabled)
            {
                float throttle = Throttle, steer = Steer, brakeAmount = Brake;
                ShapeDrive(dt, up, down, left, right, brake, ref throttle, ref steer, ref brakeAmount);
                Throttle = throttle;
                Steer = steer;
                Brake = brakeAmount;
                WinchIn = ControlMap.Held(GameAction.WinchIn) || VirtualHeld(VButton.WinchIn);
                WinchOut = ControlMap.Held(GameAction.WinchOut) || VirtualHeld(VButton.WinchOut);
                ArmBoom = (ControlMap.Held(GameAction.ArmBoomUp) ? 1f : 0f) - (ControlMap.Held(GameAction.ArmBoomDown) ? 1f : 0f);
                ArmBucket = (ControlMap.Held(GameAction.BucketCurl) ? 1f : 0f) - (ControlMap.Held(GameAction.BucketDump) ? 1f : 0f);
            }
            else
            {
                Throttle = Mathf.MoveTowards(Throttle, 0f, 8f * dt);
                Steer = Mathf.MoveTowards(Steer, 0f, 8f * dt);
                Brake = 0f;
                WinchIn = WinchOut = false;
                ArmBoom = ArmBucket = 0f;
            }

            if (ControlMap.Pressed(GameAction.ToggleBuild) || Edge(VButton.Build))
            {
                if (ToggleBuild != null)
                {
                    ToggleBuild();
                }
            }
            if (ControlMap.Pressed(GameAction.Retry) || Edge(VButton.Retry))
            {
                if (Retry != null)
                {
                    Retry();
                }
            }
            if (ControlMap.Pressed(GameAction.Undo) || Edge(VButton.Undo))
            {
                if (Undo != null)
                {
                    Undo();
                }
            }
            if (ControlMap.Pressed(GameAction.Cancel))
            {
                if (Cancel != null)
                {
                    Cancel();
                }
            }
            // P pauses explicitly; Escape also works but browsers may claim it (pointer lock, fullscreen)
            if (ControlMap.Pressed(GameAction.Pause))
            {
                if (Pause != null)
                {
                    Pause();
                }
            }
            for (int i = 0; i < ControlMap.ToolCount; i++)
            {
                if (ControlMap.Pressed((GameAction)((int)GameAction.ToolLine + i)))
                {
                    if (SelectTool != null)
                    {
                        SelectTool(i);
                    }
                }
            }
            _edge = 0;
        }

        private bool Held(GameAction action, VButton button)
        {
            return VirtualHeld(button) || ControlMap.Held(action);
        }

        private bool Edge(VButton button)
        {
            return (_edge & (int)button) != 0;
        }
    }
}
