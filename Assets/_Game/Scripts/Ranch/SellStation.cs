namespace RideADino
{
    /// <summary>Sell Dinos stall: opens the collection in sell mode.</summary>
    public class SellStation : Interactable
    {
        public override string Prompt => "Sell";
        public override string LabelText => "<b>SELL MONSTERS</b>";
        protected override int LabelSize => 46;   // big, low over the stall (user)
        public override void Interact() => GameUI.I?.OpenPanel(PanelId.Sell);
    }
}
