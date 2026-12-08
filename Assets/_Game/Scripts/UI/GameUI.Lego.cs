using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RideADino
{
    /// <summary>
    /// Original-style lego UI (sprites from the Break-An-Egg pack in Resources/UI/Lego):
    /// hotbar with the ride slot (Q), the pets side panel (paw button) and the Dino Index split by era.
    /// </summary>
    public partial class GameUI
    {
        static readonly Dictionary<string, Sprite> legoCache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, string> legoToEgg = new Dictionary<string, string>
        {
            {"ui_panel", "frame_bg_white"}, {"btn_buy", "btn_green"}, {"btn_on", "btn_green"}, {"btn_green_sq", "btn_green"},
            {"btn_yellow_sq", "btn_yellow"}, {"btn_red_sq", "btn_red"}, {"btn_red", "btn_red"}, {"btn_purple_sq", "btn_purple"},
            {"btn_close", "btn_close"}, {"btn_plus", "btn_plus_number"}, {"frame_unlocked", "frame_slot"}, {"frame_equipped", "frame_selected"},
            {"frame_selected", "frame_selected"}, {"frame_common", "frame_common"}, {"frame_uncommon", "frame_uncommon"}, {"frame_epic", "frame_epic"},
            {"frame_mythics", "frame_mythics"}, {"frame_cosmic", "frame_cosmic"}, {"ic_gift", "ic_gift"}, {"ic_shop", "ic_shop"}, {"ic_pets", "ic_pets"},
            {"ic_night", "ic_moon_round"}, {"ic_money1_reward", "ic_money1_reward"}, {"btn_gray", "frame_white_shop"}, {"home_card_frame", "frame_bg_white"},
        };
        static Sprite LS(string n)
        {
            if (!legoCache.TryGetValue(n, out var s) || !s)
            {
                s = legoToEgg.TryGetValue(n, out var e) ? ES(e) : null;   // Steal-an-Egg set first (user)
                if (!s) s = Resources.Load<Sprite>("UI/Lego/" + n);
                legoCache[n] = s;
            }
            return s;
        }

        /// <summary>Card frame per rarity, like the original's grey / green / blue / purple / orange cards.</summary>
        static Sprite RarityCard(Rarity r, out Color tint)
        {
            tint = Color.white;
            switch (r)
            {
                case Rarity.Common: return LS("frame_common");
                case Rarity.Uncommon: return LS("frame_uncommon");
                case Rarity.Epic: return LS("frame_epic");
                case Rarity.Mythic: return LS("frame_mythics");
                case Rarity.Cosmic: return LS("frame_cosmic");
                case Rarity.Rare: tint = new Color(0.42f, 0.7f, 1f); return LS("frame_common");
                case Rarity.Legendary: tint = new Color(1f, 0.68f, 0.22f); return LS("frame_common");
                default: tint = Color.Lerp(Color.white, RarityInfo.Color(r), 0.85f); return LS("frame_common");
            }
        }

        // ---------------------------------------------------------------- tutorial hand
        RectTransform tutHand;
        public RectTransform JumpButtonRect => jumpImg ? jumpImg.rectTransform : null;
        public RectTransform InteractButtonRect => interactBtn && interactBtn.gameObject.activeInHierarchy ? interactBtn.rectTransform : null;

        Image tutFrame; Text tutArrow;

        /// <summary>
        /// Tutorial highlight on the button to press, like the reference video: a glowing green square around it and a
        /// small white arrow bouncing above it (null hides it).
        /// </summary>
        readonly Image[] tutBars = new Image[4];
        public void PointHand(RectTransform target)
        {
            if (!tutHand)
            {
                tutHand = UIKit.Rect(safe, "TutorialHighlight");
                tutHand.anchorMin = tutHand.anchorMax = new Vector2(0.5f, 0.5f);
                tutFrame = UIKit.Image(tutHand, "Frame", null, new Color(0, 0, 0, 0));
                tutFrame.rectTransform.Stretch();
                // a glowing green border (not a filled box) so the button itself stays visible
                for (int i = 0; i < 0; i++)   // no green highlight (user): only the spotlight hole
                {
                    var bar = UIKit.Image(tutFrame.transform, "Bar" + i, null, new Color(0.45f, 1f, 0.3f, 0.9f)).rectTransform;
                    if (i == 0) bar.Anchor(0, 1, 1, 1, new Vector2(0.5f, 1));
                    else if (i == 1) bar.Anchor(0, 0, 1, 0, new Vector2(0.5f, 0));
                    else if (i == 2) bar.Anchor(0, 0, 0, 1, new Vector2(0, 0.5f));
                    else bar.Anchor(1, 0, 1, 1, new Vector2(1, 0.5f));
                    bar.sizeDelta = i < 2 ? new Vector2(0, 9) : new Vector2(9, 0); bar.anchoredPosition = Vector2.zero;
                    tutBars[i] = bar.GetComponent<Image>();
                }
                tutArrow = UIKit.Text(tutHand, "Arrow", "▼", 46, Color.white); tutArrow.fontStyle = FontStyle.Bold;
                tutArrow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 50), new Vector2(80, 60));
                foreach (var g in tutHand.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }
            bool show = target && target.gameObject.activeInHierarchy;
            if (tutHand.gameObject.activeSelf != show) tutHand.gameObject.SetActive(show);
            UpdateFocus(show ? target : null);
            if (!show) return;
            // target inside a window (e.g. the SHOP's aura price): spotlight + hand go above the panels
            if (target.IsChildOf(panelRoot) && focusRoot && focusRoot.GetSiblingIndex() < panelRoot.GetSiblingIndex())
            {
                int pi = panelRoot.GetSiblingIndex();
                focusRoot.SetSiblingIndex(pi); tutHand.SetSiblingIndex(pi);
            }
            Vector3 world = target.TransformPoint(target.rect.center);
            tutHand.anchoredPosition = (Vector2)safe.InverseTransformPoint(world);
            var size = Vector2.Scale(target.rect.size, target.lossyScale) / Mathf.Max(0.0001f, safe.lossyScale.x);
            tutHand.sizeDelta = size + new Vector2(24f, 24f);
            // keep it under the button so the button stays clickable, but above everything else around it
            if (target.parent == tutHand.parent)
            {
                int ti = target.GetSiblingIndex(), hi = tutHand.GetSiblingIndex();
                if (hi != ti - 1) tutHand.SetSiblingIndex(hi < ti ? ti - 1 : ti);
            }
            float t = Time.unscaledTime;
            foreach (var b in tutBars) if (b) b.color = new Color(0.45f, 1f, 0.3f, 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 3f)));
            tutArrow.rectTransform.anchoredPosition = new Vector2(0, 46f + Mathf.Abs(Mathf.Sin(t * 5f)) * 14f);
        }

        // ---------------------------------------------------------------- tutorial focus: dark screen with a hole
        RectTransform focusRoot;
        readonly Image[] focusParts = new Image[4];
        float focusAlpha;
        /// <summary>True while the tutorial spotlight is on (the tutorial slows time meanwhile).</summary>
        public bool FocusActive => focusRoot && focusRoot.gameObject.activeSelf && focusAlpha > 0.05f;

        /// <summary>
        /// Darkens the whole screen except a hole around the button to press; the dark parts block taps, so only
        /// that button (and its keyboard key) can be used. Fades in/out.
        /// </summary>
        void UpdateFocus(RectTransform target)
        {
            if (!focusRoot)
            {
                focusRoot = UIKit.Rect(safe, "TutorialFocus").Stretch();
                for (int i = 0; i < 4; i++)
                {
                    focusParts[i] = UIKit.Image(focusRoot, "Dark" + i, null, new Color(0, 0, 0, 0f), true);
                    focusParts[i].rectTransform.anchorMin = focusParts[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                }
                focusRoot.gameObject.SetActive(false);
            }
            bool riding = R && R.IsBusy;
            focusAlpha = Mathf.MoveTowards(focusAlpha, target ? (riding ? 0.95f : 0.7f) : 0f, Time.unscaledDeltaTime * 3.5f);   // 0.95 (linear colour space: ~75% darker)
            bool on = focusAlpha > 0.001f && (target || focusRoot.gameObject.activeSelf);
            if (focusRoot.gameObject.activeSelf != on) focusRoot.gameObject.SetActive(on);
            if (!on) return;
            foreach (var p in focusParts) { p.color = new Color(0, 0, 0, focusAlpha); p.raycastTarget = target && riding; }
            if (target)
            {
                // hole = the highlight frame around the button (in the safe area's local space)
                Vector2 c = safe.InverseTransformPoint(target.TransformPoint(target.rect.center));
                Vector2 s = Vector2.Scale(target.rect.size, target.lossyScale) / Mathf.Max(0.0001f, safe.lossyScale.x) + new Vector2(16f, 16f);
                lastHole = new Rect(c - s * 0.5f, s);
            }
            float W = safe.rect.width * 0.5f + 60f, H = safe.rect.height * 0.5f + 60f;   // half extents of the screen (local origin = centre)
            float x0 = lastHole.xMin, x1 = lastHole.xMax, y0 = lastHole.yMin, y1 = lastHole.yMax;
            void Part(int i, float ax, float bx, float ay, float by)
            {
                var rt = focusParts[i].rectTransform;
                rt.anchoredPosition = new Vector2((ax + bx) * 0.5f, (ay + by) * 0.5f);
                rt.sizeDelta = new Vector2(Mathf.Max(0, bx - ax), Mathf.Max(0, by - ay));
            }
            Part(0, -W, x0, -H, H);    // left
            Part(1, x1, W, -H, H);     // right
            Part(2, x0, x1, y1, H);    // above
            Part(3, x0, x1, -H, y0);   // below
            // dark layer goes right under the highlight + button; the hint line stays readable on top
            if (tutHand && tutHand.parent == focusRoot.parent)
            {
                int hi = tutHand.GetSiblingIndex(), fi = focusRoot.GetSiblingIndex();
                if (fi != hi - 1) focusRoot.SetSiblingIndex(fi < hi ? hi - 1 : hi);
            }
            if (tutorialBox && tutorialBox.parent != safe) tutorialBox.SetParent(safe, true);
            if (tutorialBox) tutorialBox.SetAsLastSibling();
        }
        Rect lastHole;

        static string Short(string name, int max) => name.Length <= max ? name : name.Substring(0, max) + ".";

        static Text Bold(Transform parent, string name, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = UIKit.Text(parent, name, text, size, color, align);
            t.fontStyle = FontStyle.Bold;
            var o = t.GetComponent<Outline>(); if (o) { o.effectColor = new Color(0, 0, 0, 0.9f); o.effectDistance = new Vector2(2.2f, -2.2f); }
            return t;
        }

        // =====================================================================================
        // HOTBAR: slot 1 = your ride pet (Q), then the pets you are carrying
        // =====================================================================================
        void RefreshHotbar()
        {
            if (!hotbarRoot) return;
            var list = G.Data.securedCatches;
            var ride = G.RidePet;
            bool homeRiding = PlayerController.I && PlayerController.I.HomeMount;
            string sig = list.Count + "|" + G.HeldInstanceId + "|" + ride?.instanceId + "|" + ride?.size + "|" + homeRiding;
            for (int i = 0; i < list.Count && i < 7; i++) sig += "|" + list[i].instanceId;
            if (sig == hotbarSig) return;
            hotbarSig = sig;
            UIKit.Clear(hotbarRoot);
            HotbarSlot(ride, true, homeRiding, () => ToggleHomeRide());
            for (int i = 0; i < 7; i++)
            {
                var d = i < list.Count ? list[i] : null;
                HotbarSlot(d, false, d != null && d.instanceId == G.HeldInstanceId, d == null ? (System.Action)null : () => { G.ToggleHold(d); AudioManager.I?.Play(SfxId.Click); });   // tap again: put it away
            }
        }

        void HotbarSlot(OwnedDino d, bool rideSlot, bool highlighted, System.Action onClick)
        {
            var cfg = d != null ? G.database.GetDino(d.dinoId) : null;
            var holder = UIKit.Rect(hotbarRoot, rideSlot ? "RideSlot" : "Slot");
            holder.sizeDelta = rideSlot ? new Vector2(112, 112) : new Vector2(86, 86);   // the ride slot is bigger: tap it to ride
            if (highlighted)
            {
                var hl = UIKit.Image(holder, "Glow", ES("frame_selected"), new Color(0.45f, 1f, 0.3f, 1f));
                hl.rectTransform.Stretch(-9, -9, -9, -9);
                holder.localScale = Vector3.one * 1.12f;
            }
            Color tint = new Color(0.25f, 0.27f, 0.32f, 0.55f);
            var sprite = cfg ? RarityCard(cfg.rarity, out tint) : LS("frame_unlocked");
            var frame = UIKit.Image(holder, "Frame", sprite, tint, true);
            frame.rectTransform.Stretch();
            if (cfg)
            {
                var ic = UIKit.Image(frame.transform, "Icon", cfg.icon, VariantInfo.Tint(d.variant)); ic.preserveAspect = true;
                ic.rectTransform.Stretch(6, 14, 6, 8);
                string tag = d.variant != DinoVariant.Normal ? d.variant.ToString().ToUpperInvariant() : d.size != PetSize.Normal ? SizeInfo.Label(d.size).Trim().ToUpperInvariant() : "";
                if (tag != "")
                {
                    var t = Bold(frame.transform, "Tag", tag, 13, d.variant != DinoVariant.Normal ? VariantInfo.Tint(d.variant) : Color.white, TextAnchor.UpperLeft);
                    t.rectTransform.Stretch(5, 50, 2, 3);
                }
                Bold(frame.transform, "Name", Short(cfg.displayName, rideSlot ? 10 : 8), rideSlot ? 20 : 17, Color.white).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(rideSlot ? 118 : 92, 26));
            }
            if (onClick != null)
            {
                var b = frame.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => onClick());
                frame.gameObject.AddComponent<ButtonPop>();
            }
        }

        /// <summary>Hotbar slot 1 / Q: ride your best (or picked) pet around the ranch, or put it away.</summary>
        public void ToggleHomeRide()
        {
            var p = PlayerController.I;
            if (!p || (R && R.IsBusy) || p.Mode != PlayerMode.Free) return;
            if (p.HomeMount) { p.DismountHome(); hotbarSig = null; return; }
            var ride = G.RidePet;
            var cfg = ride != null ? G.database.GetDino(ride.dinoId) : null;
            if (!cfg) { G.Warn("Requirements not met: catch a monster first"); return; }
            p.MountHome(cfg, ride.size, ride.variant);
            hotbarSig = null;
        }

        // =====================================================================================
        // PETS SIDE PANEL (paw button): Active / Stored list with Equip and Equip Best
        // =====================================================================================
        RectTransform petsSide, petsSideContent;
        Text petsSideHeader;
        bool petsSideOpen;

        void BuildPetsSide()
        {
            var bg = UIKit.Image(hudRoot, "PetsSide", ES("frame_blue_shop"), new Color(0.32f, 0.45f, 0.8f, 1f), true);
            bg.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-120, 70), new Vector2(620, 600));
            petsSide = bg.rectTransform;
            petsSideHeader = Bold(bg.transform, "Header", "", 34, Color.white, TextAnchor.MiddleLeft);
            petsSideHeader.rectTransform.Place(new Vector2(0, 1), new Vector2(24, -10), new Vector2(580, 56));
            var sr = UIKit.ScrollList(bg.transform, "List", false, Vector2.zero, out petsSideContent);
            ((RectTransform)sr.transform).Stretch(14, 104, 14, 70);
            var vl = petsSideContent.GetComponent<VerticalLayoutGroup>(); vl.spacing = 8; vl.padding = new RectOffset(4, 4, 4, 4);
            // ">" tab on the left edge closes it (like the original)
            var tab = UIKit.Button(bg.transform, "Collapse", LS("btn_red_sq"), ">", 34, TogglePetsSide);
            ((RectTransform)tab.transform).Place(new Vector2(0, 0.5f), new Vector2(-52, 0), new Vector2(50, 70));
            var best = UIKit.Button(bg.transform, "EquipBest", LS("btn_buy"), "Equip Best", 34, () => G.EquipBest());
            ((RectTransform)best.transform).Place(new Vector2(1, 0), new Vector2(-16, 12), new Vector2(330, 84));
            best.Label().fontStyle = FontStyle.Bold;
            bg.gameObject.SetActive(false);
        }

        void TogglePetsSide()
        {
            petsSideOpen = !petsSideOpen;
            petsSide.gameObject.SetActive(petsSideOpen);
            if (petsSideOpen && panelRoot && petsSide.parent != panelRoot) petsSide.SetParent(panelRoot, true);   // panels sit on top of the HUD
            RefreshPetsSide();
        }

        void RefreshPetsSide()
        {
            if (!petsSide || !petsSideOpen) return;
            UIKit.Clear(petsSideContent);
            var db = G.database;
            int stored = G.Data.dinosaurs.Count(o => !o.active);
            petsSideHeader.text = $"{G.ActiveCount}/{G.PenCapacity} Active   <size=22>{stored} stored</size>";
            var list = G.Data.dinosaurs.OrderByDescending(o => o.active).ThenByDescending(o => G.DinoIncome(o)).ToList();
            if (list.Count == 0)
                UIKit.Text(petsSideContent, "Empty", "No pets in your pen yet.\nCatch some and walk into your pen!", 26, new Color(0.85f, 0.85f, 0.9f), TextAnchor.MiddleCenter).Layout(140).GetComponent<RectTransform>().sizeDelta = new Vector2(0, 140);
            bool full = G.ActiveCount >= G.PenCapacity;
            foreach (var o in list)
            {
                var cfg = db.GetDino(o.dinoId);
                if (!cfg) continue;
                var owned = o;
                var row = UIKit.Image(petsSideContent, "Row", LS("frame_unlocked"), new Color(0.12f, 0.12f, 0.15f, 0.95f), true);
                row.Layout(96); row.rectTransform.sizeDelta = new Vector2(0, 96);
                var ic = UIKit.Image(row.transform, "Icon", cfg.icon, VariantInfo.Tint(o.variant)); ic.preserveAspect = true;
                ic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(80, 80));
                Bold(row.transform, "Name", cfg.displayName, 25, Color.white, TextAnchor.UpperLeft).rectTransform.Place(new Vector2(0, 1), new Vector2(100, -6), new Vector2(260, 32));
                string tag = (o.variant != DinoVariant.Normal ? $"<color=#{ColorUtility.ToHtmlStringRGB(VariantInfo.Tint(o.variant))}>{o.variant.ToString().ToUpper()}</color> " : "") + (o.size != PetSize.Normal ? $"<color=#FFD54A>{SizeInfo.Label(o.size).Trim().ToUpper()}</color>" : "");
                if (G.RidePet == o) tag += " <color=#7FD7FF>RIDE</color>";
                UIKit.Text(row.transform, "Tag", tag, 17, Color.white, TextAnchor.MiddleLeft).rectTransform.Place(new Vector2(0, 1), new Vector2(100, -38), new Vector2(260, 22));
                Bold(row.transform, "Income", Fmt.Cash(G.DinoIncome(o)) + "/s", 28, new Color(0.5f, 1f, 0.45f), TextAnchor.LowerLeft).rectTransform.Place(new Vector2(0, 0), new Vector2(100, 4), new Vector2(260, 36));
                var btn = UIKit.Button(row.transform, "Equip", o.active ? LS("btn_red") : LS("btn_buy"), o.active ? "Unequip" : "Equip", 26, () => G.SetActive(owned, !owned.active));
                ((RectTransform)btn.transform).Place(new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(190, 70));
                btn.Label().fontStyle = FontStyle.Bold;
                if (!o.active && full) btn.interactable = false;
            }
        }

        // =====================================================================================
        // DINO INDEX: one block per era (painted era card + pets grid + progress), detail on the right
        // =====================================================================================
        RectTransform indexContent, indexDetail;
        Text indexUnlocked;
        Button indexClaimAll;
        DinosaurConfigSO indexSelected;

        static readonly Color[] EraTint =
        {
            new Color(1f, 1f, 1f), new Color(0.75f, 1f, 0.7f), new Color(1f, 0.85f, 0.55f), new Color(0.6f, 0.95f, 0.55f), new Color(0.85f, 0.95f, 1f),
            new Color(0.55f, 0.85f, 0.5f), new Color(0.5f, 0.8f, 1f), new Color(1f, 0.55f, 0.4f), new Color(0.8f, 0.72f, 0.65f), new Color(0.75f, 0.6f, 1f),
        };

        void BuildIndexPanel()
        {
            var dim = UIKit.Image(panelRoot, "IndexPanel", null, new Color(0, 0, 0, 0.55f), true);
            dim.rectTransform.Stretch();
            var win = UIKit.Image(dim.transform, "Window", ES("frame_blue_shop"), new Color(0.32f, 0.45f, 0.8f, 1f), true);
            win.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 900)); win.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            AdSafe(win.rectTransform, new Vector2(1600, 900));   // UX doc: right side, MREC left, banner below

            // blue title bar with Claim All and the red X
            var bar = UIKit.Image(win.transform, "TitleBar", ES("frame_purplel_shop"), Color.white);
            bar.rectTransform.Anchor(0, 1, 1, 1, new Vector2(0.5f, 1)); bar.rectTransform.sizeDelta = new Vector2(-16, 116); bar.rectTransform.anchoredPosition = new Vector2(0, -8);
            Bold(bar.transform, "Title", "Monster Index", 66, Color.white, TextAnchor.MiddleLeft).rectTransform.Stretch(34, 6, 600, 6);
            indexClaimAll = UIKit.Button(bar.transform, "ClaimAll", LS("btn_buy"), "Claim All", 34, () => { G.ClaimAllIndex(); RefreshIndex(); });
            ((RectTransform)indexClaimAll.transform).Place(new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(360, 88));
            indexClaimAll.Label().fontStyle = FontStyle.Bold;
            var close = UIKit.Button(bar.transform, "Close", LS("btn_close"), null, 0, CloseAll);
            { var cx = UIKit.Image(close.transform, "X", ES("ic_x"), Color.white); cx.preserveAspect = true; cx.rectTransform.Stretch(14, 14, 14, 14); }
            ((RectTransform)close.transform).Place(new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(98, 94));

            // era list (scrolls vertically)
            var body = UIKit.Image(win.transform, "Body", ES("frame_bg_white"), new Color(0.2f, 0.27f, 0.5f, 1f), true);
            body.rectTransform.Stretch(20, 120, 480, 136);
            var sr = UIKit.ScrollList(body.transform, "Eras", false, Vector2.zero, out indexContent);
            ((RectTransform)sr.transform).Stretch(8, 8, 8, 8);
            indexContent.GetComponent<VerticalLayoutGroup>().spacing = 18;

            // detail (right)
            var det = UIKit.Image(win.transform, "Detail", LS("frame_common"), new Color(0.78f, 0.8f, 0.85f), true);
            det.rectTransform.Place(new Vector2(1, 1), new Vector2(-20, -136), new Vector2(440, 420));
            indexDetail = det.rectTransform;

            // bottom: unlocked counter
            var bottom = UIKit.Image(win.transform, "Bottom", LS("frame_unlocked"), new Color(0.1f, 0.1f, 0.12f, 1f));
            bottom.rectTransform.Anchor(0, 0, 1, 0, new Vector2(0, 0)); bottom.rectTransform.offsetMin = new Vector2(20, 20); bottom.rectTransform.offsetMax = new Vector2(-480, 116);
            var book = UIKit.Image(bottom.transform, "Book", S ? S.iconCollection : null, Color.white); book.preserveAspect = true;
            book.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(-10, 6), new Vector2(110, 110));
            indexUnlocked = Bold(bottom.transform, "Unlocked", "", 50, Color.white);
            indexUnlocked.rectTransform.Stretch(100, 0, 20, 0);

            dim.gameObject.SetActive(false);
            panels[PanelId.Index] = dim.rectTransform;
        }

        void RefreshIndex()
        {
            if (!indexContent) return;
            UIKit.Clear(indexContent);
            var db = G.database;
            int claim = G.IndexClaimableCount;
            indexClaimAll.Label().text = claim > 0 ? $"Claim All ({claim})" : "Claim All";
            indexClaimAll.interactable = claim > 0;
            int found = db.dinosaurs.Count(d => G.Data.discoveredDinoIds.Contains(d.dinosaurId));
            indexUnlocked.text = $"Unlocked: {found}/{db.dinosaurs.Count}";
            if (!indexSelected) indexSelected = db.dinosaurs.FirstOrDefault(d => G.IndexClaimable(d)) ?? db.dinosaurs.FirstOrDefault(d => G.Data.discoveredDinoIds.Contains(d.dinosaurId)) ?? db.dinosaurs.FirstOrDefault();

            for (int e = 0; e < db.zones.Count; e++) EraBlock(e, db.zones[e].displayName, EraTint[e % EraTint.Length]);
            if (db.dinosaurs.Any(d => d.isEvent)) EraBlock(-1, "Event", new Color(1f, 0.6f, 0.9f));
            RefreshIndexDetail();
        }

        void EraBlock(int era, string name, Color tint)
        {
            const float cellW = 238, cellH = 196, gap = 14;
            var dinos = G.EraDinos(era).ToList();
            int rows = Mathf.Max(1, Mathf.CeilToInt(dinos.Count / 3f));
            float gridH = rows * cellH + (rows - 1) * gap;
            float h = Mathf.Max(400, gridH + 96);

            var block = UIKit.Rect(indexContent, "Era" + era);
            block.gameObject.AddComponent<LayoutElement>().preferredHeight = h;
            block.sizeDelta = new Vector2(0, h);   // the list's layout group uses the rect height

            // painted era card (left)
            var card = UIKit.Image(block, "Card", LS("frame_unlocked"), new Color(0.3f, 0.32f, 0.36f), true);
            card.rectTransform.Anchor(0, 0, 0, 1, new Vector2(0, 0.5f)); card.rectTransform.sizeDelta = new Vector2(200, 0); card.rectTransform.anchoredPosition = Vector2.zero;
            var art = UIKit.Image(card.transform, "Art", LS("frame_env_forest"), tint);
            art.rectTransform.Stretch(6, 6, 6, 6);
            Bold(card.transform, "Name", name, 34, Color.white, TextAnchor.UpperCenter).rectTransform.Stretch(4, 0, 4, 18);
            var (ec, es) = G.EraReward(era);
            bool eraClaim = era >= 0 && G.EraClaimable(era);
            bool eraDone = era >= 0 && G.Data.claimedEraIds.Contains("era" + era);
            var done = UIKit.Image(card.transform, "Complete", LS("ui_panel"), eraClaim ? new Color(0.35f, 0.85f, 0.35f) : new Color(0.12f, 0.4f, 0.2f, 0.92f), true);
            done.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(176, 140));
            Bold(done.transform, "T", eraDone ? "Completed!" : "Complete:", 21, Color.white, TextAnchor.UpperCenter).rectTransform.Stretch(4, 0, 4, 8);
            if (era >= 0)
            {
                RewardLine(done.transform, LS("ic_money1_reward"), Fmt.Cash(ec), new Color(0.6f, 1f, 0.5f), -50);
                RewardLine(done.transform, LS("ic_stamina"), "+" + Fmt.Num(es), new Color(1f, 0.85f, 0.3f), -92);
            }
            if (eraClaim)
            {
                var b = done.gameObject.AddComponent<Button>(); int eraCopy = era;
                b.onClick.AddListener(() => { G.ClaimEra(eraCopy); RefreshIndex(); });
                done.gameObject.AddComponent<ButtonPop>();
            }

            // pets grid
            var grid = UIKit.Rect(block, "Grid");
            grid.Anchor(0, 1, 1, 1, new Vector2(0, 1)); grid.offsetMin = new Vector2(216, -gridH); grid.offsetMax = new Vector2(0, 0);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(cellW, cellH); gl.spacing = new Vector2(gap, gap); gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3;
            foreach (var d in dinos) IndexCard(grid, d);

            // progress bar + chest
            int f = dinos.Count(d => G.Data.discoveredDinoIds.Contains(d.dinosaurId));
            var pb = UIKit.Image(block, "Progress", LS("frame_unlocked"), new Color(0.08f, 0.08f, 0.1f, 1f));
            pb.rectTransform.Anchor(0, 0, 1, 0, new Vector2(0, 0)); pb.rectTransform.offsetMin = new Vector2(216, 6); pb.rectTransform.offsetMax = new Vector2(-70, 70);
            var fill = UIKit.Image(pb.transform, "Fill", LS("ui_panel"), new Color(0.35f, 0.85f, 0.15f));
            fill.rectTransform.Anchor(0, 0, dinos.Count > 0 ? Mathf.Max(0.02f, f / (float)dinos.Count) : 0, 1, new Vector2(0, 0.5f));
            fill.rectTransform.offsetMin = new Vector2(6, 6); fill.rectTransform.offsetMax = new Vector2(-6, -6);
            Bold(pb.transform, "T", $"{f}/{dinos.Count}", 40, Color.white).rectTransform.Stretch();
            var chest = UIKit.Image(block, "Chest", LS("ic_gift"), Color.white); chest.preserveAspect = true;
            chest.rectTransform.Place(new Vector2(1, 0), new Vector2(-6, 2), new Vector2(76, 76));
        }

        void RewardLine(Transform parent, Sprite icon, string text, Color col, float y)
        {
            var ic = UIKit.Image(parent, "I", icon, Color.white); ic.preserveAspect = true;
            ic.rectTransform.Place(new Vector2(0, 1), new Vector2(10, y), new Vector2(40, 40));
            Bold(parent, "V", text, 26, col, TextAnchor.MiddleLeft).rectTransform.Place(new Vector2(0, 1), new Vector2(54, y), new Vector2(120, 40));
        }

        void IndexCard(RectTransform grid, DinosaurConfigSO d)
        {
            bool known = G.Data.discoveredDinoIds.Contains(d.dinosaurId);
            var holder = UIKit.Rect(grid, d.dinosaurId);
            if (indexSelected == d)
            {
                var sel = UIKit.Image(holder, "Sel", LS("ui_panel"), Color.white);
                sel.rectTransform.Stretch(-6, -6, -6, -6);
            }
            var frame = UIKit.Image(holder, "Frame", RarityCard(d.rarity, out var tint), tint, true);
            frame.rectTransform.Stretch();
            var ic = UIKit.Image(frame.transform, "Icon", d.icon, known ? Color.white : new Color(0.05f, 0.05f, 0.08f, 0.9f)); ic.preserveAspect = true;
            ic.rectTransform.Stretch(26, 12, 26, 40);
            Bold(frame.transform, "Name", known ? d.displayName : "???", 22, Color.white, TextAnchor.UpperCenter).rectTransform.Stretch(6, 0, 6, 6);
            if (G.IndexClaimable(d))
            {
                var bang = UIKit.Image(holder, "New", LS("btn_red_sq"), Color.white);
                bang.rectTransform.Place(new Vector2(1, 1), new Vector2(10, 12), new Vector2(42, 42));
                Bold(bang.transform, "T", "!", 30, Color.white).rectTransform.Stretch();
            }
            var b = frame.gameObject.AddComponent<Button>();
            var dd = d;
            b.onClick.AddListener(() => { indexSelected = dd; AudioManager.I?.Play(SfxId.Click); RefreshIndex(); });
            frame.gameObject.AddComponent<ButtonPop>();
        }

        void RefreshIndexDetail()
        {
            UIKit.Clear(indexDetail);
            var d = indexSelected;
            if (!d) return;
            bool known = G.Data.discoveredDinoIds.Contains(d.dinosaurId);
            var ic = UIKit.Image(indexDetail, "Icon", d.icon, known ? Color.white : new Color(0.05f, 0.05f, 0.08f, 0.9f)); ic.preserveAspect = true;
            ic.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(220, 190));
            Bold(indexDetail, "Name", known ? d.displayName : "???", 36, Color.white).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -214), new Vector2(420, 46));
            Bold(indexDetail, "Rarity", d.rarity.ToString(), 28, RarityInfo.Color(d.rarity)).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -258), new Vector2(420, 36));
            Bold(indexDetail, "Income", Fmt.Cash(d.baseIncomePerSecond) + "/s", 34, new Color(0.45f, 1f, 0.4f)).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -296), new Vector2(420, 44));
            var vp = UIKit.Image(indexDetail, "Variants", LS("btn_yellow_sq"), new Color(1f, 0.82f, 0.35f));
            vp.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -350), new Vector2(330, 56));
            Bold(vp.transform, "T", $"Variants {G.VariantsFound(d)}/{G.VariantTotal}", 26, Color.white).rectTransform.Stretch();

            // rewards box
            var box = UIKit.Image(indexDetail, "Rewards", LS("ui_panel"), new Color(0.1f, 0.3f, 0.16f, 1f));
            box.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, -16), new Vector2(440, 300)); box.rectTransform.pivot = new Vector2(0.5f, 1);
            Bold(box.transform, "T", "Rewards:", 26, Color.white, TextAnchor.UpperLeft).rectTransform.Stretch(18, 0, 10, 10);
            RewardTile(box.transform, LS("ic_money1_reward"), Fmt.Cash(G.IndexCash(d)), new Vector2(-70, -48));
            RewardTile(box.transform, LS("ic_stamina"), "+" + Fmt.Num(G.IndexStaminaBonus(d)), new Vector2(70, -48));
            bool claimable = G.IndexClaimable(d), claimed = G.Data.claimedIndexIds.Contains(d.dinosaurId);
            var cb = UIKit.Button(box.transform, "Claim", LS("btn_buy"), claimed ? "Claimed" : known ? "Claim!" : "Locked", 36, () => { if (G.ClaimIndex(d)) RefreshIndex(); });
            ((RectTransform)cb.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(300, 78));
            cb.Label().fontStyle = FontStyle.Bold;
            cb.interactable = claimable;
        }

        void RewardTile(Transform parent, Sprite icon, string text, Vector2 pos)
        {
            var t = UIKit.Image(parent, "Tile", LS("frame_unlocked"), new Color(0.15f, 0.17f, 0.2f));
            t.rectTransform.Place(new Vector2(0.5f, 1), pos, new Vector2(120, 110)); t.rectTransform.pivot = new Vector2(0.5f, 1);
            var ic = UIKit.Image(t.transform, "I", icon, Color.white); ic.preserveAspect = true;
            ic.rectTransform.Stretch(18, 34, 18, 6);
            Bold(t.transform, "V", text, 22, Color.white).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(118, 30));
        }
    }
}
