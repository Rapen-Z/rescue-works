using System;
using System.Collections.Generic;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>Everything the player can ask of the game. One entry per action in <see cref="ControlMap"/>.</summary>
    public enum GameAction
    {
        ThrottleUp,
        ThrottleDown,
        SteerLeft,
        SteerRight,
        Brake,
        WinchIn,
        WinchOut,
        ToggleBuild,
        Retry,
        Undo,
        Cancel,
        Pause,
        ToolLine,
        ToolAnchor,
        ToolPulley,
        ToolRemove,
        ToolRamp,
        // the wheel loader's arm (only read while the loader is the player's machine)
        ArmBoomUp,
        ArmBoomDown,
        BucketCurl,
        BucketDump
    }

    /// <summary>
    /// The input configuration (task T02): which keys and which on-screen button stand for each action.
    /// Keyboard, mouse and the touch buttons all end in <see cref="InputRouter"/>, so the game has one
    /// input state however it is played. The keys stay clear of the browser's own shortcuts: no function
    /// keys, no Ctrl/Alt/Cmd chords on their own, and nothing the page does on key-down. Escape is only
    /// a fallback for cancel and pause because a browser may take it, which is why P pauses as well.
    /// </summary>
    public static class ControlMap
    {
        public sealed class Binding
        {
            public readonly GameAction action;
            /// <summary>What the action does, for the HUD and the manual.</summary>
            public readonly string label;
            /// <summary>Keys that act on their own.</summary>
            public readonly KeyCode[] keys;
            /// <summary>Keys that act together with Ctrl or Cmd (Y for undo, the usual redo chord).</summary>
            public readonly KeyCode[] chordKeys;
            /// <summary>The on-screen button of the touch layout; None when the touch layout has none.</summary>
            public readonly InputRouter.VButton button;
            /// <summary>Name of the on-screen button, or how the action is reached on a touch screen.</summary>
            public readonly string touch;

            public Binding(GameAction action, string label, KeyCode[] keys, InputRouter.VButton button, string touch, KeyCode[] chordKeys = null)
            {
                this.action = action;
                this.label = label;
                this.keys = keys ?? new KeyCode[0];
                this.chordKeys = chordKeys ?? new KeyCode[0];
                this.button = button;
                this.touch = touch;
            }
        }

        public static readonly Binding[] All =
        {
            new Binding(GameAction.ThrottleUp, "drive forward", new[] { KeyCode.W, KeyCode.UpArrow }, InputRouter.VButton.Up, "FWD"),
            new Binding(GameAction.ThrottleDown, "reverse / brake", new[] { KeyCode.S, KeyCode.DownArrow }, InputRouter.VButton.Down, "REV"),
            new Binding(GameAction.SteerLeft, "steer left", new[] { KeyCode.A, KeyCode.LeftArrow }, InputRouter.VButton.Left, "LEFT"),
            new Binding(GameAction.SteerRight, "steer right", new[] { KeyCode.D, KeyCode.RightArrow }, InputRouter.VButton.Right, "RIGHT"),
            new Binding(GameAction.Brake, "brake", new[] { KeyCode.Space }, InputRouter.VButton.Brake, "BRAKE"),
            new Binding(GameAction.WinchIn, "winch in", new[] { KeyCode.E }, InputRouter.VButton.WinchIn, "WINCH IN"),
            new Binding(GameAction.WinchOut, "pay out", new[] { KeyCode.Q }, InputRouter.VButton.WinchOut, "PAY OUT"),
            new Binding(GameAction.ToggleBuild, "engineering view on / off", new[] { KeyCode.B }, InputRouter.VButton.Build, "BUILD / DRIVE button"),
            new Binding(GameAction.Retry, "retry", new[] { KeyCode.R }, InputRouter.VButton.Retry, "retry button"),
            new Binding(GameAction.Undo, "undo", new[] { KeyCode.Z }, InputRouter.VButton.Undo, "UNDO button", new[] { KeyCode.Y }),
            new Binding(GameAction.Cancel, "step back / pause", new[] { KeyCode.Escape }, InputRouter.VButton.None, "tap an earlier point of the line, or the pause button"),
            new Binding(GameAction.Pause, "pause", new[] { KeyCode.P }, InputRouter.VButton.None, "pause button"),
            new Binding(GameAction.ToolLine, "winch line tool", new[] { KeyCode.Alpha1, KeyCode.Keypad1 }, InputRouter.VButton.None, "1 LINE button"),
            new Binding(GameAction.ToolAnchor, "anchor tool", new[] { KeyCode.Alpha2, KeyCode.Keypad2 }, InputRouter.VButton.None, "2 ANCHOR button"),
            new Binding(GameAction.ToolPulley, "pulley tool", new[] { KeyCode.Alpha3, KeyCode.Keypad3 }, InputRouter.VButton.None, "3 PULLEY button"),
            new Binding(GameAction.ToolRemove, "remove tool", new[] { KeyCode.Alpha4, KeyCode.Keypad4 }, InputRouter.VButton.None, "4 REMOVE button"),
            new Binding(GameAction.ToolRamp, "ramp tool", new[] { KeyCode.Alpha5, KeyCode.Keypad5 }, InputRouter.VButton.None, "5 RAMP button"),
            new Binding(GameAction.ArmBoomUp, "loader: raise the boom", new[] { KeyCode.I }, InputRouter.VButton.None, "I"),
            new Binding(GameAction.ArmBoomDown, "loader: lower the boom", new[] { KeyCode.K }, InputRouter.VButton.None, "K"),
            new Binding(GameAction.BucketCurl, "loader: roll the bucket in", new[] { KeyCode.J }, InputRouter.VButton.None, "J"),
            new Binding(GameAction.BucketDump, "loader: tip the bucket out", new[] { KeyCode.L }, InputRouter.VButton.None, "L"),
        };

        private static readonly Dictionary<GameAction, Binding> ByAction = Build();
        /// <summary>Number of tool actions, starting at <see cref="GameAction.ToolLine"/>, in toolbar order.</summary>
        public const int ToolCount = 5;

        private static Dictionary<GameAction, Binding> Build()
        {
            var map = new Dictionary<GameAction, Binding>();
            foreach (Binding b in All)
            {
                map[b.action] = b;
            }
            return map;
        }

        public static Binding Of(GameAction action)
        {
            Binding b;
            return ByAction.TryGetValue(action, out b) ? b : null;
        }

        /// <summary>The key of an action as the HUD prints it (its first key, or the chord).</summary>
        public static string KeyLabel(GameAction action)
        {
            Binding b = Of(action);
            if (b == null)
            {
                return "";
            }
            if (b.chordKeys.Length > 0 && b.keys.Length == 0)
            {
                return "Ctrl+Y";
            }
            KeyCode k = b.keys[0];
            if (k == KeyCode.UpArrow || k == KeyCode.DownArrow || k == KeyCode.LeftArrow || k == KeyCode.RightArrow)
            {
                return "Arrow" + k.ToString().Replace("Arrow", "");
            }
            return k.ToString().Replace("Alpha", "").Replace("Keypad", "Numpad ");
        }

        /// <summary>True while any of the action's keys (or its chord with Ctrl/Cmd) is held.</summary>
        public static bool Held(GameAction action)
        {
            Binding b = Of(action);
            if (b == null)
            {
                return false;
            }
            foreach (KeyCode k in b.keys)
            {
                if (Input.GetKey(k))
                {
                    return true;
                }
            }
            foreach (KeyCode k in b.chordKeys)
            {
                if (Input.GetKey(k) && Chord())
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True on the frame one of the action's keys (or its chord) went down.</summary>
        public static bool Pressed(GameAction action)
        {
            Binding b = Of(action);
            if (b == null)
            {
                return false;
            }
            foreach (KeyCode k in b.keys)
            {
                if (Input.GetKeyDown(k))
                {
                    return true;
                }
            }
            foreach (KeyCode k in b.chordKeys)
            {
                if (Input.GetKeyDown(k) && Chord())
                {
                    return true;
                }
            }
            return false;
        }

        private static bool Chord()
        {
            return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)
                   || Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
        }
    }
}
