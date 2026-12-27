using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace RescueWorks.Tests
{
    /// <summary>
    /// The input configuration (task T02): every action is reachable with a key and on a touch
    /// screen, no key does two jobs, and the keys leave the browser's own alone.
    /// </summary>
    public class ControlMapTests
    {
        [Test]
        public void Controls_EveryDrivingAndWinchActionHasAKeyAndAnOnScreenButton()
        {
            GameAction[] played = {
                GameAction.ThrottleUp, GameAction.ThrottleDown, GameAction.SteerLeft, GameAction.SteerRight, GameAction.Brake,
                GameAction.WinchIn, GameAction.WinchOut, GameAction.ToggleBuild, GameAction.Retry, GameAction.Undo
            };
            foreach (GameAction action in played)
            {
                ControlMap.Binding b = ControlMap.Of(action);
                Assert.IsNotNull(b, action.ToString() + " is in the control map");
                Assert.Greater(b.keys.Length + b.chordKeys.Length, 0, action.ToString() + " has a key");
                Assert.AreNotEqual(InputRouter.VButton.None, b.button, action.ToString() + " has an on-screen button");
                Assert.IsFalse(string.IsNullOrEmpty(b.touch), action.ToString() + " says how it is reached on a touch screen");
            }
            foreach (GameAction action in new[] { GameAction.Cancel, GameAction.Pause, GameAction.ToolLine })
            {
                Assert.IsFalse(string.IsNullOrEmpty(ControlMap.Of(action).touch), action.ToString() + " says how it is reached on a touch screen");
            }
        }

        [Test]
        public void Controls_NoKeyDoesTwoJobsAndTheBrowsersOwnKeysAreLeftAlone()
        {
            var seen = new Dictionary<KeyCode, GameAction>();
            foreach (ControlMap.Binding b in ControlMap.All)
            {
                foreach (KeyCode k in b.keys)
                {
                    Assert.IsFalse(k >= KeyCode.F1 && k <= KeyCode.F15, b.action.ToString() + ": function keys belong to the browser");
                    Assert.AreNotEqual(KeyCode.Tab, k, b.action.ToString() + ": Tab moves the focus around the page");
                    Assert.AreNotEqual(KeyCode.Return, k, b.action.ToString() + ": Enter belongs to the page");
                    Assert.AreNotEqual(KeyCode.Backspace, k, b.action.ToString() + ": Backspace navigates back in some browsers");
                    GameAction other;
                    if (seen.TryGetValue(k, out other))
                    {
                        Assert.Fail(k + " is bound to both " + other + " and " + b.action);
                    }
                    seen[k] = b.action;
                }
                foreach (KeyCode k in b.chordKeys)
                {
                    Assert.IsFalse(seen.ContainsKey(k), k + " is both a key on its own and part of a chord");
                }
            }
            Assert.AreEqual(Enum.GetValues(typeof(GameAction)).Length, ControlMap.All.Length, "every action has exactly one binding");
        }

        [Test]
        public void Controls_TheToolKeysFollowTheToolbar()
        {
            Assert.AreEqual(Enum.GetValues(typeof(BuildTool)).Length, ControlMap.ToolCount, "one tool key per tool, in toolbar order");
            Assert.AreEqual(BuildTool.Link, (BuildTool)0);
            for (int i = 0; i < ControlMap.ToolCount; i++)
            {
                ControlMap.Binding b = ControlMap.Of((GameAction)((int)GameAction.ToolLine + i));
                Assert.AreEqual(KeyCode.Alpha1 + i, b.keys[0], "tool " + i + " is key " + (i + 1));
                Assert.AreEqual(KeyCode.Keypad1 + i, b.keys[1], "and its numpad twin");
            }
        }

        [Test]
        public void Controls_TheKeyLabelsMatchTheHud()
        {
            Assert.AreEqual("B", ControlMap.KeyLabel(GameAction.ToggleBuild));
            Assert.AreEqual("E", ControlMap.KeyLabel(GameAction.WinchIn));
            Assert.AreEqual("Q", ControlMap.KeyLabel(GameAction.WinchOut));
            Assert.AreEqual("R", ControlMap.KeyLabel(GameAction.Retry));
            Assert.AreEqual("Space", ControlMap.KeyLabel(GameAction.Brake));
            Assert.AreEqual("P", ControlMap.KeyLabel(GameAction.Pause));
            Assert.AreEqual("Z", ControlMap.KeyLabel(GameAction.Undo));
            Assert.AreEqual("Escape", ControlMap.KeyLabel(GameAction.Cancel));
            Assert.AreEqual("W", ControlMap.KeyLabel(GameAction.ThrottleUp));
            Assert.AreEqual("S", ControlMap.KeyLabel(GameAction.ThrottleDown));
            Assert.AreEqual("A", ControlMap.KeyLabel(GameAction.SteerLeft));
            Assert.AreEqual("D", ControlMap.KeyLabel(GameAction.SteerRight));
        }
    }
}
