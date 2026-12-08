using UnityEngine;

namespace RideADino
{
    /// <summary>"Pen Upgrade" sign outside your pen: each level adds Active slots (like the original's board).</summary>
    public class PenUpgradeStation : Interactable, IUpgradeBoard
    {
        GameManager G => GameManager.I;
        double Cost => G ? G.NextCapacityCost : -1;
        int Level => G ? G.Data.penCapacityLevel + 1 : 1;
        int NextSlots => G ? G.Eco.penCapacity[Mathf.Min(G.Data.penCapacityLevel + 1, G.Eco.penCapacity.Length - 1)] : 0;

        public override string Prompt => Cost >= 0 ? "Upgrade" : "Max";
        public override string LabelText => "";   // the board shows it

        public string BoardTitle => "House Upgrade";
        public Sprite BoardIcon => Resources.Load<Sprite>("UI/Egg/ic_house") ? Resources.Load<Sprite>("UI/Egg/ic_house") : null;
        public string BoardName => Cost >= 0 ? $"Level {Level} > Level {Level + 1}" : $"Level {Level} (MAX)";
        public string BoardInfo => G ? (Cost >= 0 ? $"{G.PenCapacity} > {NextSlots} slots" : $"{G.PenCapacity} slots") : "";
        public string BoardPrice => Cost >= 0 ? Fmt.Cash(Cost) : "MAX";
        public bool BoardAffordable => Cost >= 0 && G.CanAfford(Cost);
        public Color BoardPriceColor => new Color(0.62f, 0.66f, 0.72f);
        public string BoardAdKey => Cost >= 0 ? "pen_" + G.Data.penCapacityLevel : null;
        public void BoardAdUpgrade()
        {
            G.UpgradeCapacityFree();
            FxFactory.Poof(transform.position + Vector3.up * 3f, new Color(1f, 0.85f, 0.3f), 18);
        }

        public override void Interact()
        {
            if (Cost < 0) { G.Warn("Pen is already MAX"); return; }
            if (!G.CanAfford(Cost)) { G.WarnMoney(Cost); return; }
            if (G.UpgradeCapacity())
            {
                FxFactory.Poof(transform.position + Vector3.up * 3f, new Color(1f, 0.85f, 0.3f), 18);
                G.Toast($"Pen upgraded: {G.PenCapacity} slots!");
            }
        }
    }
}
