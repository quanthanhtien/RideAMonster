namespace RideADino
{
    /// <summary>Jurassic Airlines: buy a one-time ticket to a zone and choose where runs start.</summary>
    public class TravelStation : Interactable
    {
        public override string Prompt => "Airlines";
        public override string LabelText => "<b>JURASSIC AIRLINES</b>\n<size=20>Unlock zones & pick where runs start</size>";
        public override void Interact() => GameUI.I?.OpenPanel(PanelId.Travel);
    }
}
