using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// A pet wandering in your pen: walk up to it and press "Ride" (E) to make it your mount for the next run,
    /// like "Press E to ride your Pachycephalosaur!" in the video.
    /// </summary>
    public class PenPetRide : Interactable
    {
        public string instanceId;
        public string petName;

        bool IsRide => GameManager.I && GameManager.I.RidePet?.instanceId == instanceId;
        public override string Prompt => IsRide ? "Riding" : "Ride";
        public override string LabelText => "";   // the PenWander label already shows name + income
        public override bool Available => !IsRide;

        public override void Interact()
        {
            var g = GameManager.I;
            var d = g.Data.dinosaurs.Find(x => x.instanceId == instanceId);
            if (d == null) return;
            g.SetRidePet(d);
            g.Toast($"You'll ride your {petName} on the next run!");
            FxFactory.Poof(transform.position + Vector3.up * 1.2f, new Color(1f, 0.9f, 0.3f), 14);
        }
    }
}
