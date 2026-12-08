using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    public class AuraShopStation : Interactable
    {
        public override string Prompt => "Auras";
        public override string LabelText => "<b>AURAS</b>";
        protected override int LabelSize => 46;   // big, low over the stall (user)
        public override void Interact() => GameUI.I?.OpenPanel(PanelId.Auras);
    }
}
