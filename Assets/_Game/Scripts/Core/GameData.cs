using System;
using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    // ordered by value (source game's rarityType 0..9 is remapped onto this in the content builder)
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary, Mythic, Cosmic, Divine, Eternal, Secret }

    public enum PetSize { Tiny, Normal, Big, Giant, Huge, Colossal }

    public enum DinoVariant { Normal, Golden, Magma, Silver, Rainbow, Spectral }

    public static class RarityInfo
    {
        static readonly Color[] colors =
        {
            new Color(0.78f, 0.80f, 0.82f), new Color(0.35f, 0.85f, 0.35f), new Color(0.25f, 0.6f, 1f),
            new Color(0.7f, 0.35f, 1f), new Color(1f, 0.78f, 0.15f), new Color(1f, 0.3f, 0.45f),
            new Color(0.35f, 0.45f, 1f), new Color(0.4f, 1f, 1f), new Color(1f, 0.55f, 0.9f), new Color(0.15f, 0.1f, 0.2f)
        };

        public static Color Color(Rarity r) => colors[(int)r];
        public static string Hex(Rarity r) => r == Rarity.Secret ? "FF4FD8" : ColorUtility.ToHtmlStringRGB(Color(r));

        public static float ModelLength(Rarity r) => 2.4f + (int)r * 0.35f;
    }

    /// <summary>
    /// Sizes of the original (games.gg guide): Tiny 0.75x, Big 1.5x, Giant 3x, Huge 5x, Colossal 10x income/sale.
    /// Spawn chances, model scale and the Required multipliers are not published: values here are ours (VERIFY).
    /// </summary>
    public static class SizeInfo
    {
        public static float Scale(PetSize s) => s switch { PetSize.Tiny => 0.7f, PetSize.Big => 1.45f, PetSize.Giant => 2.1f, PetSize.Huge => 2.9f, PetSize.Colossal => 4f, _ => 1f };
        public static float Income(PetSize s) => s switch { PetSize.Tiny => 0.75f, PetSize.Big => 1.5f, PetSize.Giant => 3f, PetSize.Huge => 5f, PetSize.Colossal => 10f, _ => 1f };
        public static float Required(PetSize s) => s switch { PetSize.Tiny => 0.8f, PetSize.Big => 1.25f, PetSize.Giant => 1.6f, PetSize.Huge => 2.2f, PetSize.Colossal => 3.2f, _ => 1f };
        public static string Label(PetSize s) => s switch { PetSize.Tiny => "TINY ", PetSize.Big => "BIG ", PetSize.Giant => "GIANT ", PetSize.Huge => "HUGE ", PetSize.Colossal => "COLOSSAL ", _ => "" };
        public const PetSize Max = PetSize.Colossal;

        public static PetSize Roll()
        {
            float r = UnityEngine.Random.value;
            // more big ones on the track (user): Big 22%, Giant 7%, Huge 2.5%, Colossal 0.6%, Tiny 16%
            if (r < 0.006f) return PetSize.Colossal;
            if (r < 0.031f) return PetSize.Huge;
            if (r < 0.10f) return PetSize.Giant;
            if (r < 0.32f) return PetSize.Big;
            if (r < 0.48f) return PetSize.Tiny;
            return PetSize.Normal;
        }
    }

    /// <summary>
    /// Mutations of the original (games.gg guide): Silver 1.25x, Golden 1.5x, Rainbow 2.25x, Magma 4x (certain
    /// biomes, more during the Meteor Shower), Spectral (not obtainable yet). Chances are ours (VERIFY).
    /// </summary>
    public static class VariantInfo
    {
        public static float IncomeMultiplier(DinoVariant v) => v switch
        {
            DinoVariant.Silver => 1.25f, DinoVariant.Golden => 1.5f, DinoVariant.Rainbow => 2.25f, DinoVariant.Magma => 4f, _ => 1f
        };

        public static Color Tint(DinoVariant v) => v switch
        {
            DinoVariant.Silver => new Color(0.85f, 0.9f, 1f),
            DinoVariant.Golden => new Color(1f, 0.82f, 0.3f),
            DinoVariant.Rainbow => Color.HSVToRGB(Mathf.Repeat(Time.realtimeSinceStartup * 0.25f, 1f), 0.45f, 1f),
            DinoVariant.Magma => new Color(1f, 0.45f, 0.25f),
            DinoVariant.Spectral => new Color(0.7f, 0.85f, 1f, 0.6f),
            _ => Color.white
        };

        public static string Label(DinoVariant v) => v == DinoVariant.Normal ? "" : v.ToString().ToUpperInvariant() + " ";

        /// <param name="magmaBiome">Volcano / Extinction eras, where Magma appears.</param>
        /// <param name="luck">Luck boost multiplier on mutation chances.</param>
        /// <param name="meteor">Meteor Shower event running (more Magma).</param>
        public static DinoVariant Roll(bool magmaBiome = false, float luck = 1f, bool meteor = false)
        {
            float r = UnityEngine.Random.value;
            float magma = (magmaBiome ? 0.01f : 0f) * (meteor ? 5f : 1f) * luck;
            float rainbow = 0.008f * luck, golden = 0.04f * luck, silver = 0.07f * luck;
            if (r < magma) return DinoVariant.Magma;
            r -= magma;
            if (r < rainbow) return DinoVariant.Rainbow;
            r -= rainbow;
            if (r < golden) return DinoVariant.Golden;
            r -= golden;
            if (r < silver) return DinoVariant.Silver;
            return DinoVariant.Normal;
        }
    }

    /// <summary>Size and mutation bonuses ADD (games.gg: Golden + Big = 1.5 + 1.5 = 3x; Magma + Colossal = 14x).</summary>
    public static class PetValue
    {
        public static float Multiplier(PetSize s, DinoVariant v)
        {
            float m = (s != PetSize.Normal ? SizeInfo.Income(s) : 0f) + (v != DinoVariant.Normal ? VariantInfo.IncomeMultiplier(v) : 0f);
            return m > 0f ? m : 1f;
        }
    }

    [Serializable]
    public class OwnedDino
    {
        public string instanceId;
        public string dinoId;
        public DinoVariant variant;
        public PetSize size = PetSize.Normal;
        public bool active;
        public long caughtAtUnix;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int version = 2;
        public int playerLevel = 1;
        public double xp;
        public double cash;
        public double lifetimeCash;
        public long luckBoostUntilUnix;
        public double trainedStamina;          // from Dino Machines
        public double indexStamina;            // permanent bonus from Dino Index rewards
        public int machineUpgradeLevel;        // "Upgrade Machine" board
        public string equippedAuraId = "";
        public List<string> unlockedAuraIds = new List<string>();
        public List<string> unlockedMachineIds = new List<string>();
        public List<string> adUpgradeKeys = new List<string>();            // one FREE (rewarded ad) upgrade per level / item
        public List<string> unlockedZoneIds = new List<string> { "zone_1" };
        public string startZoneId = "zone_1";
        public List<string> discoveredDinoIds = new List<string>();
        public List<string> claimedIndexIds = new List<string>();
        public List<string> claimedEraIds = new List<string>();
        public long freeGiftAtUnix;                                         // Shop: next free gift           // Index: era completion rewards taken
        public List<string> discoveredVariantKeys = new List<string>();   // Index: "dinoId|size|variant" seen
        public List<OwnedDino> dinosaurs = new List<OwnedDino>();
        public List<OwnedDino> securedCatches = new List<OwnedDino>();
        public string rideInstanceId;          // pen pet used as the starting mount
        public int penCapacityLevel;
        public int freeRevives = 3;
        public long revivesRefillUnix;
        public int tutorialStep;
        public bool musicOn = true;
        public bool sfxOn = true;
        public int qualityLevel = 1;
        public long lastSaveUnix;
        public long incomeBoostUntilUnix;
        public int totalTames;
        public int totalRuns;
        public int bestRunCatches;
    }
}
