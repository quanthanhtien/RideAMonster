using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RideADino
{
    public enum PanelId { None, Collection, Pen, Travel, Auras, Settings, Fuse, Shop, Index, Sell }

    /// <summary>
    /// Whole mobile UI built from code: home HUD, run HUD (timer, green stamina, pink capture heart),
    /// results / revive popups, panels (pets & index, pen, Jurassic Airlines, auras, fuse, settings).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public partial class GameUI : MonoBehaviour
    {
        public static GameUI I { get; private set; }

        Canvas canvas;
        /// <summary>Height of the bottom strip reserved for the banner ad (all HUD sits above it).</summary>
        public const float BannerH = 100f;
        RectTransform safe, hudRoot, runRoot, panelRoot, popupRoot, fxRoot;
        UISkinSO S;
        GameManager G => GameManager.I;
        RunController R => RunController.I;

        // HUD
        Text levelText, cashText, incomeText, staminaHudText, zoneText, carryText, interactText, trainText, boostText;
        Image xpFill, jumpImg, interactBtn, carryBox, trainBox;
        Text jumpText;
        // run HUD
        Text timerText, runInfo, mountName, mountInfo, runMsg, staminaText, captureText, catchCount;
        Image staminaFill, captureFill, glideFill;
        RectTransform captureBar, progressRoot, playerMarker, trayRoot;
        Text trayTitle;
        int trayCount = -1;
        bool progressBuilt;
        float runMsgTimer;
        // feedback
        Text toastText; float toastTimer;
        RectTransform bannerRt; Text bannerTitle, bannerSub; Image bannerIcon, bannerRibbon; float bannerTimer;
        Text tutorialText; RectTransform tutorialBox;
        RectTransform hotbarRoot; string hotbarSig;
        Text goalText, goalBarText; Image goalFill; RectTransform goalBar;
        Text meteorText, herdText;
        Image shopBadge, indexBadge;
        // panels
        readonly Dictionary<PanelId, RectTransform> panels = new Dictionary<PanelId, RectTransform>();
        PanelId openPanel = PanelId.None;
        RectTransform collectionContent, travelContent, auraContent, penContent, fuseContent;
        Text collectionHeader;
        Button claimAllBtn;
        string collectionSearch = "";
        int collectionSort;
        bool indexTab;

        public MachineStation TrainingStation { get; private set; }

        void Awake()
        {
            I = this;
            S = G ? G.uiSkin : null;
            if (S) S = EggSkin(S);   // runtime copy: the asset itself is left untouched
            UIKit.Skin = S;
            Build();
        }

        void Start()
        {
            G.OnChanged += RefreshHud;
            G.OnToast += Toast;
            G.OnWarn += ShowWarn;
            G.OnCollectionChanged += () => { if (openPanel == PanelId.Collection) RefreshCollection(); if (openPanel == PanelId.Pen) RefreshPen(); if (openPanel == PanelId.Fuse) RefreshFuse(); if (openPanel == PanelId.Index) RefreshIndex(); if (openPanel == PanelId.Sell) RefreshSell(); RefreshPetsSide(); };
            if (R)
            {
                R.OnRunStarted += () => SetRunMode(true);
                R.OnRunEnded += ShowResults;
                R.OnMessage += RunMessage;
                R.OnDown += ShowRevive;
            }
            SetRunMode(false);
            RefreshHud();
            if (G.OfflineReward > 0) ShowOfflinePopup();
        }

        // =====================================================================================
        // BUILD
        // =====================================================================================
        void Build()
        {
            var cgo = new GameObject("Canvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            cgo.layer = 5;
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);   // everything ~1.2x bigger than the old 1920x1080 layout (easier to read on phones)
            scaler.matchWidthOrHeight = 0.6f;
            cgo.AddComponent<GraphicRaycaster>();
            if (!FindFirstObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }
            var wl = UIKit.Rect(cgo.transform, "WorldLabels").Stretch();
            wl.gameObject.AddComponent<WorldLabels>();
            var td = UIKit.Rect(cgo.transform, "TameRing").Stretch();
            td.gameObject.AddComponent<TameDonut>();
            safe = UIKit.Rect(cgo.transform, "SafeArea").Stretch();
            safe.gameObject.AddComponent<SafeArea>();

            BuildTouchLayer();
            hudRoot = UIKit.Rect(safe, "HUD").Stretch(0, BannerH, 0, 0);   // bottom strip is kept free for the banner ad
            BuildHud();
            BuildPetsSide();
            runRoot = UIKit.Rect(safe, "RunHUD").Stretch(0, BannerH, 0, 0);
            BuildRunHud();
            BuildActionButtons();
            fxRoot = UIKit.Rect(safe, "FX").Stretch();
            BuildFeedback();
            panelRoot = UIKit.Rect(safe, "Panels").Stretch();
            BuildPanels();
            popupRoot = UIKit.Rect(safe, "Popups").Stretch();
            BuildAdSlots();
        }

        void BuildTouchLayer()
        {
            var look = UIKit.Image(safe, "LookZone", null, new Color(0, 0, 0, 0.001f), true);
            look.rectTransform.Anchor(0.4f, 0, 1, 1, new Vector2(0.5f, 0.5f)); look.rectTransform.offsetMin = look.rectTransform.offsetMax = Vector2.zero;
            look.gameObject.AddComponent<TouchLookZone>();
            var area = UIKit.Image(safe, "JoystickArea", null, new Color(0, 0, 0, 0.001f), true);
            area.rectTransform.Anchor(0, 0, 0.4f, 0.75f, Vector2.zero); area.rectTransform.offsetMin = new Vector2(0, BannerH); area.rectTransform.offsetMax = Vector2.zero;
            var baseImg = UIKit.Image(area.transform, "Base", S && S.joystickBase ? S.joystickBase : S ? S.circle : null, new Color(1, 1, 1, 0.35f));   // visible joystick (user)
            baseImg.rectTransform.Place(Vector2.zero, new Vector2(150, 150), new Vector2(200, 200));   // bottom-left corner (centre-pivoted: ~60 px margin)
            baseImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var knob = UIKit.Image(baseImg.transform, "Knob", S && S.joystickKnob ? S.joystickKnob : S ? S.circle : null, new Color(1, 1, 1, 0.8f));
            knob.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
            knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var js = area.gameObject.AddComponent<VirtualJoystick>();
            js.baseRect = baseImg.rectTransform; js.knob = knob.rectTransform;
        }

        void BuildHud()
        {
            // ---- layout copied from the original game's HUD ----
            // hidden legacy fields (level/xp/zone) so existing refresh code keeps working
            var hidden = UIKit.Rect(hudRoot, "Hidden"); hidden.gameObject.SetActive(false);
            levelText = UIKit.Text(hidden, "Lv", "1", 20, Color.white);
            xpFill = UIKit.Image(hidden, "XP", null, Color.white);
            zoneText = UIKit.Text(hidden, "Zone", "", 20, Color.white);

            // bottom-left: stamina and cash pills with a green "+" each
            Image Pill(string name, float y, Sprite icon, out Text value, out Text sub, System.Action plus)
            {
                var pill = UIKit.Image(hudRoot, name, ES("frame_popup_bg2"), new Color(0.1f, 0.11f, 0.18f, 0.8f));
                pill.rectTransform.Place(new Vector2(0, 1), new Vector2(18, y), new Vector2(320, 64));
                var ic = UIKit.Image(pill.transform, "Icon", icon, Color.white); ic.preserveAspect = true;
                ic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(52, 52)); ic.rectTransform.pivot = new Vector2(0, 0.5f);
                value = UIKit.Text(pill.transform, "V", "0", 34, Color.white, TextAnchor.MiddleLeft);
                value.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(66, 4), new Vector2(170, 44)); value.rectTransform.pivot = new Vector2(0, 0.5f);
                value.fontStyle = FontStyle.Bold;
                sub = UIKit.Text(pill.transform, "S", "", 16, new Color(0.7f, 1f, 0.7f), TextAnchor.MiddleLeft);
                sub.rectTransform.Place(new Vector2(0, 0), new Vector2(68, 2), new Vector2(170, 20)); sub.rectTransform.pivot = new Vector2(0, 0);
                var plusBtn = UIKit.Button(pill.transform, "Plus", ES("btn_plus_number") ? ES("btn_plus_number") : LS("btn_plus"), null, 30, () => plus());
                ((RectTransform)plusBtn.transform).Place(new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(46, 46));
                ((RectTransform)plusBtn.transform).pivot = new Vector2(1, 0.5f);
                return pill;
            }
            Pill("StaminaPill", -14, LS("ic_stamina"), out staminaHudText, out boostText, () => OpenPanel(PanelId.Auras));
            Pill("CashPill", -84, LS("ic_money1_reward"), out cashText, out incomeText, () => AdService.ShowRewarded("income_boost", () => G.ActivateIncomeBoost(300)));

            // top-left: GOAL panel (green tab + dark box with the current goal and a progress bar)
            var goalTab = UIKit.Image(hudRoot, "GoalTab", S ? S.buttonGreen : null, Color.white);
            goalTab.rectTransform.Place(new Vector2(0, 1), new Vector2(90, -160), new Vector2(150, 40));
            UIKit.Text(goalTab.transform, "T", "GOAL", 26, Color.white).rectTransform.Stretch();
            var goalBox = UIKit.Image(hudRoot, "GoalBox", S ? S.white : null, new Color(0.08f, 0.1f, 0.08f, 0.6f));
            goalBox.rectTransform.Place(new Vector2(0, 1), new Vector2(18, -200), new Vector2(330, 96));
            goalText = UIKit.Text(goalBox.transform, "T", "", 20, Color.white, TextAnchor.UpperLeft, false);
            goalText.rectTransform.Stretch(10, 6, 10, 40);
            var gb = UIKit.Bar(goalBox.transform, "Bar", new Color(1f, 0.82f, 0.15f));
            gb.bg.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(310, 26)); goalFill = gb.fill;
            goalBarText = UIKit.Text(gb.bg.transform, "T", "", 18, Color.white); goalBarText.rectTransform.Stretch();
            goalBar = gb.bg.rectTransform;
            // like the reference video: no GOAL panel, the tutorial is a short hint line + markers + a pointing hand
            Destroy(goalTab.gameObject); Destroy(goalBox.gameObject); goalText = null;

            // left: Shop (red) and Index (blue) buttons, stacked like the original
            // left: big Shop (pink-red, shop icon) and Index (blue, book icon) buttons with red "!" badges like the original
            Button BigButton(string name, string label, Color col, Sprite icon, float y, UnityEngine.Events.UnityAction click, out Image badge)
            {
                var b0 = UIKit.Button(hudRoot, name, LS("ui_panel"), null, 0, click, col);
                ((RectTransform)b0.transform).Place(new Vector2(0, 0.5f), new Vector2(18, y), new Vector2(250, 82));
                var ol = b0.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.08f, 0.08f, 0.12f, 0.9f); ol.effectDistance = new Vector2(3, -3);
                var ic = UIKit.Image(b0.transform, "Icon", icon, Color.white); ic.preserveAspect = true;
                ic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(74, 74));
                var t = UIKit.Text(b0.transform, "Label", label, 40, Color.white, TextAnchor.MiddleLeft); t.fontStyle = FontStyle.Bold;
                t.rectTransform.Stretch(90, 2, 6, 2);
                badge = UIKit.Image(b0.transform, "Badge", LS("btn_red_sq"), Color.white);
                badge.rectTransform.Place(new Vector2(1, 1), new Vector2(14, 14), new Vector2(40, 40));
                UIKit.Text(badge.transform, "T", "!", 30, Color.white).rectTransform.Stretch();
                return b0;
            }
            BuildLeftTiles();   // SHOP / PETS / INDEX icon tiles (Steal-an-Egg style)

            BuildCountdown();   // reset countdown pill, centred at the top

            // right: red paw button (your pets), small gear for settings

            var set = UIKit.IconButton(hudRoot, "Settings", ES("ic_setting") ? ES("ic_setting") : S ? S.iconSettings : null, null, () => OpenPanel(PanelId.Settings), new Vector2(76, 76));
            set.sprite = ES("frame_blue_shop"); set.type = Image.Type.Sliced; set.pixelsPerUnitMultiplier = 2f; set.color = Color.white;
            set.transform.Find("Icon").GetComponent<RectTransform>().Stretch(12, 12, 12, 12);
            set.rectTransform.Place(new Vector2(1, 1), new Vector2(-16, -12), new Vector2(76, 76));

            carryBox = UIKit.Image(hudRoot, "Carry", S ? S.panelHeader : null, new Color(1f, 0.85f, 0.3f, 0.95f));
            carryBox.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 106), new Vector2(680, 54));

            // inventory hotbar: carried (secured) catches; tap one to hold it, walk into your pen to place it
            hotbarRoot = UIKit.Rect(hudRoot, "Hotbar").Place(new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(112 + 7 * 86 + 7 * 10, 112));
            var hb = hotbarRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            hb.spacing = 10; hb.childControlWidth = false; hb.childControlHeight = false; hb.childForceExpandWidth = false; hb.childForceExpandHeight = false; hb.childAlignment = TextAnchor.LowerCenter;
            carryText = UIKit.Text(carryBox.transform, "Text", "", 28, Color.white); carryText.rectTransform.Stretch(10, 2, 10, 2);

            trainBox = UIKit.Image(hudRoot, "Training", S ? S.rounded : null, new Color(0.15f, 0.2f, 0.3f, 0.9f));
            trainBox.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(560, 90));
            trainText = UIKit.Text(trainBox.transform, "Text", "", 28, Color.white); trainText.rectTransform.Stretch(10, 4, 10, 4);

            tutorialBox = UIKit.Image(hudRoot, "Tutorial", ES("frame_popup_bg2"), new Color(0.1f, 0.11f, 0.18f, 0.75f)).rectTransform;
            tutorialBox.Place(new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(720, 58));
            tutorialText = UIKit.Text(tutorialBox, "Text", "", 32, Color.white); tutorialText.rectTransform.Stretch(12, 0, 12, 0);
            tutorialText.fontStyle = FontStyle.Bold;
            var tol = tutorialText.GetComponent<Outline>(); if (tol) { tol.effectColor = new Color(0, 0, 0, 0.9f); tol.effectDistance = new Vector2(3, -3); }
        }

        void BuildRunHud()
        {
            // zone progress strip (like the reference: biome icons across the top with a player marker)
            var prog = UIKit.Image(runRoot, "Progress", S ? S.rounded : null, new Color(0, 0, 0, 0.45f));
            prog.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(860, 46));
            progressRoot = prog.rectTransform;
            var mk = UIKit.Image(progressRoot, "Marker", S && S.roundButton ? S.roundButton : S ? S.circle : null, new Color(1f, 0.9f, 0.2f));
            mk.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(30, 30)); mk.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            playerMarker = mk.rectTransform;

            var myPen = UIKit.Button(runRoot, "MyPen", S ? S.buttonRed : null, "My pen", 28, () => R?.ReturnHome());
            myPen.gameObject.SetActive(false);   // removed (user): no Pen button
            ((RectTransform)myPen.transform).Place(new Vector2(1, 1), new Vector2(-20, -120), new Vector2(190, 76));

            trayTitle = UIKit.Text(runRoot, "TrayTitle", "", 24, new Color(0.6f, 1f, 0.6f), TextAnchor.MiddleLeft);
            trayTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(26, -216), new Vector2(300, 32));
            trayRoot = UIKit.Rect(runRoot, "Tray").Place(new Vector2(0, 1), new Vector2(20, -250), new Vector2(340, 300));
            var tg = trayRoot.gameObject.AddComponent<GridLayoutGroup>(); tg.cellSize = new Vector2(76, 76); tg.spacing = new Vector2(6, 6); tg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; tg.constraintCount = 4;

            var timer = UIKit.Image(runRoot, "Timer", S ? S.rounded : null, new Color(0.08f, 0.08f, 0.1f, 0.8f));
            timer.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -58), new Vector2(190, 54));
            timerText = UIKit.Text(timer.transform, "T", "0 m", 36, Color.white); timerText.rectTransform.Stretch();
            timerText.fontStyle = FontStyle.Bold;
            runInfo = UIKit.Text(runRoot, "Info", "", 22, new Color(1f, 1f, 1f, 0.85f));
            runInfo.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -114), new Vector2(900, 30));
            var cc = UIKit.Rect(runRoot, "Catches").Place(new Vector2(0, 1), new Vector2(26, -158), new Vector2(330, 54));
            catchCount = UIKit.Text(cc, "T", "0 SECURED", 38, new Color(0.45f, 1f, 0.35f), TextAnchor.MiddleLeft); catchCount.rectTransform.Stretch();
            catchCount.fontStyle = FontStyle.Bold;
            var ol = catchCount.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0.25f, 0, 0.9f); ol.effectDistance = new Vector2(2, -2);

            var bars = UIKit.Rect(runRoot, "Bars").Place(new Vector2(0.5f, 0), new Vector2(0, 142), new Vector2(760, 210));
            mountName = UIKit.Text(bars, "Mount", "", 34, Color.white);
            mountName.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(760, 46));
            mountInfo = UIKit.Text(bars, "MountInfo", "", 24, Color.white);
            mountInfo.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(760, 34));
            var st = UIKit.Bar(bars, "Stamina", new Color(1f, 0.82f, 0.2f));
            st.bg.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(520, 26)); staminaFill = st.fill;
            staminaText = UIKit.Text(st.bg.transform, "T", "STAMINA", 18, Color.white); staminaText.rectTransform.Stretch();
            var cp = UIKit.Bar(bars, "Capture", new Color(1f, 0.45f, 0.75f));
            cp.bg.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(760, 54)); captureFill = cp.fill; captureBar = cp.bg.rectTransform;
            cp.bg.gameObject.SetActive(false);   // the original shows taming as the ring next to the pet (TameDonut)
            captureText = UIKit.Text(cp.bg.transform, "T", "♥ CAPTURE 0%", 26, Color.white); captureText.rectTransform.Stretch();
            var gl = UIKit.Bar(runRoot, "Glide", new Color(0.6f, 0.85f, 1f));
            gl.bg.rectTransform.Place(new Vector2(1, 0), new Vector2(-70, 300), new Vector2(210, 22)); glideFill = gl.fill;

            runMsg = UIKit.Text(runRoot, "Msg", "", 34, Color.white);
            runMsg.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -205), new Vector2(1200, 50));
            var rmo = runMsg.gameObject.AddComponent<Outline>(); rmo.effectColor = new Color(0, 0, 0, 0.75f); rmo.effectDistance = new Vector2(2, -2);
        }

        void BuildActionButtons()
        {
            jumpImg = UIKit.Image(safe, "Jump", S && S.jumpButton ? S.jumpButton : S ? S.circle : null, Color.white, true);
            jumpImg.rectTransform.Place(new Vector2(1, 0), new Vector2(-60, 70 + BannerH), new Vector2(230, 230));
            // pivot in the centre so the arrow can flip (down = DIVE) without leaving the screen
            jumpImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            jumpImg.rectTransform.anchoredPosition = new Vector2(-60 - 115, 70 + 115 + BannerH);   // above the banner ad
            // label is a sibling so it never rotates with the arrow
            jumpText = UIKit.Text(safe, "JumpLabel", "JUMP", 30, Color.white);
            jumpText.rectTransform.Place(new Vector2(1, 0), new Vector2(-60, 70 + BannerH), new Vector2(230, 40));
            jumpText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            jumpText.rectTransform.anchoredPosition = new Vector2(-175, 156 + BannerH);   // inside the circle, lower half
            jumpText.raycastTarget = false;
            var hb = jumpImg.gameObject.AddComponent<HoldButton>();
            hb.onHold = held => InputHub.I?.SetJumpHeld(held);

            interactBtn = UIKit.Image(safe, "Interact", ES("frame_yellow_shop"), new Color(1f, 0.78f, 0.25f), true);
            interactBtn.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 250 + BannerH), new Vector2(260, 100));   // centred above the hotbar
            interactText = UIKit.Text(interactBtn.transform, "Label", "Interact", 36, Color.white); interactText.fontStyle = FontStyle.Bold; interactText.rectTransform.Stretch(8, 4, 8, 4);
            interactBtn.gameObject.AddComponent<HoldButton>().onDown = () => InputHub.I?.PressInteract();
            BuildAdUpgradeButton(safe);
        }

        void BuildFeedback()
        {
            toastText = UIKit.Text(fxRoot, "Toast", "", 34, Color.white);
            toastText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 480 + BannerH), new Vector2(1200, 70));   // above the action buttons, under nothing
            // lego banner: dark rounded panel, coloured ribbon with the title, subtitle centred underneath
            var bannerBg = UIKit.Image(fxRoot, "Banner", ES("frame_blue_shop"), new Color(0.45f, 0.62f, 1f, 0.97f), true);
            bannerRt = bannerBg.rectTransform;
            bannerRt.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(820, 220));   // above the centre buttons
            bannerBg.gameObject.AddComponent<Button>().onClick.AddListener(() => { bannerTimer = 0f; bannerRt.gameObject.SetActive(false); });   // tap to close
            bannerRt.pivot = new Vector2(0.5f, 0.5f);
            bannerRibbon = UIKit.Image(bannerRt, "Ribbon", ES("frame_white_shop"), Color.white);
            bannerRibbon.rectTransform.Anchor(0, 1, 1, 1, new Vector2(0.5f, 0.5f));
            bannerRibbon.rectTransform.sizeDelta = new Vector2(60, 110); bannerRibbon.rectTransform.anchoredPosition = new Vector2(0, -8);
            bannerTitle = UIKit.Text(bannerRibbon.transform, "Title", "", 64, Color.white);
            bannerTitle.rectTransform.Stretch(24, 6, 24, 6);
            bannerTitle.fontStyle = FontStyle.Bold;
            bannerTitle.resizeTextForBestFit = true; bannerTitle.resizeTextMinSize = 30; bannerTitle.resizeTextMaxSize = 64;
            bannerTitle.horizontalOverflow = HorizontalWrapMode.Wrap; bannerTitle.verticalOverflow = VerticalWrapMode.Truncate;
            var tol = bannerTitle.GetComponent<Outline>(); if (tol) { tol.effectColor = new Color(0, 0, 0, 0.85f); tol.effectDistance = new Vector2(3, -3); }
            bannerIcon = UIKit.Image(bannerRt, "Icon", null, Color.white); bannerIcon.preserveAspect = true;
            bannerIcon.rectTransform.Place(new Vector2(0, 0), new Vector2(26, 18), new Vector2(110, 110));
            bannerSub = UIKit.Text(bannerRt, "Sub", "", 32, Color.white);
            bannerSub.rectTransform.Stretch(30, 16, 30, 70);
            bannerSub.fontStyle = FontStyle.Bold;
            bannerSub.resizeTextForBestFit = true; bannerSub.resizeTextMinSize = 20; bannerSub.resizeTextMaxSize = 32;
            bannerSub.verticalOverflow = VerticalWrapMode.Truncate;
            bannerRt.gameObject.SetActive(false);
        }

        // =====================================================================================
        // PANELS
        // =====================================================================================
        RectTransform MakePanel(PanelId id, string title, Vector2 size)
        {
            var dim = UIKit.Image(panelRoot, id + "Panel", null, new Color(0, 0, 0, 0.55f), true);
            dim.rectTransform.Stretch();
            var win = UIKit.Image(dim.transform, "Window", ES("frame_white_shop"), new Color(0.86f, 0.89f, 0.97f), true);
            AdSafe(win.rectTransform, size);
            var head = UIKit.Image(win.transform, "Header", ES("frame_purplel_shop"), Color.white);
            head.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 40), new Vector2(Mathf.Min(720, size.x - 60), 96));
            var t = UIKit.Text(head.transform, "Title", title, 46, Color.white); t.rectTransform.Stretch(); t.fontStyle = FontStyle.Bold;
            EggClose(win.transform, CloseAll).Place(new Vector2(1, 1), new Vector2(20, 24), new Vector2(84, 88));
            dim.gameObject.SetActive(false);
            panels[id] = dim.rectTransform;
            return win.rectTransform;
        }

        RectTransform ListPanel(PanelId id, string title, Vector2 size, out RectTransform content, float top = 90)
        {
            var w = MakePanel(id, title, size);
            var sr = UIKit.ScrollList(w, "List", false, Vector2.zero, out content);
            ((RectTransform)sr.transform).Stretch(30, 30, 30, top);
            return w;
        }

        void BuildPanels()
        {
            var c = MakePanel(PanelId.Collection, "PETS", new Vector2(1500, 860));
            var tabs = UIKit.Rect(c, "Tabs").Place(new Vector2(0, 1), new Vector2(40, -80), new Vector2(520, 70));
            var tl = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); tl.spacing = 12; tl.childControlWidth = true; tl.childForceExpandWidth = true;
            UIKit.Button(tabs, "Mine", S ? S.buttonGreen : null, "My Pets", 28, () => { indexTab = false; RefreshCollection(); });
            UIKit.Button(tabs, "Index", S ? S.buttonBlue : null, "Pet Index", 28, () => { indexTab = true; RefreshCollection(); });
            var tools = UIKit.Rect(c, "Tools").Place(new Vector2(1, 1), new Vector2(-40, -80), new Vector2(860, 70));
            var tll = tools.gameObject.AddComponent<HorizontalLayoutGroup>(); tll.spacing = 10; tll.childControlWidth = true; tll.childForceExpandWidth = true;
            var search = UIKit.Input(tools, "Search", "Search name...", s => { collectionSearch = s; RefreshCollection(); });
            var sle = search.gameObject.AddComponent<LayoutElement>(); sle.minWidth = 230; sle.flexibleWidth = 2.2f;
            if (search.placeholder is Text phText) { phText.horizontalOverflow = HorizontalWrapMode.Overflow; phText.resizeTextForBestFit = false; }
            UIKit.Button(tools, "SortR", S ? S.buttonGrey : null, "Rarity", 24, () => { collectionSort = 0; RefreshCollection(); });
            UIKit.Button(tools, "SortI", S ? S.buttonGrey : null, "Income", 24, () => { collectionSort = 1; RefreshCollection(); });
            UIKit.Button(tools, "SortN", S ? S.buttonGrey : null, "Newest", 24, () => { collectionSort = 2; RefreshCollection(); });
            UIKit.Button(tools, "Best", S ? S.buttonOrange : null, "Equip Best", 24, () => G.EquipBest());
            claimAllBtn = UIKit.Button(tools, "Claim", S ? S.buttonGreen : null, "CLAIM ALL", 24, () => { G.ClaimAllIndex(); RefreshCollection(); });
            collectionHeader = UIKit.Text(c, "Header", "", 28, new Color(0.2f, 0.2f, 0.25f), TextAnchor.MiddleLeft, false);
            collectionHeader.rectTransform.Place(new Vector2(0, 1), new Vector2(46, -152), new Vector2(1400, 40));
            var sr = UIKit.ScrollList(c, "List", true, new Vector2(330, 320), out collectionContent);
            ((RectTransform)sr.transform).Stretch(30, 30, 30, 200);

            ListPanel(PanelId.Pen, "MY PEN", new Vector2(980, 760), out penContent);
            BuildRefPanels();   // Auras, Sell Monsters, Jurassic Airlines, Fuse Machine (original-style windows)
            BuildEggShop();

            BuildIndexPanel();

            var s = MakePanel(PanelId.Settings, "SETTINGS", new Vector2(760, 860));
            var col = UIKit.Rect(s, "Col").Stretch(60, 60, 60, 110);
            var v = col.gameObject.AddComponent<VerticalLayoutGroup>(); v.spacing = 22; v.childControlHeight = false; v.childForceExpandHeight = false; v.childControlWidth = true;
            Button music = null, sfx = null, quality = null;
            music = UIKit.Button(col, "Music", S ? S.buttonBlue : null, "", 32, () => { G.Data.musicOn = !G.Data.musicOn; AudioManager.I?.RefreshSettings(); G.MarkDirty(); music.Label().text = "Music: " + (G.Data.musicOn ? "ON" : "OFF"); });
            music.Layout(96);
            sfx = UIKit.Button(col, "Sfx", S ? S.buttonBlue : null, "", 32, () => { G.Data.sfxOn = !G.Data.sfxOn; AudioManager.I?.RefreshSettings(); G.MarkDirty(); sfx.Label().text = "Sound: " + (G.Data.sfxOn ? "ON" : "OFF"); });
            sfx.Layout(96);
            quality = UIKit.Button(col, "Quality", S ? S.buttonBlue : null, "", 32, () =>
            {
                G.Data.qualityLevel = (G.Data.qualityLevel + 1) % Mathf.Max(1, QualitySettings.names.Length);
                QualitySettings.SetQualityLevel(G.Data.qualityLevel, true); G.MarkDirty();
                quality.Label().text = "Graphics: " + QualitySettings.names[G.Data.qualityLevel];
            });
            quality.Layout(96);
            // CHEAT (testing): add cash
            var cheat = UIKit.Rect(col, "CheatCash"); cheat.gameObject.AddComponent<LayoutElement>().preferredHeight = 96;
            var ch = cheat.gameObject.AddComponent<HorizontalLayoutGroup>(); ch.spacing = 10; ch.childControlWidth = true; ch.childForceExpandWidth = true; ch.childControlHeight = true; ch.childForceExpandHeight = true;
            foreach (var amt in new double[] { 1e5, 1e7, 1e9, 1e12 })
            {
                double a0 = amt;
                UIKit.Button(cheat, "Cash", S ? S.buttonOrange : null, "+" + Fmt.Cash(a0), 28, () => { G.AddCash(a0, "cheat"); Toast("CHEAT: +" + Fmt.Cash(a0)); });
            }
            UIKit.Button(col, "Reset", S ? S.buttonRed : null, "Reset progress", 32, () => Confirm("Reset progress?", "All pets, cash and upgrades will be deleted.", "Reset", () => G.ResetProgress())).Layout(96);
            UIKit.Text(col, "Info", "Ride a Monster: Catch & Tame - learning project", 22, new Color(0.25f, 0.25f, 0.3f), TextAnchor.MiddleCenter, false).Layout(60);
            music.Label().text = "Music: " + (G && G.Data.musicOn ? "ON" : "OFF");
            sfx.Label().text = "Sound: " + (G && G.Data.sfxOn ? "ON" : "OFF");
            quality.Label().text = "Graphics: " + (QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "-");
        }

        public void OpenPanel(PanelId id)
        {
            if (R && R.IsBusy) { G.Warn("Finish your run first!"); return; }
            CloseAll();
            if (id == PanelId.Auras) { shopTab = ShopTab.Auras; id = PanelId.Shop; }   // auras live in the shop now
            if (!panels.TryGetValue(id, out var p)) return;
            p.gameObject.SetActive(true);
            openPanel = id;
            if (InputHub.I) InputHub.I.BlockGameplay = true;
            switch (id)
            {
                case PanelId.Collection: RefreshCollection(); break;
                case PanelId.Pen: RefreshPen(); break;
                case PanelId.Travel: RefreshTravel(); break;
                case PanelId.Auras: RefreshAuras(); break;
                case PanelId.Shop: RefreshEggShop(); break;
                case PanelId.Index: RefreshIndex(); break;
                case PanelId.Sell: sellPicked.Clear(); RefreshSell(); break;
                case PanelId.Fuse: RefreshFuse(); break;
            }
        }

        public void CloseAll()
        {
            foreach (var kv in panels) kv.Value.gameObject.SetActive(false);
            openPanel = PanelId.None;
            if (InputHub.I) InputHub.I.BlockGameplay = popupRoot && popupRoot.childCount > 0;
        }

        Image Row(RectTransform parent, float height, Color color)
        {
            var r = UIKit.Image(parent, "Row", S ? S.frameItem : null, color * new Color(0.55f, 0.6f, 0.75f, 1f), true);
            r.Layout(height);
            return r;
        }

        Button RowButton(Image row, string label, Sprite sprite, Action onClick, int fontSize = 30, float width = 250)
        {
            var b = UIKit.Button(row.transform, "Btn", sprite, label, fontSize, () => onClick());
            var brt = (RectTransform)b.transform; brt.Place(new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(width, 96)); brt.pivot = new Vector2(1, 0.5f);
            return b;
        }

        static string PetName(DinosaurConfigSO cfg, OwnedDino o)
        {
            string v = o.variant != DinoVariant.Normal ? $"<color=#{ColorUtility.ToHtmlStringRGB(VariantInfo.Tint(o.variant))}>{o.variant.ToString().ToUpper()}</color> " : "";
            return v + SizeInfo.Label(o.size) + cfg.displayName;
        }

        void RefreshCollection()
        {
            UIKit.Clear(collectionContent);
            var db = G.database;
            int claimable = G.IndexClaimableCount;
            claimAllBtn.gameObject.SetActive(indexTab);
            claimAllBtn.interactable = claimable > 0;
            claimAllBtn.Label().text = claimable > 0 ? $"CLAIM ALL ({claimable})" : "CLAIM ALL";
            if (indexTab)
            {
                int found = db.dinosaurs.Count(d => G.Data.discoveredDinoIds.Contains(d.dinosaurId));
                collectionHeader.text = $"Monster Index: discovered {found}/{db.dinosaurs.Count}   ·   First catch of each pet gives cash + permanent ⚡";
                foreach (var d in db.dinosaurs.OrderBy(d => d.isEvent ? 99 : d.zoneIndex).ThenBy(d => d.rarity))
                {
                    bool known = G.Data.discoveredDinoIds.Contains(d.dinosaurId);
                    if (!string.IsNullOrEmpty(collectionSearch) && (!known || d.displayName.IndexOf(collectionSearch, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                    var card = UIKit.Image(collectionContent, d.dinosaurId, S ? (G.IndexClaimable(d) ? S.frameSelect : S.frameItem) : null, Color.Lerp(new Color(0.5f, 0.55f, 0.7f), RarityInfo.Color(d.rarity), 0.45f));
                    var ic = UIKit.Image(card.transform, "Icon", d.icon, known ? Color.white : new Color(0, 0, 0, 0.85f)); ic.preserveAspect = true;
                    ic.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(170, 150));
                    UIKit.Text(card.transform, "Name", known ? d.displayName : "???", 28, Color.white).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 112), new Vector2(316, 40));
                    string zone = d.isEvent ? "Event" : db.zones[Mathf.Clamp(d.zoneIndex, 0, db.zones.Count - 1)].displayName;
                    string reward = G.IndexClaimable(d) ? $"\n<color=#7CFC8A>Reward: {Fmt.Cash(G.IndexCash(d))} +⚡{Fmt.Num(G.IndexStaminaBonus(d))}</color>" : G.Data.claimedIndexIds.Contains(d.dinosaurId) ? "\n<color=#BBBBBB>Claimed</color>" : "";
                    UIKit.Text(card.transform, "Info", $"<color=#{RarityInfo.Hex(d.rarity)}>{d.rarity}</color> · {zone}\n⚡{Fmt.Num(d.requiredStamina)} · {Fmt.Cash(d.baseIncomePerSecond)}/s{reward}", 21, Color.white)
                        .rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(316, 100));
                }
                return;
            }

            IEnumerable<OwnedDino> list = G.Data.dinosaurs;
            if (!string.IsNullOrEmpty(collectionSearch))
                list = list.Where(o => { var cf = db.GetDino(o.dinoId); return cf && cf.displayName.IndexOf(collectionSearch, StringComparison.OrdinalIgnoreCase) >= 0; });
            list = collectionSort switch
            {
                1 => list.OrderByDescending(o => G.DinoIncome(o)),
                2 => list.OrderByDescending(o => o.caughtAtUnix),
                _ => list.OrderByDescending(o => db.GetDino(o.dinoId) ? (int)db.GetDino(o.dinoId).rarity : 0).ThenByDescending(o => G.DinoIncome(o))
            };
            collectionHeader.text = $"Active {G.ActiveCount}/{G.PenCapacity}   ·   Owned {G.Data.dinosaurs.Count}   ·   Income {Fmt.Cash(G.IncomePerSecond())}/s   ·   Start mount: {(G.RidePet != null ? db.GetDino(G.RidePet.dinoId)?.displayName : (db.starterPet ? db.starterPet.displayName : "Starter pet"))}";
            if (G.Data.dinosaurs.Count == 0)
            {
                var e = UIKit.Text(collectionContent, "Empty", "No pets yet!\nCatch some on a run and deposit them at your pen.", 30, new Color(0.25f, 0.25f, 0.3f), TextAnchor.MiddleCenter, false);
                e.rectTransform.sizeDelta = new Vector2(330, 320);
            }
            foreach (var o in list.ToList())
            {
                var cfg = db.GetDino(o.dinoId);
                if (!cfg) continue;
                var owned = o;
                bool isRide = G.RidePet == o;
                var card = UIKit.Image(collectionContent, o.instanceId, S ? (o.active ? S.frameSelect : S.frameItem) : null, Color.Lerp(new Color(0.5f, 0.55f, 0.7f), RarityInfo.Color(cfg.rarity), 0.45f));
                var ic = UIKit.Image(card.transform, "Icon", cfg.icon, VariantInfo.Tint(o.variant)); ic.preserveAspect = true;
                ic.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(150, 110));
                UIKit.Text(card.transform, "Name", PetName(cfg, o) + (isRide ? " <color=#FFD54A>★</color>" : ""), 24, Color.white).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -118), new Vector2(316, 34));
                UIKit.Text(card.transform, "Info", $"<color=#{RarityInfo.Hex(cfg.rarity)}>{cfg.rarity}</color>  <color=#7CFC8A>{Fmt.Cash(G.DinoIncome(o))}/s</color>  ⚡{Fmt.Num(cfg.RequiredFor(o.size))}", 21, Color.white)
                    .rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(316, 30));
                var eq = UIKit.Button(card.transform, "Equip", o.active ? (S ? S.buttonGrey : null) : (S ? S.buttonGreen : null), o.active ? "Unequip" : "Equip", 22, () => G.SetActive(owned, !owned.active));
                ((RectTransform)eq.transform).Place(new Vector2(0, 0), new Vector2(10, 84), new Vector2(150, 62));
                var ride = UIKit.Button(card.transform, "Ride", isRide ? (S ? S.buttonGrey : null) : (S ? S.buttonBlue : null), isRide ? "Riding" : "Ride", 22, () => G.SetRidePet(isRide ? null : owned));
                ((RectTransform)ride.transform).Place(new Vector2(1, 0), new Vector2(-10, 84), new Vector2(150, 62));
                var sell = UIKit.Button(card.transform, "Sell", S ? S.buttonRed : null, "Sell " + Fmt.Cash(G.SellValue(o)), 20, () =>
                    Confirm("Sell " + cfg.displayName + "?", "This pet will leave your collection.", Fmt.Cash(G.SellValue(owned)), () => G.Sell(owned)));
                ((RectTransform)sell.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(300, 62));
            }
        }

        void RefreshPen()
        {
            UIKit.Clear(penContent);
            UIKit.Text(penContent, "Hdr", $"Active {G.ActiveCount}/{G.PenCapacity}   ·   Income {Fmt.Cash(G.IncomePerSecond())}/s   ·   Carrying {G.Data.securedCatches.Count}", 30, new Color(0.2f, 0.2f, 0.25f), TextAnchor.MiddleCenter, false).Layout(60);
            if (G.Data.securedCatches.Count > 0)
            {
                UIKit.Button(penContent, "Deposit", S ? S.buttonOrange : null, $"Deposit {G.Data.securedCatches.Count} pets", 30, () =>
                {
                    var pen = FindFirstObjectByType<PenStation>();
                    if (pen && PlayerController.I && Vector3.Distance(pen.transform.position, PlayerController.I.transform.position) < pen.radius + 2) ShowDeposit(G.DepositAll());
                    else { WorldMap.I?.TeleportHome(); CloseAll(); Toast("GO TO YOUR PEN TO DEPOSIT"); }
                }).Layout(96);
            }
            double cc = G.NextCapacityCost;
            var r1 = Row(penContent, 150, Color.white);
            UIKit.Text(r1.transform, "T", $"<b>Upgrade Pen</b>\n{G.PenCapacity} active pets" + (cc >= 0 ? $"  →  {G.Eco.penCapacity[Mathf.Min(G.Data.penCapacityLevel + 1, G.Eco.penCapacity.Length - 1)]}" : " (MAX)"), 30, Color.white, TextAnchor.MiddleLeft).rectTransform.Stretch(30, 10, 300, 10);
            RowButton(r1, cc >= 0 ? Fmt.Cash(cc) : "MAX", S ? S.buttonGreen : null, () => { G.UpgradeCapacity(); RefreshPen(); }).interactable = cc >= 0;
            UIKit.Button(penContent, "Manage", S ? S.buttonBlue : null, "Manage pets (Active / Stored / Ride)", 30, () => { indexTab = false; OpenPanel(PanelId.Collection); }).Layout(96);
            UIKit.Button(penContent, "Best", S ? S.buttonOrange : null, "Equip Best", 30, () => { G.EquipBest(); RefreshPen(); }).Layout(96);
        }


        RectTransform shopContent;

        /// <summary>
        /// The original's Shop sells Robux products (2X Money, cash packs, Luck). Offline here they map to
        /// rewarded-ad placeholders (AdService) instead of Robux; auras have their own shop.
        /// </summary>
        void RefreshShop()
        {
            UIKit.Clear(shopContent);
            void Item(string title, string desc, string btn, Color col, System.Action buy)
            {
                var row = Row(shopContent, 130, Color.white);
                var sw = UIKit.Image(row.transform, "Swatch", S && S.joystickKnob ? S.joystickKnob : S ? S.circle : null, col);
                sw.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(90, 90)); sw.rectTransform.pivot = new Vector2(0, 0.5f);
                UIKit.Text(row.transform, "T", $"<b>{title}</b>\n<size=24>{desc}</size>", 30, Color.white, TextAnchor.MiddleLeft).rectTransform.Stretch(136, 6, 300, 6);
                RowButton(row, btn, S ? S.buttonGreen : null, () => { buy(); RefreshShop(); });
            }
            string luck = G.LuckActive ? $"Active: {Fmt.Time(G.Data.luckBoostUntilUnix - TimeUtil.Now)} left" : "x2 mutation chances, Fuse 50% → 75%, 10 min";
            Item("Luck Boost", luck, "Watch ad", new Color(0.45f, 1f, 0.45f), () => AdService.ShowRewarded("luck_boost", () => G.ActivateLuck(600)));
            string money = G.IncomeBoostActive ? $"Active: {Fmt.Time(G.Data.incomeBoostUntilUnix - TimeUtil.Now)} left" : "Pen income x2 for 5 min";
            Item("2X Money", money, "Watch ad", new Color(0.4f, 0.9f, 0.4f), () => AdService.ShowRewarded("income_boost", () => G.ActivateIncomeBoost(300)));
            double pack = System.Math.Max(500, System.Math.Floor(G.IncomePerSecond(true) * 600));
            Item("Cash Pack", $"+{Fmt.Cash(pack)} (10 min of income)", "Watch ad", new Color(1f, 0.85f, 0.3f), () => AdService.ShowRewarded("cash_pack", () => G.AddCash(pack, "shop_pack")));
            Item("Aura Shop", "Stamina multipliers x1.5 – x4", "Open", new Color(0.7f, 0.5f, 1f), () => OpenPanel(PanelId.Auras));
            // UX doc: the free reward sits at the bottom, a treat for scrolling through the shop
            long wait = G.Data.freeGiftAtUnix - TimeUtil.Now;
            double gift = System.Math.Max(200, System.Math.Floor(G.IncomePerSecond(true) * 120));
            Item("FREE GIFT", wait > 0 ? $"Next gift in {Fmt.Time(wait)}" : $"+{Fmt.Cash(gift)} for scrolling down!", wait > 0 ? "Wait" : "FREE", new Color(1f, 0.85f, 0.25f), () =>
            {
                if (G.Data.freeGiftAtUnix > TimeUtil.Now) return;
                G.Data.freeGiftAtUnix = TimeUtil.Now + 600;
                G.AddCash(gift, "free_gift");
                Toast("Free gift: +" + Fmt.Cash(gift));
            });
        }



        // =====================================================================================
        // POPUPS
        // =====================================================================================
        /// <summary>UX doc: windows sit in the right part of the screen, smaller, so an MREC fits on the left and a banner at the bottom.</summary>
        public static void AdSafe(RectTransform win, Vector2 size)
        {
            win.anchorMin = win.anchorMax = new Vector2(1f, 0.5f);
            win.pivot = new Vector2(1f, 0.5f);
            win.sizeDelta = size;
            win.anchoredPosition = new Vector2(-28f, 52f);
            win.localScale = Vector3.one * Mathf.Min(0.92f, 900f / size.x, 690f / (size.y + 60f));   // about the right half of the screen
        }

        RectTransform Popup(string title, Vector2 size, bool adSafe = false)
        {
            var dim = UIKit.Image(popupRoot, "Popup", null, new Color(0, 0, 0, 0.6f), true);
            dim.rectTransform.Stretch();
            var win = UIKit.Image(dim.transform, "Window", ES("frame_white_shop"), new Color(0.88f, 0.91f, 0.98f), true);
            win.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, size); win.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            win.rectTransform.localScale = Vector3.one * Mathf.Min(1f, 790f / (size.y + 40f));   // tall windows still fit the 900-high canvas
            if (adSafe) { AdSafe(win.rectTransform, size); adPopup = dim.gameObject; }
            var head = UIKit.Image(win.transform, "Header", ES("frame_purplel_shop"), Color.white);
            head.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 30), new Vector2(size.x - 120, 88));
            var ht = UIKit.Text(head.transform, "Title", title, 40, Color.white); ht.rectTransform.Stretch(10, 2, 10, 2); ht.fontStyle = FontStyle.Bold;
            if (InputHub.I) InputHub.I.BlockGameplay = true;
            return win.rectTransform;
        }

        void ClosePopup(RectTransform win)
        {
            Destroy(win.parent.gameObject);
            if (InputHub.I) InputHub.I.BlockGameplay = openPanel != PanelId.None || popupRoot.childCount > 1;
        }

        Button PopupButton(RectTransform w, string label, Sprite sprite, float x, Action onClick, float width = 300)
        {
            var b = UIKit.Button(w, label, sprite, label, 32, () => onClick());
            ((RectTransform)b.transform).Place(new Vector2(0.5f, 0), new Vector2(x, 32), new Vector2(width, 104));
            return b;
        }

        public void Confirm(string title, string body, string confirmLabel, Action onConfirm)
        {
            var w = Popup(title, new Vector2(840, 460));
            UIKit.Text(w, "Body", body, 30, new Color(0.2f, 0.2f, 0.25f), TextAnchor.MiddleCenter, false).rectTransform.Stretch(40, 140, 40, 80);
            PopupButton(w, confirmLabel, S ? S.buttonGreen : null, 170, () => { ClosePopup(w); onConfirm?.Invoke(); }, 280);
            PopupButton(w, "Cancel", S ? S.buttonRed : null, -170, () => ClosePopup(w), 280);
        }

        void ShowOfflinePopup()
        {
            // like the reference: blue title bar (chest + "Welcome Back!" + red X), "OFFLINE EARNINGS:", chest + big amount,
            // purple "Claim x3" (rewarded ad) and green "Claim!"
            var dim = UIKit.Image(popupRoot, "Popup", null, new Color(0, 0, 0, 0.6f), true); dim.rectTransform.Stretch();
            var w = UIKit.Image(dim.transform, "Window", ES("frame_blue_shop"), new Color(0.2f, 0.25f, 0.42f, 0.97f), true).rectTransform;
            w.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(860, 560)); w.pivot = new Vector2(0.5f, 0.5f);
            if (InputHub.I) InputHub.I.BlockGameplay = true;
            var bar = UIKit.Image(w, "Bar", ES("frame_blue_shop"), new Color(0.35f, 0.75f, 1f), false).rectTransform;
            bar.Anchor(0, 1, 1, 1, new Vector2(0.5f, 1)); bar.sizeDelta = new Vector2(-12, 104); bar.anchoredPosition = new Vector2(0, -6);
            var chestIc = UIKit.Image(bar, "Icon", ES("ic_money_reward"), Color.white); chestIc.preserveAspect = true;
            chestIc.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(96, 96));
            var tt = Outlined(bar, "Title", "Welcome Back!", 50, Color.white, TextAnchor.MiddleLeft, 4f); tt.rectTransform.Stretch(122, 0, 110, 0);
            EggClose(bar, () => { G.ClaimOffline(false); ClosePopup(w); }).Place(new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(84, 88));
            Outlined(w, "Label", "OFFLINE EARNINGS:", 40, Color.white, TextAnchor.MiddleCenter, 3f).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(760, 56));
            var chest = UIKit.Image(w, "Chest", ES("ic_money_reward"), Color.white); chest.preserveAspect = true;
            chest.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-170, -10), new Vector2(230, 200));
            Outlined(w, "Amount", Fmt.Cash(G.OfflineReward), 76, new Color(1f, 0.8f, 0.2f), TextAnchor.MiddleLeft, 4f).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(150, -10), new Vector2(420, 110));
            Outlined(w, "Away", $"away {Fmt.Time(G.OfflineSeconds)}", 24, new Color(0.8f, 0.88f, 1f), TextAnchor.MiddleLeft, 2f).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(150, -72), new Vector2(420, 34));
            var x3 = UIKit.Button(w, "ClaimX3", ES("btn_purple"), "", 0, () => AdService.ShowRewarded("offline_x3", () => { G.ClaimOffline(3); ClosePopup(w); }));
            ((RectTransform)x3.transform).Place(new Vector2(0.5f, 0), new Vector2(-200, 30), new Vector2(370, 104));
            var adI = UIKit.Image(x3.transform, "Ad", ES("ic_ads"), Color.white); adI.preserveAspect = true; adI.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(60, 60));
            Outlined(x3.transform, "T", "Claim x3", 40, Color.white, TextAnchor.MiddleCenter, 3f).rectTransform.Stretch(70, 0, 10, 0);
            var cl = UIKit.Button(w, "Claim", ES("btn_green"), "", 0, () => { G.ClaimOffline(false); ClosePopup(w); });
            ((RectTransform)cl.transform).Place(new Vector2(0.5f, 0), new Vector2(200, 30), new Vector2(370, 104));
            Outlined(cl.transform, "T", "Claim!", 42, Color.white, TextAnchor.MiddleCenter, 3f).rectTransform.Stretch();
            x3.gameObject.AddComponent<Pulse>();
        }

        /// <summary>
        /// Revive bar like the reference: a compact strip at the top (heart countdown ring, "Keep riding!", green
        /// Revive FREE button; a rewarded ad once the free ones are used). When the ring runs out you go home.
        /// </summary>
        void ShowRevive()
        {
            var dim = UIKit.Image(popupRoot, "Revive", null, new Color(0.05f, 0.04f, 0.1f, 0.72f), true);
            dim.rectTransform.Stretch();
            if (InputHub.I) InputHub.I.BlockGameplay = true;
            bool done = false;
            void Close() { done = true; if (dim) Destroy(dim.gameObject); if (InputHub.I) InputHub.I.BlockGameplay = openPanel != PanelId.None; }

            // left: ad slot (MREC placeholder for the ad SDK)
            var ad = UIKit.Image(dim.transform, "AdSlot", ES("frame_popup_bg2"), new Color(0.12f, 0.12f, 0.16f, 0.95f));
            ad.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-330, 30), new Vector2(460, 384));
            UIKit.Text(ad.transform, "T", "AD\n<size=22>MREC 300x250</size>", 46, new Color(1, 1, 1, 0.45f)).rectTransform.Stretch();

            // right: revive card
            var card = UIKit.Image(dim.transform, "Card", ES("frame_blue_shop"), new Color(0.3f, 0.36f, 0.62f, 0.98f), true);
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(300, 30), new Vector2(560, 560));
            var head = UIKit.Image(card.transform, "Head", ES("frame_purplel_shop"), Color.white);
            head.rectTransform.Anchor(0, 1, 1, 1, new Vector2(0.5f, 1)); head.rectTransform.sizeDelta = new Vector2(-12, 96); head.rectTransform.anchoredPosition = new Vector2(0, -6);
            Outlined(head.transform, "Title", "Revive", 54, Color.white, TextAnchor.MiddleCenter, 4f).rectTransform.Stretch();
            Outlined(card.transform, "Q", "Revive and keep riding?", 32, Color.white, TextAnchor.MiddleCenter, 2.5f).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(520, 48));
            // revive icon (generated with the local ComfyUI; a drawn heart if the file is missing), in its own space between the question and the button
            var revIcon = Resources.Load<Sprite>("UI/Generated/ic_revive");
            var glow = UIKit.Image(card.transform, "Glow", S ? S.circle : null, new Color(1f, 0.85f, 0.5f, 0.28f));
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -272), new Vector2(180, 180)); glow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            if (revIcon)
            {
                var ic = UIKit.Image(card.transform, "Icon", revIcon, Color.white); ic.preserveAspect = true;
                ic.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -272), new Vector2(180, 160)); ic.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                ic.gameObject.AddComponent<Pulse>();
            }
            else
            {
                var heart = Outlined(card.transform, "Heart", "♥", 120, new Color(1f, 0.28f, 0.45f), TextAnchor.MiddleCenter, 4f);
                heart.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -272), new Vector2(150, 150)); heart.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                heart.gameObject.AddComponent<Pulse>();
            }
            // rewarded-ad revive button
            var rev = UIKit.Button(card.transform, "Ads", ES("btn_purple"), "", 0, () =>
            {
                if (done) return;
                AdService.ShowRewarded("revive", () => { Close(); R.Revive(); });
            });
            ((RectTransform)rev.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 82), new Vector2(300, 96));
            var ai = UIKit.Image(rev.transform, "Ad", ES("ic_ads"), Color.white); ai.preserveAspect = true; ai.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(62, 62));
            Outlined(rev.transform, "T", "Ads", 44, Color.white, TextAnchor.MiddleCenter, 3f).rectTransform.Stretch(80, 0, 10, 0);
            rev.gameObject.AddComponent<Pulse>();
            // "No thanks!" fades in after 2 s
            var no = UIKit.Button(card.transform, "NoThanks", null, "No thanks!", 28, () => { if (done) return; Close(); AdService.ShowInterstitial("revive_declined", () => R.DeclineRevive()); }, new Color(0, 0, 0, 0));
            ((RectTransform)no.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(260, 50));
            no.Label().color = new Color(0.8f, 0.82f, 0.92f);
            no.gameObject.SetActive(false);
            StartCoroutine(ShowLater(no.gameObject, 2f));
        }

        System.Collections.IEnumerator ReviveCountdown(Image ring, System.Func<bool> done, System.Action timeout)
        {
            const float T = 8f;
            for (float t = 0; t < T; t += Time.unscaledDeltaTime)
            {
                if (done() || !ring) yield break;
                ring.fillAmount = 1f - t / T;
                yield return null;
            }
            if (!done()) timeout();
        }

        /// <summary>No Run Over screen (user): straight home, with a short note about what you caught.</summary>
        void ShowResults(string reason)
        {
            int n = R.RunCatches.Count;
            R.GoHome();
            SetRunMode(false);
            if (n > 0) Toast($"{n} monster{(n > 1 ? "s" : "")} in your hotbar: put them in your pen!");
        }

        public void ShowDeposit(List<OwnedDino> moved)
        {
            if (moved == null || moved.Count == 0) { Toast("Nothing to deposit"); return; }
            var w = Popup(moved.Count == 1 ? "IN YOUR PEN!" : $"{moved.Count} PETS IN YOUR PEN!", new Vector2(980, 640));
            var sr = UIKit.ScrollList(w, "List", true, new Vector2(200, 220), out var content);
            ((RectTransform)sr.transform).Stretch(30, 150, 30, 80);
            foreach (var o in moved)
            {
                var cfg = G.database.GetDino(o.dinoId);
                if (!cfg) continue;
                var card = UIKit.Image(content, "C", S ? S.frameItem : null, Color.Lerp(new Color(0.5f, 0.55f, 0.7f), RarityInfo.Color(cfg.rarity), 0.45f));
                var ic = UIKit.Image(card.transform, "I", cfg.icon, VariantInfo.Tint(o.variant)); ic.preserveAspect = true;
                ic.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(140, 120));
                UIKit.Text(card.transform, "T", $"{PetName(cfg, o)}\n<size=20>{(o.active ? "<color=#7CFC8A>ACTIVE</color>" : "<color=#BBBBBB>STORED</color>")}</size>", 20, Color.white).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(196, 80));
            }
            PopupButton(w, "OK", S ? S.buttonGreen : null, -170, () => ClosePopup(w), 280);
            PopupButton(w, "Manage", S ? S.buttonBlue : null, 170, () => { ClosePopup(w); indexTab = false; OpenPanel(PanelId.Collection); }, 280);
        }

        public void ShowAdOverlay(float seconds, Action done)
        {
            var dim = UIKit.Image(popupRoot, "Ad", null, new Color(0, 0, 0, 0.92f), true);
            dim.rectTransform.Stretch();
            UIKit.Text(dim.transform, "T", "Simulated rewarded ad...\n(placeholder - no ad SDK)", 40, Color.white).rectTransform.Stretch();
            StartCoroutine(AdRoutine(dim.gameObject, seconds, done));
        }

        System.Collections.IEnumerator AdRoutine(GameObject go, float seconds, Action done)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Destroy(go);
            done?.Invoke();
        }

        // =====================================================================================
        // FEEDBACK
        // =====================================================================================
        public void Toast(string msg) { toastText.text = msg; toastTimer = 2.4f; }

        public void ShowBanner(string title, string sub, Color color, float time, Sprite icon = null)
        {
            bannerRt.gameObject.SetActive(true);
            // ribbon in the event colour (white lego sprite, so the tint is the exact colour)
            bannerRibbon.color = color;
            bannerTitle.text = title;
            bannerSub.text = sub;
            bannerSub.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            bannerRt.sizeDelta = new Vector2(820, string.IsNullOrEmpty(sub) ? 140 : 220);
            bannerIcon.sprite = icon;
            bannerIcon.enabled = icon;
            // only make room for the icon when there is one, so the text stays centred
            bannerSub.rectTransform.offsetMin = new Vector2(icon ? 150 : 30, 16);
            bannerTimer = time;
            bannerRt.localScale = Vector3.one * 0.6f;
        }

        RectTransform yoursCard; Image yoursIcon; Text yoursName; float yoursTimer;

        public void ShowTamed(DinosaurConfigSO cfg, DinoVariant v, PetSize s)
        {
            if (!yoursCard)
            {
                var card = UIKit.Image(fxRoot, "ItsYours", S ? S.rounded : null, new Color(0.18f, 0.55f, 0.25f, 0.95f));
                yoursCard = card.rectTransform;
                yoursCard.Place(new Vector2(0, 0.5f), new Vector2(24, 70), new Vector2(560, 170));   // big, left side (UX doc)
                yoursCard.localRotation = Quaternion.Euler(0, 0, 7f);
                var ol = card.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.55f, 1f, 0.45f); ol.effectDistance = new Vector2(3, -3);
                yoursIcon = UIKit.Image(yoursCard, "Icon", null, Color.white); yoursIcon.preserveAspect = true;
                yoursIcon.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(150, 150)); yoursIcon.rectTransform.pivot = new Vector2(0, 0.5f);
                var t = UIKit.Text(yoursCard, "T", "IT'S YOURS!", 64, Color.white, TextAnchor.MiddleLeft);
                t.rectTransform.Place(new Vector2(0, 1), new Vector2(170, -6), new Vector2(390, 84)); t.rectTransform.pivot = new Vector2(0, 1); t.fontStyle = FontStyle.Bold;
                yoursName = UIKit.Text(yoursCard, "N", "", 28, new Color(0.85f, 1f, 0.85f), TextAnchor.MiddleLeft);
                yoursName.rectTransform.Place(new Vector2(0, 0), new Vector2(170, 10), new Vector2(390, 74)); yoursName.rectTransform.pivot = new Vector2(0, 0);
            }
            string vt = v != DinoVariant.Normal ? v.ToString().ToUpper() + " " : "";
            yoursIcon.sprite = cfg.icon; yoursIcon.enabled = cfg.icon;
            int caught = R ? R.RunCatches.Count : 1;
            yoursName.text = $"{vt}{SizeInfo.Label(s)}<color=#{RarityInfo.Hex(cfg.rarity)}>{cfg.displayName}</color>\n<size=34><b>{caught} CAUGHT</b></size>";
            yoursCard.gameObject.SetActive(true);
            yoursCard.localScale = Vector3.one * 0.5f;
            yoursTimer = 2.5f;
            return;
        }

        void TickYours()
        {
            if (!yoursCard || !yoursCard.gameObject.activeSelf) return;
            yoursTimer -= Time.unscaledDeltaTime;
            yoursCard.localScale = Vector3.Lerp(yoursCard.localScale, Vector3.one, 12f * Time.unscaledDeltaTime);
            if (yoursTimer <= 0) yoursCard.gameObject.SetActive(false);
        }

        void ShowTamedOld(DinosaurConfigSO cfg, DinoVariant v, PetSize s)
        {
            string vtxt = v != DinoVariant.Normal ? v.ToString().ToUpper() + " " : "";
            ShowBanner("IT'S YOURS!", $"{vtxt}{SizeInfo.Label(s)}{cfg.displayName}\n<size=24><color=#{RarityInfo.Hex(cfg.rarity)}>{cfg.rarity}</color> · {Fmt.Cash(cfg.baseIncomePerSecond * PetValue.Multiplier(s, v))}/s</size>",
                Color.Lerp(new Color(1f, 0.5f, 0.75f), RarityInfo.Color(cfg.rarity), 0.35f), 1.8f, cfg.icon);
        }

        void RunMessage(string text, Color c) { runMsg.text = text; runMsg.color = c; runMsgTimer = 1.5f; }

        public void FloatText(Vector3 world, string text, Color color)
        {
            var cam = Camera.main;
            if (!cam) return;
            var t = UIKit.Text(fxRoot, "Float", text, 40, color);
            t.rectTransform.sizeDelta = new Vector2(400, 60);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(fxRoot, cam.WorldToScreenPoint(world), null, out var local);
            t.rectTransform.anchoredPosition = local;
            StartCoroutine(FloatRoutine(t));
        }

        System.Collections.IEnumerator FloatRoutine(Text t)
        {
            float a = 0;
            var start = t.rectTransform.anchoredPosition;
            while (a < 1f)
            {
                a += Time.deltaTime / 0.9f;
                t.rectTransform.anchoredPosition = start + Vector2.up * 120 * a;
                var c = t.color; c.a = 1 - a; t.color = c;
                yield return null;
            }
            Destroy(t.gameObject);
        }

        public void SetTrainingStation(MachineStation st) { TrainingStation = st; }

        public void SetTutorial(string text)
        {
            bool blocked = openPanel != PanelId.None || petsSideOpen || (popupRoot && popupRoot.childCount > 0);
            bool show = !string.IsNullOrEmpty(text) && !blocked;
            if (tutorialBox.gameObject.activeSelf != show) tutorialBox.gameObject.SetActive(show);
            if (show && tutorialText.text != text)
            {
                tutorialText.text = text;
                tutorialBox.sizeDelta = new Vector2(Mathf.Clamp(tutorialText.preferredWidth + 60f, 320f, 900f), 46f);
            }
            tutorialBox.anchoredPosition = new Vector2(0, R && R.IsBusy ? -150 : -84);
        }

        void UpdateProgress(WorldMap map)
        {
            if (!map || map.zones.Count == 0) return;
            if (R && R.State == RunState.Home && runRoot.gameObject.activeSelf) { SetRunMode(false); return; }
            float start = map.zones[0].zMin, end = map.zones[map.zones.Count - 1].zMax;
            float w = progressRoot.rect.width;
            if (!progressBuilt)
            {
                progressBuilt = true;
                foreach (var z in map.zones)
                {
                    float x = (z.zMin - start) / (end - start) * w;
                    float zw = (z.zMax - z.zMin) / (end - start) * w;
                    int zi = map.zones.IndexOf(z);
                    var tile = UIKit.Image(progressRoot, "Z", LS("frame_unlocked"), new Color(0.12f, 0.12f, 0.15f));
                    tile.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(x + 1, 0), new Vector2(zw - 2, 42)); tile.rectTransform.pivot = new Vector2(0, 0.5f);
                    var art = UIKit.Image(tile.transform, "Art", LS("frame_env_forest"), EraTint[zi % EraTint.Length]);
                    art.rectTransform.Stretch(2, 2, 2, 2);
                    var nm = UIKit.Text(tile.transform, "N", z.config.displayName, 15, Color.white); nm.fontStyle = FontStyle.Bold;
                    nm.rectTransform.Stretch(1, 1, 1, 1);
                }
                playerMarker.SetAsLastSibling();
            }
            float pz = PlayerController.I ? PlayerController.I.transform.position.z : start;
            playerMarker.anchoredPosition = new Vector2(Mathf.Clamp01((pz - start) / (end - start)) * w, 0);
        }

        void SetRunMode(bool running)
        {
            progressBuilt = false;
            if (progressRoot) foreach (Transform c in progressRoot) if (c != playerMarker) Destroy(c.gameObject);
            trayCount = -1;
            runRoot.gameObject.SetActive(running);
            // like the original: stamina/cash pills and the hotbar stay on screen during runs
            foreach (Transform c in hudRoot)
            {
                if (c.name == "Tutorial" || c.name == "Hidden" || c.name == "TopNotice") continue;
                bool always = c.name == "StaminaPill" || c.name == "CashPill" || c.name == "Hotbar";
                if (c.name == "PetsSide") { c.gameObject.SetActive(!running && petsSideOpen); continue; }
                c.gameObject.SetActive(always || !running);
            }
            if (running) CloseAll();
            // keep the tutorial hint clear of the run HUD (distance pill + zone label at the top)
            if (tutorialBox) tutorialBox.anchoredPosition = new Vector2(0, running ? -150 : -84);
            RefreshHud();
        }

        // =====================================================================================
        // TICK
        // =====================================================================================
        /// <summary>GOAL panel like the original: the next progression step with a progress bar.</summary>
        string tutorialGoal;

        void RefreshGoal()
        {
            if (goalText == null) return;
            if (!string.IsNullOrEmpty(tutorialGoal)) { goalText.text = tutorialGoal; goalBar.gameObject.SetActive(false); return; }
            var m1 = G.database.machines.Count > 0 ? G.database.machines[0] : null;
            bool hasMachine = m1 && G.HasMachine(m1.machineId);
            if (G.Data.dinosaurs.Count == 0 && G.Data.securedCatches.Count == 0)
            { goalText.text = "Catch a monster for your pen"; goalBar.gameObject.SetActive(false); }
            else if (G.Data.securedCatches.Count > 0)
            { goalText.text = "Put it in your pen"; goalBar.gameObject.SetActive(false); }
            else if (!hasMachine && m1)
            {
                goalText.text = "Buy your first Monster Machine";
                goalBar.gameObject.SetActive(true);
                goalFill.fillAmount = Mathf.Clamp01((float)(G.Data.cash / m1.unlockCost));
                goalBarText.text = $"{Fmt.Cash(System.Math.Min(G.Data.cash, m1.unlockCost))} / {Fmt.Cash(m1.unlockCost)}";
            }
            else
            {
                goalText.text = "Tame bigger monsters in the canyon!\n<size=16>Train on your Monster Machine for more Stamina</size>";
                goalBar.gameObject.SetActive(false);
            }
        }

        void RefreshHud()
        {
            if (!G) return;
            var d = G.Data;
            levelText.text = d.playerLevel.ToString();
            xpFill.fillAmount = (float)(d.xp / Math.Max(1, G.XpToNext(d.playerLevel)));
            cashText.text = Fmt.Cash(d.cash);
            incomeText.text = "+" + Fmt.Cash(G.IncomePerSecond()) + "/s";
            staminaHudText.text = Fmt.Num(G.Stamina);
            RefreshGoal();
            if (indexBadge) { int ic = G.IndexClaimableCount; indexBadge.gameObject.SetActive(ic > 0); var bt = indexBadge.GetComponentInChildren<Text>(); if (bt) bt.text = ic > 9 ? "9+" : ic.ToString(); }
            if (shopBadge) shopBadge.gameObject.SetActive(!G.LuckActive);
            HerdSpawner.I?.RefreshLabels();
        }

        void Update()
        {
            if (!G) return;
            TickYours();
            TickAdSlots();
            TickWarn();
            TickTopNotice();
            if (InputHub.I && InputHub.I.RidePressed) ToggleHomeRide();
            var hs = HerdSpawner.I;
            if (hs && meteorText != null)
            {
                meteorText.text = hs.MeteorActive ? "<color=#FF8A3D>NOW " + Fmt.Time(hs.MeteorIn) + "</color>" : "in " + Fmt.Time(hs.MeteorIn);
                herdText.text = "Reset in " + Fmt.Time(hs.ResetIn);
            }
            var map = WorldMap.I;
            bool running = R && R.IsBusy;
            if (!running && R && R.State == RunState.Home && runRoot.gameObject.activeSelf) SetRunMode(false);   // any way home (My pen, revive decline, teleport) restores the home HUD

            if (map) zoneText.text = map.CurrentZoneIndex >= 0 ? map.zones[map.CurrentZoneIndex].config.displayName : "Home";
            boostText.text = G.EquippedAura.staminaMultiplier > 1f ? $"x{G.EquippedAura.staminaMultiplier:0.##} aura" : "";
            if (G.IncomeBoostActive) incomeText.text += "  x2 " + Fmt.Time(G.Data.incomeBoostUntilUnix - TimeUtil.Now);

            if (!running)
            {
                RefreshHotbar();
                int carry = G.Data.securedCatches.Count;
                if (carryBox.gameObject.activeSelf) carryBox.gameObject.SetActive(false);   // no carry text bar (the hotbar shows it)
                if (carry > 0)
                {
                    var h = G.Held; var hc = h != null ? G.database.GetDino(h.dinoId) : null;
                    carryText.text = hc ? $"Holding {SizeInfo.Label(h.size)}{hc.displayName}  ·  WALK INTO YOUR PEN TO PLACE IT" : $"Carrying {carry} pet{(carry > 1 ? "s" : "")}  ·  GO TO YOUR PEN";
                }
                bool training = TrainingStation && TrainingStation.Training;
                if (trainBox.gameObject.activeSelf) trainBox.gameObject.SetActive(false);   // no text box: the Stop button + stamina pops say it
                if (training) trainText.text = $"Training on {TrainingStation.config.displayName}\n<size=22>Move or tap Stop to leave</size>";
            }

            var cur = InteractionSystem.I ? InteractionSystem.I.Current : null;
            bool showInteract = cur && !running && openPanel == PanelId.None && !petsSideOpen && !(TrainingStation && TrainingStation.Training);   // panels on top: no buttons poking through
            if (interactBtn.gameObject.activeSelf != showInteract) interactBtn.gameObject.SetActive(showInteract);
            if (showInteract) interactText.text = cur.Prompt;
            TickAdUpgrade(showInteract ? cur : null);

            // jump button
            if (R)
            {
                Color c = Color.white;
                bool flying = R.State == RunState.Airborne;
                if (R.State == RunState.Riding) { jumpText.text = "JUMP"; c = new Color(0.8f, 1f, 0.8f, 1f); }
                else if (flying) { jumpText.text = ""; c = new Color(0.8f, 0.92f, 1f, 1f); }
                else jumpText.text = "JUMP";
                jumpImg.color = c;
                jumpImg.rectTransform.localEulerAngles = new Vector3(0, 0, flying ? 180f : 0f);
            }

            if (running)
            {
                timerText.text = $"{R.Distance:0} m";
                timerText.color = Color.white;
                string zone = map && map.CurrentZoneIndex >= 0 ? map.zones[map.CurrentZoneIndex].config.displayName : "";
                runInfo.text = $"{zone}   ·   ⚡{Fmt.Num(G.Stamina)}";
                catchCount.text = $"{R.RunCatches.Count} SECURED";
                UpdateProgress(map);
                if (trayCount != R.RunCatches.Count)
                {
                    trayCount = R.RunCatches.Count;
                    UIKit.Clear(trayRoot);
                    trayTitle.text = "";   // the green "N SECURED" counter already shows this
                    for (int i = Mathf.Max(0, trayCount - 12); i < trayCount; i++)
                    {
                        var o = R.RunCatches[i];
                        var cfg = G.database.GetDino(o.dinoId);
                        var cell = UIKit.Image(trayRoot, "C", S ? S.frameItem : null, Color.Lerp(Color.white, cfg ? RarityInfo.Color(cfg.rarity) : Color.white, 0.4f));
                        var ic = UIKit.Image(cell.transform, "I", cfg ? cfg.icon : null, VariantInfo.Tint(o.variant)); ic.preserveAspect = true; ic.rectTransform.Stretch(6, 6, 6, 6);
                    }
                }
                var m = R.Mount;
                bool hasMount = m && R.State == RunState.Riding;
                mountName.gameObject.SetActive(false);   // the original shows only the steer hint while riding
                mountInfo.gameObject.SetActive(hasMount);
                staminaFill.transform.parent.gameObject.SetActive(false);   // shown by the green stamina donut beside the mount
                captureBar.gameObject.SetActive(false);   // taming shown by TameDonut ring
                if (hasMount)
                {
                    mountName.text = (m.IsStarter ? "Your " : m.Caught ? "Caught " : "Wild ") + SizeInfo.Label(m.Size) + m.Config.displayName;
                    mountInfo.text = "";   // less text (UX doc)
                    captureFill.fillAmount = Mathf.Clamp01(R.Capture01);
                    captureText.text = m.Caught ? "♥ CAUGHT!" : $"♥ CAPTURE {Mathf.FloorToInt(Mathf.Clamp01(R.Capture01) * 100)}%";
                }
                staminaFill.fillAmount = Mathf.Clamp01(R.Stamina01);
                staminaFill.color = Color.Lerp(new Color(1f, 0.3f, 0.25f), new Color(0.3f, 0.9f, 0.4f), R.Stamina01);
                staminaText.text = $"STAMINA {Mathf.CeilToInt(Mathf.Clamp01(R.Stamina01) * 100)}%";
                glideFill.transform.parent.gameObject.SetActive(false);
            }

            if (runMsgTimer > 0) { runMsgTimer -= Time.deltaTime; if (runMsgTimer <= 0) runMsg.text = ""; }
            if (toastTimer > 0) { toastTimer -= Time.deltaTime; if (toastTimer <= 0) toastText.text = ""; }
            if (bannerTimer > 0)
            {
                bannerTimer -= Time.unscaledDeltaTime;
                bannerRt.localScale = Vector3.Lerp(bannerRt.localScale, Vector3.one, 12f * Time.unscaledDeltaTime);
                if (bannerTimer <= 0) bannerRt.gameObject.SetActive(false);
            }
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && openPanel != PanelId.None) CloseAll();
        }
    }
}
