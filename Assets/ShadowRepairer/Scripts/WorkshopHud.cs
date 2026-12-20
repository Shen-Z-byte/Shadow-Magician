using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowRepairer
{
    [DisallowMultipleComponent]
    public sealed partial class WorkshopHud : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(10, 21, 37, 247);
        private static readonly Color Navy = new Color32(17, 34, 53, 247);
        private static readonly Color Tile = new Color32(23, 43, 64, 255);
        private static readonly Color SelectedTile = new Color32(44, 53, 61, 255);
        private static readonly Color Stroke = new Color32(63, 82, 103, 255);
        private static readonly Color BrassStroke = new Color32(123, 99, 68, 255);
        private static readonly Color Brass = new Color32(234, 191, 126, 255);
        private static readonly Color Cream = new Color32(254, 247, 231, 255);
        private static readonly Color Muted = new Color32(184, 199, 216, 255);
        private static readonly Color[] PieceColors =
        {
            new Color32(230, 189, 124, 255),
            new Color32(107, 186, 202, 255),
            new Color32(232, 143, 115, 255),
            new Color32(181, 154, 250, 255)
        };

        private readonly HudButton[] pieces = new HudButton[PieceColors.Length];
        private readonly HudButton[] tools = new HudButton[4];
        private readonly RawImage[] previews = new RawImage[3];
        private readonly RectTransform[] previewFrames = new RectTransform[3];
        private readonly Text[] previewLabels = new Text[3];
        private readonly Text[] metrics = new Text[3];

        private ShadowMaskSampler sampler;
        private Action<int> selectAction;
        private Action<int> rotateAction;
        private Action restartAction;
        private Action continueAction;
        private RectTransform root;
        private RectTransform brand;
        private RectTransform brandKey;
        private RectTransform brandSwallow;
        private RectTransform finishKey;
        private RectTransform finishSwallow;
        private RectTransform headerRule;
        private RectTransform scorePanel;
        private RectTransform toolbar;
        private RectTransform debugPanel;
        private RectTransform finishPanel;
        private RectTransform errorPanel;
        private RectTransform progress;
        private Image curtain;
        private Text gameTitle;
        private Text levelTitle;
        private Text finishTitle;
        private Text finishDetail;
        private Text hint;
        private Text scoreLabel;
        private Text scoreTitle;
        private Text errorLabel;
        private Text debugIou;
        private HudButton advance;
        private Font uiFont;
        private Texture2D panelTexture;
        private Sprite panelSprite;
        private bool ownsFont;
        private bool useChinese;
        private bool hasScore;
        private bool adjusting;
        private bool unlocking;
        private bool complete;
        private bool swallow, sailing, beacon, reefHint;
        private RotatablePiece[] activePieces;
        private RectTransform brandBeacon, finishBeacon, depthTrack, cursor;
        private Text angle;
        private float pieceStride;
        private RectTransform brandSail, finishSail, rail, lampDot;
        private string moonPrompt;
        private bool debug;
        private string errorMessage;
        private int pieceCount = 3;
        private int selected;
        private MaskScore score;
        private float layoutWidth;

        public void Initialize(ShadowMaskSampler sampler, Action<int> select, Action<int> rotate, Action restart, Action onContinue, Action<Vector2Int> move)
        {
            this.sampler = sampler;
            selectAction = select;
            rotateAction = rotate;
            restartAction = restart;
            continueAction = onContinue;
            moveView = move;
            EnsureCanvas();
            RefreshState();
            RefreshPreviews();
        }

        public void SetLevel(int levelIndex, RotatablePiece[] pieces)
        {
            swallow = levelIndex == 1;
            sailing = levelIndex == 2;
            beacon = levelIndex == 3;
            whale = levelIndex == 4;
            activePieces = pieces;
            reefHint = false;
            pieceCount = pieces.Length;
            selected = 0;
            hasScore = adjusting = unlocking = complete = debug = false;
            progress.anchorMax = Vector2.up;
            levelTitle.text = whale ? Copy("05 / 05   ·   鲸跃星海","05 / 05   ·   Star Whale") : beacon ? Copy("04 / 05   ·   归港灯塔", "04 / 05   ·   Beacon") : sailing ? Copy("03 / 05   ·   月下归帆", "03 / 05   ·   Moonlit Sail") : swallow ? Copy("02 / 05   ·   飞燕", "02 / 05   ·   Swallow") :
                Copy("01 / 05   ·   熄灯工坊", "01 / 05   ·   Workshop");
            finishTitle.text = whale ? Copy("星海重明","STARLIT SEA") : beacon ? Copy("灯塔重燃", "BEACON RELIT") : sailing ? Copy("月光引航", "HOMEWARD") : swallow ? Copy("飞燕归来", "SWALLOW RESTORED") : Copy("钥匙归位", "KEY RESTORED");
            finishDetail.text = whale ? Copy("五幅剪影已全部修复","All five shadows restored.") :
                beacon ? Copy("港外还有一道影子","A shadow beyond the harbor.") :
                sailing ? Copy("港口的灯塔还没亮", "The beacon has gone dark.") :
                swallow ? Copy("跟随飞燕，去往月港", "Follow the swallow home.") :
                Copy("工坊已重新点亮", "The workshop is alight.");
            advance.Caption.text = whale ? Copy("从头再玩", "Play again") :
                beacon ? Copy("循星出海","Follow stars") : sailing ? Copy("前往灯塔", "To beacon") :
                swallow ? Copy("月下归帆", "Set sail") : Copy("前往飞燕", "Next level");
            string[] names = whale
                ? new[] {Copy("鲸身","Whale"),Copy("尾鳍","Tail"),Copy("潮浪","Tide"),Copy("引航灯","Lamp")}
                : beacon
                ? new[] { Copy("灯室","Lantern"), Copy("塔身","Tower"), Copy("礁岸","Reef"), Copy("双光翼","Beams") }
                : sailing
                ? new[] { Copy("月轮", "Moon"), Copy("主帆", "Mainsail"), Copy("船身", "Hull"), Copy("前帆", "Jib") }
                : swallow
                ? new[] { Copy("左翼", "Left wing"), Copy("燕尾", "Tail"), Copy("燕身", "Body"), Copy("右翼", "Right wing") }
                : new[] { Copy("钥匙头", "Key bow"), Copy("钥匙杆", "Shaft"), Copy("钥匙齿", "Teeth") };
            for (int index = 0; index < this.pieces.Length; index++)
            {
                HudButton button = this.pieces[index];
                button.Rect.gameObject.SetActive(index < pieceCount);
                if (index < pieceCount)
                    button.Caption.text = names[index];
            }
            UpdateLayout(layoutWidth);
            RefreshState();
            RefreshPreviews();
        }

        // Last sibling above every control, including the debug preview.
        public void SetFade(float opacity)
        {
            curtain.enabled = opacity > 0f;
            curtain.color = new Color(Ink.r, Ink.g, Ink.b, Mathf.Clamp01(opacity));
        }

        public void SetSelection(int index)
        {
            selected = Mathf.Clamp(index, 0, pieceCount - 1);
            if (root)
                RefreshState();
        }

        public void BeginTransition()
        {
            finishPanel.gameObject.SetActive(false);
            debug = false;
            debugPanel.gameObject.SetActive(false);
            curtain.enabled = true;
            hint.text = beacon ? Copy("灯影之下，鲸尾掠过","A fluke stirs under the beacon") : sailing ? Copy("循着微光，驶向港口", "Follow the flicker into port") : swallow ? Copy("跟随飞燕，去往月港", "Follow the swallow to the harbor") : "";
        }

        public void ReefHint(bool show) => reefHint = show;

        public void ShowPosition()
        {
            var piece = activePieces[selected];
            if (piece.Slides)
                cursor.anchoredPosition = new Vector2(46 + 148 * piece.DisplayStep / piece.LastStep, 15);
            else
                angle.text = Mathf.RoundToInt((piece.DisplayStep-5)*5).ToString("+0;-0;0") + "°";
        }

        public void ShowLamp(float pin)
        {
            lampDot.anchoredPosition = new Vector2(pin * rail.sizeDelta.x * .42f, 0);
        }

        public void MoonHint(bool stuck)
        {
            moonPrompt = stuck ? Copy("船和帆都偏向一边？试试转动月轮", "Try moving the lamp with the moon wheel.")
                : Copy("灯动时，近处的帆影移得更远", "The nearer sail casts a faster-moving shadow.");
            hint.text = moonPrompt;
        }

        public void SetThreshold(float threshold)
        {
            string goal = Mathf.RoundToInt(threshold * 100) + "%";
            scoreTitle.text = Copy("目标 " + goal, "GOAL " + goal);
        }

        public void SetAdjusting()
        {
            hasScore = false;
            adjusting = true;
            if (root)
                RefreshState();
        }

        public void SetScore(MaskScore score)
        {
            this.score = score;
            hasScore = true;
            adjusting = false;
            if (root)
                RefreshState();
        }

        public void BeginUnlock()
        {
            unlocking = true;
            debug = false;
            RefreshState();
        }

        public void SetComplete(bool complete)
        {
            unlocking = false;
            if (!complete) moonPrompt = null;
            this.complete = complete;
            if (root)
                RefreshState();
        }

        public void ToggleDebug()
        {
            if (unlocking)
                return;
            debug = !debug;
            if (root)
            {
                RefreshState();
                RefreshPreviews();
            }
        }

        public void ShowError(string message)
        {
            errorMessage = message;
            if (root)
                RefreshState();
        }

        private void EnsureCanvas()
        {
            if (root)
                return;

            uiFont = GetFont();
            CreatePanelSprite();
            root = Rect("Workshop HUD", transform);
            Canvas canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 960);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            root.gameObject.AddComponent<GraphicRaycaster>();

            BuildHeader();
            BuildToolbar();
            BuildObservation();
            BuildDebug();
            BuildCompletion();
            errorPanel = Panel("Error", root, Ink, BrassStroke);
            errorLabel = Label("Message", errorPanel, "", 19, Cream, TextAnchor.MiddleCenter, 13);
            Inset(errorLabel.rectTransform, 12, 3, 12, 3);
            curtain = Block("Level transition", root, Ink);
            Inset(curtain.rectTransform, 0, 0, 0, 0);
            curtain.raycastTarget = true;
            SetFade(0);
            UpdateLayout(960f * Screen.width / Mathf.Max(1, Screen.height));
        }

        private void BuildHeader()
        {
            headerRule = Block("Header rule", root, new Color32(114, 138, 161, 125)).rectTransform;
            brand = Panel("Title", root, Ink, Stroke);
            brandKey = BuildEmblem(brand, false);
            brandSwallow = BuildEmblem(brand, true);
            brandSail = BuildEmblem(brand, false, true);
            brandBeacon = BuildEmblem(brand, false, false, true);
            gameTitle = Label("Game title", brand, Copy("影子修复师", "Shadow Repairer"), 30, Cream, TextAnchor.MiddleLeft, 14, true);
            levelTitle = Label("Level title", brand, "", 16, Brass, TextAnchor.MiddleLeft, 11);

            hint = Label("Instruction", root, "", 22, Cream, TextAnchor.MiddleCenter, 13);
            Shadow shadow = hint.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(2, 9, 19, 215);
            shadow.effectDistance = new Vector2(1, -2);

            scorePanel = Panel("Overlap score", root, Ink, Stroke);
            scoreTitle = Label("Score title", scorePanel, "", 18, Muted, TextAnchor.MiddleLeft, 10);
            Inset(scoreTitle.rectTransform, 15, 27, 57, 7);
            scoreLabel = Label("Score value", scorePanel, "—", 29, Cream, TextAnchor.MiddleRight, 14, true);
            Inset(scoreLabel.rectTransform, 66, 22, 15, 8);
            RectTransform track = Block("Track", scorePanel, Stroke).rectTransform;
            StretchAt(track, 0, 0, 15, 12, 15, 5);
            progress = Block("Fill", track, Brass).rectTransform;
            progress.anchorMin = Vector2.zero;
            progress.anchorMax = Vector2.up;
            progress.offsetMin = Vector2.zero;
            progress.offsetMax = Vector2.zero;
        }

        private void BuildToolbar()
        {
            toolbar = Panel("Workshop controls", root, Ink, Stroke);
            for (int index = 0; index < pieces.Length; index++)
            {
                int pieceIndex = index;
                pieces[index] = MakeButton(toolbar, (index + 1).ToString(CultureInfo.InvariantCulture), "Piece " + (index + 1),
                    () => selectAction?.Invoke(pieceIndex), PieceColors[index], true);
            }
            rail = Panel("Lamp rail", toolbar, Ink, BrassStroke);
            StretchAt(Block("Track",rail,BrassStroke).rectTransform,.5f,.5f,7,-1,7,2);
            Place(Block("Centre",rail,Muted).rectTransform,Vector2.one*.5f,-1,-5,2,10);
            lampDot = Block("Light position",rail,Brass).rectTransform;
            Place(lampDot,Vector2.one*.5f,0,0,11,11);
            lampDot.pivot = Vector2.one*.5f;
            lampDot.localRotation = Quaternion.Euler(0,0,45);
            depthTrack = Panel("Depth", toolbar, Ink, BrassStroke);
            Place(Label("Near",depthTrack,Copy("灯","Lamp"),15,Brass,TextAnchor.MiddleCenter,10,true).rectTransform,
                Vector2.zero,3,1,38,28);
            Place(Label("Far",depthTrack,Copy("幕","Wall"),15,Muted,TextAnchor.MiddleCenter,10,true).rectTransform,
                Vector2.zero,199,1,38,28);
            Place(Block("Track",depthTrack,BrassStroke).rectTransform,Vector2.zero,46,14,148,2);
            for(int i=0; i<9; i++)
                Place(Block("Stop",depthTrack,Muted).rectTransform,Vector2.zero,45+18.5f*i,10,2,10);
            cursor = Block("Carriage",depthTrack,Brass).rectTransform;
            Place(cursor,Vector2.zero,0,0,11,11);
            cursor.pivot = Vector2.one*.5f;
            cursor.localRotation = Quaternion.Euler(0,0,45);
            angle = Label("Angle",toolbar,"",21,Brass,TextAnchor.MiddleCenter,14,true);
            tools[0] = MakeButton(toolbar, "Q", "-15°", () => rotateAction?.Invoke(activePieces[selected].Slides ? 1 : -1), Muted);
            tools[1] = MakeButton(toolbar, "E", "+15°", () => rotateAction?.Invoke(activePieces[selected].Slides ? -1 : 1), Muted);
            tools[2] = MakeButton(toolbar, "R", Copy("重试", "Reset"), () => restartAction?.Invoke(), Muted);
            tools[3] = MakeButton(toolbar, "F1", Copy("调试", "Debug"), ToggleDebug, Muted);
        }

        private void BuildDebug()
        {
            debugPanel = Panel("Mask inspection", root, Ink, BrassStroke);
            debugTitle = Label("Debug title", debugPanel, Copy("剪影检测", "MASK INSPECTION"), 22, Cream, TextAnchor.MiddleLeft, 15, true);
            StretchAt(debugTitle.rectTransform, 1, 1, 15, -43, 140, 32);
            debugIou = Label("IoU", debugPanel, "IoU —", 18, Brass, TextAnchor.MiddleRight, 13, true);
            StretchAt(debugIou.rectTransform, 1, 1, 150, -42, 15, 31);

            string[] names = { Copy("当前", "Current"), Copy("目标", "Target"), Copy("差异", "Difference") };
            string[] counts = { Copy("交集", "Overlap"), Copy("多余", "Extra"), Copy("缺失", "Missing") };
            Color[] colors =
            {
                new Color32(244, 243, 230, 255),
                new Color32(255, 146, 61, 255),
                new Color32(90, 176, 246, 255)
            };
            for (int index = 0; index < previews.Length; index++)
            {
                previewLabels[index] = Label(names[index], debugPanel, names[index], 17, Muted, TextAnchor.MiddleCenter, 11);
                previewFrames[index] = Panel(names[index] + " frame", debugPanel, Color.black, Stroke);
                RawImage image = Rect(names[index] + " texture", previewFrames[index]).gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                Inset(image.rectTransform, 2, 2, 2, 2);
                previews[index] = image;
                metrics[index] = Label(counts[index], debugPanel, counts[index], 17, colors[index], TextAnchor.MiddleCenter, 10);
            }
        }

        private void BuildCompletion()
        {
            finishPanel = Panel("Workshop restored", root, Navy, BrassStroke);
            finishKey = BuildEmblem(finishPanel, false);
            finishSwallow = BuildEmblem(finishPanel, true);
            finishSail = BuildEmblem(finishPanel, false, true);
            finishBeacon = BuildEmblem(finishPanel, false, false, true);
            finishTitle = Label("Restored title", finishPanel, "", 27, Cream, TextAnchor.MiddleLeft, 14, true);
            finishDetail = Label("Restored detail", finishPanel, "", 17, Muted, TextAnchor.MiddleLeft, 11);
            advance = MakeButton(finishPanel, "Enter", "Continue", () => continueAction?.Invoke(), Brass);
            SetButtonAccent(advance, true);
        }

        private HudButton MakeButton(RectTransform parent, string key, string caption, Action click, Color accent, bool isPiece = false)
        {
            var result = new HudButton();
            result.Rect = Panel(caption, parent, Tile, Stroke, out result.Border, out result.Face);
            result.Border.raycastTarget = true;
            result.Button = result.Rect.gameObject.AddComponent<Button>();
            result.Button.targetGraphic = result.Face;
            ColorBlock colors = result.Button.colors;
            colors.highlightedColor = new Color32(216, 226, 241, 255);
            colors.pressedColor = new Color32(177, 188, 207, 255);
            colors.disabledColor = new Color32(153, 160, 174, 211);
            colors.fadeDuration = .11f;
            result.Button.colors = colors;
            Navigation navigation = result.Button.navigation;
            navigation.mode = Navigation.Mode.None;
            result.Button.navigation = navigation;
            result.Button.onClick.AddListener(() => click());

            result.KeyCap = Block("Keycap", result.Rect, Navy, true).rectTransform;
            Text keyText = Label("Shortcut", result.KeyCap, key, 15, accent, TextAnchor.MiddleCenter, 11, true);
            result.Shortcut = keyText;
            Inset(keyText.rectTransform, 1, 0, 1, 0);
            result.Caption = Label("Action", result.Rect, caption, isPiece ? 19 : 17, Cream, TextAnchor.MiddleLeft, 11, isPiece);
            result.Accent = Block("Selected rule", result.Rect, accent);
            StretchAt(result.Accent.rectTransform, 0, 0, 8, 1, 8, 2);
            result.Accent.gameObject.SetActive(false);
            return result;
        }

        private static void SizeButton(HudButton button, float x, float y, float width, float height, bool enter = false)
        {
            bool compact = width < 93;
            float capWidth = enter ? 52 : compact ? 21 : 26;
            Place(button.Rect, Vector2.zero, x, y, width, height);
            Place(button.KeyCap, new Vector2(0, .5f), compact ? 4 : 9, -12, capWidth, 24);
            Inset(button.Caption.rectTransform, capWidth + (compact ? 8 : 16), 1, compact ? 3 : 5, 2);
        }

        private void LateUpdate()
        {
            if (!root)
                return;

            float width = root.rect.width;
            if (width > 0 && Mathf.Abs(width - layoutWidth) > .5f)
                UpdateLayout(width);
            if (debug)
                RefreshPreviews();
        }

        private void UpdateLayout(float width)
        {
            layoutWidth = width;
            float margin = Mathf.Clamp(width * .027f, 14, 42);
            bool splitRows = width < 1000;
            bool narrowHeader = width < 1070;
            float titleWidth = Mathf.Clamp(width * .32f, 164, 273);
            float scoreWidth = Mathf.Clamp(width * .26f, 126, 249);
            Place(brand, Vector2.up, margin, -99, titleWidth, 73);
            bool showBadge = titleWidth >= 222;
            brandKey.gameObject.SetActive(showBadge && !swallow && !sailing && !beacon && !whale);
            LayoutObservation(width,showBadge);
            brandBeacon.gameObject.SetActive(showBadge && beacon);
            brandSail.gameObject.SetActive(showBadge && sailing);
            brandSwallow.gameObject.SetActive(showBadge && swallow);
            float titleLeft = showBadge ? 66 : 12;
            Inset(gameTitle.rectTransform, titleLeft, 28, 12, 8);
            Inset(levelTitle.rectTransform, titleLeft + 2, 6, 12, 44);
            Place(scorePanel, Vector2.one, -margin - scoreWidth, -99, scoreWidth, 73);
            headerRule.gameObject.SetActive(!whale);
            StretchAt(headerRule, 1, 1, margin, narrowHeader ? -138 : -111, margin, 1);
            float hintLeft = narrowHeader ? margin : margin + titleWidth + 14;
            float hintRight = narrowHeader ? margin : margin + scoreWidth + 14;
            StretchAt(hint.rectTransform, 1, 1, hintLeft, narrowHeader ? -135 : -84, hintRight, 33);

            float toolbarWidth = Mathf.Min(1220, width - margin * 2);
            float toolbarHeight = splitRows ? 126 : 82;
            Place(toolbar, new Vector2(.5f, 0), -toolbarWidth / 2, 24, toolbarWidth, toolbarHeight);
            float padding = width < 520 ? 8 : 13;
            float gap = width < 520 ? 5 : 8;
            float innerWidth = toolbarWidth - padding * 2;
            float toolWidth = splitRows ? (innerWidth - gap * 3) / 4 : beacon || whale ? 120 : 94;
            float piecesWidth = splitRows ? innerWidth : innerWidth - (toolWidth + gap) * 4;
            float pieceWidth = (piecesWidth - gap * (pieceCount - 1)) / pieceCount;
            float pin = rail.sizeDelta.x > 0 ? lampDot.anchoredPosition.x / (rail.sizeDelta.x * .42f) : 0;
            Place(rail, Vector2.zero, padding, toolbarHeight + 4, pieceWidth, 23);
            ShowLamp(pin);
            pieceStride = pieceWidth + gap;
            Place(depthTrack,Vector2.zero,padding,toolbarHeight+4,240,30);
            Place(angle.rectTransform,Vector2.zero,padding+3*pieceStride,toolbarHeight+4,pieceWidth,30);
            PlaceTrack();
            for (int index = 0; index < pieceCount; index++)
            {
                float x = padding + index * (pieceWidth + gap);
                SizeButton(pieces[index], x, splitRows ? 67 : 12, pieceWidth, splitRows ? 49 : 58);
            }
            for (int index = 0; index < tools.Length; index++)
            {
                float x = padding + (splitRows ? 0 : piecesWidth + gap) + index * (toolWidth + gap);
                SizeButton(tools[index], x, splitRows ? 10 : 12, toolWidth, splitRows ? 47 : 58);
            }

            float panelWidth = Mathf.Min(517, width - margin * 2);
            float frameSize = (panelWidth - 42) / 3;
            float debugY = narrowHeader ? -151 : -124;
            Place(debugPanel, Vector2.one, -margin - panelWidth, debugY - frameSize - 118,
                panelWidth, frameSize + 118);
            for (int index = 0; index < previews.Length; index++)
            {
                float x = 13 + index * (frameSize + 8);
                Place(previewLabels[index].rectTransform, Vector2.zero, x, frameSize + 45, frameSize, 24);
                Place(previewFrames[index], Vector2.zero, x, 42, frameSize, frameSize);
                Place(metrics[index].rectTransform, Vector2.zero, x, 9, frameSize, 27);
            }

            FitDebug(width);
            float finishWidth = Mathf.Min(565, width - margin * 2);
            Place(finishPanel, new Vector2(.5f, 0), -finishWidth / 2, whale ? 22 : toolbarHeight + 40, finishWidth, 92);
            finishKey.gameObject.SetActive(finishWidth >= 465 && !swallow && !sailing && !beacon && !whale);
            finishBeacon.gameObject.SetActive(finishWidth >= 465 && beacon);
            finishSail.gameObject.SetActive(finishWidth >= 465 && sailing);
            finishSwallow.gameObject.SetActive(finishWidth >= 465 && swallow);
            float finishLeft = finishWidth >= 465 ? 70 : 12;
            float continueWidth = Mathf.Min(176, finishWidth * .44f);
            Inset(finishTitle.rectTransform, finishLeft, 39, continueWidth + 26, 10);
            Inset(finishDetail.rectTransform, finishLeft + 1, 11, continueWidth + 26, 56);
            SizeButton(advance, finishWidth - continueWidth - 13, 20, continueWidth, 52, true);
            float errorWidth = Mathf.Min(660, width - margin * 2);
            Place(errorPanel, new Vector2(.5f, 1), -errorWidth / 2, narrowHeader ? -214 : -187, errorWidth, 49);
        }

        private void RefreshState()
        {
            bool hasError = !string.IsNullOrWhiteSpace(errorMessage);
            if (complete)
                hint.text = whale ? Copy("全部通关   ·   R 重试本关", "ALL LEVELS COMPLETE   ·   R to retry") : beacon ? Copy("第四关完成","LEVEL FOUR COMPLETE") : sailing ? Copy("第三关完成","LEVEL THREE COMPLETE") : swallow ? Copy("第二关完成", "LEVEL TWO COMPLETE") : Copy("第一关完成", "LEVEL ONE COMPLETE");
            else if (unlocking)
                hint.text = whale ? Copy("鲸跃星海","The whale takes flight") : beacon ? Copy("灯火引航，归帆入港","Guiding the ship home") : sailing ? Copy("月下归帆", "Sailing home") : swallow ? Copy("飞燕展翅", "Taking flight") : Copy("工坊重燃", "Lighting the workshop");
            else
                hint.text = whale ? ObservationHint() : beacon ? (selected == 3 ? Copy("转动双光翼，让两束光对准灯室","Turn both beams to meet the lantern.")
                    : reefHint ? Copy("看看拱门下沿，礁石有没有挡住它？","Is the reef blocking the arch?")
                    : Copy("往灯拉，影子变大。往幕推，影子变小。","Pull toward the lamp to enlarge. Push away to shrink.")) :
                    sailing ? (moonPrompt ?? Copy("转动月轮，让一线月光穿过双帆", "Turn the moon wheel to let light between the sails.")) :
                    swallow ? Copy("先展开双翼，再对齐燕尾、翻转燕身", "Spread the wings, align the tail and tilt the body.") :
                    Copy("转动残片，让影子与墙上的钥匙轮廓重合", "Rotate the pieces to match the key on the wall.");
            errorLabel.text = errorMessage;
            errorPanel.gameObject.SetActive(hasError);
            finishPanel.gameObject.SetActive(complete && !hasError);
            debugPanel.gameObject.SetActive(debug);
            SetButtonAccent(tools[3], debug);

            bool canMove = !unlocking && !complete && !hasError;
            var current = activePieces?[selected];
            bool slide = current != null && current.Slides;
            bool lamp = current != null && current.IsLamp;
            toolbar.gameObject.SetActive(!whale || (!complete && !unlocking));
            eyePanel.gameObject.SetActive(whale && canMove);
            instrumentPanel.gameObject.SetActive(whale && canMove && !debug && layoutWidth >= 1120);
            if (whale) ShowInstruments();
            tools[0].Shortcut.text = slide ? "W" : lamp ? "A" : "Q";
            tools[1].Shortcut.text = slide ? "S" : lamp ? "D" : "E";
            tools[0].Caption.text = slide ? Copy("推向幕 −","Push −") : lamp ? Copy("灯向左","Left") : whale ? "-"+current.degrees+"°" : beacon ? "-5°" : "-15°";
            tools[1].Caption.text = slide ? Copy("拉向灯 +","Pull +") : lamp ? Copy("灯向右","Right") : whale ? "+"+current.degrees+"°" : beacon ? "+5°" : "+15°";
            tools[0].Button.interactable = canMove && rotateAction != null && current != null && current.CanMove(slide ? 1 : -1);
            tools[1].Button.interactable = canMove && rotateAction != null && current != null && current.CanMove(slide ? -1 : 1);
            tools[2].Button.interactable = restartAction != null;
            tools[3].Button.interactable = !unlocking;
            advance.Button.interactable = continueAction != null;
            foreach (HudButton piece in pieces)
                piece.Button.interactable = canMove && selectAction != null;
            RefreshSelection();
            RefreshScore();
        }

        private void PlaceTrack()
        {
            var pos = depthTrack.anchoredPosition;
            pos.x = Mathf.Clamp(rail.anchoredPosition.x + selected*pieceStride + rail.sizeDelta.x/2-120,
                0, Mathf.Max(0,toolbar.sizeDelta.x-240));
            depthTrack.anchoredPosition = pos;
        }

        private void RefreshSelection()
        {
            bool show = beacon && !unlocking && !complete;
            depthTrack.gameObject.SetActive(show && activePieces[selected].Slides);
            angle.gameObject.SetActive(show && !activePieces[selected].Slides);
            if (show) { PlaceTrack(); ShowPosition(); }
            rail.gameObject.SetActive(sailing && selected == 0 && !unlocking && !complete);
            for (int index = 0; index < pieces.Length; index++)
                SetButtonAccent(pieces[index], selected == index);
        }

        private void RefreshScore()
        {
            float iou = hasScore && !float.IsNaN(score.IoU) ? Mathf.Clamp01(score.IoU) : 0;
            if (!adjusting)
                progress.anchorMax = new Vector2(iou, 1);
            scoreLabel.text = hasScore
                ? (Mathf.Floor(iou * 1000 + .0001f) / 10f).ToString("0.#", CultureInfo.InvariantCulture) + "%"
                : adjusting ? Copy("调整中", "Moving") : "—";
            debugIou.text = hasScore ? "IoU " + iou.ToString("0.000", CultureInfo.InvariantCulture) : "IoU —";
            SetMetric(0, Copy("交集", "Overlap"), score.Intersection);
            SetMetric(1, Copy("多余", "Extra"), score.Extra);
            SetMetric(2, Copy("缺失", "Missing"), score.Missing);
        }

        private void SetMetric(int index, string label, int count)
        {
            metrics[index].text = label + "  " + (hasScore ? count.ToString("N0", CultureInfo.InvariantCulture) : "—");
        }

        private void RefreshPreviews()
        {
            bool available = sampler;
            UpdatePreview(0, available ? sampler.ScoreMask : null);
            UpdatePreview(1, available ? sampler.targetMask : null);
            UpdatePreview(2, available ? sampler.Difference : null);
        }

        private void UpdatePreview(int index, Texture texture)
        {
            RawImage preview = previews[index];
            if (preview.texture != texture)
                preview.texture = texture;
            bool visible = texture;
            if (preview.enabled != visible)
                preview.enabled = visible;
        }

        private static void SetButtonAccent(HudButton button, bool active)
        {
            button.Border.color = active ? Brass : Stroke;
            button.Face.color = active ? SelectedTile : Tile;
            button.Caption.color = active ? Brass : Cream;
            button.Accent.gameObject.SetActive(active);
        }

        private RectTransform BuildEmblem(Transform parent, bool bird, bool boat = false, bool tower = false)
        {
            RectTransform badge = Rect(tower ? "Beacon emblem" : boat ? "Sail emblem" : bird ? "Swallow emblem" : "Key emblem", parent);
            Place(badge, new Vector2(0, 0.5f), 13, -22, 44, 44);
            DrawOutline(badge, new[]
            {
                new Vector2(0, 20), new Vector2(20, 0), new Vector2(0, -20), new Vector2(-20, 0), new Vector2(0, 20)
            }, new Color32(126, 106, 81, 255), 1);
            if (tower)
            {
                DrawOutline(badge,new Vector2[]{new(-7,-9),new(7,-9),new(4,3),new(-4,3),new(-7,-9)},Brass,1.5f);
                DrawOutline(badge,new Vector2[]{new(-4,3),new(-4,8),new(0,12),new(4,8),new(4,3)},Brass,1.5f);
                DrawOutline(badge,new Vector2[]{new(-5,8),new(5,8)},Brass,1.5f);
                DrawOutline(badge,new Vector2[]{new(-5,-4),new(4,0)},Brass,1.5f);
                for (int sign=-1; sign<=1; sign+=2)
                    DrawOutline(badge,new Vector2[]{new(sign*6,5),new(sign*11,4)},Brass,2);
                return badge;
            }
            if (boat)
            {
                DrawOutline(badge, new Vector2[]{ new(-11,-4), new(-6,-8), new(6,-8), new(11,-3), new(-11,-4) }, Brass,1.5f);
                DrawOutline(badge, new Vector2[]{ new(-8,-1),new(1,12),new(-1,-1),new(-8,-1) }, Brass,1.5f);
                DrawOutline(badge, new Vector2[]{ new(2,-1),new(3,6),new(9,0),new(2,-1) }, Brass,1.5f);
                return badge;
            }
            if (bird)
            {
                DrawOutline(badge, new[]
                {
                    new Vector2(0, 8), new Vector2(2, 3), new Vector2(6, 5), new Vector2(12, 5),
                    new Vector2(5, 0), new Vector2(2, -1), new Vector2(4, -9), new Vector2(0, -5),
                    new Vector2(-4, -9), new Vector2(-2, -1), new Vector2(-5, 0), new Vector2(-12, 5),
                    new Vector2(-6, 5), new Vector2(-2, 3), new Vector2(0, 8)
                }, Brass, 1.5f);
                return badge;
            }
            DrawOutline(badge, new[]
            {
                new Vector2(-12, 2), new Vector2(-7, 7), new Vector2(-2, 2), new Vector2(-7, -3), new Vector2(-12, 2)
            }, Brass, 1.8f);
            DrawOutline(badge, new[]
            {
                new Vector2(-2, 2), new Vector2(10, 2), new Vector2(10, -4), new Vector2(6, -4),
                new Vector2(6, -1), new Vector2(3, -1)
            }, Brass, 1.8f);
            return badge;
        }

        private void DrawOutline(RectTransform parent, Vector2[] vertices, Color color, float thickness)
        {
            for (int index = 1; index < vertices.Length; index++)
            {
                Vector2 from = vertices[index - 1];
                Vector2 to = vertices[index];
                Vector2 delta = to - from;
                RectTransform line = Block("Emblem line", parent, color).rectTransform;
                line.anchorMin = line.anchorMax = new Vector2(.5f, .5f);
                line.anchoredPosition = (from + to) / 2;
                line.sizeDelta = new Vector2(delta.magnitude + thickness * .45f, thickness);
                line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
        }

        private Font GetFont()
        {
            string[] preferred =
            {
                "Microsoft YaHei", "Microsoft YaHei UI", "微软雅黑", "SimHei", "SimSun",
                "Microsoft JhengHei", "Noto Sans CJK SC", "PingFang SC", "Arial", "Liberation Sans"
            };
            Font font = Font.CreateDynamicFontFromOSFont(preferred, 32);
            if (font)
            {
                ownsFont = true;
                useChinese = font.HasCharacter('影') && font.HasCharacter('钥') && font.HasCharacter('齿') &&
                    font.HasCharacter('燕') && font.HasCharacter('翼');
                return font;
            }

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void CreatePanelSprite()
        {
            const int size = 24;
            const float radius = 6f;
            panelTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "HUD panel texture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cornerX = Mathf.Max(radius - Mathf.Min(x + .5f, size - x - .5f), 0);
                    float cornerY = Mathf.Max(radius - Mathf.Min(y + .5f, size - y - .5f), 0);
                    float coverage = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(cornerX * cornerX + cornerY * cornerY));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * coverage));
                }
            }
            panelTexture.SetPixels32(pixels);
            panelTexture.Apply(false, true);
            panelSprite = Sprite.Create(panelTexture, new UnityEngine.Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(radius + 1, radius + 1, radius + 1, radius + 1));
            panelSprite.name = "HUD rounded panel";
        }

        private RectTransform Panel(string name, Transform parent, Color fill, Color border)
        {
            return Panel(name, parent, fill, border, out _, out _);
        }

        private RectTransform Panel(string name, Transform parent, Color fill, Color border, out Image edge, out Image face)
        {
            edge = Block(name, parent, border, true);
            face = Block("Surface", edge.rectTransform, fill, true);
            Inset(face.rectTransform, 1, 1, 1, 1);
            return edge.rectTransform;
        }

        private Image Block(string name, Transform parent, Color color, bool rounded = false)
        {
            Image image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (rounded)
            {
                image.sprite = panelSprite;
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        private Text Label(string name, Transform parent, string value, int size, Color color, TextAnchor alignment,
            int minSize, bool bold = false)
        {
            Text label = Rect(name, parent).gameObject.AddComponent<Text>();
            label.font = uiFont;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minSize;
            label.resizeTextMaxSize = size;
            label.text = value;
            return label;
        }

        private string Copy(string chinese, string english)
        {
            return useChinese ? chinese : english;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 anchor, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Inset(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void StretchAt(RectTransform rect, float anchorMinY, float anchorMaxY,
            float left, float bottom, float right, float height)
        {
            rect.anchorMin = new Vector2(0, anchorMinY);
            rect.anchorMax = new Vector2(1, anchorMaxY);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, bottom + height);
        }

        private void OnDestroy()
        {
            if (root)
                Destroy(root.gameObject);
            if (panelSprite)
                Destroy(panelSprite);
            if (panelTexture)
                Destroy(panelTexture);
            if (ownsFont && uiFont)
                Destroy(uiFont);
        }

        private sealed class HudButton
        {
            public RectTransform Rect;
            public RectTransform KeyCap;
            public Button Button;
            public Image Border;
            public Image Face;
            public Image Accent;
            public Text Caption, Shortcut;
        }
    }
}
