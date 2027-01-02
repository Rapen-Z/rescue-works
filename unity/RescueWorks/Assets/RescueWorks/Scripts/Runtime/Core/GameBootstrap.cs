using System;
using System.Globalization;
using UnityEngine;

namespace RescueWorks
{
    /// <summary>When true, MonoBehaviour.FixedUpdate hooks skip their step so tests can drive the simulation manually.</summary>
    public static class RwSim
    {
        public static bool Manual;
    }

    /// <summary>
    /// Composition root: builds the level from data, wires the systems, maps input to the
    /// truck and winch, switches between driving and engineering mode, and resets the
    /// mission in place (no scene reload) so retry is instant.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public string LevelId = "L01_cliff_rescue";
        public bool CreateUi = true;
        public bool AutoPauseOnFocusLoss = true;

        public static GameBootstrap Instance { get; private set; }

        public LevelDefinition Level { get; private set; }
        public BuiltLevel World { get; private set; }
        public VehiclePhysics Truck
        {
            get { return World != null ? World.Truck : null; }
        }
        public VehiclePhysics Target
        {
            get { return World != null ? World.Target : null; }
        }
        public WinchSystem Winch
        {
            get { return World != null ? World.Winch : null; }
        }
        public MissionSystem Mission { get; private set; }
        public BuildSystem Build { get; private set; }
        public InputRouter InputRig { get; private set; }
        public ChaseCamera Rig { get; private set; }
        public GameUI Ui { get; private set; }
        public PlatformAdapter Platform { get; private set; }
        public Camera Camera { get; private set; }
        public bool IsReady { get; private set; }
        public bool BuildMode { get; private set; }
        public bool Paused { get; private set; }
        public float LastResetMs { get; private set; }
        public int Resets { get; private set; }
        /// <summary>What the last retry had to tell the player about the rig; empty when there was nothing to say.</summary>
        public string RetryNotice { get; private set; } = "";
        /// <summary>Message shown once on the HUD (retry notice, winch cut-out); empty when there was nothing to say.</summary>
        public string Notice { get; private set; } = "";
        /// <summary>Number of notices shown so far, so the UI shows each of them once.</summary>
        public int NoticeCount { get; private set; }
        public float LoadMs { get; private set; }
        /// <summary>True from the moment the truck was seen lying on its side or roof until the next retry.</summary>
        public bool TruckOverturned { get; private set; }

