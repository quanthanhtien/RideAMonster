using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>The player's pen: deposit secured catches, manage Active/Stored and upgrades (GDD 8).</summary>
    public class PenStation : Interactable
    {
        public override bool Available => GameManager.I && (GameManager.I.Held != null || GameManager.I.Data.securedCatches.Count > 0);
        public override string Prompt
        {
            get
            {
                var g = GameManager.I;
                if (!g) return "Pen";
                if (g.Held != null) return g.Data.securedCatches.Count > 1 ? $"Place all ({g.Data.securedCatches.Count})" : "Place";
                return g.Data.securedCatches.Count > 0 ? "Deposit all" : "";
            }
        }

        public override string LabelText
        {
            get
            {
                var g = GameManager.I;
                if (!g) return "My Pen";
                string carry = g.Data.securedCatches.Count > 0 ? $"\n<color=#FFD54A>Place your {g.Data.securedCatches.Count} pet{(g.Data.securedCatches.Count > 1 ? "s" : "")} here!</color>" : "";
                return $"<b>MY PEN</b>  {g.ActiveCount}/{g.PenCapacity}\n<color=#7CFC8A>{Fmt.Cash(g.IncomePerSecond())}/s</color>{carry}";
            }
        }

        public override void Interact()
        {
            var g = GameManager.I;
            var held = g.Held;
            if (held != null && g.Data.securedCatches.Count > 1)
            {
                // one tap places every monster you carried home (user)
                var moved = g.DepositAll();
                FxFactory.Poof(transform.position + Vector3.up * 1.5f, Color.white, 24);
                g.Toast(moved.Count > 1 ? $"{moved.Count} monsters are in your pen!" : "Placed in your pen!");
                return;
            }
            if (held != null)
            {
                // place the pet you're holding into the pen
                var cfg = g.database.GetDino(held.dinoId);
                g.DepositOne(held);
                FxFactory.Poof(transform.position + Vector3.up * 1.5f, cfg ? RarityInfo.Color(cfg.rarity) : Color.white, 18);
                g.Toast(cfg ? $"{cfg.displayName} is in your pen!" + (held.active ? "" : " (stored: pen full)") : "Placed in your pen!");
                return;
            }
            if (g.Data.securedCatches.Count > 0)
            {
                var moved = g.DepositAll();
                GameUI.I?.ShowDeposit(moved);
            }

        }
    }


}
