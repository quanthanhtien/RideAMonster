namespace RideADino
{
    /// <summary>Fuse Machine: 3 pets of the same species and size -> 50% chance the best one grows a size.</summary>
    public class FuseStation : Interactable
    {
        public override string Prompt => "Fuse";
        public override string LabelText => "<b>FUSE MACHINE</b>\n<size=20>3 same pets → bigger size (50%)</size>";
        public override void Interact() => GameUI.I?.OpenPanel(PanelId.Fuse);
    }
}
