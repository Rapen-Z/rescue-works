using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RescueWorks.Tests
{
    /// <summary>
    /// The ramp as a placeable construction part (task T04), in the real L01 level: what the preview
    /// promises is what a click does, illegal spots are refused, the part is solid under wheels and rope,
    /// and undo, the remove tool and "clear gear" leave nothing behind. Last, the direct pull and the
    /// redirected pull measured on the same car (evidence/T04/direct_vs_pulley.json).
    /// </summary>
    public class BuildTests
    {
        private GameBootstrap _game;
        private const float Dt = 0.02f;

        private static string EvidenceDir
        {
            get
            {
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "evidence", "T04"));
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private IEnumerator Boot()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            _game = new GameObject("Game").AddComponent<GameBootstrap>();
            _game.LevelId = "L01_cliff_rescue";
            _game.CreateUi = false;
            _game.AutoPauseOnFocusLoss = false;
            float waited = 0f;
            while (!_game.IsReady && waited < 60f)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
            }
            Assert.IsTrue(_game.IsReady, "level became ready (waited " + waited.ToString("0.0") + "s)");
        }

        [TearDown]
        public void Teardown()
        {
            Physics.simulationMode = SimulationMode.FixedUpdate;
            RwSim.Manual = false;
            Time.timeScale = 1f;
            if (_game != null)
            {
                _game.Shutdown();
                UnityEngine.Object.Destroy(_game.gameObject);
            }
            _game = null;
            foreach (var link in UnityEngine.Object.FindObjectsByType<CableLink>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(link.gameObject);
            }
            foreach (var tool in UnityEngine.Object.FindObjectsByType<Placeable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(tool.gameObject);
            }
            foreach (var go in UnityEngine.Object.FindObjectsByType<CableNode>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(go.transform.parent == null ? go.gameObject : go.transform.parent.gameObject);
            }
        }

        /// <summary>Engineering view with a camera of the test's own: above the road behind the truck, looking forward along it.</summary>
        private IEnumerator EnterBuildView()
        {
            Sim(0f);
            _game.SetBuildMode(true);
            Assert.IsTrue(_game.BuildMode, "engineering mode is on");
            _game.Rig.enabled = false;
            Camera cam = _game.Camera;
            cam.transform.position = new Vector3(1.4f, 9f, -23f);
            cam.transform.LookAt(new Vector3(1.4f, 0f, -9f));
            yield return null;
        }

        private void Sim(float seconds)
        {
            int steps = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                _game.Truck.Step(Dt);
                _game.Target.Step(Dt);
                _game.Winch.Step(Dt);
                _game.Mission.Step(Dt);
                Physics.Simulate(Dt);
            }
        }

        private Vector3 Screen(Vector3 world)
        {
            return _game.Camera.WorldToScreenPoint(world);
        }

        private int RampCount()
        {
            int n = 0;
            foreach (Placeable t in _game.Build.Tools)
            {
                if (t != null && t.type == ToolType.Ramp)
                {
                    n++;
                }
            }
            return n;
        }

        /// <summary>Colliders in the loaded level that take part in the simulation right now (the preview's are switched off).</summary>
        private static int SolidColliders()
        {
            int n = 0;
            foreach (Collider c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (c.enabled)
                {
                    n++;
                }
            }
            return n;
        }

        /// <summary>Height of the first solid thing under a world point (ground, a ramp on it).</summary>
        private static float HeightAt(Vector3 over)
        {
            RaycastHit hit;
            if (!Physics.Raycast(over + Vector3.up * 5f, Vector3.down, out hit, 20f, ~0, QueryTriggerInteraction.Ignore))
            {
                return float.NaN;
            }
            return hit.point.y;
        }

        private CableNode Stake(string id, Vector3 position)
        {
            var go = new GameObject("stake_" + id);
            go.transform.position = position;
            CableNode n = go.AddComponent<CableNode>();
            n.Initialise(CableNodeKind.AnchorAttach, id, id);
            _game.Build.RegisterNode(n);
            return n;
        }

        private static bool IsPlaced(BuildSystem build, Placeable part)
        {
            foreach (Placeable t in build.Tools)
            {
                if (t == part)
                {
                    return true;
                }
            }
            return false;
        }

        private static string V(Vector3 v)
        {
            return "(" + v.x.ToString("0.00") + ", " + v.y.ToString("0.00") + ", " + v.z.ToString("0.00") + ")";
        }

        /// <summary>
        /// T04-02 / T04-03: with the ramp tool, the preview and the click are the same decision, made by
        /// the same test of the spot. Every spot below is pointed at through the screen, the way a player
        /// would, and previewed and clicked in turn.
        /// </summary>
        [UnityTest]
        public IEnumerator Ramp_PreviewAndClickAgree_AndIllegalSpotsAreRefused()
        {
            yield return Boot();
            Sim(1f);
            yield return EnterBuildView();
            BuildSystem build = _game.Build;
            build.SelectTool(BuildTool.Ramp);
            Assert.AreEqual(2, build.RampsLeft, "the truck carries two ramps");
            var log = new StringBuilder();
            int placed = 0;

            Action<string, Vector3, bool, string[]> point = (name, world, valid, reasons) =>
            {
                Vector3 screen = Screen(world);
                Assert.Greater(screen.z, 0f, name + ": in front of the camera");
                RaycastHit ground;
                Assert.IsTrue(build.RaycastGround(screen, out ground), name + ": the pointer finds the ground");
                build.UpdateHoverAndGhostAt(screen);
                Assert.IsTrue(build.GhostShown, name + ": a preview is shown");
                bool shownValid = build.GhostValid;
                string reason = build.GhostReason;
                // the preview is not solid: the first thing under the pointer is not a part that is only a preview
                RaycastHit first;
                Physics.Raycast(_game.Camera.ScreenPointToRay(screen), out first, 500f, ~0, QueryTriggerInteraction.Ignore);
                Placeable hitPart = first.collider != null ? first.collider.GetComponentInParent<Placeable>() : null;
                Assert.IsTrue(hitPart == null || IsPlaced(build, hitPart), name + ": the preview does not collide");

                int before = RampCount();
                build.PrimaryClick();
                int after = RampCount();
                Assert.AreEqual(valid, shownValid, name + ": the preview says " + (shownValid ? "valid" : "invalid"));
                Assert.AreEqual(valid ? before + 1 : before, after, name + (valid ? ": the click lays the ramp the preview promised" : ": the click lays nothing"));
                if (valid)
                {
                    placed++;
                    Placeable ramp = null;
                    foreach (Placeable t in build.Tools)
                    {
                        if (t != null && t.type == ToolType.Ramp && Vector3.Distance(t.transform.position, ground.point) < 0.05f)
                        {
                            ramp = t;
                        }
                    }
                    Assert.IsNotNull(ramp, name + ": the ramp is where the pointer pointed");
                    Assert.Less(Vector3.Distance(ramp.transform.position, ground.point), 0.02f, name + ": on the ground under the pointer");
                    Assert.AreEqual(Mathf.Repeat(build.RampYaw, 360f), Mathf.Repeat(ramp.transform.eulerAngles.y, 360f), 0.01f, name + ": turned as the preview was");
                    MeshCollider mc = ramp.GetComponentInChildren<MeshCollider>();
                    Assert.IsNotNull(mc, name + ": solid");
                    Assert.IsTrue(mc.convex && mc.enabled, name + ": a convex collider that is on");
                    Vector3 size = mc.sharedMesh.bounds.size;
                    Assert.Less(Mathf.Abs(size.x - BuildSystem.RampWidth), 0.03f, name + ": 1.5 m wide");
                    Assert.Less(Mathf.Abs(size.z - BuildSystem.RampLength), 0.03f, name + ": 2.7 m long");
                    Assert.Less(Mathf.Abs(size.y - BuildSystem.RampHeight), 0.03f, name + ": 0.65 m high");
                    // the collider is turned with the ramp: its upright box is wider across the turn
                    Vector3 box = mc.bounds.size;
                    float yaw = ramp.transform.eulerAngles.y * Mathf.Deg2Rad;
                    float expectX = BuildSystem.RampWidth * Mathf.Abs(Mathf.Cos(yaw)) + BuildSystem.RampLength * Mathf.Abs(Mathf.Sin(yaw));
                    Assert.Less(Mathf.Abs(box.x - expectX), 0.04f, name + ": the collider follows the turn (x " + box.x.ToString("0.00") + " m)");
                }
                else
                {
                    Assert.IsNotEmpty(reason, name + ": the refusal says why");
                    bool known = false;
                    foreach (string r in reasons)
                    {
                        known |= reason == r;
                    }
                    Assert.IsTrue(known, name + ": refused for " + reason);
                    Assert.That(build.StatusMessage, Does.Contain(reason), name + ": the status line tells the player");
                }
                log.Append("    ").Append(name.PadRight(46)).Append(valid ? "laid    " : "refused ").Append(reason).Append(" at ").Append(V(ground.point)).Append('\n');
            };

            point("flat road ahead of the truck", new Vector3(1.4f, 0f, -11f), true, new string[0]);
            point("the truck itself", new Vector3(0.9f, 1.0f, -16f), false, new[] { "Something is in the way" });
            point("on the first ramp", new Vector3(1.4f, 0.3f, -11f), false, new[] { "Too steep for a ramp", "Overlaps another ramp" });
            point("road beside it, within a ramp's width", new Vector3(0.2f, 0f, -11f), false, new[] { "Overlaps another ramp" });
            // a slope of the scree: found by looking down over the side of the road
            RaycastHit slope = new RaycastHit();
            bool found = false;
            for (int x = 6; x <= 16 && !found; x += 2)
            {
                for (int z = -10; z <= 10 && !found; z += 5)
                {
                    if (Physics.Raycast(new Vector3(x, 40f, z), Vector3.down, out slope, 80f, build.GroundMask, QueryTriggerInteraction.Ignore)
                        && slope.normal.y < Mathf.Cos(BuildSystem.RampMaxSlopeDeg * Mathf.Deg2Rad))
                    {
                        found = true;
                    }
                }
            }
            Assert.IsTrue(found, "the level has ground too steep for a ramp");
            string why;
            Assert.IsFalse(build.ValidateRamp(slope.point, slope.normal, build.RampYaw, out why), "refused on the scree");
            Assert.AreEqual("Too steep for a ramp", why);
            // the same slope through the screen, the way a player would point at it
            Vector3 slopeScreen = Screen(slope.point);
            if (slopeScreen.z > 0f)
            {
                build.UpdateHoverAndGhostAt(slopeScreen);
                Assert.IsTrue(build.GhostShown, "the scree can be pointed at");
                Assert.IsFalse(build.GhostValid, "and refused");
                Assert.That(build.GhostReason, Does.Contain("Too steep"));
                build.PrimaryClick();
                Assert.AreEqual(placed, RampCount(), "clicking the scree lays nothing");
                log.Append("    ").Append("the scree, through the screen".PadRight(46)).Append("refused ").Append(build.GhostReason).Append('\n');
            }
            // turned by six right-clicks (90 degrees): the same spot is now clear of the first ramp
            for (int i = 0; i < 6; i++)
            {
                build.TurnRamp(15f);
            }
            Assert.AreEqual(90f, build.RampYaw, 0.01f, "six right-clicks turn the preview by 90 degrees");
            point("turned 90 degrees, beside the first ramp", new Vector3(-1.0f, 0f, -11f), true, new string[0]);
            Assert.AreEqual(0, build.RampsLeft, "both ramps are laid");
            point("flat road, nothing left on the truck", new Vector3(-1.0f, 0f, -8f), false, new[] { "No ramps left on the truck" });
            // the budget is what refused the last spot, not the spot: clear the gear and it is good
            build.ClearAll();
            Assert.AreEqual(2, build.RampsLeft, "cleared gear is back on the truck");
            Assert.AreEqual(0, RampCount());
            point("the same spot after clearing the gear", new Vector3(-1.0f, 0f, -8f), true, new string[0]);
            Debug.Log("[Test] ramp preview and click: " + placed + " laid\n" + log + "    scree refused at " + V(slope.point) + " (normal " + slope.normal.ToString("0.00") + ")");
        }

        /// <summary>
        /// T04-04 and the part itself: the laid ramp is the thing wheels roll on and the rope bends over;
        /// undo, the remove tool and "clear gear" take it away without a trace. A retry keeps the gear the
        /// player laid (decision D-013); clearing it removes it.
        /// </summary>
        [UnityTest]
        public IEnumerator Ramp_IsSolidForWheelsAndRope_AndNothingIsLeftAfterUndoRemoveAndClear()
        {
            yield return Boot();
            Sim(1f);
            int solid = SolidColliders();
            yield return EnterBuildView();
            BuildSystem build = _game.Build;

            Placeable ramp = build.PlaceRamp(new Vector3(1.4f, 0f, -11f), 0f);
            Assert.IsNotNull(ramp, "ramp laid");
            Assert.AreEqual(solid + 1, SolidColliders(), "one more solid thing in the level");
            float ahead = HeightAt(ramp.transform.position + ramp.transform.forward * 1.2f);
            float behind = HeightAt(ramp.transform.position - ramp.transform.forward * 1.2f);
            Assert.Greater(Mathf.Max(ahead, behind), 0.5f, "one end of the ramp is 0.65 m up");
            Assert.Less(Mathf.Min(ahead, behind), 0.15f, "and the other is on the ground");
            bool highIsForward = ahead > behind;
            Debug.Log("[Test] ramp " + ramp.name + ": its local +Z end is the " + (highIsForward ? "high" : "low") + " one (" + ahead.ToString("0.00") + " m against "
                      + behind.ToString("0.00") + " m)");

            // a rope from a stake beyond one end to a stake beyond the other, both at ground level
            CableNode a = Stake("rampTest:a", new Vector3(1.4f, 0.05f, -12.5f));
            CableNode b = Stake("rampTest:b", new Vector3(1.4f, 0.05f, -9.5f));
            CableLink rope = build.CreateLink(new List<CableNode> { a, b });
            Assert.IsNotNull(rope, "rope tied");
            rope.PhysicsStep(Dt);
            float straight = Vector3.Distance(a.WorldPosition, b.WorldPosition);
            float overRamp = rope.PathLength;
            int contacts = rope.ContactCount;
            Assert.Greater(overRamp, straight + 0.3f, "the rope bends over the ramp instead of going through it");
            Assert.GreaterOrEqual(contacts, 1, "it touches something on the way");
            build.RemoveTool(ramp, false);
            rope.PhysicsStep(Dt);
            Assert.LessOrEqual(rope.PathLength, straight + 0.05f, "with the ramp gone the rope is the straight line again");
            Assert.AreEqual(0, rope.ContactCount, "and touches nothing");
            Assert.AreEqual(solid, SolidColliders(), "the removed ramp does not collide from this step on");
            build.RemoveLink(rope, false);
            yield return null;
            Assert.IsTrue(ramp == null, "and is destroyed by the end of the frame");
            Debug.Log("[Test] rope over the ramp: path " + overRamp.ToString("0.00") + " m against a straight " + straight.ToString("0.00") + " m, " + contacts
                      + " contacts; without the ramp " + rope.PathLength.ToString("0.00") + " m");

            // again, one under each wheel line with the low end towards the truck: the truck's wheels are
            // 1.74 m apart and a ramp is 1.5 m wide, so one alone passes under the truck between its wheels
            float yaw = highIsForward ? 0f : 180f;
            Vector3 leftWheel = _game.Truck.WheelWorldPosition(0), rightWheel = _game.Truck.WheelWorldPosition(1);
            float track = Mathf.Abs(rightWheel.x - leftWheel.x);
            Debug.Log("[Test] truck wheel track " + track.ToString("0.00") + " m against a ramp " + BuildSystem.RampWidth.ToString("0.00") + " m wide");
            Placeable left = build.PlaceRamp(new Vector3(leftWheel.x, 0f, -11f), yaw);
            ramp = build.PlaceRamp(new Vector3(rightWheel.x, 0f, -11f), yaw);
            Assert.IsNotNull(left, "ramp under the left wheels");
            Assert.IsNotNull(ramp, "ramp under the right wheels");
            Assert.AreEqual(solid + 2, SolidColliders());
            Assert.AreEqual(0, build.RampsLeft, "both ramps of the truck are in use");
            _game.SetBuildMode(false);
            Assert.IsFalse(_game.BuildMode, "back in drive mode");
            Vector3 start = _game.Truck.Body.position;
            float top = start.y, lowestUp = 1f;
            bool climbed = false;
            var trace = new StringBuilder();
            _game.Truck.Command = new DriveCommand { throttle = 1f, steer = 0f, brake = 0f };
            float furthest = start.z;
            float rampFarEnd = ramp.transform.position.z + (highIsForward ? 1f : -1f) * BuildSystem.RampLength * 0.5f;
            for (int i = 0; i < 200; i++)
            {
                Sim(Dt);
                top = Mathf.Max(top, _game.Truck.Body.position.y);
                lowestUp = Mathf.Min(lowestUp, Vector3.Dot(_game.Truck.Body.rotation * Vector3.up, Vector3.up));
                climbed |= _game.Truck.Body.position.y > start.y + 0.3f;
                furthest = Mathf.Max(furthest, _game.Truck.Body.position.z);
                if (i > 100 && furthest - 1.4f > rampFarEnd + 0.5f)
                {
                    break;     // the rear wheels are clear of the far end
                }
                if (i % 25 == 24)
                {
                    trace.Append("    t=").Append(((i + 1) * Dt).ToString("0.0")).Append(" truck ").Append(V(_game.Truck.Body.position)).Append(" speed=")
                        .Append(_game.Truck.Speed.ToString("0.00")).Append('\n');
                }
            }
            _game.Truck.Command = new DriveCommand { throttle = 0f, steer = 0f, brake = 1f };
            Sim(2f);
            _game.Truck.Command = DriveCommand.None;
            Debug.Log("[Test] truck over two ramps: rose " + (top - start.y).ToString("0.00") + " m, lowest up=" + lowestUp.ToString("0.000") + ", ended at "
                      + V(_game.Truck.Body.position) + " (start " + V(start) + ")\n" + trace);
            Assert.IsTrue(climbed, "the truck climbed onto the ramp: it is solid under the wheels");
            Assert.Greater(furthest - 1.4f, rampFarEnd + 0.5f, "and came down the far side: the rear wheels are past the top edge");
            Assert.Greater(lowestUp, 0.9f, "on its wheels throughout");

            // retry keeps the player's gear; undo, the remove tool and clear gear take it away
            _game.Retry();
            Assert.IsNotNull(left, "a retry keeps the laid ramps (D-013)");
            Assert.IsNotNull(ramp);
            Assert.AreEqual(2, RampCount());
            Assert.AreEqual(0, build.RampsLeft);
            yield return EnterBuildView();
            build.Undo();
            Assert.AreEqual(1, RampCount(), "undo takes the last ramp away");
            build.Undo();
            Assert.AreEqual(0, RampCount(), "and the one before");
            Assert.AreEqual(solid, SolidColliders());
            Assert.AreEqual(2, build.RampsLeft);

            build.SelectTool(BuildTool.Ramp);
            build.UpdateHoverAndGhostAt(Screen(new Vector3(1.4f, 0f, -11f)));
            Assert.IsTrue(build.GhostValid, "a good spot again");
            build.PrimaryClick();
            Assert.AreEqual(1, RampCount(), "laid by click");
            Placeable laid = null;
            foreach (Placeable t in build.Tools)
            {
                if (t != null && t.type == ToolType.Ramp)
                {
                    laid = t;
                }
            }
            Assert.IsNotNull(laid);
            build.SelectTool(BuildTool.Delete);
            build.UpdateHoverAndGhostAt(Screen(laid.transform.position + Vector3.up * 0.3f));
            Assert.AreSame(laid, build.HoveredTool, "the remove tool picks the ramp by its body");
            build.PrimaryClick();
            Assert.AreEqual(0, RampCount(), "removed by click");
            Assert.AreEqual(solid, SolidColliders());

            build.SelectTool(BuildTool.Ramp);
            Assert.IsNotNull(build.PlaceRamp(new Vector3(1.4f, 0f, -11f), 0f));
            Assert.IsNotNull(build.PlaceRamp(new Vector3(1.4f, 0f, -8f), 0f));
            Assert.AreEqual(solid + 2, SolidColliders());
            build.ClearAll();
            Assert.AreEqual(0, RampCount(), "clear gear takes both ramps");
            Assert.AreEqual(solid, SolidColliders(), "nothing solid is left");
            Assert.AreEqual(2, build.RampsLeft);
            build.SelectTool(BuildTool.Link);     // takes the preview away as well
            yield return null;
            int rampsAlive = 0;
            foreach (Placeable t in UnityEngine.Object.FindObjectsByType<Placeable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                rampsAlive += t != null && t.type == ToolType.Ramp ? 1 : 0;
            }
            Assert.AreEqual(0, rampsAlive, "no ramp object survives the frame");
        }

        /// <summary>
        /// The owner's G1 feedback: once the car had been towed up, a vehicle drove straight over the anchor
        /// and pulley it had been towed past. Neither had a collider. Now a placed anchor and the pulley on
        /// it are solid to vehicles, a towed car stops against a pulley that stands in its way, and the
        /// pulley of the reference solution stands on the verge, clear of the car's run-out.
        /// </summary>
        [UnityTest]
        public IEnumerator Gear_IsSolidToVehicles_AndTheReferencePulleyStandsClearOfTheTowedCar()
        {
            yield return Boot();
            Sim(1f);
            yield return EnterBuildView();
            BuildSystem build = _game.Build;
            int solid = SolidColliders();

            // ---- the truck is stopped by an anchor that stands in its lane ------------------------
            Vector3 spawn = _game.Truck.Body.position;          // on the road, facing +Z
            Vector3 lanePos = new Vector3(spawn.x, 0f, spawn.z + 5f);
            Placeable lane = build.PlaceAnchor(lanePos, 0f);
            Assert.IsNotNull(lane, "an anchor in the truck's lane");
            Placeable block = build.AttachPulley(lane.Attach);
            Assert.IsNotNull(block, "with a pulley on it");
            float face = lanePos.z - 0.20f;                      // the near side of the anchor's post
            _game.SetBuildMode(false);
            float lowestUp = 1f, fastest = 0f, deepest = float.MinValue;
            bool sane = true;
            var trace = new StringBuilder();
            _game.Truck.Command = new DriveCommand { throttle = 1f, steer = 0f, brake = 0f };
            for (int i = 0; i < 250; i++)
            {
                Sim(Dt);
                Vector3 p = _game.Truck.Body.position;
                deepest = Mathf.Max(deepest, p.z + 2.24f - face);
                lowestUp = Mathf.Min(lowestUp, Vector3.Dot(_game.Truck.Body.rotation * Vector3.up, Vector3.up));
                fastest = Mathf.Max(fastest, _game.Truck.Speed);
                sane &= !float.IsNaN(p.x + p.y + p.z + p.sqrMagnitude) && p.sqrMagnitude < 1e6f && _game.Truck.Body.linearVelocity.sqrMagnitude < 400f;
                if (i % 50 == 49)
                {
                    trace.Append("    t=").Append(((i + 1) * Dt).ToString("0.0")).Append(" truck ").Append(V(p)).Append(" speed=")
                        .Append(_game.Truck.Speed.ToString("0.00")).Append('\n');
                }
            }
            _game.Truck.Command = new DriveCommand { throttle = 0f, steer = 0f, brake = 1f };
            Sim(1.5f);
            _game.Truck.Command = DriveCommand.None;
            Debug.Log("[Test] truck at an anchor 5 m ahead: fastest " + fastest.ToString("0.00") + " m/s, the chassis front came " + deepest.ToString("0.00")
                      + " m past the post's near side at most, lowest up=" + lowestUp.ToString("0.000") + ", ended at " + V(_game.Truck.Body.position) + "\n" + trace);
            Assert.IsTrue(sane, "nothing runs away");
            Assert.Greater(lowestUp, 0.8f, "on its wheels");
            Assert.Less(deepest, 0.15f, "the truck's chassis does not go through the anchor");
            Assert.Less(_game.Truck.Body.position.z + 2.24f, face + 0.15f, "and the truck is still in front of the anchor");
            Assert.Less(_game.Truck.Speed, 0.5f, "stopped");
            Assert.Less((lane.transform.position - lanePos).magnitude, 0.001f, "the anchor stays where it was bolted");
            int gearColliders = 0;
            foreach (Collider c in lane.GetComponentsInChildren<Collider>(true))
            {
                gearColliders += c.enabled && !c.isTrigger ? 1 : 0;
            }
            Assert.GreaterOrEqual(gearColliders, 3, "the anchor's plate, its post and the pulley's block are solid boxes");
            Assert.GreaterOrEqual(SolidColliders(), solid + 3, "the gear is part of the solid world");
            build.ClearAll();
            Assert.AreEqual(solid, SolidColliders(), "and clearing the gear takes its boxes away at once");

            // ---- a towed car is stopped by gear that stands in its way, however hard the winch pulls ------
            SolutionData redirected = null;
            foreach (SolutionData s in _game.Level.solutions)
            {
                if (s.tools != null && s.tools.Length > 0)
                {
                    redirected = s;
                }
            }
            Assert.IsNotNull(redirected, "the level has the redirected solution");
            _game.ResetMission();
            Sim(0.5f);
            Assert.IsTrue(_game.ApplySolution(redirected), "the redirected solution applies: " + build.StatusMessage);
            build.RemoveLink(_game.Winch.Link, false);
            foreach (Placeable tool in new List<Placeable>(build.Tools))
            {
                build.RemoveTool(tool, false);
            }
            Assert.AreEqual(0, build.Tools.Count, "the solution's gear is gone; the truck keeps its pose");
            // on the road, in the lane the car is towed along, just short of the zone: four wheels are not
            // in yet, so nothing stops the winch - only the anchor does
            Vector3 inTheWay = new Vector3(2.0f, 0f, 0f);
            Placeable wrong = build.PlaceAnchor(inTheWay, 0f);
            Assert.IsNotNull(wrong, "an anchor planted in the car's way");
            Placeable wrongPulley = build.AttachPulley(wrong.Attach);
            CableNode winchNode = build.FindNode("winch");
            CableLink line = build.CreateLink(new List<CableNode> { winchNode, wrongPulley.Sheave, build.FindNode("target:rear") });
            Assert.IsNotNull(line, "the line runs through it: " + build.StatusMessage);
            float bumper = float.MaxValue, peak = 0f, t = 0f;
            int releases = _game.Winch.OverloadReleases;
            while (_game.Mission.State == MissionState.Running && _game.Winch.OverloadReleases == releases && t < 45f)
            {
                _game.Truck.Step(Dt);
                _game.Target.Step(Dt);
                _game.Winch.ReelIn = true;
                _game.Winch.Step(Dt);
                _game.Mission.Step(Dt);
                Physics.Simulate(Dt);
                t += Dt;
                // the car is towed rear first towards -X: its rear bumper leads
                bumper = Mathf.Min(bumper, _game.Target.Body.position.x - 1.885f);
                peak = Mathf.Max(peak, line != null ? line.Tension : 0f);
            }
            MissionResult hit = _game.Mission.CurrentResult();
            Debug.Log("[Test] an anchor with a pulley at " + V(inTheWay) + " in the towed car's lane: the car's bumper came to x=" + bumper.ToString("0.00")
                      + " (the plate's near face is at x=" + (inTheWay.x + 0.26f).ToString("0.00") + "), " + t.ToString("0.0") + " s of pulling, peak "
                      + (peak / 1000f).ToString("0.0") + " kN, overload releases +" + (_game.Winch.OverloadReleases - releases) + ", mission " + _game.Mission.State
                      + ", car at " + V(_game.Target.Body.position));
            Assert.GreaterOrEqual(bumper, inTheWay.x + 0.26f - 0.15f, "the car's bumper does not go through the anchor");
            Assert.Less((wrong.transform.position - inTheWay).magnitude, 0.001f, "the anchor stays where it was bolted");
            Assert.AreEqual(MissionState.Running, _game.Mission.State, "a car held short of the zone is not a rescue");
            Assert.Greater(_game.Winch.OverloadReleases, releases, "pulling against the anchor ends in the overload cut-out");

            // ---- the reference solution: the car ends clear of the pulley it was towed past ---------
            _game.ResetMission();
            Sim(0.5f);
            Assert.IsTrue(_game.ApplySolution(redirected), "the redirected solution applies again");
            line = _game.Winch.Link;
            Vector3 anchorPos = Vector3.zero;
            foreach (Placeable tool in build.Tools)
            {
                if (tool != null && tool.type == ToolType.Anchor)
                {
                    anchorPos = tool.transform.position;
                }
            }
            float t3 = 0f, arrivedAt = -1f, speedAtArrival = 0f;
            var runout = new StringBuilder();
            while (_game.Mission.State == MissionState.Running && t3 < 60f)
            {
                _game.Truck.Step(Dt);
                _game.Target.Step(Dt);
                _game.Winch.ReelIn = true;
                _game.Winch.Step(Dt);
                _game.Mission.Step(Dt);
                Physics.Simulate(Dt);
                t3 += Dt;
                if (arrivedAt < 0f && _game.Mission.TargetInZone)
                {
                    arrivedAt = t3;
                    speedAtArrival = _game.Target.Speed;
                }
                if (arrivedAt >= 0f && (t3 - arrivedAt) % 0.5f < Dt * 0.5f)
                {
                    runout.Append("    +").Append((t3 - arrivedAt).ToString("0.0")).Append(" s  car ").Append(V(_game.Target.Body.position)).Append("  speed=")
                        .Append(_game.Target.Speed.ToString("0.00")).Append("  inZone=").Append(_game.Mission.TargetInZone).Append("  winch=")
                        .Append(_game.Winch.State.ToString()).Append('\n');
                }
            }
            MissionResult result = _game.Mission.CurrentResult();
            float clearance = (_game.Target.Body.position.x - 1.885f) - (anchorPos.x + 0.26f);
            Debug.Log("[Test] " + redirected.name + ": " + result.state + " in " + R(result.elapsedSec) + " s, " + result.stars + " stars, car damage " + R(result.targetDamage)
                      + ", car at " + V(_game.Target.Body.position) + ", anchor at " + V(anchorPos) + ", " + R(clearance) + " m between the car's nose and the anchor's plate, rope "
                      + (line != null ? R(line.PathLength) + " m of " + R(_game.Winch.MaxRopeLength) : "gone")
                      + "\n    in zone at t=" + R(arrivedAt) + " s doing " + R(speedAtArrival) + " m/s\n" + runout);
            Assert.AreEqual(MissionState.Won, _game.Mission.State, "the redirected rescue succeeds");
            Assert.AreEqual(3, result.stars, "with three stars");
            Assert.Greater(clearance, 0.4f, "the car's run-out stops well short of its own pulley");
            Assert.IsNotNull(line, "the line is still there");
            Assert.LessOrEqual(line.PathLength, _game.Winch.MaxRopeLength, "and fits the rope");
        }

        /// <summary>
        /// T04-01: the same car, pulled directly from the winch and through an anchor and pulley. Both are
        /// played out to the end; what differs is written to evidence/T04/direct_vs_pulley.json: where the
        /// truck has to stand, how the rope runs (one straight span or two with a bend at the pulley), and
        /// which way the rope pulls the truck.
        /// </summary>
        [UnityTest]
        public IEnumerator L01_DirectVersusPulley_ComparedOnTheSameCar()
        {
            yield return Boot();
            Sim(1f);
            Vector3 carSpawn = _game.Target.Body.position;
            var runs = new List<Dictionary<string, object>>();
            foreach (SolutionData s in _game.Level.solutions)
            {
                _game.ResetMission();     // the car back on its spawn; the mission running again
                Sim(0.5f);
                Assert.IsTrue(_game.ApplySolution(s), s.name + " applies");
                Sim(0.5f);
                CableLink link = _game.Winch.Link;
                Assert.IsNotNull(link, s.name + ": the winch has its line");
                CableNode hook = _game.Build.FindNode("target:rear");
                CableNode winchNode = _game.Build.FindNode("winch");
                Assert.AreEqual(carSpawn.x, _game.Target.Body.position.x, 0.01f, s.name + ": the car starts from the same place");
                Vector3 truckStart = _game.Truck.Body.position;
                // where the truck has to stand: measured from the pulley site at the gap (the anchor of the pulley solution)
                Vector3 gap = Vector3.zero;
                foreach (SolutionData other in _game.Level.solutions)
                {
                    if (other.tools != null && other.tools.Length > 0 && other.tools[0] != null && other.tools[0].position.Length > 2)
                    {
                        Vector3 anchorPos = new Vector3(other.tools[0].position[0], other.tools[0].position[1], other.tools[0].position[2]);
                        gap = gap == Vector3.zero ? anchorPos : gap;
                    }
                }
                float peak = 0f, mostContacts = 0f, t = 0f;
                Vector3 onCar = Vector3.zero, onTruck = Vector3.zero, winchToNext = Vector3.zero, pulleyToCar = Vector3.zero;
                var path = new List<float[]>();
                while (_game.Mission.State == MissionState.Running && t < 90f)
                {
                    _game.Truck.Step(Dt);
                    _game.Target.Step(Dt);
                    _game.Winch.ReelIn = true;
                    _game.Winch.Step(Dt);
                    _game.Mission.Step(Dt);
                    Physics.Simulate(Dt);
                    t += Dt;
                    peak = Mathf.Max(peak, link.Tension);
                    mostContacts = Mathf.Max(mostContacts, link.ContactCount);
                    if (link.Tension > 500f)
                    {
                        Vector3 f = link.ForceOn(hook);
                        if (f.sqrMagnitude > 1f)
                        {
                            onCar += f.normalized;
                        }
                        f = link.ForceOn(winchNode);
                        if (f.sqrMagnitude > 1f)
                        {
                            onTruck += f.normalized;
                            winchToNext += link.SegmentDirection(0);
                            if (link.Nodes.Count > 2)
                            {
                                pulleyToCar += link.SegmentDirection(1);
                            }
                        }
                    }
                    if (path.Count == 0 || t >= path.Count)
                    {
                        Vector3 c = _game.Target.Body.position;
                        path.Add(new[] { t, c.x, c.y, c.z, link.Tension });
                    }
                }
                MissionResult result = _game.Mission.CurrentResult();
                Assert.AreEqual(MissionState.Won, _game.Mission.State, s.name + ": the rescue succeeds");
                Vector3 truck = _game.Truck.Body.position, car = _game.Target.Body.position;
                float bend = link.Nodes.Count > 2 ? Vector3.Angle(winchToNext.normalized, pulleyToCar.normalized) : 0f;
                var run = new Dictionary<string, object>
                {
                    { "solution", s.name },
                    { "outcome", result.state },
                    { "seconds", result.elapsedSec },
                    { "stars", result.stars },
                    { "toolsPlaced", result.toolsUsed },
                    { "peakTensionKN", peak / 1000f },
                    { "ropeContactsMax", (int)mostContacts },
                    { "ropeSegments", link.Nodes.Count - 1 },
                    { "bendAtPulleyDeg", link.Nodes.Count > 2 ? bend : 0f },
                    { "ropePathM", link.PathLength },
                    { "spoolPaidOutM", link.SpoolLength },
                    { "truckPosition", new[] { R(truck.x), R(truck.y), R(truck.z) } },
                    { "truckToCarM", Vector3.Distance(truck, car) },
                    { "truckStart", new[] { R(truckStart.x), R(truckStart.y), R(truckStart.z) } },
                    { "truckStartToCarM", Vector3.Distance(truckStart, carSpawn) },
                    { "truckStartToGapM", Vector3.Distance(truckStart, gap) },
                    { "pullOnCarDir", new[] { R(onCar.normalized.x), R(onCar.normalized.y), R(onCar.normalized.z) } },
                    { "pullOnTruckDir", new[] { R(onTruck.normalized.x), R(onTruck.normalized.y), R(onTruck.normalized.z) } },
                    { "winchToNextNodeDir", new[] { R(winchToNext.normalized.x), R(winchToNext.normalized.y), R(winchToNext.normalized.z) } },
                    { "nextNodeToCarDir", link.Nodes.Count > 2 ? new[] { R(pulleyToCar.normalized.x), R(pulleyToCar.normalized.y), R(pulleyToCar.normalized.z) } : new string[0] },
                    { "carDamage", result.targetDamage },
                    { "carEndsAt", new[] { R(car.x), R(car.y), R(car.z) } },
                    { "carPathEverySecond", path },
                };
                runs.Add(run);
                Debug.Log("[Test] " + s.name + ": " + result.state + " in " + R(result.elapsedSec) + " s, " + result.stars + " stars, tools " + result.toolsUsed + ", peak "
                          + R(peak / 1000f) + " kN, rope " + (link.Nodes.Count - 1) + " segment(s), bend at the pulley " + (link.Nodes.Count > 2 ? R(bend) : "none")
                          + " deg, truck at " + V(truck) + " pulling the truck towards " + V(onTruck.normalized) + ", pulling the car towards " + V(onCar.normalized));
            }

            Assert.AreEqual(2, runs.Count, "the level offers the two solutions");
            Dictionary<string, object> direct = runs[0], pulley = runs[1];
            Assert.AreEqual(1, direct["ropeSegments"], "a direct pull is one span");
            Assert.AreEqual(2, pulley["ropeSegments"], "through a pulley it is two");
            Assert.Greater((float)pulley["bendAtPulleyDeg"], 45f, "and the pulley turns the rope");
            var d = Array.ConvertAll((string[])direct["pullOnTruckDir"], s => float.Parse(s, CultureInfo.InvariantCulture));
            var p = Array.ConvertAll((string[])pulley["pullOnTruckDir"], s => float.Parse(s, CultureInfo.InvariantCulture));
            float apart = Vector3.Angle(new Vector3(d[0], 0f, d[2]), new Vector3(p[0], 0f, p[2]));
            Assert.Greater(apart, 30f, "the rope pulls the truck in different directions");
            Assert.Less((float)direct["truckStartToGapM"], 5f, "for a direct pull the truck has to stand right at the gap");
            Assert.Greater((float)pulley["truckStartToGapM"], 10f, "through the pulley it stays back on the road");
            Debug.Log("[Test] the two solutions pull the truck " + R(apart) + " degrees apart; the truck starts " + R((float)direct["truckStartToGapM"])
                      + " m (direct) and " + R((float)pulley["truckStartToGapM"]) + " m (pulley) from the gap, " + R((float)direct["truckStartToCarM"]) + " m and "
                      + R((float)pulley["truckStartToCarM"]) + " m from the car");

            var json = new StringBuilder();
            json.Append("{\n  \"level\": \"").Append(_game.Level.id).Append("\",\n  \"carSpawn\": [").Append(R(carSpawn.x)).Append(", ").Append(R(carSpawn.y)).Append(", ").Append(R(carSpawn.z))
                .Append("],\n  \"pullOnTruckDegApart\": ").Append(R(apart)).Append(",\n  \"runs\": [\n");
            for (int i = 0; i < runs.Count; i++)
            {
                json.Append("    {\n");
                WriteObject(json, runs[i], "      ");
                json.Append("    }").Append(i < runs.Count - 1 ? "," : "").Append('\n');
            }
            json.Append("  ]\n}\n");
            string file = Path.Combine(EvidenceDir, "direct_vs_pulley.json");
            File.WriteAllBytes(file, System.Text.Encoding.UTF8.GetBytes(json.ToString()));
            Assert.IsTrue(JsonValid(json.ToString()), "the comparison file is JSON");
            Debug.Log("[Test] comparison written to " + file);
        }

        private static string R(float f)
        {
            return f.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static void WriteObject(StringBuilder json, Dictionary<string, object> o, string indent)
        {
            int n = 0;
            foreach (KeyValuePair<string, object> kv in o)
            {
                json.Append(indent).Append("  \"").Append(kv.Key).Append("\": ");
                object v = kv.Value;
                if (v is string[])
                {
                    string[] arr = (string[])v;
                    json.Append("[").Append(string.Join(", ", arr)).Append("]");
                }
                else if (v is List<float[]>)
                {
                    json.Append("[\n");
                    var rows = (List<float[]>)v;
                    for (int r = 0; r < rows.Count; r++)
                    {
                        var parts = new string[rows[r].Length];
                        for (int c = 0; c < rows[r].Length; c++)
                        {
                            parts[c] = R(rows[r][c]);
                        }
                        json.Append(indent).Append("    [").Append(string.Join(", ", parts)).Append("]").Append(r < rows.Count - 1 ? "," : "").Append('\n');
                    }
                    json.Append(indent).Append("  ]");
                }
                else if (v is string)
                {
                    json.Append('"').Append(v).Append('"');
                }
                else if (v is float)
                {
                    json.Append(R((float)v));
                }
                else
                {
                    json.Append(v.ToString());
                }
                json.Append(++n < o.Count ? "," : "").Append('\n');
            }
        }

        /// <summary>Checks the obvious: balanced brackets and quotes outside strings.</summary>
        private static bool JsonValid(string text)
        {
            var stack = new Stack<char>();
            bool inString = false;
            foreach (char ch in text)
            {
                if (ch == '"')
                {
                    inString = !inString;
                }
                else if (!inString)
                {
                    if (ch == '{' || ch == '[')
                    {
                        stack.Push(ch);
                    }
                    else if (ch == '}' || ch == ']')
                    {
                        if (stack.Count == 0 || (ch == '}' ? stack.Pop() != '{' : stack.Pop() != '['))
                        {
                            return false;
                        }
                    }
                }
            }
            return stack.Count == 0 && !inString;
        }
    }
}
