using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RideADino
{
    /// <summary>
    /// Panels rebuilt after the original's screens: dark lego window with a coloured title bar and a red X,
    /// Auras (horizontal cards), Sell Monsters (grid + Sort / Select All / Total / Sell), Jurassic Airlines
    /// (Captain Pip stamina gate) and the Fuse Machine (3 slots + picker).
    /// </summary>
    public partial class GameUI
    {
        // ------------------------------------------------------------------ window kit
        RectTransform RefWindow(PanelId id, string title, Color bar, Sprite icon, Vector2 size)
        {
            var dim = UIKit.Image(panelRoot, id + "Panel", null, new Color(0, 0, 0, 0.5f), true);
            dim.rectTransform.Stretch();
            var win = UIKit.Image(dim.transform, "Window", ES("frame_blue_shop"), new Color(0.36f, 0.5f, 0.86f, 0.98f), true);
            AdSafe(win.rectTransform, size);
            var head = UIKit.Image(win.transform, "TitleBar", ES("frame_purplel_shop"), Color.white);
            head.rectTransform.Anchor(0, 1, 1, 1, new Vector2(0.5f, 1)); head.rectTransform.sizeDelta = new Vector2(-16, 92); head.rectTransform.anchoredPosition = new Vector2(0, -8);
            float tx = 30;
            if (icon)
            {
                var ic = UIKit.Image(head.transform, "Icon", icon, Color.white); ic.preserveAspect = true;
                ic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(72, 72));
                tx = 104;
            }
            Bold(head.transform, "Title", title, 50, Color.white, TextAnchor.MiddleLeft).rectTransform.Stretch(tx, 4, 120, 4);
            EggClose(head.transform, CloseAll).Place(new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(76, 80));
            var body = UIKit.Rect(win.transform, "Body").Stretch(18, 18, 18, 112);
            dim.gameObject.SetActive(false);
            panels[id] = dim.rectTransform;
            return body;
        }

        // ---------------------------------------------------------------- ad slots (placeholders for the ad SDK)
        RectTransform adRoot, bannerSlot; GameObject adPopup;

        void BuildAdSlots()
        {
            adRoot = UIKit.Rect(safe, "AdSlots").Stretch();
            var mrec = UIKit.Image(adRoot, "MREC", LS("ui_panel"), new Color(0.12f, 0.12f, 0.14f, 0.85f));
            mrec.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(22, 52), new Vector2(300, 250));
            UIKit.Text(mrec.transform, "T", "AD\n<size=20>MREC 300x250</size>", 40, new Color(1, 1, 1, 0.5f)).rectTransform.Stretch();
            // banner slot: always on, a full-width strip at the bottom (the HUD sits above it)
            bannerSlot = UIKit.Image(safe, "BannerAd", null, new Color(0.08f, 0.08f, 0.1f, 0.92f)).rectTransform;
            bannerSlot.Anchor(0, 0, 1, 0, new Vector2(0.5f, 0)); bannerSlot.sizeDelta = new Vector2(0, BannerH); bannerSlot.anchoredPosition = Vector2.zero;
            UIKit.Text(bannerSlot, "T", "AD  <size=20>banner 320x50 / 728x90</size>", 34, new Color(1, 1, 1, 0.45f)).rectTransform.Stretch();
            bannerSlot.GetComponent<Image>().raycastTarget = false;
            foreach (var g in adRoot.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            adRoot.gameObject.SetActive(false);
        }

        void TickAdSlots()
        {
            if (!adRoot) return;
            bool show = (openPanel != PanelId.None) || adPopup;
            if (adRoot.gameObject.activeSelf != show) adRoot.gameObject.SetActive(show);
            if (show) adRoot.SetAsLastSibling();
            if (bannerSlot) bannerSlot.SetAsLastSibling();
        }

        System.Collections.IEnumerator ShowLater(GameObject go, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (go) go.SetActive(true);
        }

        /// <summary>
        /// Training feedback (UX doc): a stamina bolt with the amount gained pops up next to you.
        /// </summary>
        public void FloatStamina(Vector3 world, float amount)
        {
            var cam = Camera.main;
            if (!cam || !fxRoot) return;
            var root = UIKit.Rect(fxRoot, "FloatStamina");
            root.sizeDelta = new Vector2(220, 80);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(fxRoot, cam.WorldToScreenPoint(world), null, out var local);
            root.anchoredPosition = local + new Vector2(Random.Range(-40f, 40f), 0);
            var ic = UIKit.Image(root, "Bolt", LS("ic_stamina"), Color.white); ic.preserveAspect = true;
            ic.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(70, 70));
            var t = Bold(root, "V", "+" + amount.ToString("0.#"), 44, new Color(1f, 0.92f, 0.3f), TextAnchor.MiddleLeft);
            t.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(74, 0), new Vector2(150, 70));
            StartCoroutine(FloatRise(root));
        }

        System.Collections.IEnumerator FloatRise(RectTransform rt)
        {
            Vector2 start = rt.anchoredPosition; float a = 0;
            var graphics = rt.GetComponentsInChildren<Graphic>();
            while (a < 1f)
            {
                a += Time.deltaTime / 1.1f;
                rt.anchoredPosition = start + Vector2.up * 130 * a;
                rt.localScale = Vector3.one * (a < 0.15f ? Mathf.Lerp(0.5f, 1.15f, a / 0.15f) : 1f);
                foreach (var g in graphics) { var c = g.color; c.a = 1f - Mathf.Max(0, a - 0.6f) / 0.4f; g.color = c; }
                yield return null;
            }
            Destroy(rt.gameObject);
        }

        // ---------------------------------------------------------------- warnings (not enough money / requirements)
        RectTransform warnRt; Text warnText; float warnTimer;

        public void ShowWarn(string msg)
        {
            if (!warnRt)
            {
                var bg = UIKit.Image(safe, "Warning", ES("frame_white_shop"), new Color(0.95f, 0.25f, 0.22f, 0.98f));
                warnRt = bg.rectTransform;
                warnRt.Place(new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(760, 74));
                var ol = bg.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.35f, 0f, 0f, 0.9f); ol.effectDistance = new Vector2(4, -4);
                var ic = UIKit.Text(warnRt, "Icon", "!", 54, new Color(1f, 0.92f, 0.3f)); ic.fontStyle = FontStyle.Bold;
                ic.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(50, 70));
                warnText = Bold(warnRt, "T", "", 32, Color.white);
                warnText.rectTransform.Stretch(66, 4, 20, 4);
                foreach (var g in warnRt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }
            warnText.text = msg;
            warnRt.sizeDelta = new Vector2(Mathf.Clamp(warnText.preferredWidth + 110f, 420f, 1200f), 74f);
            warnRt.anchoredPosition = new Vector2(0, R && R.IsBusy ? -228 : -160);   // never on top of the tutorial line
            warnRt.gameObject.SetActive(true);
            warnRt.SetAsLastSibling();
            warnTimer = 2.2f;
        }

        void TickWarn()
        {
            if (!warnRt || !warnRt.gameObject.activeSelf) return;
            warnTimer -= Time.unscaledDeltaTime;
            float shake = warnTimer > 1.9f ? Mathf.Sin(Time.unscaledTime * 60f) * 10f : 0f;
            warnRt.anchoredPosition = new Vector2(shake, R && R.IsBusy ? -228 : -160);   // below the tutorial line
            var cg = warnRt.GetComponent<CanvasGroup>();
            if (!cg) cg = warnRt.gameObject.AddComponent<CanvasGroup>();   // (?? does not work on Unity objects)
            cg.alpha = Mathf.Clamp01(warnTimer / 0.4f);
            if (warnTimer <= 0f) warnRt.gameObject.SetActive(false);
        }

        static Image Slab(Transform parent, string name, Color col) => UIKit.Image(parent, name, LS("frame_unlocked"), col, true);

        static Button LegoButton(Transform parent, string name, string label, Sprite sprite, int size, System.Action click)
        {
            var b = UIKit.Button(parent, name, sprite, label, size, () => click());
            if (label != null) b.Label().fontStyle = FontStyle.Bold;
            return b;
        }

        void BuildRefPanels()
        {
            BuildAurasPanel();
            BuildSellPanel();
            BuildTravelPanel();
            BuildFusePanel();
        }

        // ================================================================== AURAS
        RectTransform auraRow;

        void BuildAurasPanel()
        {
            var body = RefWindow(PanelId.Auras, "AURAS", new Color(0.62f, 0.62f, 0.95f), LS("ic_stamina"), new Vector2(1400, 640));
            var sr = body.gameObject.AddComponent<ScrollRect>();
            var vp = UIKit.Rect(body, "Viewport").Stretch(0, 14, 0, 0);
            vp.gameObject.AddComponent<RectMask2D>();
            vp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
            auraRow = UIKit.Rect(vp, "Cards");
            auraRow.anchorMin = new Vector2(0, 0); auraRow.anchorMax = new Vector2(0, 1); auraRow.pivot = new Vector2(0, 0.5f);
            auraRow.sizeDelta = Vector2.zero;
            var h = auraRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 18; h.padding = new RectOffset(10, 10, 10, 10); h.childControlWidth = false; h.childControlHeight = true; h.childForceExpandHeight = true; h.childForceExpandWidth = false;
            auraRow.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp; sr.content = auraRow; sr.vertical = false; sr.horizontal = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;
        }

        void RefreshAuras()
        {
            UIKit.Clear(auraRow);
            int lvl = 0;
            foreach (var a in G.database.auras)
            {
                lvl++;
                var aura = a;
                bool owned = G.HasAura(a.auraId), equipped = G.Data.equippedAuraId == a.auraId;
                var card = UIKit.Image(auraRow, a.auraId, RarityCard(a.rarity, out var tint), Color.Lerp(tint, a.color, 0.55f), true);
                card.gameObject.AddComponent<LayoutElement>().preferredWidth = 300;
                card.rectTransform.sizeDelta = new Vector2(300, 0);
                if (equipped)
                {
                    var ol = card.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.4f, 1f, 0.3f); ol.effectDistance = new Vector2(5, -5);
                }
                Bold(card.transform, "Name", a.displayName, 32, Color.white, TextAnchor.UpperCenter).rectTransform.Stretch(6, 0, 6, 10);
                UIKit.Text(card.transform, "Lvl", $"Lvl {lvl} <color=#{RarityInfo.Hex(a.rarity)}>{a.rarity}</color>", 22, Color.white, TextAnchor.UpperCenter).rectTransform.Stretch(6, 0, 6, 48);
                // picture: a cream frame with the stamina bolt glowing in the aura colour
                var pic = UIKit.Image(card.transform, "Pic", LS("home_card_frame"), new Color(0.98f, 0.94f, 0.85f));
                pic.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(240, 210)); pic.rectTransform.pivot = new Vector2(0.5f, 1);
                var glow = UIKit.Image(pic.transform, "Glow", LS("ui_panel"), new Color(a.color.r, a.color.g, a.color.b, 0.55f));
                glow.rectTransform.Stretch(26, 22, 26, 22);
                var bolt = UIKit.Image(pic.transform, "Bolt", LS("ic_stamina"), Color.Lerp(Color.white, a.color, 0.35f)); bolt.preserveAspect = true;
                bolt.rectTransform.Stretch(40, 26, 40, 26);
                var mult = Slab(card.transform, "Mult", new Color(0.1f, 0.1f, 0.12f, 0.55f));
                mult.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(270, 50)); mult.rectTransform.pivot = new Vector2(0.5f, 1);
                Bold(mult.transform, "T", $"<color=#7CFC5A>x{a.staminaMultiplier:0.##}</color> Stamina", 30, Color.white).rectTransform.Stretch();
                string label = equipped ? "Unequip" : owned ? "Equip" : Fmt.Cash(a.cost);
                bool afford = owned || G.CanAfford(a.cost);
                var btn = LegoButton(card.transform, "Buy", label, equipped ? LS("btn_buy") : owned ? LS("btn_on") : afford ? LS("btn_buy") : LS("btn_gray"), 32, () =>
                {
                    if (equipped) { G.Data.equippedAuraId = ""; G.MarkDirty(); G.Changed(); RefreshAuras(); return; }
                    if (G.BuyOrEquipAura(aura)) RefreshAuras();
                });
                ((RectTransform)btn.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(250, 70));
            }
        }

        // ================================================================== SELL MONSTERS
        RectTransform sellGrid;
        Text sellTotal, sellSelectAllText;
        Button sellButton, sortValueBtn, sortRarityBtn;
        readonly HashSet<string> sellPicked = new HashSet<string>();
        bool sellByRarity;

        void BuildSellPanel()
        {
            var body = RefWindow(PanelId.Sell, "Sell Monsters", new Color(0.55f, 0.92f, 0.2f), S ? S.iconCollection : null, new Vector2(1300, 860));
            var left = UIKit.Rect(body, "Left"); left.Anchor(0, 0, 0, 1, new Vector2(0, 1)); left.offsetMin = new Vector2(0, 150); left.offsetMax = new Vector2(250, 0);
            Bold(left, "Sort", "Sort By:", 30, Color.white, TextAnchor.MiddleCenter).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(240, 44));
            sortValueBtn = LegoButton(left, "Value", "Value", LS("btn_buy"), 30, () => { sellByRarity = false; RefreshSell(); });
            ((RectTransform)sortValueBtn.transform).Place(new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(230, 64));
            sortRarityBtn = LegoButton(left, "Rarity", "Rarity", LS("btn_gray"), 30, () => { sellByRarity = true; RefreshSell(); });
            ((RectTransform)sortRarityBtn.transform).Place(new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(230, 64));
            var all = LegoButton(left, "SelectAll", null, LS("frame_unlocked"), 0, () =>
            {
                var sellable = SellableList();
                if (sellPicked.Count >= sellable.Count) sellPicked.Clear(); else foreach (var d in sellable) sellPicked.Add(d.instanceId);
                RefreshSell();
            });
            ((RectTransform)all.transform).Place(new Vector2(0.5f, 1), new Vector2(0, -222), new Vector2(230, 64));
            all.GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.2f);
            sellSelectAllText = Bold(all.transform, "T", "Select All", 28, Color.white, TextAnchor.MiddleCenter);
            sellSelectAllText.rectTransform.Stretch(40, 0, 6, 0);
            UIKit.Text(left, "Note", "Monsters equipped in your pen cannot be sold.", 20, new Color(0.85f, 0.85f, 0.9f), TextAnchor.UpperLeft).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -306), new Vector2(230, 90));

            var gridBg = Slab(body, "GridBg", new Color(0.14f, 0.15f, 0.18f, 1f));
            gridBg.rectTransform.Stretch(262, 150, 0, 0);
            var sr = UIKit.ScrollList(gridBg.transform, "Grid", true, new Vector2(300, 270), out sellGrid);
            ((RectTransform)sr.transform).Stretch(6, 6, 6, 6);

            var bottom = Slab(body, "Bottom", new Color(0.12f, 0.12f, 0.14f, 1f));
            bottom.rectTransform.Anchor(0, 0, 1, 0, new Vector2(0.5f, 0)); bottom.rectTransform.offsetMin = new Vector2(0, 0); bottom.rectTransform.offsetMax = new Vector2(0, 130);
            Bold(bottom.transform, "L", "Total Value:", 44, Color.white, TextAnchor.MiddleLeft).rectTransform.Stretch(30, 0, 700, 0);
            var cashIc = UIKit.Image(bottom.transform, "Cash", LS("ic_money1_reward"), Color.white); cashIc.preserveAspect = true;
            cashIc.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(300, 0), new Vector2(90, 80));
            sellTotal = Bold(bottom.transform, "Total", "$0", 52, Color.white, TextAnchor.MiddleLeft);
            sellTotal.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(400, 0), new Vector2(330, 80));
            sellButton = LegoButton(bottom.transform, "Sell", "Sell (0)", LS("btn_gray"), 44, () =>
            {
                var picked = SellableList().Where(d => sellPicked.Contains(d.instanceId)).ToList();
                if (picked.Count == 0) return;
                G.SellMany(picked);
                sellPicked.Clear();
                RefreshSell();
            });
            ((RectTransform)sellButton.transform).Place(new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(400, 96));
        }

        List<OwnedDino> SellableList()
        {
            var list = G.Data.dinosaurs.Where(d => !d.active).Concat(G.Data.securedCatches).Where(d => G.database.GetDino(d.dinoId)).ToList();
            return sellByRarity
                ? list.OrderByDescending(d => (int)G.database.GetDino(d.dinoId).rarity).ThenByDescending(G.SellValue).ToList()
                : list.OrderByDescending(G.SellValue).ToList();
        }

        void RefreshSell()
        {
            if (!sellGrid) return;
            UIKit.Clear(sellGrid);
            sortValueBtn.GetComponent<Image>().sprite = sellByRarity ? LS("btn_gray") : LS("btn_buy");
            sortRarityBtn.GetComponent<Image>().sprite = sellByRarity ? LS("btn_buy") : LS("btn_gray");
            var list = SellableList();
            sellPicked.RemoveWhere(id => !list.Any(d => d.instanceId == id));
            double total = 0;
            foreach (var d in list)
            {
                var cfg = G.database.GetDino(d.dinoId);
                bool picked = sellPicked.Contains(d.instanceId);
                if (picked) total += G.SellValue(d);
                var dd = d;
                var card = UIKit.Image(sellGrid, d.instanceId, LS("frame_unlocked"), picked ? new Color(0.2f, 0.32f, 0.2f) : new Color(0.2f, 0.21f, 0.25f), true);
                if (picked) { var ol = card.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.4f, 1f, 0.3f); ol.effectDistance = new Vector2(4, -4); }
                Bold(card.transform, "Name", cfg.displayName, 24, RarityInfo.Color(cfg.rarity), TextAnchor.UpperLeft).rectTransform.Stretch(12, 0, 8, 8);
                string tag = (d.variant != DinoVariant.Normal ? d.variant.ToString().ToUpper() + " " : "") + (d.size != PetSize.Normal ? SizeInfo.Label(d.size).Trim().ToUpper() : "");
                if (tag != "") Bold(card.transform, "Tag", tag, 18, new Color(1f, 0.85f, 0.35f), TextAnchor.UpperLeft).rectTransform.Stretch(12, 0, 8, 38);
                var ic = UIKit.Image(card.transform, "Icon", cfg.icon, VariantInfo.Tint(d.variant)); ic.preserveAspect = true;
                ic.rectTransform.Stretch(60, 92, 60, 58);
                Bold(card.transform, "Inc", Fmt.Cash(G.DinoIncome(d)) + "/s", 28, new Color(0.45f, 1f, 0.35f)).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 52), new Vector2(280, 36));
                var price = Slab(card.transform, "Price", new Color(0.1f, 0.1f, 0.12f, 1f));
                price.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(270, 46));
                var pc = UIKit.Image(price.transform, "C", LS("ic_money1_reward"), Color.white); pc.preserveAspect = true;
                pc.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(46, 40));
                Bold(price.transform, "V", Fmt.Cash(G.SellValue(d)), 28, Color.white, TextAnchor.MiddleLeft).rectTransform.Stretch(62, 0, 6, 0);
                if (picked)
                {
                    var chk = UIKit.Image(card.transform, "Check", LS("btn_plus"), Color.white);
                    chk.rectTransform.Place(new Vector2(1, 1), new Vector2(8, 8), new Vector2(46, 46));
                }
                var b = card.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => { if (!sellPicked.Remove(dd.instanceId)) sellPicked.Add(dd.instanceId); AudioManager.I?.Play(SfxId.Click); RefreshSell(); });
            }
            if (list.Count == 0)
            {
                var e = UIKit.Text(sellGrid, "Empty", "Nothing to sell.\nMonsters you carry or keep stored show up here.", 26, new Color(0.8f, 0.8f, 0.85f), TextAnchor.MiddleCenter);
                e.rectTransform.sizeDelta = new Vector2(300, 270);
            }
            sellTotal.text = Fmt.Cash(total);
            sellButton.Label().text = $"Sell ({sellPicked.Count})";
            sellButton.GetComponent<Image>().sprite = sellPicked.Count > 0 ? LS("btn_buy") : LS("btn_gray");
            sellSelectAllText.text = list.Count > 0 && sellPicked.Count >= list.Count ? "Deselect" : "Select All";
        }

        // ================================================================== JURASSIC AIRLINES
        RectTransform travelBody;

        void BuildTravelPanel()
        {
            travelBody = RefWindow(PanelId.Travel, "JURASSIC AIRLINES", new Color(0.7f, 0.72f, 0.95f), null, new Vector2(1240, 760));
        }

        void RefreshTravel()
        {
            UIKit.Clear(travelBody);
            var zones = G.database.zones;
            int next = -1;
            for (int i = 0; i < zones.Count; i++) if (!G.IsZoneUnlocked(zones[i])) { next = i; break; }

            // Captain Pip: the stamina gate for the next flight (like the original's popup)
            var top = Slab(travelBody, "Captain", new Color(0.16f, 0.17f, 0.2f, 1f));
            top.rectTransform.Anchor(0, 1, 1, 1, new Vector2(0.5f, 1)); top.rectTransform.sizeDelta = new Vector2(0, 330); top.rectTransform.anchoredPosition = Vector2.zero;
            var portrait = UIKit.Image(top.transform, "Portrait", LS("ui_panel"), new Color(0.98f, 0.95f, 0.88f));
            portrait.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(18, 10), new Vector2(250, 260));
            var face = UIKit.Image(portrait.transform, "Face", G.database.starterPet ? G.database.starterPet.icon : null, Color.white); face.preserveAspect = true;
            face.rectTransform.Stretch(16, 30, 16, 12);
            var tag = UIKit.Image(portrait.transform, "Tag", LS("btn_yellow_sq"), new Color(1f, 0.75f, 0.3f));
            tag.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, -16), new Vector2(230, 52));
            Bold(tag.transform, "T", "CAPTAIN PIP", 28, Color.white).rectTransform.Stretch();
            var bubble = UIKit.Image(top.transform, "Bubble", LS("ui_panel"), Color.white);
            bubble.rectTransform.Stretch(300, 150, 20, 20);
            string say;
            if (next < 0) say = "You've flown everywhere, captain! Pick any zone below to start your next run there.";
            else if (G.Stamina < zones[next].minimumStamina) say = $"Whoa there, rookie! My pteranodons only carry seasoned wranglers. Come back with {Fmt.Num(zones[next].minimumStamina)} Stamina and your wings are waiting!";
            else if (!G.CanAfford(zones[next].cashCost)) say = $"You're strong enough for {zones[next].displayName}! A ticket costs {Fmt.Cash(zones[next].cashCost)}.";
            else say = $"All aboard for {zones[next].displayName}! Tap Fly below and your runs can start there.";
            UIKit.Text(bubble.transform, "T", say, 26, new Color(0.12f, 0.12f, 0.15f), TextAnchor.MiddleLeft, false).rectTransform.Stretch(22, 10, 22, 10);
            if (next >= 0)
            {
                double need = zones[next].minimumStamina;
                Bold(top.transform, "YS", "YOUR STAMINA", 24, new Color(1f, 0.8f, 0.3f), TextAnchor.MiddleLeft).rectTransform.Place(new Vector2(0, 0), new Vector2(380, 104), new Vector2(300, 32));
                Bold(top.transform, "Go", G.Stamina >= need ? "READY!" : $"{Fmt.Num(need - G.Stamina)} TO GO", 24, Color.white, TextAnchor.MiddleRight).rectTransform.Place(new Vector2(1, 0), new Vector2(-24, 104), new Vector2(300, 32));
                var bar = Slab(top.transform, "Bar", new Color(0.12f, 0.08f, 0.25f, 1f));
                bar.rectTransform.Anchor(0, 0, 1, 0, new Vector2(0, 0)); bar.rectTransform.offsetMin = new Vector2(360, 40); bar.rectTransform.offsetMax = new Vector2(-20, 96);
                var fill = UIKit.Image(bar.transform, "Fill", LS("ui_panel"), new Color(1f, 0.78f, 0.15f));
                fill.rectTransform.Anchor(0, 0, Mathf.Clamp01((float)(G.Stamina / need)), 1, new Vector2(0, 0.5f)); fill.rectTransform.offsetMin = new Vector2(5, 5); fill.rectTransform.offsetMax = new Vector2(-5, -5);
                Bold(bar.transform, "V", $"{Fmt.Num(G.Stamina)} / {Fmt.Num(need)}", 32, Color.white).rectTransform.Stretch();
                var bolt = UIKit.Image(top.transform, "Bolt", LS("ic_stamina"), Color.white); bolt.preserveAspect = true;
                bolt.rectTransform.Place(new Vector2(0, 0), new Vector2(312, 34), new Vector2(66, 66));
                UIKit.Text(top.transform, "Hint", "Train on your Monster Machine to earn Stamina.", 22, Color.white, TextAnchor.MiddleCenter).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(150, 6), new Vector2(760, 30));
            }

            // flights: every zone as a ticket row
            var list = UIKit.Rect(travelBody, "Flights").Stretch(0, 0, 0, 344);
            var sr = UIKit.ScrollList(list, "List", false, Vector2.zero, out var content);
            ((RectTransform)sr.transform).Stretch();
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                int zi = i;
                bool unlocked = G.IsZoneUnlocked(z), isStart = G.StartZoneIndex == i;
                string reason = unlocked ? null : G.ZoneLockReason(z);
                var row = Slab(content, z.displayName, isStart ? new Color(0.18f, 0.32f, 0.18f) : new Color(0.18f, 0.19f, 0.23f));
                row.Layout(96); row.rectTransform.sizeDelta = new Vector2(0, 96);
                var tint = UIKit.Image(row.transform, "Tint", LS("ui_panel"), z.themeColor);
                tint.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(70, 70));
                Bold(tint.transform, "N", (i + 1).ToString(), 34, Color.white).rectTransform.Stretch();
                Bold(row.transform, "T", z.displayName, 32, Color.white, TextAnchor.MiddleLeft).rectTransform.Stretch(100, 30, 380, 6);
                UIKit.Text(row.transform, "D", $"⚡{Fmt.Num(z.minimumStamina)}   ·   {(z.cashCost > 0 ? Fmt.Cash(z.cashCost) : "Free")}", 22, new Color(0.85f, 0.85f, 0.9f), TextAnchor.MiddleLeft).rectTransform.Stretch(100, 6, 380, 52);
                Button b;
                if (unlocked && isStart) { b = LegoButton(row.transform, "B", "Starting here", LS("btn_gray"), 26, () => { }); b.interactable = false; }
                else if (unlocked) b = LegoButton(row.transform, "B", "Start here", LS("btn_on"), 28, () => { G.SetStartZone(zones[zi]); RefreshTravel(); });
                else if (reason == null) b = LegoButton(row.transform, "B", "Fly " + Fmt.Cash(z.cashCost), LS("btn_buy"), 28, () => { if (G.UnlockZone(zones[zi])) RefreshTravel(); });
                else b = LegoButton(row.transform, "B", reason, LS("btn_gray"), 22, () => { if (reason.Contains("$")) G.WarnMoney(z.cashCost); else G.Warn("Requirements not met: " + reason); });
                ((RectTransform)b.transform).Place(new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(330, 70));
            }
        }

        // ================================================================== FUSE MACHINE
        RectTransform fuseBody;
        readonly List<OwnedDino> fusePicked = new List<OwnedDino>();
        bool fusePicking, fuseIncludePen;

        void BuildFusePanel()
        {
            fuseBody = RefWindow(PanelId.Fuse, "Fuse Machine", new Color(0.78f, 0.45f, 0.95f), null, new Vector2(1000, 760));
        }

        List<OwnedDino> FuseCandidates()
        {
            IEnumerable<OwnedDino> src = G.Data.securedCatches.Concat(G.Data.dinosaurs.Where(d => fuseIncludePen || !d.active));
            src = src.Where(d => d.size != SizeInfo.Max && G.database.GetDino(d.dinoId) && !fusePicked.Contains(d));
            if (fusePicked.Count > 0) { var f = fusePicked[0]; src = src.Where(d => d.dinoId == f.dinoId && d.size == f.size); }
            return src.ToList();
        }

        void RefreshFuse()
        {
            UIKit.Clear(fuseBody);
            fusePicked.RemoveAll(d => !G.Data.dinosaurs.Contains(d) && !G.Data.securedCatches.Contains(d));
            if (fusePicking) { FusePicker(); return; }
            Bold(fuseBody, "H1", "Bring <color=#FF5A4A>3</color> same Monsters to Fuse", 34, Color.white).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(900, 44));
            Bold(fuseBody, "H2", $"<color=#7CFC5A><i>Fusing</i></color> makes the biggest one <color=#7CFC5A>grow a size</color>!  <size=20>({G.FuseChance * 100:0}% chance)</size>", 24, Color.white).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(900, 34));
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var d = i < fusePicked.Count ? fusePicked[i] : null;
                var cfg = d != null ? G.database.GetDino(d.dinoId) : null;
                var box = Slab(fuseBody, "Slot" + i, new Color(0.15f, 0.15f, 0.18f, 1f));
                box.rectTransform.Place(new Vector2(0.5f, 1), new Vector2((i - 1) * 270, -100), new Vector2(240, 200)); box.rectTransform.pivot = new Vector2(0.5f, 1);
                if (cfg)
                {
                    var ic = UIKit.Image(box.transform, "Icon", cfg.icon, VariantInfo.Tint(d.variant)); ic.preserveAspect = true;
                    ic.rectTransform.Stretch(30, 50, 30, 40);
                    Bold(box.transform, "N", Short(cfg.displayName, 14), 22, Color.white, TextAnchor.UpperCenter).rectTransform.Stretch(4, 0, 4, 6);
                    var rm = LegoButton(box.transform, "Remove", "Remove", LS("btn_red"), 22, () => { fusePicked.Remove(d); RefreshFuse(); });
                    ((RectTransform)rm.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(160, 42));
                }
                else
                {
                    Bold(box.transform, "E", "Empty", 30, Color.white, TextAnchor.UpperCenter).rectTransform.Stretch(4, 0, 4, 10);
                    var add = LegoButton(box.transform, "Add", "+", LS("btn_buy"), 48, () => { fusePicking = true; RefreshFuse(); });
                    ((RectTransform)add.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(170, 72));
                }
                string size = fusePicked.Count > 0 ? SizeInfo.Label(fusePicked[0].size).Trim() : "";
                Bold(fuseBody, "Size" + i, size == "" ? "NORMAL" : size, 24, Color.white).rectTransform.Place(new Vector2(0.5f, 1), new Vector2((i - 1) * 270, -306), new Vector2(240, 30));
                // connector to the result box
                var line = UIKit.Image(fuseBody, "Wire" + i, null, new Color(0.15f, 0.15f, 0.18f));
                line.rectTransform.Place(new Vector2(0.5f, 1), new Vector2((i - 1) * 270, -340), new Vector2(12, 60));
                if (slot == 1) continue;
                var h = UIKit.Image(fuseBody, "WireH" + i, null, new Color(0.15f, 0.15f, 0.18f));
                h.rectTransform.Place(new Vector2(0.5f, 1), new Vector2((i - 1) * 190, -394), new Vector2(170, 12));
            }
            var result = Slab(fuseBody, "Result", new Color(0.15f, 0.15f, 0.18f, 1f));
            result.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -400), new Vector2(170, 150)); result.rectTransform.pivot = new Vector2(0.5f, 1);
            if (fusePicked.Count == 3)
            {
                var cfg = G.database.GetDino(fusePicked[0].dinoId);
                var ic = UIKit.Image(result.transform, "Icon", cfg.icon, Color.white); ic.preserveAspect = true; ic.rectTransform.Stretch(14, 28, 14, 10);
                Bold(result.transform, "S", SizeInfo.Label(fusePicked[0].size + 1).Trim(), 22, new Color(1f, 0.85f, 0.3f), TextAnchor.LowerCenter).rectTransform.Stretch(2, 4, 2, 0);
            }
            else Bold(result.transform, "Q", "?", 90, Color.white).rectTransform.Stretch();
            int left = 3 - fusePicked.Count;
            var go = LegoButton(fuseBody, "Go", left > 0 ? $"{left} Monster{(left > 1 ? "s" : "")} Left" : "FUSE!", left > 0 ? LS("btn_gray") : LS("btn_buy"), 36, () =>
            {
                if (fusePicked.Count < 3) { fusePicking = true; RefreshFuse(); return; }
                var cfg = G.database.GetDino(fusePicked[0].dinoId);
                // the Fuse rules work on pen pets: carried ones are put in the pen (stored) first
                foreach (var d in fusePicked) if (G.Data.securedCatches.Remove(d)) { d.active = false; G.Data.dinosaurs.Add(d); }
                bool ok = G.Fuse(new List<OwnedDino>(fusePicked), out var res);
                fusePicked.Clear();
                ShowBanner(ok ? "FUSION SUCCESS!" : "No luck this time.", ok ? $"{SizeInfo.Label(res.size)}{cfg.displayName}!" : "All 3 monsters were lost", ok ? new Color(1f, 0.7f, 0.2f) : new Color(0.5f, 0.5f, 0.6f), 2.2f, cfg.icon);
                RefreshFuse();
            });
            ((RectTransform)go.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(380, 80));
        }

        void FusePicker()
        {
            Bold(fuseBody, "H", "Select Monsters to Fuse!", 36, Color.white).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(-80, -4), new Vector2(700, 50));
            var tog = LegoButton(fuseBody, "Pen", null, LS("frame_unlocked"), 0, () => { fuseIncludePen = !fuseIncludePen; RefreshFuse(); });
            ((RectTransform)tog.transform).Place(new Vector2(1, 1), new Vector2(-6, -4), new Vector2(54, 54));
            tog.GetComponent<Image>().color = fuseIncludePen ? new Color(0.35f, 0.85f, 0.3f) : new Color(0.15f, 0.15f, 0.18f);
            UIKit.Text(fuseBody, "PenT", "Include monsters\nin your pen", 18, Color.white, TextAnchor.MiddleRight).rectTransform.Place(new Vector2(1, 1), new Vector2(-66, -4), new Vector2(200, 54));
            var gridBg = Slab(fuseBody, "GridBg", new Color(0.15f, 0.15f, 0.18f, 1f));
            gridBg.rectTransform.Stretch(0, 100, 0, 64);
            var sr = UIKit.ScrollList(gridBg.transform, "Grid", true, new Vector2(210, 200), out var grid);
            ((RectTransform)sr.transform).Stretch(6, 6, 6, 6);
            var cands = FuseCandidates();
            foreach (var d in cands)
            {
                var cfg = G.database.GetDino(d.dinoId);
                var dd = d;
                var card = Slab(grid, d.instanceId, new Color(0.22f, 0.22f, 0.27f, 1f));
                var ic = UIKit.Image(card.transform, "Icon", cfg.icon, VariantInfo.Tint(d.variant)); ic.preserveAspect = true;
                ic.rectTransform.Stretch(26, 56, 26, 10);
                Bold(card.transform, "N", Short(cfg.displayName, 13), 20, RarityInfo.Color(cfg.rarity), TextAnchor.LowerCenter).rectTransform.Stretch(4, 26, 4, 0);
                Bold(card.transform, "S", SizeInfo.Label(d.size).Trim() == "" ? "NORMAL" : SizeInfo.Label(d.size).Trim(), 18, new Color(1f, 0.85f, 0.35f), TextAnchor.LowerCenter).rectTransform.Stretch(4, 4, 4, 0);
                var b = card.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => { fusePicked.Add(dd); if (fusePicked.Count >= 3) fusePicking = false; AudioManager.I?.Play(SfxId.Click); RefreshFuse(); });
            }
            if (cands.Count == 0)
            {
                var e = UIKit.Text(grid, "Empty", fusePicked.Count > 0 ? "No more of this monster at this size." : "No monsters to fuse yet.", 24, new Color(0.8f, 0.8f, 0.85f), TextAnchor.MiddleCenter);
                e.rectTransform.sizeDelta = new Vector2(210, 200);
            }
            var back = LegoButton(fuseBody, "Back", "Back", LS("btn_on"), 34, () => { fusePicking = false; RefreshFuse(); });
            ((RectTransform)back.transform).Place(new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(300, 80));
        }
    }
}
