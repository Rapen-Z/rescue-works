using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace RescueWorks
{

    public static class UiFont
    {
        private static TMP_FontAsset _font;

        public static TMP_FontAsset Get()
        {
            if (_font != null)
            {
                return _font;
            }
            // the static SDF font shipped with TMP's essential resources (Liberation Sans, SIL OFL):
            // no runtime atlas generation, ASCII coverage is all the HUD needs
            _font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (_font != null)
            {
                return _font;
            }
            Font legacy = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (legacy == null)
            {
                legacy = Font.CreateDynamicFontFromOSFont("Helvetica Neue", 64);
            }
            _font = TMP_FontAsset.CreateFontAsset(legacy, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            return _font;
        }
    }

    /// <summary>
    /// Runtime-built uGUI front end. Text is always dynamic (TextMeshPro); sprites and the
    /// nine-slice panels come from the V0.1 art kit through the KitLibrary.
    /// </summary>
    public sealed class GameUI : MonoBehaviour
    {
        public static readonly Color Navy = Hex("#22394C");
        public static readonly Color NavyDark = Hex("#18293A");
        public static readonly Color Orange = Hex("#E78A36");
        public static readonly Color Amber = Hex("#FFC253");
        public static readonly Color Cream = Hex("#F3E5C8");
        public static readonly Color Teal = Hex("#3FBF9F");
        public static readonly Color Red = Hex("#E0584A");
        public static readonly Color Steel = Hex("#657783");

        private static Color Hex(string h)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(h, out c) ? c : Color.magenta;
        }

        private GameBootstrap _game;
        private Sprite _panel, _buttonPrimary, _buttonSecondary;
        private Sprite _iconAnchor, _iconWinch, _iconRetry, _iconPause, _iconPlay, _iconStar, _iconCheck, _iconWarning, _iconCamera, _iconPulley, _iconRamp;
        private Sprite _marker;

        private TextMeshProUGUI _title, _objective, _hint, _tensionText, _overload, _timeText;
        private TextMeshProUGUI _speedText, _lineText, _anchorText, _pulleyText, _rampText, _modeLabel, _statusText;
        private Image _tensionFill, _damageCarFill, _damageTruckFill, _modeButtonImage;
        private Image _winchInKey, _winchOutKey;
        private GameObject _buildBar, _resultPanel, _pausePanel;
        private readonly Image[] _toolButtons = new Image[5];
        private readonly Image[] _stars = new Image[3];
        private TextMeshProUGUI _resultTitle, _resultSub, _resultStats, _resultPrimaryLabel, _resultSecondaryLabel, _resultSecondary;
        private Image _resultPrimaryImage, _resultSecondaryImage;
        private readonly List<Image> _markers = new List<Image>();
        private readonly List<TextMeshProUGUI> _markerLabels = new List<TextMeshProUGUI>();
        private RectTransform _markerLayer;
        private Canvas _canvas;
        private float _cacheTime = -1f, _cacheSpeed = -1f, _cacheLine = -1f, _cacheTension = -1f;
        private int _cacheAnchors = -1, _cachePulleys = -1, _cacheRamps = -1;
        private string _cacheHint;
        private bool _cacheMode;
        private MissionState _lastState = MissionState.Running;
        private bool _lastPaused;
        private float _hintPulse;
        private GameObject _noticePanel;
        private TextMeshProUGUI _notice;
        private Image _noticeImage;
        private int _noticeId = -1;
        private float _noticeUntil;
        private const float NoticeSeconds = 7f;

        public bool OverUi
        {
            get
            {
                EventSystem es = EventSystem.current;
                if (es == null)
                {
                    return false;
                }
                if (Input.touchCount > 0)
                {
                    for (int i = 0; i < Input.touchCount; i++)
                    {
                        if (es.IsPointerOverGameObject(Input.GetTouch(i).fingerId))
                        {
                            return true;
                        }
                    }
                    return false;
                }
                return es.IsPointerOverGameObject();
            }
        }

        public static GameUI Create(GameBootstrap game)
        {
            if (EventSystem.current == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
            var canvasGo = new GameObject("GameUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            GameUI ui = canvasGo.AddComponent<GameUI>();
            ui._game = game;
            ui._canvas = canvas;
            ui.BuildAll();
            return ui;
        }

        // ------------------------------------------------------------------ construction helpers

        private static RectTransform Anchored(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform Stretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Image Panel(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color? tint = null)
        {
            RectTransform rt = Anchored(parent, name, anchor, pivot, pos, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = tint ?? Color.white;
            return img;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string text, int fontSize, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, TextAlignmentOptions align = TextAlignmentOptions.Left,
            FontStyles style = FontStyles.Normal)
        {
            RectTransform rt = Anchored(parent, name, anchor, pivot, pos, size);
            TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = UiFont.Get();
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        private Image IconButton(Transform parent, string name, Sprite sprite, Sprite bg, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Action onClick)
        {
            Image img = Panel(parent, name, bg, anchor, pivot, pos, size);
            Image icon = Panel(img.transform, "Icon", sprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.y * 0.56f, size.y * 0.56f));
            icon.type = Image.Type.Simple;
            Button button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            return img;
        }

        private static Sprite MakeMarker()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "MarkerRing" };
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    float dx = (i + 0.5f) / n * 2f - 1f, dy = (j + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Clamp01((0.16f - Mathf.Abs(r - 0.7f)) * n * 0.5f);
                    float core = Mathf.Clamp01((0.22f - r) * n * 0.5f) * 0.55f;
                    float a = Mathf.Max(ring, core);
                    px[j * n + i] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        // ------------------------------------------------------------------ build

        private void BuildAll()
        {
            KitLibrary kit = RwResources.Kit;
            _panel = kit.GetSprite("panel_nineslice");
            _buttonPrimary = kit.GetSprite("button_primary");
            _buttonSecondary = kit.GetSprite("button_secondary");
            _iconAnchor = kit.GetSprite("icon_anchor");
            _iconWinch = kit.GetSprite("icon_winch");
            // S2 pack (task T06): the pulley has its own icon and the wedge stands for the ramp; until then both
            // borrowed the winch icon and the anchor icon
            _iconPulley = kit.GetSprite("icon_pulley") != null ? kit.GetSprite("icon_pulley") : _iconWinch;
            _iconRamp = kit.GetSprite("icon_build") != null ? kit.GetSprite("icon_build") : _iconAnchor;
            _iconRetry = kit.GetSprite("icon_retry");
            _iconPause = kit.GetSprite("icon_pause");
            _iconPlay = kit.GetSprite("icon_play");
            _iconStar = kit.GetSprite("icon_star");
            _iconCheck = kit.GetSprite("icon_check");
            _iconWarning = kit.GetSprite("icon_warning");
            _iconCamera = kit.GetSprite("icon_camera");
            _marker = MakeMarker();

            RectTransform root = GetComponent<RectTransform>();
            bool touch = Input.touchSupported && !Input.mousePresent;

            // mission card (top-left)
            RectTransform mission = Panel(root, "MissionCard", _panel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -24f), new Vector2(470f, 168f), new Color(1f, 1f, 1f, 0.94f)).rectTransform;
            _title = Text(mission, "Title", "", 27, Cream, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(430f, 36f), TextAlignmentOptions.Left, FontStyles.Bold);
            _objective = Text(mission, "Objective", "", 18, new Color(1f, 1f, 1f, 0.86f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -50f), new Vector2(430f, 28f));
            _hint = Text(mission, "Hint", "", 18, Amber, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 12f), new Vector2(430f, 66f));

            // tension meter (top-centre)
            RectTransform tension = Panel(root, "Tension", _panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -20f), new Vector2(470f, 78f), new Color(1f, 1f, 1f, 0.94f)).rectTransform;
            Text(tension, "Label", "CABLE TENSION", 15, Cream, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -9f), new Vector2(240f, 22f), TextAlignmentOptions.Left, FontStyles.Bold);
            RectTransform barBg = Panel(tension, "BarBg", null, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 14f), new Vector2(330f, 20f), NavyDark).rectTransform;
            ((Image)barBg.GetComponent<Image>()).type = Image.Type.Simple;
            RectTransform fillRt = Anchored(barBg, "Fill", new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(0f, 20f));
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            // A plain rect: an Image without a sprite ignores fillAmount (it always draws its whole
            // rect), so the bar is sized through its rect by BarFill().
            _tensionFill = fillRt.gameObject.AddComponent<Image>();
            _tensionFill.type = Image.Type.Simple;
            _tensionFill.color = Orange;
            _tensionFill.raycastTarget = false;
            _tensionFill.rectTransform.anchorMax = Vector2.zero;
            _tensionText = Text(tension, "Value", "0.0 kN", 19, Cream, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 10f), new Vector2(110f, 26f), TextAlignmentOptions.Right);
            _overload = Text(tension, "Overload", "", 17, Red, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -9f), new Vector2(220f, 24f), TextAlignmentOptions.Right, FontStyles.Bold);

            // status (top-right)
            RectTransform status = Panel(root, "Status", _panel, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -24f), new Vector2(330f, 150f), new Color(1f, 1f, 1f, 0.94f)).rectTransform;
            _timeText = Text(status, "Time", "0:00", 26, Cream, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(170f, 34f), TextAlignmentOptions.Left, FontStyles.Bold);
            IconButton(status, "Pause", _iconPause, _buttonSecondary, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -10f), new Vector2(46f, 46f), () => _game.TogglePause());
            _damageCarFill = DamageRow(status, "Car", new Vector2(18f, -54f));
            _damageTruckFill = DamageRow(status, "Truck", new Vector2(18f, -92f));

            // gear (bottom-left)
            float leftLift = touch ? 250f : 0f;
            RectTransform gear = Panel(root, "Gear", _panel, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 24f + leftLift), new Vector2(300f, 172f), new Color(1f, 1f, 1f, 0.94f)).rectTransform;
            Image aIcon = Panel(gear, "AnchorIcon", _iconAnchor, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(44f, 44f));
            aIcon.type = Image.Type.Simple;
            _anchorText = Text(gear, "AnchorCount", "", 22, Cream, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, -18f), new Vector2(200f, 30f));
            Image pIcon = Panel(gear, "PulleyIcon", _iconPulley, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -62f), new Vector2(44f, 44f));
            pIcon.type = Image.Type.Simple;
            _pulleyText = Text(gear, "PulleyCount", "", 22, Cream, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, -68f), new Vector2(200f, 30f));
            Image rIcon = Panel(gear, "RampIcon", _iconRamp, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -112f), new Vector2(44f, 44f));
            rIcon.type = Image.Type.Simple;
            _rampText = Text(gear, "RampCount", "", 22, Cream, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, -118f), new Vector2(200f, 30f));

            // speed + winch keys (bottom-right)
            float rightLift = touch ? 250f : 0f;
            RectTransform speed = Panel(root, "Speed", _panel, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 24f + rightLift), new Vector2(330f, 122f), new Color(1f, 1f, 1f, 0.94f)).rectTransform;
            _speedText = Text(speed, "Kmh", "0 km/h", 27, Cream, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(200f, 34f), TextAlignmentOptions.Left, FontStyles.Bold);
            _lineText = Text(speed, "Line", "No line", 17, new Color(1f, 1f, 1f, 0.8f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -20f), new Vector2(140f, 24f), TextAlignmentOptions.Right);
            _winchInKey = KeyCap(speed, "E", "Winch in", new Vector2(18f, -56f), Orange);
            _winchOutKey = KeyCap(speed, "Q", "Pay out", new Vector2(166f, -56f), Steel);

            // mode + retry (bottom-centre)
            _modeButtonImage = Panel(root, "ModeButton", _buttonSecondary, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(236f, 58f));
            _modeLabel = Text(_modeButtonImage.transform, "Label", "BUILD  [B]", 21, Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 40f), TextAlignmentOptions.Center, FontStyles.Bold);
            Button modeBtn = _modeButtonImage.gameObject.AddComponent<Button>();
            modeBtn.targetGraphic = _modeButtonImage;
            modeBtn.onClick.AddListener(() => _game.ToggleBuildMode());
            IconButton(root, "Retry", _iconRetry, _buttonSecondary, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(154f, 24f), new Vector2(58f, 58f), () => _game.Retry());

            // retry notice (centre of the screen for a few seconds; lets clicks through)
            _noticeImage = Panel(root, "Notice", _panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 70f), new Vector2(680f, 66f), new Color(1f, 1f, 1f, 0.96f));
            _noticeImage.raycastTarget = false;
            _noticePanel = _noticeImage.gameObject;
            _notice = Text(_noticePanel.transform, "Text", "", 19, Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(644f, 50f), TextAlignmentOptions.Center, FontStyles.Bold);
            _noticePanel.SetActive(false);

            // build bar
            _buildBar = Anchored(root, "BuildBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 94f), new Vector2(1040f, 58f)).gameObject;
            _toolButtons[0] = ToolButton(_buildBar.transform, "1  LINE", _iconWinch, -370f, 0);
            _toolButtons[1] = ToolButton(_buildBar.transform, "2  ANCHOR", _iconAnchor, -222f, 1);
            _toolButtons[2] = ToolButton(_buildBar.transform, "3  PULLEY", _iconPulley, -74f, 2);
            // no icon of the kit stands for "remove", so the button is text only rather than borrow a wrong one
            _toolButtons[3] = ToolButton(_buildBar.transform, "4  REMOVE", null, 74f, 3);
            _toolButtons[4] = ToolButton(_buildBar.transform, "5  RAMP", _iconRamp, 222f, 4);
            Image undo = ToolButton(_buildBar.transform, "Z  UNDO", _iconRetry, 370f, -1);
            undo.GetComponent<Button>().onClick.AddListener(() => _game.Build.Undo());

            _statusText = Text(root, "Status", "", 20, Cream, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 160f), new Vector2(1100f, 30f), TextAlignmentOptions.Center, FontStyles.Bold);
            _statusText.fontStyle = FontStyles.Normal;

            _markerLayer = Stretch(root, "Markers");

            BuildResultPanel(root);
            BuildPausePanel(root);
            if (touch)
            {
                BuildTouchControls(root);
            }
        }

        private static Image DamageRow(Transform parent, string label, Vector2 pos)
        {
            Text(parent, label + "Label", label.ToUpper(), 14, Cream, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(80f, 20f), TextAlignmentOptions.Left, FontStyles.Bold);
            RectTransform bg = Panel(parent, label + "Bar", null, new Vector2(0f, 1f), new Vector2(0f, 1f), pos + new Vector2(90f, 0f), new Vector2(200f, 12f), NavyDark).rectTransform;
            ((Image)bg.GetComponent<Image>()).type = Image.Type.Simple;
            RectTransform fr = Anchored(bg, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            Image fill = fr.gameObject.AddComponent<Image>();
            fill.color = Teal;
            fill.raycastTarget = false;
            fill.rectTransform.anchorMax = Vector2.zero;
            return fill;
        }

        /// <summary>Bar fill width as a fraction of its track (0..1).</summary>
        private static void BarFill(Image fill, float ratio)
        {
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        }

        private Image KeyCap(Transform parent, string key, string label, Vector2 pos, Color color)
        {
            Image cap = Panel(parent, "Key_" + key, null, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(36f, 36f), color);
            cap.type = Image.Type.Simple;
            Text(cap.transform, "K", key, 19, Navy, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f), TextAlignmentOptions.Center, FontStyles.Bold);
            Text(parent, "KeyLabel_" + key, label, 15, Cream, new Vector2(0f, 1f), new Vector2(0f, 1f), pos + new Vector2(44f, -3f), new Vector2(100f, 30f));
            return cap;
        }

        private Image ToolButton(Transform parent, string label, Sprite icon, float x, int toolIndex)
        {
            Image img = Panel(parent, "Tool" + toolIndex, _buttonSecondary, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(142f, 54f));
            if (icon != null)
            {
                Image ic = Panel(img.transform, "Icon", icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(30f, 30f));
                ic.type = Image.Type.Simple;
                Text(img.transform, "Label", label, 16, Cream, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(96f, 36f), TextAlignmentOptions.Center, FontStyles.Bold);
            }
            else
            {
                Text(img.transform, "Label", label, 16, Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 36f), TextAlignmentOptions.Center, FontStyles.Bold);
            }
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            if (toolIndex >= 0)
            {
                int idx = toolIndex;
                b.onClick.AddListener(() => _game.Build.SelectTool((BuildTool)idx));
            }
            return img;
        }

        private void BuildResultPanel(RectTransform root)
        {
            _resultPanel = Panel(root, "ResultPanel", _panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 470f)).gameObject;
            _resultTitle = Text(_resultPanel.transform, "Title", "", 44, Cream, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(600f, 56f), TextAlignmentOptions.Center, FontStyles.Bold);
            _resultSub = Text(_resultPanel.transform, "Sub", "", 21, Cream, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(580f, 30f), TextAlignmentOptions.Center);
            for (int i = 0; i < 3; i++)
            {
                Image star = Panel(_resultPanel.transform, "Star" + i, _iconStar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((i - 1) * 86f, -164f), new Vector2(66f, 66f));
                star.type = Image.Type.Simple;
                _stars[i] = star;
            }
            _resultStats = Text(_resultPanel.transform, "Stats", "", 18, new Color(1f, 1f, 1f, 0.86f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -212f), new Vector2(560f, 96f), TextAlignmentOptions.Center);
            _resultPrimaryImage = Panel(_resultPanel.transform, "Primary", _buttonPrimary, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(270f, 60f));
            _resultPrimaryLabel = Text(_resultPrimaryImage.transform, "Label", "RETRY  [R]", 21, Navy, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250f, 40f), TextAlignmentOptions.Center, FontStyles.Bold);
            Button primary = _resultPrimaryImage.gameObject.AddComponent<Button>();
            primary.targetGraphic = _resultPrimaryImage;
            primary.onClick.AddListener(() => _game.Retry());
            _resultSecondary = Text(_resultPanel.transform, "Secondary", "", 18, Cream, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(560f, 28f), TextAlignmentOptions.Center);
            _resultPanel.SetActive(false);
        }

        private void BuildPausePanel(RectTransform root)
        {
            _pausePanel = Panel(root, "PausePanel", _panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 300f)).gameObject;
            Text(_pausePanel.transform, "Title", "PAUSED", 40, Cream, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(420f, 52f), TextAlignmentOptions.Center, FontStyles.Bold).raycastTarget = false;
            Image resume = Panel(_pausePanel.transform, "Resume", _buttonPrimary, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(260f, 58f));
            Text(resume.transform, "Label", "RESUME  [P]", 21, Navy, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 40f), TextAlignmentOptions.Center, FontStyles.Bold);
            Button rb = resume.gameObject.AddComponent<Button>();
            rb.targetGraphic = resume;
            rb.onClick.AddListener(() => _game.TogglePause());
            Image quit = Panel(_pausePanel.transform, "Retry", _buttonSecondary, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(260f, 54f));
            Text(quit.transform, "Label", "RESTART MISSION  [R]", 19, Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 40f), TextAlignmentOptions.Center, FontStyles.Bold);
            Button qb = quit.gameObject.AddComponent<Button>();
            qb.targetGraphic = quit;
            qb.onClick.AddListener(() => _game.Retry());
            _pausePanel.SetActive(false);
        }

        private void BuildTouchControls(RectTransform root)
        {
            InputRouter rig = _game.InputRig;
            RectTransform pad = Anchored(root, "TouchPad", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 250f), new Vector2(330f, 330f));
            // plain ASCII labels: the runtime font has no arrow glyphs
            HoldButton(pad, "Up", "FWD", new Vector2(123f, 246f), h => rig.SetVirtual(InputRouter.VButton.Up, h));
            HoldButton(pad, "Down", "REV", new Vector2(123f, 0f), h => rig.SetVirtual(InputRouter.VButton.Down, h));
            HoldButton(pad, "Left", "LEFT", new Vector2(0f, 123f), h => rig.SetVirtual(InputRouter.VButton.Left, h));
            HoldButton(pad, "Right", "RIGHT", new Vector2(246f, 123f), h => rig.SetVirtual(InputRouter.VButton.Right, h));
            RectTransform right = Anchored(root, "TouchWinch", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 250f), new Vector2(420f, 164f));
            HoldButton(right, "WinchIn", "WINCH IN", new Vector2(150f, 84f), h => rig.SetVirtual(InputRouter.VButton.WinchIn, h), 260f, 76f);
            HoldButton(right, "WinchOut", "PAY OUT", new Vector2(0f, 0f), h => rig.SetVirtual(InputRouter.VButton.WinchOut, h), 160f, 76f);
            HoldButton(right, "Brake", "BRAKE", new Vector2(250f, 0f), h => rig.SetVirtual(InputRouter.VButton.Brake, h), 160f, 76f);
        }

        private void HoldButton(Transform parent, string name, string label, Vector2 pos, Action<bool> onHold, float w = 80f, float h = 80f)
        {
            Image img = Panel(parent, name, _buttonSecondary, Vector2.zero, Vector2.zero, pos, new Vector2(w, h));
            Text(img.transform, "Label", label, 22, Cream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w - 8f, h), TextAlignmentOptions.Center, FontStyles.Bold);
            TouchHold hold = img.gameObject.AddComponent<TouchHold>();
            hold.Target = img;
            hold.OnHold = onHold;
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (_game == null || !_game.IsReady)
            {
                return;
            }
            GameBootstrap g = _game;
            bool buildMode = g.BuildMode;
            UpdateNotice(g);
            if (_buildBar.activeSelf != buildMode)
            {
                _buildBar.SetActive(buildMode);
            }
            for (int i = 0; i < _toolButtons.Length; i++)
            {
                bool selected = buildMode && (int)g.Build.Tool == i;
                Sprite want = selected ? _buttonPrimary : _buttonSecondary;
                if (_toolButtons[i].sprite != want)
                {
                    _toolButtons[i].sprite = want;
                    _toolButtons[i].SetAllDirty();
                }
            }
            bool modeChanged = _cacheMode != buildMode;
            if (modeChanged)
            {
                _cacheMode = buildMode;
                _modeLabel.text = buildMode ? "DRIVE  [B]" : "BUILD  [B]";
                _modeButtonImage.sprite = buildMode ? _buttonPrimary : _buttonSecondary;
                _modeButtonImage.SetAllDirty();
            }

            if (_cacheAnchors != g.Build.AnchorsLeft)
            {
                _cacheAnchors = g.Build.AnchorsLeft;
                _anchorText.text = "Anchors   " + _cacheAnchors + " / " + g.Level.budget.anchor;
            }
            if (_cachePulleys != g.Build.PulleysLeft)
            {
                _cachePulleys = g.Build.PulleysLeft;
                _pulleyText.text = "Pulleys    " + _cachePulleys + " / " + g.Level.budget.pulley;
            }
            if (_cacheRamps != g.Build.RampsLeft)
            {
                _cacheRamps = g.Build.RampsLeft;
                _rampText.text = "Ramps      " + _cacheRamps + " / " + g.Level.budget.ramp;
            }

            float t = g.Mission.Elapsed;
            if (Mathf.Abs(t - _cacheTime) >= 0.5f)
            {
                _cacheTime = t;
                int m = (int)(t / 60f), s = (int)(t % 60f);
                _timeText.text = m + ":" + s.ToString("00");
            }
            float speed = g.Truck != null ? g.Truck.Speed * 3.6f : 0f;
            if (Mathf.Abs(speed - _cacheSpeed) >= 0.6f)
            {
                _cacheSpeed = speed;
                _speedText.text = speed.ToString("0") + " km/h";
            }

            DamageMonitor car = g.Target != null ? g.Target.GetComponent<DamageMonitor>() : null;
            DamageMonitor truck = g.Truck != null ? g.Truck.GetComponent<DamageMonitor>() : null;
            float cd = car != null ? car.Damage : 0f, td = truck != null ? truck.Damage : 0f;
            _damageCarFill.color = Color.Lerp(Color.Lerp(Teal, Amber, Mathf.Clamp01(cd * 2f)), Red, Mathf.Clamp01(cd * 2f - 1f));
            _damageTruckFill.color = Color.Lerp(Teal, Red, td);
            BarFill(_damageCarFill, cd);
            BarFill(_damageTruckFill, td);

            WinchSystem w = g.Winch;
            float tension = w != null ? w.Tension : 0f;
            float ratio = w != null ? Mathf.Clamp01(tension / w.MaxTension) : 0f;
            if (Mathf.Abs(ratio - _cacheTension) >= 0.004f)
            {
                _cacheTension = ratio;
                BarFill(_tensionFill, ratio);
                _tensionFill.color = Color.Lerp(Orange, Red, Mathf.Clamp01((ratio - 0.7f) / 0.3f));
                _tensionText.text = (tension / 1000f).ToString("0.0") + " kN";
            }
            bool overload = w != null && w.IsOverloaded;
            _overload.text = overload ? "OVERLOAD " + w.ReleaseCountdown.ToString("0.0") + " s" : "";
            _winchInKey.color = w != null && w.ReelIn ? Amber : Orange;
            _winchOutKey.color = w != null && w.ReelOut ? Amber : Steel;
            float line = w != null && w.HasRope ? w.Link.PathLength : -1f;
            if (Mathf.Abs(line - _cacheLine) >= 0.1f)
            {
                _cacheLine = line;
                _lineText.text = line < 0f ? "No line" : "Line " + line.ToString("0.0") + " m   drum " + (w.MaxRopeLength - w.SpoolLength).ToString("0.0") + " m used";
            }

            _statusText.text = g.Build.StatusMessage ?? "";
            _title.text = g.Level.title;
            _objective.text = "Get the stranded car back into the safe zone";
            string hint = CurrentHint();
            if (hint != _cacheHint)
            {
                _cacheHint = hint;
                _hint.text = hint;
            }
            _hintPulse += Time.unscaledDeltaTime;
            _hint.color = overload ? Red : Amber;
            _hint.fontSize = 18f + Mathf.Sin(_hintPulse * 2.2f) * 0.6f;

            MissionState state = g.Mission.State;
            bool paused = g.Paused;
            if (state != _lastState || paused != _lastPaused)
            {
                _lastState = state;
                _lastPaused = paused;
                RefreshPanels(state, paused);
            }
            if (state == MissionState.Running)
            {
                UpdateMarkers(buildMode);
            }
            else if (_markerLayer.gameObject.activeSelf)
            {
                _markerLayer.gameObject.SetActive(false);
            }
        }

        /// <summary>Shows the notice a retry left, once per retry, for a few seconds of unscaled time.</summary>
        private void UpdateNotice(GameBootstrap g)
        {
            if (g.NoticeCount != _noticeId)
            {
                _noticeId = g.NoticeCount;
                _notice.text = g.Notice;
                _noticePanel.SetActive(true);
                _noticeUntil = Time.unscaledTime + NoticeSeconds;
            }
            if (!_noticePanel.activeSelf)
            {
                return;
            }
            float left = _noticeUntil - Time.unscaledTime;
            if (left <= 0f)
            {
                _noticePanel.SetActive(false);
                return;
            }
            float alpha = Mathf.Clamp01(left);
            Color c = _notice.color;
            c.a = alpha;
            _notice.color = c;
            Color p = _noticeImage.color;
            p.a = 0.96f * alpha;
            _noticeImage.color = p;
        }

        private string CurrentHint()
        {
            GameBootstrap g = _game;
            if (g.Paused || g.Mission.State != MissionState.Running)
            {
                return "";
            }
            if (g.TruckOverturned)
            {
                return "Truck overturned - press R or the retry button to start again.";
            }
            if (g.BuildMode)
            {
                if (g.Build.HasPendingPath)
                {
                    return "Click a pulley or a tow hook to extend the line - a tow hook finishes it.  Esc steps back.";
                }
                return "Click the winch on the back of the truck, then the car's tow hook.  Keys 2/3/5: anchor, pulley, ramp (right-click turns it).  Drag RMB to orbit.";
            }
            WinchSystem w = g.Winch;
            if (w == null || !w.HasRope)
            {
                float d = Vector3.Distance(g.Truck.transform.position, g.Target.transform.position);
                if (d > g.Level.ropeMaxLength * 0.8f)
                {
                    return "Drive closer to the stranded car.  W/S throttle, A/D steer, Space brake.";
                }
                return "Press B to open Build mode and connect the winch line to the car.";
            }
            // Checked first: the winch holds its rope once the car is in the zone, so with E still held
            // neither "take up the slack" nor "change the pull direction" is what the player has to do now.
            if (g.Mission.TargetInZone)
            {
                return "The car is in the safe zone, its parking brake is on - release E.";
            }
            if (w.IsOverloaded)
            {
                return "Overload! Release E within " + w.ReleaseCountdown.ToString("0.0") + " s or the winch lets go. Q pays out.";
            }
            if (w.Link.Slack > 0.25f)
            {
                return "Hold E to take up the slack and winch.  Q pays out.";
            }
            return "Winch in slowly (hold E). Watch the cable tension and the car.";
        }

        private static readonly Color[] NodeColors =
        {
            Hex("#E78A36"), // winch
            Hex("#3D9BC2"), // hook
            Hex("#FFC253"), // anchor
            Hex("#FFC253"), // sheave
            Hex("#FFC253")  // pulley mount
        };

        private void UpdateMarkers(bool buildMode)
        {
            if (!_markerLayer.gameObject.activeSelf)
            {
                _markerLayer.gameObject.SetActive(true);
            }
            IReadOnlyList<CableNode> nodes = _game.Build.Nodes;
            Camera cam = _game.Camera;
            int used = 0;
            CableNode hover = _game.Build.Hovered;
            // marker positions are in canvas units: convert the pixel-space projection with the scaler's factor
            float scaleFactor = _canvas != null && _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            float scale = Screen.height / 1080f;
            for (int i = 0; i < nodes.Count; i++)
            {
                CableNode n = nodes[i];
                if (n == null || n.kind == CableNodeKind.PulleyAttach)
                {
                    continue;
                }
                Vector3 sp = cam.WorldToScreenPoint(n.WorldPosition);
                if (sp.z <= 0f)
                {
                    continue;
                }
                sp /= scaleFactor;
                if (used == _markers.Count)
                {
                    Image m = Panel(_markerLayer, "Marker" + used, _marker, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
                    m.type = Image.Type.Simple;
                    m.raycastTarget = false;
                    _markers.Add(m);
                    TextMeshProUGUI l = Text(_markerLayer, "MarkerLabel" + used, "", 15, Cream, Vector2.zero, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(260f, 24f), TextAlignmentOptions.Center);
                    _markerLabels.Add(l);
                }
                Image img = _markers[used];
                TextMeshProUGUI label = _markerLabels[used];
                used++;
                bool emph = buildMode && (n == hover || (_game.Build.Path.Count > 0 && _game.Build.Path[0] == n));
                float size = (emph ? 66f : 46f) * Mathf.Clamp(scale, 0.7f, 1.6f);
                RectTransform rt = img.rectTransform;
                rt.anchoredPosition = new Vector2(sp.x, sp.y);
                rt.sizeDelta = new Vector2(size, size);
                bool onPath = _game.Build.Path.Count > 0 && _game.Build.Path.Contains(n);
                img.color = NodeColors[(int)n.kind];
                img.gameObject.SetActive(true);
                bool showLabel = emph || (buildMode && onPath) || !buildMode;
                label.gameObject.SetActive(showLabel);
                if (showLabel)
                {
                    RectTransform lr = label.rectTransform;
                    lr.anchoredPosition = new Vector2(sp.x, sp.y + size * 0.5f + 4f);
                    label.text = n.displayName;
                    label.color = onPath ? Amber : Cream;
                }
            }
            for (int i = used; i < _markers.Count; i++)
            {
                _markers[i].gameObject.SetActive(false);
                _markerLabels[i].gameObject.SetActive(false);
            }
        }

        private void RefreshPanels(MissionState state, bool paused)
        {
            GameBootstrap g = _game;
            if (state == MissionState.Running && !paused)
            {
                _resultPanel.SetActive(false);
                _pausePanel.SetActive(false);
                return;
            }
            if (state == MissionState.Running && paused)
            {
                _pausePanel.SetActive(true);
                _resultPanel.SetActive(false);
                return;
            }
            MissionResult r = g.Mission.Result;
            bool won = state == MissionState.Won;
            _pausePanel.SetActive(false);
            _resultPanel.SetActive(true);
            _resultTitle.text = won ? "RESCUE COMPLETE" : "MISSION FAILED";
            _resultTitle.color = won ? Teal : Red;
            _resultSub.text = won
                ? (g.Mission.Stars >= 3 ? "Flawless recovery" : g.Mission.Stars == 2 ? "Solid work" : "Job done - leaner ways exist")
                : (g.Mission.FailReasonKind == FailReason.TruckFell
                    ? "The recovery truck went over the edge."
                    : "The stranded car went over the edge.");
            for (int i = 0; i < 3; i++)
            {
                _stars[i].color = won && i < g.Mission.Stars ? Amber : new Color(1f, 1f, 1f, 0.18f);
            }
            if (r != null)
            {
                string goals = "\nStars: complete the rescue  -  use at most " + g.Level.stars.leanGearMaxTools
                               + " tools  -  almost no damage";
                _resultStats.text = "Time  " + FormatTime(r.elapsedSec) + "      Tools used  " + r.toolsUsed
                                    + "\nDamage  car " + (r.targetDamage * 100f).ToString("0") + "%   truck " + (r.truckDamage * 100f).ToString("0")
                                    + "%      Peak tension  " + (r.peakTensionN / 1000f).ToString("0.0") + " kN" + goals;
            }
            _resultPrimaryLabel.text = won ? "IMPROVE  [R]" : "RETRY  [R]";
            _resultSecondary.text = won ? "Retry resets the vehicles and keeps your anchors; the line stays when it still reaches."
                                        : "Retry is instant. Placed anchors are kept; the line stays connected when it still reaches.";
        }

        private static string FormatTime(float t)
        {
            int m = (int)(t / 60f), s = (int)(t % 60f);
            return m + ":" + s.ToString("00");
        }
    }
}