        void Awake()
        {
            Instance = this;
            // must be in place before the first camera renders (see ShadowOffVariants)
            ShadowOffVariants.KeepAllLoaded();
            string url = Application.absoluteURL ?? string.Empty;
            AutoTest = url.IndexOf("autotest=1", StringComparison.Ordinal) >= 0;
            if (AutoTest)
            {
                // the recorder steers the truck by telemetry: it may ask for a faster line with &telemetry=0.25
                int at = url.IndexOf("telemetry=", StringComparison.Ordinal);
                float period;
                if (at >= 0)
                {
                    string value = url.Substring(at + 10);
                    int end = value.IndexOfAny(new[] { '&', '#' });
                    if (end >= 0)
                    {
                        value = value.Substring(0, end);
                    }
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out period))
                    {
                        _telemetryPeriod = Mathf.Clamp(period, 0.1f, 5f);
                    }
                }
                // the art baseline steps through ArtShots' fixed camera poses, one every &shotdwell= seconds
                _artShots = url.IndexOf("artshots=1", StringComparison.Ordinal) >= 0;
                if (_artShots)
                {
                    int dwell = url.IndexOf("shotdwell=", StringComparison.Ordinal);
                    float seconds;
                    if (dwell >= 0 && float.TryParse(UrlValue(url, dwell + 10), NumberStyles.Float, CultureInfo.InvariantCulture, out seconds))
                    {
                        _artShotDwell = Mathf.Clamp(seconds, 1f, 30f);
                    }
                }
                Debug.Log("[AutoTest] enabled: telemetry every " + _telemetryPeriod.ToString("0.00") + " s; F8/F9 apply scripted solution 1/2; "
                          + "connection points on screen in Build mode" + (_artShots ? "; art shots every " + _artShotDwell.ToString("0.0") + " s" : ""));
            }
            Physics.defaultSolverIterations = Mathf.Max(12, Physics.defaultSolverIterations);
            Physics.defaultSolverVelocityIterations = Mathf.Max(6, Physics.defaultSolverVelocityIterations);
            // at most four physics steps per frame (design seed max_substeps): a slow frame costs game time
            // instead of piling up work, and nothing below ever sees a frame delta above 80 ms
            Time.maximumDeltaTime = 4f * Time.fixedDeltaTime;
        }

        void Start()
        {
            LoadLevel(LevelId);
        }

        public void LoadLevel(string id)
        {
            float t0 = Time.realtimeSinceStartup;
            Platform = gameObject.AddComponent<PlatformAdapter>();
            Platform.LoadingStart();
            Level = LevelLoader.Load(id);
            if (Level == null)
            {
                Debug.LogError("[Game] Could not load level " + id);
                return;
            }
            World = LevelBuilder.Build(Level);
            if (World == null || World.Truck == null || World.Target == null)
            {
                Debug.LogError("[Game] Level build failed for " + id);
                return;
            }

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            Camera = camGo.GetComponent<Camera>();
            Camera.fieldOfView = 48f;
            Camera.nearClipPlane = 0.2f;
            Camera.farClipPlane = 700f;
            Camera.clearFlags = CameraClearFlags.Skybox;
            Camera.gameObject.tag = "MainCamera";
            Rig = camGo.AddComponent<ChaseCamera>();
            Rig.CollisionMask = RwResources.Mask("Ground", "Prop");

            Build = new GameObject("BuildSystem").AddComponent<BuildSystem>();
            Build.transform.SetParent(transform, false);
            Build.Budget = new BudgetData { anchor = Level.budget.anchor, pulley = Level.budget.pulley, ramp = Level.budget.ramp };
            Build.GroundMask = RwResources.Mask("Ground");
            Build.ViewCamera = Camera;
            foreach (var v in new[] { World.Truck, World.Target })
            {
                foreach (var c in v.GetComponentsInChildren<CableNode>(true))
                {
                    Build.RegisterNode(c);
                }
            }
            if (Winch != null && Winch.Node != null)
            {
                Build.RegisterNode(Winch.Node);
            }
            if (Level.staticAnchors != null)
            {
                foreach (SpawnData fixture in Level.staticAnchors)
                {
                    if (fixture == null)
                    {
                        continue;
                    }
                    Build.PlaceFixtureAnchor(fixture.pose.Position, fixture.pose.yaw, fixture.prefab);
                }
            }

            if (Winch != null)
            {
                // the car is home: holding the reel-in key must not drag it on (defect D-BAL-1)
                Winch.PullBlocked = () => Mission != null && Mission.TargetInZone;
                Winch.OverloadReleased += OnWinchOverload;
            }

            Mission = gameObject.AddComponent<MissionSystem>();
            Mission.Level = Level;
            Mission.Truck = World.Truck;
            Mission.Target = World.Target;
            Mission.Build = Build;
            Mission.Winch = Winch;
            Mission.StateChanged += OnMissionStateChanged;

            InputRig = gameObject.AddComponent<InputRouter>();
            InputRig.ToggleBuild += ToggleBuildMode;
            InputRig.Retry += Retry;
            InputRig.Undo += () => { if (BuildMode) Build.Undo(); };
            InputRig.Cancel += OnCancel;
            InputRig.Pause += TogglePause;
            InputRig.SelectTool += i =>
            {
                if (BuildMode)
                {
                    Build.SelectTool((BuildTool)i);
                }
            };

            Rig.Subject = World.Truck.transform;
            Rig.Secondary = World.Target.transform;
            Vector3 a = World.Truck.transform.position, b = World.Target.transform.position;
            Rig.OrbitTarget = new Vector3((a.x + b.x) * 0.5f, Mathf.Max(0f, b.y), (a.z + b.z) * 0.5f);
            Rig.OrbitDistance = Mathf.Clamp(Vector3.Distance(a, b) * 1.7f, 18f, 44f);
            Rig.CurrentMode = ChaseCamera.Mode.Follow;
            Rig.SnapToTarget();
            World.Truck.Flipped += OnTruckFlipped;

            if (CreateUi)
            {
                Ui = GameUI.Create(this);
                Build.PointerOverUi = () => Ui != null && Ui.OverUi;
                Rig.PointerOverUi = () => Ui != null && Ui.OverUi;
                if (_artShots)
                {
                    // the art baseline compares the rendered scene; the HUD would cover part of it
                    Ui.GetComponent<Canvas>().enabled = false;
                }
            }

            Mission.Reset();
            IsReady = true;
            LoadMs = (Time.realtimeSinceStartup - t0) * 1000f;
            Platform.LoadingStop();
            Platform.GameplayStart();
            Debug.Log("[Game] Level " + Level.id + " ready in " + LoadMs.ToString("0") + " ms  tris(terrain)="
                      + (World.Terrain != null && World.Terrain.GetComponent<MeshFilter>() != null
                          ? World.Terrain.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3
                          : 0));
        }

        void Update()
        {
            if (!IsReady)
            {
                return;
            }
            bool driving = !BuildMode && !Paused && Mission.State == MissionState.Running;
            Truck.Command = driving
                ? new DriveCommand { throttle = InputRig.Throttle, steer = InputRig.Steer, brake = InputRig.Brake }
                : DriveCommand.None;
            LoaderArm arm = Truck != null ? Truck.GetComponent<LoaderArm>() : null;
            if (arm != null)
            {
                arm.BoomCommand = driving ? InputRig.ArmBoom : 0f;
                arm.BucketCommand = driving ? InputRig.ArmBucket : 0f;
            }
            if (Winch != null)
            {
                Winch.ReelIn = driving && InputRig.WinchIn;
                Winch.ReelOut = driving && InputRig.WinchOut;
                Rig.FrameSecondary = Winch.HasRope
                                     && Vector3.Distance(Truck.transform.position, Target.transform.position) > 7.5f;
            }
            if (AutoTest)
            {
                RunAutoTest();
                if (_artShots)
                {
                    RunArtShots();
                }
            }
        }

        public void ToggleBuildMode()
        {
            SetBuildMode(!BuildMode);
        }

        public void SetBuildMode(bool on)
        {
            if (!IsReady || Paused || Mission.State != MissionState.Running || BuildMode == on)
            {
                return;
            }
            BuildMode = on;
            Build.SetActive(on);
            Rig.CurrentMode = on ? ChaseCamera.Mode.Orbit : ChaseCamera.Mode.Follow;
            InputRig.KeyboardDriveEnabled = !on;
            if (on)
            {
                Vector3 a = Truck.transform.position, b = Target.transform.position;
                Rig.OrbitTarget = new Vector3((a.x + b.x) * 0.5f, Mathf.Max(0f, b.y), (a.z + b.z) * 0.5f);
                Rig.OrbitDistance = Mathf.Clamp(Vector3.Distance(a, b) * 1.7f, 18f, 44f);
            }
        }

        private void OnCancel()
        {
            if (!IsReady)
            {
                return;
            }
            if (BuildMode && Build.HasPendingPath)
            {
                Build.CancelLast();
                return;
            }
            if (BuildMode && Build.Tool != BuildTool.Link)
            {
                Build.SelectTool(BuildTool.Link);
                return;
            }
            TogglePause();
        }

        public void TogglePause()
        {
            if (!IsReady || Mission.State != MissionState.Running)
            {
                return;
            }
            SetPaused(!Paused);
        }

        public void SetPaused(bool paused)
        {
            if (Paused == paused)
            {
                return;
            }
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (paused && InputRig != null)
            {
                // nothing held before the pause may go on acting after it
                InputRig.Reset();
            }
            if (Platform != null)
            {
                if (paused)
                {
                    Platform.GameplayStop();
                }
                else
                {
                    Platform.GameplayStart();
                }
            }
        }

        private void OnMissionStateChanged(MissionState state)
        {
            if (state == MissionState.Running)
            {
                return;
            }
            Time.timeScale = 0f;
            if (Platform != null)
            {
                Platform.GameplayStop();
            }
            MissionResult r = Mission.CurrentResult();
            Debug.Log("[Game] mission " + state + " t=" + r.elapsedSec.ToString("0.0", CultureInfo.InvariantCulture) + "s stars=" + r.stars + " fail=" + r.failReason
                      + " tools=" + r.toolsUsed + " peakTension=" + (r.peakTensionN / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + "kN solution=" + r.solution);
        }

        /// <summary>
        /// Browser self-test switch. With <c>?autotest=1</c> in the page address the game prints one
        /// telemetry line per second and F8/F9 apply the level's scripted solutions, so a browser
        /// harness can drive and verify a build from the console alone. Off in normal play.
        /// </summary>
        public bool AutoTest { get; private set; }
        private float _telemetryAt;
        private float _telemetryPeriod = 1f;

        /// <summary>Value of a page-address parameter up to the next &amp; or #.</summary>
        private static string UrlValue(string url, int start)
        {
            string value = url.Substring(start);
            int end = value.IndexOfAny(new[] { '&', '#' });
            return end >= 0 ? value.Substring(0, end) : value;
        }

        /// <summary>
        /// Art baseline of task T06: with <c>&amp;artshots=1</c> the camera steps through the fixed poses of
        /// <see cref="ArtShots"/>, one every <see cref="_artShotDwell"/> seconds, and each is named in the
        /// console, so a browser harness takes one screenshot per line and gets the same cameras as the
        /// Editor test. The last pose is held afterwards.
        /// </summary>
        private bool _artShots;
        private float _artShotDwell = 2.5f;
        private int _artShot = -1;
        private float _artShotAt;
        public int ArtShotIndex { get { return _artShot; } }

        private void RunArtShots()
        {
            if (Time.unscaledTime < _artShotAt)
            {
                return;
            }
            _artShot++;
            int index = Mathf.Clamp(_artShot, 0, ArtShots.All.Length - 1);
            ArtShots.Shot shot = ArtShots.All[index];
            ArtShots.Apply(Rig, shot);
            bool last = index == ArtShots.All.Length - 1;
            _artShotAt = last ? float.PositiveInfinity : Time.unscaledTime + _artShotDwell;
            Debug.Log("[AutoTest] artshot " + (index + 1) + "/" + ArtShots.All.Length + " name=" + shot.name + (last ? " last=1" : ""));
        }

        private void RunAutoTest()
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                ApplyScriptedSolution(0);
            }
            if (Input.GetKeyDown(KeyCode.F9))
            {
                ApplyScriptedSolution(1);
            }
            if (Time.unscaledTime < _telemetryAt)
            {
                return;
            }
            _telemetryAt = Time.unscaledTime + _telemetryPeriod;
            Vector3 truck = Truck.Body.position, car = Target.Body.position;
            Vector3 forward = Truck.Body.rotation * Vector3.forward;
            float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            if (BuildMode)
            {
                LogPickTargets();
            }
            Debug.Log("[AutoTest] t=" + Mission.Elapsed.ToString("0.0", CultureInfo.InvariantCulture) + " state=" + Mission.State + " mode=" + (BuildMode ? "Build" : "Drive")
                      + " paused=" + Paused + " truck=(" + Num(truck.x) + "," + Num(truck.y) + "," + Num(truck.z) + ") yaw="
                      + heading.ToString("0.0", CultureInfo.InvariantCulture) + " speed="
                      + (Truck.Body.linearVelocity.magnitude * 3.6f).ToString("0.0", CultureInfo.InvariantCulture) + "km/h car=(" + Num(car.x) + ","
                      + Num(car.y) + "," + Num(car.z) + ") line=" + (Winch != null && Winch.HasRope ? "on" : "none") + " tension="
                      + ((Winch != null ? Winch.Tension : 0f) / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + "kN winch="
                      + (Winch != null ? Winch.State.ToString() : "-") + " stall=" + (Winch != null && Winch.IsStalled ? 1 : 0) + " spool="
                      + (Winch != null ? Winch.SpoolLength : 0f).ToString("0.00", CultureInfo.InvariantCulture) + " cutouts="
                      + (Winch != null ? Winch.OverloadReleases : 0) + " tools="
                      + (Build != null ? Build.ToolsUsed : 0) + " ramps=" + (Build != null ? Build.RampsPlaced : 0) + " rampYaw="
                      + (Build != null ? Build.RampYaw : 0f).ToString("0", CultureInfo.InvariantCulture) + " ghost="
                      + (Build != null && Build.GhostShown ? (Build.GhostValid ? 1 : 2) : 0) + " stars=" + Mission.Stars + " resets=" + Resets + " resetMs="
                      + LastResetMs.ToString("0.00", CultureInfo.InvariantCulture) + " fps="
                      + (1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f)).ToString("0", CultureInfo.InvariantCulture) + " hidden="
                      + (Rig != null ? Rig.HiddenOccluders : 0));
        }

        /// <summary>
        /// Self-test: where the connection points are on screen while in Build mode, in Unity screen
        /// pixels (origin bottom-left), plus a few spots of road and the truck. A browser harness uses
        /// them to click with a real mouse.
        /// </summary>
        private void LogPickTargets()
        {
            if (Build == null || Camera == null || Truck == null)
            {
                return;
            }
            var sb = new System.Text.StringBuilder("[AutoTest] pick W=").Append(Screen.width).Append(" H=").Append(Screen.height);
            foreach (CableNode n in Build.Nodes)
            {
                if (n == null || n.kind == CableNodeKind.PulleyAttach)
                {
                    continue;
                }
                AppendScreen(sb, n.nodeId, n.WorldPosition);
            }
            AppendScreen(sb, "spot:anchor", new Vector3(-4.0f, 0f, 0f));     // the verge past the safe zone: where the pulley solution plants its anchor
            AppendScreen(sb, "spot:road", new Vector3(-1.2f, 0f, -4f));
            AppendScreen(sb, "spot:road2", new Vector3(-1.2f, 0f, -8f));
            // for the ramp tool: three flat spots of road, and the shoulder beyond the road edge (too steep for a ramp)
            AppendScreen(sb, "spot:ramp", new Vector3(1.4f, 0f, -11f));
            AppendScreen(sb, "spot:ramp2", new Vector3(1.4f, 0f, -7.5f));
            AppendScreen(sb, "spot:ramp3", new Vector3(-1.6f, 0f, -13f));
            AppendScreen(sb, "truck", Truck.Body.position);
            if (Physics.Raycast(new Vector3(6f, 30f, -10f), Vector3.down, out RaycastHit steep, 60f, Build != null ? Build.GroundMask : ~0, QueryTriggerInteraction.Ignore))
            {
                AppendScreen(sb, "spot:steep", steep.point);
            }
            Debug.Log(sb.ToString());
        }

        private void AppendScreen(System.Text.StringBuilder sb, string name, Vector3 world)
        {
            Vector3 sp = Camera.WorldToScreenPoint(world);
            sb.Append(' ').Append(name).Append('=');
            if (sp.z > 0f)
            {
                sb.Append(Mathf.RoundToInt(sp.x)).Append(',').Append(Mathf.RoundToInt(sp.y));
            }
            else
            {
                sb.Append("-1,-1");
            }
        }

        /// <summary>The truck lay on its side or roof for two seconds: the player has to be told how to get going again.</summary>
        private void OnTruckFlipped()
        {
            TruckOverturned = true;
            ShowNotice("Truck overturned - press R or the retry button to start again.");
        }

        /// <summary>Shows a message once on the HUD (the UI keys off <see cref="NoticeCount"/>).</summary>
        public void ShowNotice(string text)
        {
            Notice = text ?? "";
            NoticeCount++;
        }

        /// <summary>
        /// The winch's overload cut-out let go of the line (the build system drops its record by itself):
        /// tell the player why the line is gone. Counted for the browser self-test.
        /// </summary>
        private void OnWinchOverload(WinchSystem winch)
        {
            ShowNotice("Overload cut-out: the winch let go of the line. Rig it again in Build mode (B).");
        }

        /// <summary>Autotest hook: apply a scripted solution through the same calls a player makes.</summary>
        public bool ApplyScriptedSolution(int index)
        {
            if (!IsReady || Level == null || Level.solutions == null || index < 0 || index >= Level.solutions.Length)
            {
                Debug.LogWarning("[AutoTest] no scripted solution " + (index + 1));
                return false;
            }
            if (Mission.State != MissionState.Running)
            {
                Debug.LogWarning("[AutoTest] mission is " + Mission.State + "; retry first");
                return false;
            }
            SetBuildMode(false);
            bool ok = ApplySolution(Level.solutions[index]);
            Debug.Log("[AutoTest] scripted solution " + (index + 1) + " '" + Level.solutions[index].name + "' applied=" + ok);
            return ok;
        }

        private static string Num(float v)
        {
            return v.ToString("0.00", CultureInfo.InvariantCulture);
        }

        public void Retry()
        {
            if (!IsReady)
            {
                return;
            }
            ResetMission();
        }

        /// <summary>
        /// Put both vehicles back on their start poses. Placed gear is kept. The line is kept with the
        /// rope paid back out when it still fits between the start poses; otherwise it is removed and
        /// <see cref="RetryNotice"/> says so.
        /// </summary>
        public void ResetMission()
        {
            var sw = new System.Diagnostics.Stopwatch();
            sw.Start();
            if (Winch != null)
            {
                Winch.ReelIn = Winch.ReelOut = false;
            }
            if (Paused)
            {
                Paused = false;
            }
            Time.timeScale = 1f;
            TruckOverturned = false;
            Truck.SetPose(Truck.InitialPosition, Truck.InitialRotation);
            Target.SetPose(Target.InitialPosition, Target.InitialRotation);
            // The rope wound in during the attempt is far shorter than the distance between the start
            // poses: left as it is, it snaps taut at the rated pull and hauls the reset car off its
            // parking spot the moment the mission restarts (measured in the browser: 12 kN, the car
            // ended up hanging from the line). Pay it out to the new path. The truck is back on its
            // spawn, which can be farther from the rig than where the line was run: a line that no longer
            // fits the rope is removed and the player is told, the anchors and pulleys stay. Both reference
            // rigs of L01 fit (anchor_pulley needs 41 m of the 42 m rope from the spawn).
            RetryNotice = "";
            if (Winch != null && Winch.Link != null && !Winch.Link.Reslack(Winch.MaxRopeLength, out string why))
            {
                Build.RemoveLink(Winch.Link, false);
                RetryNotice = "Line disconnected on retry. " + why + " from the truck's start - reconnect it in Build mode (B).";
                ShowNotice(RetryNotice);
                Debug.Log("[Game] retry: line removed - " + why);
            }
            foreach (var d in new[] { Truck, Target })
            {
                if (d != null)
                {
                    var mon = d.GetComponent<DamageMonitor>();
                    if (mon != null)
                    {
                        mon.Reset();
                    }
                }
            }
            if (Winch != null)
            {
                Winch.ResetPeak();
            }
            Mission.Reset();
            sw.Stop();
            LastResetMs = (float)sw.Elapsed.TotalMilliseconds;
            Resets++;
            if (Platform != null)
            {
                Platform.GameplayStart();
            }
        }

        /// <summary>Apply a reference solution's truck pose, tools and line through the same API the player uses.</summary>
        public bool ApplySolution(SolutionData s)
        {
            if (s == null)
            {
                return false;
            }
            Build.ClearAll();
            Truck.SetPose(s.truck.Position, s.truck.Rotation);
            var anchors = new System.Collections.Generic.List<Placeable>();
            if (s.tools != null)
            {
                foreach (var t in s.tools)
                {
                    if (t == null)
                    {
                        continue;
                    }
                    if (t.type == "anchor")
                    {
                        Placeable a = Build.PlaceAnchor(t.position.Length > 2
                            ? new Vector3(t.position[0], t.position[1], t.position[2])
                            : Truck.transform.position, t.yaw);
                        if (a == null)
                        {
                            Debug.LogError("[Game] Solution " + s.name + ": anchor rejected - " + Build.StatusMessage);
                            return false;
                        }
                        anchors.Add(a);
                    }
                    else if (t.type == "ramp")
                    {
                        if (t.position.Length <= 2
                            || Build.PlaceRamp(new Vector3(t.position[0], t.position[1], t.position[2]), t.yaw) == null)
                        {
                            Debug.LogError("[Game] Solution " + s.name + ": ramp rejected - " + Build.StatusMessage);
                            return false;
                        }
                    }
                    else if (t.type == "pulley")
                    {
                        if (t.onAnchor < 0 || t.onAnchor >= anchors.Count || anchors[t.onAnchor] == null)
                        {
                            Debug.LogError("[Game] Solution " + s.name + ": pulley has no anchor #" + t.onAnchor);
                            return false;
                        }
                        if (Build.AttachPulley(anchors[t.onAnchor].Attach) == null)
                        {
                            Debug.LogError("[Game] Solution " + s.name + ": pulley rejected - " + Build.StatusMessage);
                            return false;
                        }
                    }
                }
            }
            var nodes = new System.Collections.Generic.List<CableNode>();
            foreach (var id in s.link)
            {
                CableNode n = Build.FindNode(id);
                if (n == null)
                {
                    Debug.LogError("[Game] Solution " + s.name + ": node '" + id + "' not found");
                    return false;
                }
                nodes.Add(n);
            }
            CableLink link = Build.CreateLink(nodes);
            if (link == null)
            {
                Debug.LogError("[Game] Solution " + s.name + ": link rejected - " + Build.StatusMessage);
                return false;
            }
            Mission.SolutionName = s.name;
            return true;
        }

        /// <summary>Tear the level down (tests): detach the line first so nothing references destroyed nodes.</summary>
        public void Shutdown()
        {
            if (Winch != null)
            {
                Winch.Detach();
            }
            if (World != null && World.Root != null)
            {
                Destroy(World.Root);
            }
            // the camera, its audio listener and the UI are separate scene roots: remove them too,
            // otherwise every boot of a test adds another audio listener to the scene
            if (Camera != null)
            {
                Destroy(Camera.gameObject);
                Camera = null;
            }
            if (Ui != null)
            {
                Destroy(Ui.gameObject);
                Ui = null;
            }
            IsReady = false;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                AutoPause();
            }
        }

        void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                AutoPause();
            }
        }

        private void AutoPause()
        {
            if (!AutoPauseOnFocusLoss || !IsReady || Paused || Mission == null || Mission.State != MissionState.Running)
            {
                return;
            }
            SetPaused(true);
        }

        void OnApplicationQuit()
        {
            if (Platform != null)
            {
                Platform.GameplayStop();
            }
        }
    }
}
