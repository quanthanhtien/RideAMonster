using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Owns player progression and the economy (spec v2): stamina = (base + trained + index) x aura,
    /// pen Active/Stored with per-second income, Dino Machines, auras, Dino Index rewards, fuse, sell,
    /// Jurassic Airlines zones, revives.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Header("Config")]
        public GameDatabaseSO database;
        public UISkinSO uiSkin;
        public AudioLibrarySO audioLibrary;
        public RuntimeAssetsSO runtimeAssets;

        public PlayerSaveData Data { get; private set; }
        public EconomyConfigSO Eco => database.economy;

        public event Action OnChanged;
        public event Action<OwnedDino> OnDinoTamed;
        public event Action<List<OwnedDino>> OnDeposited;
        public event Action<string> OnToast;
        public event Action<int> OnLevelUp;
        public event Action OnCollectionChanged;

        public double OfflineReward { get; private set; }
        public double OfflineSeconds { get; private set; }

        float incomeAccumulator;
        float autosaveTimer;
        bool dirty;

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60;
#if UNITY_EDITOR
            Application.runInBackground = true;
#endif
            Data = SaveManager.Load();
            // the first riding machine is free from the start (no purchase needed)
            if (database && database.machines.Count > 0 && database.machines[0] && !Data.unlockedMachineIds.Contains(database.machines[0].machineId))
                Data.unlockedMachineIds.Add(database.machines[0].machineId);
            QualitySettings.SetQualityLevel(Mathf.Clamp(Data.qualityLevel, 0, QualitySettings.names.Length - 1), true);
            RefillRevives();
            ComputeOffline();
        }

        void ComputeOffline()
        {
            if (Data.lastSaveUnix <= 0) return;
            double seconds = Math.Min(TimeUtil.Now - Data.lastSaveUnix, Eco.offlineMaxHours * 3600.0);
            if (seconds < 60) return;
            OfflineSeconds = seconds;
            OfflineReward = Math.Floor(IncomePerSecond(true) * seconds * Eco.offlineEfficiency);
        }

        public void ClaimOffline(bool doubled) => ClaimOffline(doubled ? 2 : 1);

        public void ClaimOffline(int mult)
        {
            if (OfflineReward <= 0) return;
            bool doubled = mult > 1;
            AddCash(OfflineReward * Mathf.Max(1, mult), "offline");
            Analytics.Log("offline_reward_claimed", ("amount", OfflineReward), ("doubled", doubled));
            OfflineReward = 0;
            SaveNow();
        }

        void Update()
        {
            incomeAccumulator += Time.unscaledDeltaTime;
            if (incomeAccumulator >= 1f)
            {
                incomeAccumulator -= 1f;
                double inc = IncomePerSecond();
                if (inc > 0) { Data.cash += inc; Data.lifetimeCash += inc; Changed(); }
            }
            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer > 20f || (dirty && autosaveTimer > 3f)) SaveNow();
        }

        void OnApplicationPause(bool pause) { if (pause) SaveNow(); }
        void OnApplicationQuit() => SaveNow();

        public void SaveNow() { autosaveTimer = 0; dirty = false; SaveManager.Save(Data); }
        public void MarkDirty() { dirty = true; }
        public void Changed() { OnChanged?.Invoke(); }
        public void Toast(string msg) { OnToast?.Invoke(msg); }
        public event Action<string> OnWarn;
        /// <summary>Red warning for the whole game (fail sound): requirements not met, maxed, locked...</summary>
        public void Warn(string msg) { AudioManager.I?.Play(SfxId.Fail); if (OnWarn != null) OnWarn(msg); else Toast(msg); }
        /// <summary>Standard "not enough money" warning with how much is missing.</summary>
        public void WarnMoney(double cost) => Warn($"Not enough money! Need {Fmt.Cash(Math.Max(0, cost - Data.cash))} more");

        // ---------------- Cash ----------------
        public bool CanAfford(double cost) => Data.cash >= cost - 0.0001;

        public bool Spend(double cost, string reason)
        {
            if (!CanAfford(cost)) { WarnMoney(cost); return false; }
            Data.cash -= cost;
            dirty = true;
            Changed();
            return true;
        }

        public void AddCash(double amount, string reason)
        {
            if (amount <= 0) return;
            Data.cash += amount;
            Data.lifetimeCash += amount;
            dirty = true;
            Changed();
        }

        public bool IncomeBoostActive => Data.incomeBoostUntilUnix > TimeUtil.Now;

        public void ActivateIncomeBoost(int seconds)
        {
            long start = Math.Max(TimeUtil.Now, Data.incomeBoostUntilUnix);
            Data.incomeBoostUntilUnix = start + seconds;
            Toast("Income x2 for " + Fmt.Time(seconds) + "!");
            SaveNow(); Changed();
        }

        // ---------------- XP ----------------
        public double XpToNext(int level) => Math.Floor(40 * Math.Pow(level, 1.45));

        public void AddXp(double xp)
        {
            Data.xp += xp;
            bool leveled = false;
            while (Data.xp >= XpToNext(Data.playerLevel)) { Data.xp -= XpToNext(Data.playerLevel); Data.playerLevel++; leveled = true; }
            if (leveled) { OnLevelUp?.Invoke(Data.playerLevel); AudioManager.I?.Play(SfxId.Upgrade); }
            dirty = true;
        }

        // ---------------- Stamina ⚡ ----------------
        static AuraConfigSO noAura;
        /// <summary>Equipped aura, or a x1 "no aura" until the player buys one (Silver costs $100 in the original).</summary>
        public AuraConfigSO EquippedAura
        {
            get
            {
                var a = string.IsNullOrEmpty(Data.equippedAuraId) ? null : database.GetAura(Data.equippedAuraId);
                if (a && HasAura(a.auraId)) return a;
                if (!noAura) { noAura = ScriptableObject.CreateInstance<AuraConfigSO>(); noAura.auraId = ""; noAura.displayName = "No Aura"; noAura.staminaMultiplier = 1f; }
                return noAura;
            }
        }
        public double RawStamina => Eco.baseStamina + Data.trainedStamina + Data.indexStamina;
        /// <summary>The ⚡ value compared against each pet's Required.</summary>
        public int Stamina => (int)Math.Floor(RawStamina * EquippedAura.staminaMultiplier);

        public bool CanRide(DinosaurConfigSO d, PetSize s) => Stamina > d.RequiredFor(s);

        /// <summary>Seconds the green ring lasts on this pet (more headroom = longer ride).</summary>
        public float RideSeconds(DinosaurConfigSO d, PetSize s)
        {
            float ratio = Stamina / (float)Mathf.Max(1, d.RequiredFor(s));
            return Mathf.Clamp(Eco.baseRideSeconds * Mathf.Sqrt(ratio) * 1.2f, 3f, Eco.maxRideSeconds);
        }

        // ---------------- Machines ----------------
        public bool HasMachine(string id) => Data.unlockedMachineIds.Contains(id);
        public float MachineMultiplier => 1f + Data.machineUpgradeLevel * Eco.machineUpgradeStep;
        public double NextMachineUpgradeCost => Data.machineUpgradeLevel < Eco.machineUpgradeMaxLevel ? Math.Floor(Eco.machineUpgradeBaseCost * Math.Pow(Eco.machineUpgradeGrowth, Data.machineUpgradeLevel)) : -1;

        public bool BuyMachine(DinoMachineConfigSO m)
        {
            if (HasMachine(m.machineId)) return true;
            if (!Spend(m.unlockCost, "machine")) return false;
            Data.unlockedMachineIds.Add(m.machineId);
            AudioManager.I?.Play(SfxId.Buy);
            Toast(m.displayName + " unlocked!");
            Analytics.Log("machine_unlocked", ("machine_id", m.machineId));
            SaveNow(); Changed();
            return true;
        }

        public bool UpgradeMachines()
        {
            double c = NextMachineUpgradeCost;
            if (c < 0) { Toast("Machines maxed"); return false; }
            if (!Spend(c, "machine_upgrade")) return false;
            Data.machineUpgradeLevel++;
            AudioManager.I?.Play(SfxId.Upgrade);
            Toast($"Machine speed x{MachineMultiplier:0.00}");
            Analytics.Log("machine_upgraded", ("level", Data.machineUpgradeLevel));
            SaveNow(); Changed();
            return true;
        }

        public void AddTrainedStamina(double amount)
        {
            Data.trainedStamina += amount;
            AddXp(Eco.xpPerTrainSecond * 0.5f);
            dirty = true;
            Changed();
        }

        // ---------------- Auras ----------------
        public bool HasAura(string id) => Data.unlockedAuraIds.Contains(id);

        public bool BuyOrEquipAura(AuraConfigSO a)
        {
            if (!HasAura(a.auraId))
            {
                if (!Spend(a.cost, "aura")) return false;
                Data.unlockedAuraIds.Add(a.auraId);
                AudioManager.I?.Play(SfxId.Buy);
                Analytics.Log("aura_purchased", ("aura_id", a.auraId));
            }
            Data.equippedAuraId = a.auraId;
            Toast($"{a.displayName} equipped (x{a.staminaMultiplier:0.##} stamina)");
            SaveNow(); Changed();
            return true;
        }

        // ---------------- Zones / Jurassic Airlines ----------------
        public bool IsZoneUnlocked(ZoneConfigSO z) => z != null && Data.unlockedZoneIds.Contains(z.zoneId);

        public string ZoneLockReason(ZoneConfigSO z)
        {
            int idx = database.zones.IndexOf(z);
            if (idx > 0 && !IsZoneUnlocked(database.zones[idx - 1])) return "Unlock " + database.zones[idx - 1].displayName + " first";
            if (Stamina < z.minimumStamina) return "Need ⚡" + Fmt.Num(z.minimumStamina);
            if (!CanAfford(z.cashCost)) return "Need " + Fmt.Cash(z.cashCost);
            return null;
        }

        public bool UnlockZone(ZoneConfigSO z)
        {
            if (IsZoneUnlocked(z)) return true;
            var reason = ZoneLockReason(z);
            if (reason != null) { if (reason.StartsWith("Need $") || reason.StartsWith("Need ")  && reason.Contains("$")) WarnMoney(z.cashCost); else Warn("Requirements not met: " + reason); return false; }
            if (!Spend(z.cashCost, "zone")) return false;
            Data.unlockedZoneIds.Add(z.zoneId);
            Data.startZoneId = z.zoneId;
            AudioManager.I?.Play(SfxId.Upgrade);
            Toast(z.displayName + " unlocked! Runs now start there.");
            Analytics.Log("zone_unlocked", ("zone_id", z.zoneId));
            SaveNow(); Changed();
            return true;
        }

        public void SetStartZone(ZoneConfigSO z)
        {
            if (!IsZoneUnlocked(z)) return;
            Data.startZoneId = z.zoneId;
            Toast("Next run starts in " + z.displayName);
            MarkDirty(); Changed();
        }

        public int StartZoneIndex => Mathf.Max(0, database.zones.FindIndex(z => z.zoneId == Data.startZoneId));

        // ---------------- Revives ----------------
        void RefillRevives()
        {
            long day = TimeUtil.Now / 86400;
            if (Data.revivesRefillUnix / 86400 != day) { Data.freeRevives = Eco.freeRevivesPerDay; Data.revivesRefillUnix = TimeUtil.Now; }
        }

        public bool UseRevive()
        {
            RefillRevives();
            if (Data.freeRevives <= 0) return false;
            Data.freeRevives--;
            MarkDirty();
            return true;
        }

        // ---------------- Catching / collection ----------------
        public OwnedDino RegisterCatch(DinosaurConfigSO cfg, DinoVariant variant, PetSize size)
        {
            HandsPutAway = false;   // new catch: carry it again when you get home
            var owned = new OwnedDino { instanceId = Guid.NewGuid().ToString("N"), dinoId = cfg.dinosaurId, variant = variant, size = size, caughtAtUnix = TimeUtil.Now };
            Data.securedCatches.Add(owned);
            if (!Data.discoveredDinoIds.Contains(cfg.dinosaurId)) Data.discoveredDinoIds.Add(cfg.dinosaurId);
            string vk = VariantKey(cfg.dinosaurId, size, variant);
            if (!Data.discoveredVariantKeys.Contains(vk)) Data.discoveredVariantKeys.Add(vk);
            Data.totalTames++;
            AddXp(Eco.xpPerCatch * (1 + (int)cfg.rarity));
            Analytics.Log("tame_completed", ("dinosaur_id", cfg.dinosaurId), ("rarity", cfg.rarity), ("zone", cfg.zoneIndex), ("size", size), ("variant", variant));
            MarkDirty();
            OnDinoTamed?.Invoke(owned);
            Changed();
            return owned;
        }

        // Dino Index
        public bool IndexClaimable(DinosaurConfigSO d) => Data.discoveredDinoIds.Contains(d.dinosaurId) && !Data.claimedIndexIds.Contains(d.dinosaurId);
        public double IndexCash(DinosaurConfigSO d) => Math.Max(50, Math.Floor(d.baseIncomePerSecond * 30));
        public double IndexStaminaBonus(DinosaurConfigSO d) => Math.Max(1, Math.Round((1 + (int)d.rarity) * (1 + d.zoneIndex) * 0.6));
        public int IndexClaimableCount => database.dinosaurs.Count(IndexClaimable) + Enumerable.Range(0, database.zones.Count).Count(EraClaimable);

        // ---- Index per era (like the original: each biome has its pets, a progress bar and a completion reward) ----
        static string VariantKey(string id, PetSize s, DinoVariant v) => id + "|" + (int)s + "|" + (int)v;
        static readonly DinoVariant[] IndexVariants = { DinoVariant.Normal, DinoVariant.Silver, DinoVariant.Golden, DinoVariant.Rainbow, DinoVariant.Magma };
        public int VariantTotal => IndexVariants.Length * 6;
        public int VariantsFound(DinosaurConfigSO d)
        {
            int n = 0;
            for (int s = 0; s < 6; s++) foreach (var v in IndexVariants) if (Data.discoveredVariantKeys.Contains(VariantKey(d.dinosaurId, (PetSize)s, v))) n++;
            if (n == 0 && Data.discoveredDinoIds.Contains(d.dinosaurId)) n = 1;   // older saves: at least the first catch
            return n;
        }
        public IEnumerable<DinosaurConfigSO> EraDinos(int era) => database.dinosaurs.Where(d => era < 0 ? d.isEvent : !d.isEvent && d.zoneIndex == era).OrderBy(d => d.requiredStamina);
        public int EraFound(int era) => EraDinos(era).Count(d => Data.discoveredDinoIds.Contains(d.dinosaurId));
        public bool EraComplete(int era) { var l = EraDinos(era).ToList(); return l.Count > 0 && l.All(d => Data.discoveredDinoIds.Contains(d.dinosaurId)); }
        static string EraKey(int era) => "era" + era;
        /// <summary>Completion bonus (self-set, VERIFY): 3x the era's index cash and 2x its index stamina.</summary>
        public (double cash, double st) EraReward(int era)
        {
            double c = 0, s = 0;
            foreach (var d in EraDinos(era)) { c += IndexCash(d); s += IndexStaminaBonus(d); }
            return (Math.Floor(c * 3), Math.Round(s * 2));
        }
        public bool EraClaimable(int era) => EraComplete(era) && !Data.claimedEraIds.Contains(EraKey(era));

        public bool ClaimIndex(DinosaurConfigSO d)
        {
            if (!IndexClaimable(d)) return false;
            Data.claimedIndexIds.Add(d.dinosaurId);
            double cash = IndexCash(d), st = IndexStaminaBonus(d);
            Data.indexStamina += st;
            AddCash(cash, "index");
            AudioManager.I?.Play(SfxId.Upgrade);
            Toast($"+{Fmt.Cash(cash)}  +⚡{Fmt.Num(st)}");
            SaveNow(); Changed();
            return true;
        }

        public bool ClaimEra(int era)
        {
            if (!EraClaimable(era)) return false;
            Data.claimedEraIds.Add(EraKey(era));
            var (cash, st) = EraReward(era);
            Data.indexStamina += st;
            AddCash(cash, "index_era");
            AudioManager.I?.Play(SfxId.Upgrade);
            Toast($"Era complete! +{Fmt.Cash(cash)}  +⚡{Fmt.Num(st)}");
            SaveNow(); Changed();
            return true;
        }

        public int ClaimAllIndex()
        {
            int n = 0; double cash = 0, st = 0;
            foreach (var d in database.dinosaurs)
            {
                if (!IndexClaimable(d)) continue;
                Data.claimedIndexIds.Add(d.dinosaurId);
                cash += IndexCash(d); st += IndexStaminaBonus(d); n++;
            }
            for (int e = 0; e < database.zones.Count; e++)
            {
                if (!EraClaimable(e)) continue;
                Data.claimedEraIds.Add(EraKey(e));
                var (ec, es) = EraReward(e); cash += ec; st += es; n++;
            }
            if (n == 0) return 0;
            Data.indexStamina += st;
            AddCash(cash, "index");
            AudioManager.I?.Play(SfxId.Upgrade);
            Toast($"Index rewards: +{Fmt.Cash(cash)}  +⚡{Fmt.Num(st)}");
            SaveNow(); Changed();
            return n;
        }

        public int PenCapacity => Eco.penCapacity[Mathf.Clamp(Data.penCapacityLevel, 0, Eco.penCapacity.Length - 1)];
        public int ActiveCount => Data.dinosaurs.Count(d => d.active);
        public double NextCapacityCost => Data.penCapacityLevel < Eco.penCapacityCost.Length ? Eco.penCapacityCost[Data.penCapacityLevel] : -1;

        /// <summary>Rewarded-ad upgrades (FREE 0/1 per level): no cash spent.</summary>
        public void UnlockMachineFree(DinoMachineConfigSO m)
        {
            if (!m || HasMachine(m.machineId)) return;
            Data.unlockedMachineIds.Add(m.machineId);
            AudioManager.I?.Play(SfxId.Buy);
            Toast(m.displayName + " unlocked!");
            SaveNow(); Changed();
        }
        public void UpgradeMachinesFree()
        {
            if (NextMachineUpgradeCost < 0) return;
            Data.machineUpgradeLevel++;
            AudioManager.I?.Play(SfxId.Upgrade);
            Toast($"Machine speed x{MachineMultiplier:0.00}");
            SaveNow(); Changed();
        }
        public void UpgradeCapacityFree()
        {
            if (NextCapacityCost < 0) return;
            Data.penCapacityLevel++;
            AudioManager.I?.Play(SfxId.Upgrade);
            Toast("Pen capacity: " + PenCapacity);
            SaveNow(); Changed(); OnCollectionChanged?.Invoke();
        }

        public bool UpgradeCapacity()
        {
            double c = NextCapacityCost;
            if (c < 0) { Toast("Pen capacity maxed"); return false; }
            if (!Spend(c, "pen_capacity")) return false;
            Data.penCapacityLevel++;
            AudioManager.I?.Play(SfxId.Upgrade);
            Toast("Pen capacity: " + PenCapacity);
            Analytics.Log("pen_upgraded", ("upgrade_level", Data.penCapacityLevel));
            SaveNow(); Changed(); OnCollectionChanged?.Invoke();
            return true;
        }

        public double DinoIncome(OwnedDino d)
        {
            var cfg = database.GetDino(d.dinoId);
            if (!cfg) return 0;
            return cfg.baseIncomePerSecond * PetValue.Multiplier(d.size, d.variant);
        }

        public double IncomePerSecond(bool ignoreBoost = false)
        {
            double sum = 0;
            foreach (var d in Data.dinosaurs) if (d.active) sum += DinoIncome(d);
            if (!ignoreBoost && IncomeBoostActive) sum *= 2;
            return sum;
        }

        // ---------------- Carrying (inventory hotbar) ----------------
        /// <summary>The secured catch the player is holding in their arms at home (runtime only).</summary>
        public string HeldInstanceId { get; private set; }
        public OwnedDino Held => string.IsNullOrEmpty(HeldInstanceId) ? null : Data.securedCatches.Find(d => d.instanceId == HeldInstanceId);
        public event Action OnHeldChanged;

        /// <summary>True after the player put the held monster away (tap its slot again): no auto-pick until they pick one.</summary>
        public bool HandsPutAway { get; private set; }

        /// <summary>Hotbar tap: hold that monster, or put it away if it's the one you're holding.</summary>
        public void ToggleHold(OwnedDino d)
        {
            if (d != null && d.instanceId == HeldInstanceId) { HandsPutAway = true; Hold(null); }
            else { HandsPutAway = false; Hold(d); }
        }

        public void Hold(OwnedDino d)
        {
            string id = d != null ? d.instanceId : null;
            if (id == HeldInstanceId) return;
            HeldInstanceId = id;
            OnHeldChanged?.Invoke();
            Changed();
        }

        /// <summary>Puts one carried pet into the pen (Active if there is room, else Stored).</summary>
        public OwnedDino DepositOne(OwnedDino d)
        {
            if (d == null || !Data.securedCatches.Remove(d)) return null;
            d.active = ActiveCount < PenCapacity;
            Data.dinosaurs.Add(d);
            Analytics.Log("dinosaur_deposited", ("dinosaur_id", d.dinoId));
            AudioManager.I?.Play(SfxId.Deposit);
            if (HeldInstanceId == d.instanceId) Hold(Data.securedCatches.Count > 0 ? Data.securedCatches[0] : null);
            SaveNow();
            OnDeposited?.Invoke(new List<OwnedDino> { d });
            OnCollectionChanged?.Invoke();
            Changed();
            return d;
        }

        public List<OwnedDino> DepositAll()
        {
            var moved = new List<OwnedDino>(Data.securedCatches);
            if (moved.Count == 0) return moved;
            Data.securedCatches.Clear();
            Hold(null);
            foreach (var d in moved)
            {
                d.active = ActiveCount < PenCapacity;
                Data.dinosaurs.Add(d);
                Analytics.Log("dinosaur_deposited", ("dinosaur_id", d.dinoId));
            }
            AudioManager.I?.Play(SfxId.Deposit);
            SaveNow();
            OnDeposited?.Invoke(moved);
            OnCollectionChanged?.Invoke();
            Changed();
            return moved;
        }

        public bool SetActive(OwnedDino d, bool active)
        {
            if (d.active == active) return true;
            if (active && ActiveCount >= PenCapacity) { Warn("Pen is full! Upgrade your Pen or unequip one"); return false; }
            d.active = active;
            if (active) Analytics.Log("dinosaur_equipped", ("dinosaur_id", d.dinoId));
            MarkDirty(); OnCollectionChanged?.Invoke(); Changed();
            return true;
        }

        public void EquipBest()
        {
            foreach (var d in Data.dinosaurs) d.active = false;
            foreach (var d in Data.dinosaurs.OrderByDescending(DinoIncome).Take(PenCapacity)) d.active = true;
            Data.rideInstanceId = null;   // ride the best pet again
            Toast("Equipped best earners");
            MarkDirty(); OnCollectionChanged?.Invoke(); Changed();
        }

        /// <summary>Every pet you own: the pen plus the ones you are still carrying.</summary>
        public IEnumerable<OwnedDino> AllOwned => Data.dinosaurs.Concat(Data.securedCatches);

        /// <summary>Strongest pet for riding: highest Required (bigger/faster species), then income.</summary>
        public double RideScore(OwnedDino d)
        {
            var c = d != null ? database.GetDino(d.dinoId) : null;
            return c ? c.RequiredFor(d.size) * 1e6 + DinoIncome(d) : -1;
        }

        public OwnedDino BestRidePet => AllOwned.Where(d => database.GetDino(d.dinoId)).OrderByDescending(RideScore).FirstOrDefault();

        /// <summary>The mount for runs and the Q slot: the pet you picked with Ride, otherwise your best pet (default).</summary>
        public OwnedDino RidePet => AllOwned.FirstOrDefault(d => d.instanceId == Data.rideInstanceId) ?? BestRidePet;

        public void SetRidePet(OwnedDino d)
        {
            Data.rideInstanceId = d?.instanceId;
            var r = RidePet;
            var cfg = r != null ? database.GetDino(r.dinoId) : null;
            Toast(d == null ? (cfg ? $"Riding your best pet: {cfg.displayName}" : "Starter Dodo will start your runs") : $"{cfg?.displayName} will start your runs");
            MarkDirty(); OnCollectionChanged?.Invoke(); Changed();
        }

        public double SellValue(OwnedDino d) => Math.Floor(DinoIncome(d) * Eco.sellSeconds);

        /// <summary>Sell Monsters panel: sells every picked monster that is not active in the pen (stored or carried).</summary>
        public double SellMany(IEnumerable<OwnedDino> list)
        {
            double total = 0; int n = 0;
            foreach (var d in list.ToList())
            {
                if (d.active) continue;
                bool removed = Data.dinosaurs.Remove(d) || Data.securedCatches.Remove(d);
                if (!removed) continue;
                if (Data.rideInstanceId == d.instanceId) Data.rideInstanceId = null;
                if (HeldInstanceId == d.instanceId) Hold(null);
                total += SellValue(d); n++;
            }
            if (n == 0) return 0;
            AddCash(total, "sell");
            AudioManager.I?.Play(SfxId.Buy);
            Toast($"Sold {n} monster{(n > 1 ? "s" : "")} for {Fmt.Cash(total)}");
            SaveNow(); OnCollectionChanged?.Invoke(); Changed();
            return total;
        }

        public void Sell(OwnedDino d)
        {
            if (!Data.dinosaurs.Remove(d)) return;
            if (Data.rideInstanceId == d.instanceId) Data.rideInstanceId = null;
            AddCash(SellValue(d), "sell");
            AudioManager.I?.Play(SfxId.Buy);
            SaveNow(); OnCollectionChanged?.Invoke(); Changed();
        }

        // ---------------- Fuse ----------------
        /// <summary>Groups of 3+ same species and size that can be fused.</summary>
        public List<List<OwnedDino>> FuseGroups()
        {
            return Data.dinosaurs.Where(d => d.size != SizeInfo.Max)
                .GroupBy(d => d.dinoId + "|" + d.size)
                .Where(g => g.Count() >= 3)
                .Select(g => g.OrderByDescending(DinoIncome).ToList()).ToList();
        }

        /// <summary>Consumes 3 pets; on success (50%) the best one grows one size tier.</summary>
        /// <summary>50% base (Bloxodes); Shop Luck raises it.</summary>
        public float FuseChance => Mathf.Min(0.95f, Eco.fuseChance * (LuckActive ? 1.5f : 1f));

        // ---------------- Luck boost (Shop) ----------------
        public bool LuckActive => Data.luckBoostUntilUnix > TimeUtil.Now;
        public float LuckMultiplier => LuckActive ? 2f : 1f;
        public void ActivateLuck(int seconds)
        {
            Data.luckBoostUntilUnix = Math.Max(Data.luckBoostUntilUnix, TimeUtil.Now) + seconds;
            Toast("Luck x2 active!");
            SaveNow(); Changed();
        }

        public bool Fuse(List<OwnedDino> group, out OwnedDino result)
        {
            result = null;
            if (group == null || group.Count < 3) return false;
            var three = group.Take(3).OrderByDescending(d => (int)d.size).ToList();
            var keep = three[0];
            bool ok = UnityEngine.Random.value < FuseChance;
            foreach (var u in three)
            {
                if (ok && u == keep) continue;
                Data.dinosaurs.Remove(u);
                if (Data.rideInstanceId == u.instanceId) Data.rideInstanceId = null;
            }
            if (ok && keep.size < SizeInfo.Max) keep.size = keep.size + 1;   // up to COLOSSAL
            result = ok ? keep : null;
            AudioManager.I?.Play(ok ? SfxId.Upgrade : SfxId.Fail);
            Analytics.Log("fuse", ("dinosaur_id", keep.dinoId), ("success", ok));
            SaveNow(); OnCollectionChanged?.Invoke(); Changed();
            return ok;
        }

        public void ResetProgress()
        {
            SaveManager.Delete();
            Data = new PlayerSaveData { lastSaveUnix = TimeUtil.Now };
            SaveNow();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }
}
