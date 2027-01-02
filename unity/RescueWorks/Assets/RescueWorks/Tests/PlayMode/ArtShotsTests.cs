using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RescueWorks.Tests
{
    /// <summary>
    /// The art baseline of task T06. Every fixed camera pose of <see cref="ArtShots"/> has to show what
    /// it is named after: the subject on screen and not hidden behind terrain or a prop. With
    /// <c>-rwArtShots &lt;dir&gt;</c> on the Editor command line the test also writes every pose as a
    /// 1920x1080 JPEG, once at the quality level the Web build runs and once at the PC level, so an
    /// Editor picture and a browser picture can be taken from the same camera.
    /// </summary>
    public class ArtShotsTests
    {
        private const int Width = 1920, Height = 1080;
        private GameBootstrap _game;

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
            foreach (var es in UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(es.gameObject);
            }
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            return null;
        }

        /// <summary>
        /// No stand-in icons (task T06, check T06-05): until 2027-01-01 the pulley button and counter showed
        /// the winch's icon, the ramp's showed the anchor's, and REMOVE showed the retry arrow. Each tool
        /// shows its own icon; REMOVE has none in the kit and is text only.
        /// </summary>
        [UnityTest]
        public IEnumerator Ui_ToolButtonsAndCountersShowTheirOwnIcons()
        {
            Physics.simulationMode = SimulationMode.Script;
            RwSim.Manual = true;
            _game = new GameObject("Game").AddComponent<GameBootstrap>();
            _game.LevelId = "L01_cliff_rescue";
            _game.AutoPauseOnFocusLoss = false;
            float waited = 0f;
            while (!_game.IsReady && waited < 60f)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
            }
            Assert.IsTrue(_game.IsReady, "level became ready");
            Assert.IsNotNull(_game.Ui, "the HUD was built");
            string[] expected = { "icon_winch", "icon_anchor", "icon_pulley", null, "icon_build" };
            string[] tools = { "LINE", "ANCHOR", "PULLEY", "REMOVE", "RAMP" };
            for (int i = 0; i < expected.Length; i++)
            {
                Transform button = Find(_game.Ui.transform, "Tool" + i);
                Assert.IsNotNull(button, "the " + tools[i] + " button exists");
                Image icon = Find(button, "Icon") != null ? Find(button, "Icon").GetComponent<Image>() : null;
                if (expected[i] == null)
                {
                    Assert.IsNull(icon, tools[i] + " borrows no icon");
                }
                else
                {
                    Assert.IsNotNull(icon, tools[i] + " has an icon");
                    Assert.IsNotNull(icon.sprite, tools[i] + " icon has a sprite");
                    Assert.AreEqual(expected[i], icon.sprite.name, tools[i] + " shows its own icon");
                }
            }
            foreach (string counter in new[] { "AnchorIcon", "PulleyIcon", "RampIcon" })
            {
                Image icon = Find(_game.Ui.transform, counter) != null ? Find(_game.Ui.transform, counter).GetComponent<Image>() : null;
                Assert.IsNotNull(icon, counter + " exists");
                Assert.IsNotNull(icon.sprite, counter + " has a sprite");
            }
            Assert.AreEqual("icon_anchor", Find(_game.Ui.transform, "AnchorIcon").GetComponent<Image>().sprite.name);
            Assert.AreEqual("icon_pulley", Find(_game.Ui.transform, "PulleyIcon").GetComponent<Image>().sprite.name);
            Assert.AreEqual("icon_build", Find(_game.Ui.transform, "RampIcon").GetComponent<Image>().sprite.name);
        }

        /// <summary>The directory named after <c>-rwArtShots</c>, or null when the switch is not given.</summary>
        private static string ShotDirectory()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-rwArtShots");
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        private VehiclePhysics[] Subjects(ArtShots.Subject subject)
        {
            if (subject == ArtShots.Subject.Parked)
            {
                return _game.World.Parked.ToArray();
            }
            return subject == ArtShots.Subject.Car ? new[] { _game.Target } : subject == ArtShots.Subject.Truck ? new[] { _game.Truck } : new[] { _game.Truck, _game.Target };
        }

        private static void WriteShot(Camera cam, string file, int msaa)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = msaa, name = "ArtShot" };
            RenderTexture prevTarget = cam.targetTexture, prev = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(file, tex.EncodeToJPG(92));
            UnityEngine.Object.Destroy(tex);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
        }

        [UnityTest]
        public IEnumerator ArtShots_EveryPoseShowsItsSubject_AndTheSetIsWrittenWhenAsked()
        {
            yield return Boot();
            string dir = ShotDirectory();
            int previous = QualitySettings.GetQualityLevel();
            string[] levels = QualitySettings.names;
            var log = new System.Text.StringBuilder();
            // the Web build runs the first of these (ProjectSettings/QualitySettings: WebGL -> Mobile)
            foreach (string level in new[] { "Mobile", "PC" })
            {
                int li = Array.IndexOf(levels, level);
                if (li < 0)
                {
                    log.Append("[Art] quality level ").Append(level).Append(" is not in this project\n");
                    continue;
                }
                QualitySettings.SetQualityLevel(li);
                yield return null;
                yield return null;
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                int msaa = urp != null ? urp.msaaSampleCount : 1;
                string outDir = dir != null ? Path.Combine(dir, level.ToLowerInvariant()) : null;
                if (outDir != null)
                {
                    Directory.CreateDirectory(outDir);
                }
                log.Append("[Art] quality ").Append(level).Append(" pipeline=").Append(GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "none")
                    .Append(" msaa=").Append(msaa).Append(" softShadows=").Append(urp != null && urp.supportsSoftShadows)
                    .Append(" shadowDistance=").Append(urp != null ? urp.shadowDistance : -1f).Append(" cascades=").Append(urp != null ? urp.shadowCascadeCount : -1)
                    .Append('\n');
                foreach (ArtShots.Shot shot in ArtShots.All)
                {
                    ArtShots.Apply(_game.Rig, shot);
                    yield return null;
                    yield return null;
                    Camera cam = _game.Camera;
                    log.Append("[Art] ").Append(shot.name).Append(" camera=").Append(cam.transform.position.ToString("F2"));
                    foreach (VehiclePhysics v in Subjects(shot.subject))
                    {
                        Vector3 p = v.Body.worldCenterOfMass;
                        Vector3 vp = cam.WorldToViewportPoint(p);
                        string what = v == _game.Truck ? "truck" : v == _game.Target ? "car" : v.name;
                        log.Append(' ').Append(what).Append(" viewport=").Append(vp.ToString("F3"));
                        Assert.IsTrue(vp.z > 0f && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f,
                            shot.name + ": the " + what + " is on screen (viewport " + vp.ToString("F2") + ")");
                        Vector3 delta = p - cam.transform.position;
                        float len = delta.magnitude;
                        Assert.IsFalse(Physics.Raycast(cam.transform.position, delta / len, len - 0.5f, RwResources.Mask("Ground", "Prop"), QueryTriggerInteraction.Ignore),
                            shot.name + ": nothing hides the " + what + " from this camera");
                    }
                    if (outDir != null)
                    {
                        string file = Path.Combine(outDir, shot.name + ".jpg");
                        WriteShot(cam, file, msaa);
                        log.Append(" -> ").Append(Path.GetFileName(file)).Append(' ').Append(new FileInfo(file).Length).Append(" B");
                    }
                    log.Append('\n');
                }
            }
            QualitySettings.SetQualityLevel(previous);
            Debug.Log(log.ToString());
        }
    }
}
