using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RideADino
{
    /// <summary>
    /// UI rebuilt with the Steal-an-Egg sprite set (Resources/UI/Egg, cut from StealAnEgg_Atlas_1..4):
    /// left icon tiles (SHOP / PETS / INDEX), centred reset countdown pill, small top notice line, and the SHOP
    /// window with Boosts / Auras / Machines tabs of horizontal cards (price + FREE rewarded-ad button).
    /// </summary>
    public partial class GameUI
    {
        static readonly Dictionary<string, Sprite> eggCache = new Dictionary<string, Sprite>();
        public static Sprite ES(string n)
        {
            if (!eggCache.TryGetValue(n, out var s) || !s) eggCache[n] = s = Resources.Load<Sprite>("UI/Egg/" + n);
            return s;
        }

        static Text Outlined(Transform parent, string name, string text, int size, Color color, TextAnchor a = TextAnchor.MiddleCenter, float thick = 3f)
        {
            var t = UIKit.Text(parent, name, text, size, color, a);
            t.fontStyle = FontStyle.Bold;
            var o = t.GetComponent<Outline>(); if (o) { o.effectColor = new Color(0.05f, 0.05f, 0.1f, 1f); o.effectDistance = new Vector2(thick, -thick); }
            return t;
        }

        /// <summary>Runtime copy of the UI skin pointing at the Steal-an-Egg sprites.</summary>
        static UISkinSO EggSkin(UISkinSO src)
        {
            var s = Object.Instantiate(src);
            void Set(ref Sprite f, string n) { var e = ES(n); if (e) f = e; }
            Set(ref s.panel, "frame_bg_white"); Set(ref s.panelHeader, "frame_purplel_shop");
            Set(ref s.buttonGreen, "btn_green"); Set(ref s.buttonBlue, "btn_blue"); Set(ref s.buttonOrange, "btn_yellow");
            Set(ref s.buttonRed, "btn_red"); Set(ref s.buttonGrey, "frame_white_shop"); Set(ref s.frameItem, "frame_bg_white");
            Set(ref s.frameSelect, "frame_selected"); Set(ref s.closeButton, "btn_close"); Set(ref s.frameMoney, "frame_popup_bg2");
            Set(ref s.iconSettings, "ic_setting"); Set(ref s.iconShop, "ic_shop"); Set(ref s.iconIndex, "ic_index");
            Set(ref s.iconCollection, "ic_pets"); Set(ref s.iconAds, "ic_ads"); Set(ref s.iconBag, "ic_bag");
            return s;
        }

        /// <summary>Red Egg close button with a white X.</summary>
        RectTransform EggClose(Transform parent, UnityEngine.Events.UnityAction onClick)
        {
            var b = UIKit.Button(parent, "Close", ES("btn_close"), null, 0, onClick);
            var x = UIKit.Image(b.transform, "X", ES("ic_x") ? ES("ic_x") : ES("ic_close"), Color.white); x.preserveAspect = true;
            x.rectTransform.Stretch(14, 14, 14, 14);
            return (RectTransform)b.transform;
        }

        // ================================================================== left icon tiles
        void BuildLeftTiles()
        {
            Image Tile(string name, string label, Sprite icon, float y, UnityEngine.Events.UnityAction click, out Image badge)
            {
                var b = UIKit.Button(hudRoot, name, ES("frame_blue_shop"), null, 0, click, Color.white);
                var rt = (RectTransform)b.transform;
                rt.Place(new Vector2(0, 0.5f), new Vector2(24, y), new Vector2(112, 112));
                var ic = UIKit.Image(rt, "Icon", icon, Color.white); ic.preserveAspect = true;
                ic.rectTransform.Stretch(10, 28, 10, 6);
                Outlined(rt, "Label", label, 26, Color.white).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(150, 36));
                badge = UIKit.Image(rt, "Badge", ES("ic_vlaue_badge_red"), Color.white);
                badge.rectTransform.Place(new Vector2(1, 1), new Vector2(12, 10), new Vector2(44, 44));
                Outlined(badge.transform, "T", "1", 24, Color.white, TextAnchor.MiddleCenter, 2f).rectTransform.Stretch();
                return b.GetComponent<Image>();
            }
            shopTileRect = Tile("Shop", "SHOP", ES("ic_shop"), 116, () => OpenPanel(PanelId.Shop), out shopBadge).rectTransform;
            // PETS lives on the right (one button, replaces the old orange paw; the left side had too many)
            var pets = Tile("Pets", "PETS", ES("ic_pets"), 120, TogglePetsSide, out var petsBadge); petsBadge.gameObject.SetActive(false);
            pets.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-24, 120), new Vector2(112, 112));
            Tile("Index", "INDEX", ES("ic_index"), -12, () => OpenPanel(PanelId.Index), out indexBadge);
        }

        // ================================================================== centred reset countdown + small top notice
        RectTransform countdownRoot;
        Text topNotice; float topNoticeTimer;

        void BuildCountdown()
        {
            countdownRoot = UIKit.Rect(hudRoot, "Countdown").Place(new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(520, 64));
            var h = countdownRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 14; h.childAlignment = TextAnchor.MiddleCenter; h.childControlWidth = false; h.childControlHeight = false; h.childForceExpandWidth = false;
            Text Pill(string name, Sprite icon, float w)
            {
                var bg = UIKit.Image(countdownRoot, name, ES("frame_popup_bg2") ? ES("frame_popup_bg2") : LS("ui_panel"), new Color(0.12f, 0.13f, 0.2f, 0.82f));
                bg.rectTransform.sizeDelta = new Vector2(w, 58);
                var ic = UIKit.Image(bg.transform, "Icon", icon, Color.white); ic.preserveAspect = true;
                ic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(54, 54));
                var t = Outlined(bg.transform, "T", "", 28, Color.white, TextAnchor.MiddleLeft, 2f);
                t.rectTransform.Stretch(66, 0, 10, 0); t.horizontalOverflow = HorizontalWrapMode.Overflow;
                return t;
            }
            herdText = Pill("Reset", ES("ic_moon_round") ? ES("ic_moon_round") : ES("ic_night"), 300);
            meteorText = Pill("Meteor", Resources.Load<Sprite>("UI/icon_meteor"), 250);
            foreach (var g in countdownRoot.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

            topNotice = Outlined(hudRoot, "TopNotice", "", 30, Color.white, TextAnchor.MiddleCenter, 2.5f);
            topNotice.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(1100, 44));
            topNotice.gameObject.SetActive(false);
        }

        /// <summary>Small one-line message at the top of the screen (rare spawns, herd reset, meteor shower).</summary>
        public void TopNotice(string richText)
        {
            if (!topNotice) return;
            topNotice.text = richText;
            topNotice.gameObject.SetActive(true);
            topNotice.transform.SetAsLastSibling();
            topNoticeTimer = 4f;
        }

        void TickTopNotice()
        {
            if (countdownRoot)
            {
                bool running = R && R.IsBusy;
                // only at home: during a run it would sit in the middle of the track view (user)
                if (countdownRoot.gameObject.activeSelf == running) countdownRoot.gameObject.SetActive(!running);
                countdownRoot.anchoredPosition = running ? new Vector2(0, -250) : new Vector2(0, -10);
                if (topNotice) topNotice.rectTransform.anchoredPosition = running ? new Vector2(0, -318) : new Vector2(0, -140);
            }
            if (!topNotice || !topNotice.gameObject.activeSelf) return;
            topNoticeTimer -= Time.unscaledDeltaTime;
            var c = topNotice.color; c.a = Mathf.Clamp01(topNoticeTimer / 0.5f); topNotice.color = c;
            if (topNoticeTimer <= 0) topNotice.gameObject.SetActive(false);
        }

        // ================================================================== FREE (rewarded ad) upgrade at the boards
        Image adUpBtn; Text adUpText; IUpgradeBoard adUpTarget;

        void BuildAdUpgradeButton(RectTransform safe)
        {
            adUpBtn = UIKit.Image(safe, "AdUpgrade", ES("frame_yellow_shop"), new Color(1f, 0.55f, 0.25f), true);
            adUpBtn.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(280, 250 + BannerH), new Vector2(240, 100));
            var pl = UIKit.Image(adUpBtn.transform, "Play", ES("ic_ads") ? ES("ic_ads") : ES("ic_play"), Color.white); pl.preserveAspect = true;
            pl.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(64, 64));
            adUpText = Outlined(adUpBtn.transform, "T", "FREE\n<size=22>(0/1)</size>", 32, Color.white, TextAnchor.MiddleCenter, 2.5f);
            adUpText.rectTransform.Stretch(74, 0, 8, 0);
            adUpBtn.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                var t = adUpTarget; var key = t?.BoardAdKey;
                if (t == null || key == null || G.Data.adUpgradeKeys.Contains(key)) return;
                AdService.ShowRewarded("upgrade_free", () => { G.Data.adUpgradeKeys.Add(key); t.BoardAdUpgrade(); G.SaveNow(); G.Changed(); });
            });
            adUpBtn.gameObject.AddComponent<Pulse>();
            adUpBtn.gameObject.SetActive(false);
        }

        void TickAdUpgrade(Interactable cur)
        {
            if (!adUpBtn) return;
            adUpTarget = cur as IUpgradeBoard;
            string key = adUpTarget?.BoardAdKey;
            bool show = key != null && !G.Data.adUpgradeKeys.Contains(key);
            if (adUpBtn.gameObject.activeSelf != show) adUpBtn.gameObject.SetActive(show);
            // the interact button shifts left so the pair sits centred: [ Upgrade $ ] [ FREE ▶ ]
            interactBtn.rectTransform.anchoredPosition = new Vector2(show ? -130 : 0, 250 + BannerH);
            adUpBtn.rectTransform.anchoredPosition = new Vector2(130, 250 + BannerH);
        }

        // ================================================================== SHOP (tabs + horizontal cards)
        enum ShopTab { Boosts, Auras, Machines }
        ShopTab shopTab = ShopTab.Boosts;
        RectTransform shopCards;
        readonly List<Image> shopTabImgs = new List<Image>();

        public bool ShopOpen => openPanel == PanelId.Shop;
        RectTransform shopTileRect, firstAuraBuy;
        /// <summary>Tutorial: the SHOP tile, then the Auras tab, then the first aura's price button.</summary>
        public RectTransform AuraTutorialRect
        {
            get
            {
                if (popupRoot && popupRoot.childCount > 0) return null;
                if (openPanel == PanelId.None && !petsSideOpen) return shopTileRect;
                if (openPanel != PanelId.Shop) return null;
                if (shopTab != ShopTab.Auras) return shopTabImgs.Count > 1 ? shopTabImgs[1].rectTransform : null;
                return firstAuraBuy;
            }
        }

        public void OpenShop(int tab) { shopTab = (ShopTab)Mathf.Clamp(tab, 0, 2); OpenPanel(PanelId.Shop); }

        void BuildEggShop()
        {
            var dim = UIKit.Image(panelRoot, "ShopPanel", null, new Color(0, 0, 0, 0.5f), true);
            dim.rectTransform.Stretch();
            var win = UIKit.Image(dim.transform, "Window", ES("frame_white_shop"), new Color(0.82f, 0.85f, 0.95f), true);
            AdSafe(win.rectTransform, new Vector2(1180, 640));
            // purple title bar like the reference (icon + big outlined title + red X)
            var head = UIKit.Image(win.transform, "Head", ES("frame_purplel_shop"), Color.white);
            head.rectTransform.Anchor(0, 1, 1, 1, new Vector2(0.5f, 1)); head.rectTransform.sizeDelta = new Vector2(-12, 100); head.rectTransform.anchoredPosition = new Vector2(0, -6);
            var hic = UIKit.Image(head.transform, "Icon", ES("ic_shop"), Color.white); hic.preserveAspect = true;
            hic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(14, 4), new Vector2(100, 100));
            Outlined(head.transform, "Title", "SHOP", 56, Color.white, TextAnchor.MiddleLeft, 4f).rectTransform.Stretch(126, 0, 120, 0);
            var close = UIKit.Button(head.transform, "Close", ES("btn_close"), null, 0, CloseAll);
            ((RectTransform)close.transform).Place(new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(76, 80));
            var cx = UIKit.Image(close.transform, "X", ES("ic_x") ? ES("ic_x") : ES("ic_close"), Color.white); cx.preserveAspect = true; cx.rectTransform.Stretch(14, 14, 14, 14);
            // tabs
            var tabs = UIKit.Rect(win.transform, "Tabs"); tabs.Anchor(0, 1, 1, 1, new Vector2(0.5f, 1)); tabs.sizeDelta = new Vector2(-40, 66); tabs.anchoredPosition = new Vector2(0, -114);
            var th = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); th.spacing = 12; th.childControlWidth = true; th.childForceExpandWidth = true; th.childControlHeight = true;
            shopTabImgs.Clear();
            foreach (var (label, tab) in new[] { ("Boosts", ShopTab.Boosts), ("Auras", ShopTab.Auras), ("Machines", ShopTab.Machines) })
            {
                var tb = UIKit.Button(tabs, label, ES("frame_white_shop"), null, 0, () => { shopTab = tab; RefreshEggShop(); });
                Outlined(tb.transform, "T", label, 32, Color.white).rectTransform.Stretch();
                shopTabImgs.Add(tb.GetComponent<Image>());
            }
            // horizontally scrolling cards
            var body = UIKit.Image(win.transform, "Body", ES("frame_white_shop"), new Color(0.88f, 0.9f, 0.97f), true);
            body.rectTransform.Stretch(18, 18, 18, 190);
            var sr = body.gameObject.AddComponent<ScrollRect>();
            var vp = UIKit.Rect(body.transform, "Viewport").Stretch(10, 10, 10, 10);
            vp.gameObject.AddComponent<RectMask2D>();
            vp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
            shopCards = UIKit.Rect(vp, "Cards");
            shopCards.anchorMin = new Vector2(0, 0); shopCards.anchorMax = new Vector2(0, 1); shopCards.pivot = new Vector2(0, 0.5f); shopCards.sizeDelta = Vector2.zero;
            var h = shopCards.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 16; h.padding = new RectOffset(6, 6, 4, 4); h.childControlWidth = false; h.childControlHeight = true; h.childForceExpandHeight = true; h.childForceExpandWidth = false;
            shopCards.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp; sr.content = shopCards; sr.vertical = false; sr.horizontal = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;
            dim.gameObject.SetActive(false);
            panels[PanelId.Shop] = dim.rectTransform;
        }

        /// <summary>One shop card: title, subtitle, picture, info bar, a price button and an optional FREE (ad) button.</summary>
        void ShopCard(string title, string sub, Color subCol, Sprite pic, Color frameTint, string info, string price, bool priceOn, System.Action buy, string freeLabel, System.Action free, bool highlight = false)
        {
            var card = UIKit.Image(shopCards, title, ES("frame_white_shop"), frameTint, true);
            card.gameObject.AddComponent<LayoutElement>().preferredWidth = 250;
            card.rectTransform.sizeDelta = new Vector2(250, 0);
            if (highlight) { var ol = card.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.4f, 1f, 0.3f); ol.effectDistance = new Vector2(5, -5); }
            Outlined(card.transform, "Title", title, 30, Color.white, TextAnchor.UpperCenter).rectTransform.Stretch(6, 0, 6, 10);
            Outlined(card.transform, "Sub", sub, 22, subCol, TextAnchor.UpperCenter, 2f).rectTransform.Stretch(6, 0, 6, 46);
            var ic = UIKit.Image(card.transform, "Pic", pic, Color.white); ic.preserveAspect = true;
            ic.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(190, 150)); ic.rectTransform.pivot = new Vector2(0.5f, 1);
            var bar = UIKit.Image(card.transform, "Info", ES("frame_bg_tag"), new Color(0.25f, 0.27f, 0.35f, 0.85f));
            bar.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(226, 40));
            Outlined(bar.transform, "T", info, 22, new Color(0.55f, 1f, 0.4f), TextAnchor.MiddleCenter, 2f).rectTransform.Stretch();
            bool hasFree = free != null;
            lastCardBuy = null;
            var pb = UIKit.Button(card.transform, "Price", priceOn ? ES("btn_green") : ES("frame_white_shop"), null, 0, () => buy?.Invoke(), priceOn ? Color.white : new Color(0.55f, 0.57f, 0.62f));   // green when you can afford it
            ((RectTransform)pb.transform).Place(new Vector2(0, 0), new Vector2(10, 18), new Vector2(hasFree ? 110 : 228, 64));
            Outlined(pb.transform, "T", price, hasFree ? 24 : 30, Color.white, TextAnchor.MiddleCenter, 2f).rectTransform.Stretch(4, 0, 4, 0);
            lastCardBuy = (RectTransform)pb.transform;
            if (hasFree)
            {
                var fb = UIKit.Button(card.transform, "Free", ES("frame_yellow_shop"), null, 0, () => free(), new Color(1f, 0.55f, 0.25f));
                ((RectTransform)fb.transform).Place(new Vector2(1, 0), new Vector2(-10, 18), new Vector2(112, 64));
                var pl = UIKit.Image(fb.transform, "Play", ES("ic_play"), Color.white); pl.preserveAspect = true;
                pl.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(34, 34));
                Outlined(fb.transform, "T", freeLabel, 18, Color.white, TextAnchor.MiddleCenter, 2f).rectTransform.Stretch(38, 0, 4, 0);
            }
        }

        RectTransform lastCardBuy;
        static Color RarityTint(Rarity r) => Color.Lerp(Color.white, RarityInfo.Color(r), 0.35f);

        void RefreshEggShop()
        {
            if (!shopCards) return;
            UIKit.Clear(shopCards);
            for (int i = 0; i < shopTabImgs.Count; i++)
                shopTabImgs[i].color = i == (int)shopTab ? new Color(0.35f, 0.8f, 0.25f) : new Color(0.45f, 0.5f, 0.65f);
            switch (shopTab)
            {
                case ShopTab.Boosts: ShopBoosts(); break;
                case ShopTab.Auras: ShopAuras(); break;
                case ShopTab.Machines: ShopMachines(); break;
            }
        }

        void ShopBoosts()
        {
            string luck = G.LuckActive ? $"{Fmt.Time(G.Data.luckBoostUntilUnix - TimeUtil.Now)} left" : "x2 luck 10 min";
            ShopCard("Luck Boost", "Rare", RarityInfo.Color(Rarity.Rare), ES("ic_light_1"), RarityTint(Rarity.Rare), luck, "Ad", true,
                () => AdService.ShowRewarded("luck_boost", () => { G.ActivateLuck(600); RefreshEggShop(); }), null, null);
            string money = G.IncomeBoostActive ? $"{Fmt.Time(G.Data.incomeBoostUntilUnix - TimeUtil.Now)} left" : "x2 cash 5 min";
            ShopCard("2X Money", "Epic", RarityInfo.Color(Rarity.Epic), ES("ic_x2faster_reward"), RarityTint(Rarity.Epic), money, "Ad", true,
                () => AdService.ShowRewarded("income_boost", () => { G.ActivateIncomeBoost(300); RefreshEggShop(); }), null, null);
            double pack = System.Math.Max(500, System.Math.Floor(G.IncomePerSecond(true) * 600));
            ShopCard("Cash Pack", "Legendary", RarityInfo.Color(Rarity.Legendary), ES("ic_money_reward"), RarityTint(Rarity.Legendary), "+" + Fmt.Cash(pack), "Ad", true,
                () => AdService.ShowRewarded("cash_pack", () => { G.AddCash(pack, "shop_pack"); RefreshEggShop(); }), null, null);
            long wait = G.Data.freeGiftAtUnix - TimeUtil.Now;
            double gift = System.Math.Max(200, System.Math.Floor(G.IncomePerSecond(true) * 120));
            ShopCard("FREE GIFT", "Every 10 min", new Color(1f, 0.9f, 0.4f), ES("ic_gift"), new Color(1f, 0.92f, 0.6f), "+" + Fmt.Cash(gift), wait > 0 ? Fmt.Time(wait) : "FREE", wait <= 0, () =>
            {
                if (G.Data.freeGiftAtUnix > TimeUtil.Now) { G.Warn("Next gift in " + Fmt.Time(G.Data.freeGiftAtUnix - TimeUtil.Now)); return; }
                G.Data.freeGiftAtUnix = TimeUtil.Now + 600; G.AddCash(gift, "free_gift"); Toast("Free gift: +" + Fmt.Cash(gift)); RefreshEggShop();
            }, null, null);
        }

        void ShopAuras()
        {
            int ai = 0; firstAuraBuy = null;
            foreach (var a in G.database.auras)
            {
                var aura = a; ai++;
                var pic = ES("ic_trail" + Mathf.Min(ai, 11)) ?? ES("ic_light_1");
                bool owned = G.HasAura(a.auraId), eq = G.Data.equippedAuraId == a.auraId;
                string adKey = "aura_" + a.auraId;
                bool adLeft = !owned && !G.Data.adUpgradeKeys.Contains(adKey) && a.cost <= 75000;
                ShopCard(a.displayName.Replace(" Aura", ""), a.rarity.ToString(), RarityInfo.Color(a.rarity), pic, Color.Lerp(Color.white, a.color, 0.45f),
                    $"x{a.staminaMultiplier:0.##} Stamina", eq ? "Unequip" : owned ? "Equip" : Fmt.Cash(a.cost), owned || G.CanAfford(a.cost), () =>
                    {
                        if (eq) { G.Data.equippedAuraId = ""; G.MarkDirty(); G.Changed(); }
                        else G.BuyOrEquipAura(aura);
                        RefreshEggShop();
                    },
                    adLeft ? "FREE\n(0/1)" : null, adLeft ? () => AdService.ShowRewarded("aura_free", () =>
                    {
                        G.Data.adUpgradeKeys.Add(adKey); G.Data.unlockedAuraIds.Add(aura.auraId); G.Data.equippedAuraId = aura.auraId;
                        G.SaveNow(); G.Changed(); Toast(aura.displayName + " equipped!"); RefreshEggShop();
                    }) : (System.Action)null, eq);
                if (!firstAuraBuy) firstAuraBuy = lastCardBuy;
            }
        }

        void ShopMachines()
        {
            var pm = MachineStation.PlayerMachine;
            int owned = pm ? pm.OwnedTier : -1;
            var list = G.database.machines;
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i]; int idx = i;
                string pet = m.displayName.Replace(" Machine", "");
                var cfg = G.database.dinosaurs.FirstOrDefault(d => d.displayName == pet) ?? G.database.dinosaurs.FirstOrDefault(d => d.displayName.Contains(pet));
                bool have = i <= owned, next = i == owned + 1;
                string adKey = "machine_" + m.machineId;
                bool adLeft = next && !G.Data.adUpgradeKeys.Contains(adKey) && i <= 3;
                ShopCard(pet, $"Tier {i + 1}", new Color(0.7f, 0.9f, 1f), cfg ? cfg.icon : ES("ic_machine"), have ? new Color(0.7f, 0.95f, 0.7f) : Color.white,
                    $"+{m.staminaPerSecond:0.#} Stamina/s", have ? "Owned" : Fmt.Cash(m.unlockCost), next && G.CanAfford(m.unlockCost), () =>
                    {
                        if (have) return;
                        if (!next) { G.Warn("Requirements not met: upgrade to Tier " + idx + " first"); return; }
                        if (G.BuyMachine(m)) RefreshEggShop();
                    },
                    adLeft ? "FREE\n(0/1)" : null, adLeft ? () => AdService.ShowRewarded("machine_free", () =>
                    {
                        G.Data.adUpgradeKeys.Add(adKey); G.UnlockMachineFree(m); RefreshEggShop();
                    }) : (System.Action)null, next);
            }
        }
    }
}
