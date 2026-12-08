using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Machine board in the player's house: sells the next tier of the player's Dino Machine
    /// (the rocking pet changes), and once every tier is owned it raises the machine's ⚡/s multiplier.
    /// </summary>
    public class MachineUpgradeStation : Interactable, IUpgradeBoard
    {
        static DinoMachineConfigSO Next => MachineStation.PlayerMachine ? MachineStation.PlayerMachine.NextTier : null;
        static bool HasAny => MachineStation.PlayerMachine && MachineStation.PlayerMachine.OwnedTier >= 0;

        public override string Prompt => "Upgrade";

        // ---- sign board (like the original: "Machine Upgrade  Compy  +2 > +5 /s  $15K")
        public string BoardTitle => "Machine Upgrade";
        public Sprite BoardIcon => Resources.Load<Sprite>("UI/Lego/ic_stamina");
        public string BoardName
        {
            get
            {
                var n = Next;
                if (n && HasAny) return n.displayName.Replace(" Machine", "");
                return GameManager.I && GameManager.I.NextMachineUpgradeCost >= 0 ? "Boost" : "MAX";
            }
        }
        public string BoardInfo
        {
            get
            {
                var g = GameManager.I; var pm = MachineStation.PlayerMachine;
                if (!g) return "";
                var n = Next;
                float cur = pm && pm.config ? pm.config.staminaPerSecond : 0f;
                if (n && HasAny) return $"+{cur:0.#} > +{n.staminaPerSecond:0.#} Stamina/s";
                return $"x{g.MachineMultiplier:0.00} > x{g.MachineMultiplier + g.Eco.machineUpgradeStep:0.00} Stamina/s";
            }
        }
        double BoardCost { get { var n = Next; if (n && HasAny) return n.unlockCost; return GameManager.I ? GameManager.I.NextMachineUpgradeCost : -1; } }
        public string BoardPrice => BoardCost >= 0 ? Fmt.Cash(BoardCost) : "MAX";
        public bool BoardAffordable => BoardCost >= 0 && GameManager.I && GameManager.I.CanAfford(BoardCost);
        public Color BoardPriceColor => new Color(0.62f, 0.66f, 0.72f);
        public string BoardAdKey
        {
            get
            {
                var g = GameManager.I; var n = Next;
                if (!g || !HasAny) return null;
                if (n) return "machine_" + n.machineId;
                return g.NextMachineUpgradeCost >= 0 ? "machinelvl_" + g.Data.machineUpgradeLevel : null;
            }
        }
        public void BoardAdUpgrade()
        {
            var g = GameManager.I; var n = Next;
            if (n && HasAny) g.UnlockMachineFree(n); else g.UpgradeMachinesFree();
            FxFactory.Poof(transform.position + Vector3.up * 3f, new Color(0.5f, 1f, 0.4f), 18);
        }

        string OldLabel
        {
            get
            {
                var g = GameManager.I;
                if (!g) return "MACHINE";
                var n = Next;
                if (n && HasAny)
                    return $"<b>NEW MACHINE</b>\n{n.displayName}  <color=#7CFC8A>+{n.staminaPerSecond:0.##} ⚡/s</color>\n<color=#FFD54A>{Fmt.Cash(n.unlockCost)}</color>";
                double c = g.NextMachineUpgradeCost;
                return $"<b>UPGRADE MACHINE</b>\nx{g.MachineMultiplier:0.00} ⚡/s" + (c >= 0 ? $"  <color=#FFD54A>{Fmt.Cash(c)}</color>" : "  MAX");
            }
        }

        public override string LabelText => "";   // the board shows it

        public override void Interact()
        {
            var g = GameManager.I;
            var n = Next;
            if (n && HasAny)
            {
                if (!g.CanAfford(n.unlockCost)) { g.WarnMoney(n.unlockCost); return; }
                if (g.BuyMachine(n)) { FxFactory.Poof(transform.position + Vector3.up * 3f, new Color(0.5f, 1f, 0.4f), 18); g.Toast($"{n.displayName}: +{n.staminaPerSecond:0.#} Stamina/s!"); }
                return;
            }
            if (!HasAny) { g.Warn("Requirements not met: get your Monster Machine first"); return; }
            double c = g.NextMachineUpgradeCost;
            if (c < 0) { g.Warn("Machine is already MAX"); return; }
            if (!g.CanAfford(c)) { g.WarnMoney(c); return; }
            if (g.UpgradeMachines()) g.Toast($"Machine x{g.MachineMultiplier:0.00} Stamina/s!");
        }
    }
}
