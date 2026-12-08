using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>Drives the contextual Interact button.</summary>
    public class InteractionSystem : MonoBehaviour
    {
        public static InteractionSystem I { get; private set; }
        public Interactable Current { get; private set; }

        void Awake() { I = this; }

        void Update()
        {
            var p = PlayerController.I;
            if (!p) return;
            Interactable best = null;
            if (p.Mode == PlayerMode.Free || p.Mode == PlayerMode.Training)
            {
                best = Interactable.Nearest(p.transform.position);
                if (p.Mode == PlayerMode.Training && GameUI.I && GameUI.I.TrainingStation) best = GameUI.I.TrainingStation;
            }
            Current = best;
            if (best && InputHub.I && InputHub.I.InteractPressed)
            {
                AudioManager.I?.Play(SfxId.Click);
                best.Interact();
            }
        }
    }
}
