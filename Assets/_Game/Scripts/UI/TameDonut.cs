using UnityEngine;
using UnityEngine.UI;

namespace RideADino
{
    /// <summary>
    /// The little ring next to the targeted pet, like the video:
    ///  - green radial ring filling up while you're taming the pet you ride,
    ///  - red ring with "Not enough stamina" when the ringed target is too strong for you.
    /// Screen-space, follows the pet.
    /// </summary>
    public class TameDonut : MonoBehaviour
    {
        RectTransform root, marker, stamRoot;
        Image stamFill; Text stamText, heartIcon;
        Text markerDist;
        Image back, fill;
        Text warn;
        Camera cam;
        float warnUntil;
        PetAgent warnPet;

        public static TameDonut I { get; private set; }

        void Awake()
        {
            I = this;
            root = UIKit.Rect(transform, "TameDonut");
            root.sizeDelta = new Vector2(70, 70);
            var circle = Disc();
            back = UIKit.Image(root, "Back", circle, new Color(0.15f, 0.15f, 0.15f, 0.75f));
            back.rectTransform.Stretch(0, 0, 0, 0);
            fill = UIKit.Image(root, "Fill", circle, new Color(0.45f, 0.95f, 0.35f, 1f));
            fill.rectTransform.Stretch(3, 3, 3, 3);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = 2; fill.fillClockwise = true;
            var hole = UIKit.Image(root, "Hole", circle, new Color(0.15f, 0.15f, 0.15f, 0.9f));
            hole.rectTransform.Stretch(17, 17, 17, 17);
            warn = UIKit.Text(root, "Warn", "Not enough stamina", 24, new Color(1f, 0.25f, 0.2f));
            warn.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 34), new Vector2(320, 34));
            warn.fontStyle = FontStyle.Bold;
            // heart in the middle: this small pink ring is TAMING progress
            heartIcon = UIKit.Text(root, "Heart", "♥", 30, new Color(1f, 0.5f, 0.78f));
            heartIcon.rectTransform.Stretch(); heartIcon.fontStyle = FontStyle.Bold;
            root.gameObject.SetActive(false);

            // big green ring with a lightning bolt: your STAMINA (like the original's donut beside the mount)
            stamRoot = UIKit.Rect(transform, "StaminaDonut");
            stamRoot.sizeDelta = new Vector2(104, 104);
            UIKit.Image(stamRoot, "Back", circle, new Color(0.1f, 0.12f, 0.1f, 0.7f)).rectTransform.Stretch();
            stamFill = UIKit.Image(stamRoot, "Fill", circle, new Color(0.45f, 0.95f, 0.3f));
            stamFill.rectTransform.Stretch(4, 4, 4, 4);
            stamFill.type = Image.Type.Filled; stamFill.fillMethod = Image.FillMethod.Radial360; stamFill.fillOrigin = 2; stamFill.fillClockwise = false;
            UIKit.Image(stamRoot, "Hole", circle, new Color(0.1f, 0.12f, 0.1f, 0.85f)).rectTransform.Stretch(24, 24, 24, 24);
            var bolt = UIKit.Image(stamRoot, "Bolt", Resources.Load<Sprite>("UI/Lego/ic_stamina"), Color.white); bolt.preserveAspect = true;
            bolt.rectTransform.Stretch(28, 28, 28, 28);
            stamText = UIKit.Text(stamRoot, "Label", "STAMINA", 18, new Color(0.7f, 1f, 0.6f));
            stamText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, -24), new Vector2(160, 26)); stamText.fontStyle = FontStyle.Bold;
            stamRoot.gameObject.SetActive(false);

            // guide marker: big yellow "!" with the distance under it, above the next catchable pet
            marker = UIKit.Rect(transform, "GuideMarker");
            marker.sizeDelta = new Vector2(140, 120);
            var ex = UIKit.Text(marker, "Ex", "!", 110, new Color(1f, 0.85f, 0.15f));
            ex.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 20), new Vector2(140, 110)); ex.fontStyle = FontStyle.Bold;
            var eo = ex.gameObject.AddComponent<Outline>(); eo.effectColor = new Color(0.25f, 0.15f, 0f); eo.effectDistance = new Vector2(3, -3);
            markerDist = UIKit.Text(marker, "D", "0m", 40, Color.white);
            markerDist.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, -6), new Vector2(200, 46)); markerDist.fontStyle = FontStyle.Bold;
            var dol = markerDist.gameObject.AddComponent<Outline>(); dol.effectColor = new Color(0, 0, 0, 0.8f);
            marker.gameObject.SetActive(false);
        }

        /// <summary>Nearest pet you can actually tame, ahead of you.</summary>
        public static PetAgent GuideTarget(Vector3 from)
        {
            PetAgent best = null; float bd = 160f;
            foreach (var a in PetAgent.All)
            {
                if (a.State != PetState.Wild || !GameManager.I.CanRide(a.Config, a.Size)) continue;
                var d = a.transform.position - from;
                if (d.z < 3f) continue;
                float m = d.magnitude;
                if (m < bd) { bd = m; best = a; }
            }
            return best;
        }

        void UpdateMarker()
        {
            var rc = RunController.I; var p = PlayerController.I;
            PetAgent t = null;
            if (rc && p && cam && (rc.OnFoot || (rc.State == RunState.Riding && rc.Mount && !rc.Capturing) || (rc.State == RunState.Airborne && !rc.Diving)))
                t = rc.PredictedTarget && GameManager.I.CanRide(rc.PredictedTarget.Config, rc.PredictedTarget.Size) ? rc.PredictedTarget : GuideTarget(p.transform.position);
            bool show = t;
            Vector3 sp = Vector3.zero;
            if (show)
            {
                sp = cam.WorldToScreenPoint(t.transform.position + Vector3.up * (t.Height + 1.6f));
                show = sp.z > 0;
            }
            if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
            if (!show) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, sp, null, out var local);
            marker.anchoredPosition = local + Vector2.up * Mathf.Sin(Time.time * 5f) * 6f;
            markerDist.text = Mathf.RoundToInt(Vector3.Distance(p.transform.position, t.transform.position)) + "m";
        }

        static Sprite disc;
        /// <summary>A clean anti-aliased white disc (the skin's circle is a textured joystick).</summary>
        static Sprite Disc()
        {
            if (disc) return disc;
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            float r = N * 0.5f - 1f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Mathf.Sqrt((x - N * 0.5f + 0.5f) * (x - N * 0.5f + 0.5f) + (y - N * 0.5f + 0.5f) * (y - N * 0.5f + 0.5f));
                    byte a = (byte)(Mathf.Clamp01(r - d) * 255);
                    px[y * N + x] = new Color32(255, 255, 255, a);
                }
            t.SetPixels32(px); t.Apply();
            disc = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            return disc;
        }

        /// <summary>Called when a mount attempt fails for lack of stamina.</summary>
        public void ShowTooStrong(PetAgent pet) { warnPet = pet; warnUntil = Time.time + 1.8f; }

        void LateUpdate()
        {
            if (!cam) cam = Camera.main;
            UpdateMarker();
            var rc = RunController.I;
            if (!cam || !rc) { root.gameObject.SetActive(false); stamRoot.gameObject.SetActive(false); return; }

            // ---- stamina donut: beside your mount (or you, on foot / in the air) during a run
            Transform anchor = null; float side = 1.2f, up = 2.2f;
            if (rc.State == RunState.Riding && rc.Mount) { anchor = rc.Mount.transform; side = rc.Mount.Length * 0.45f + 1.2f; up = rc.Mount.Height * 0.7f; }
            else if ((rc.State == RunState.Riding || rc.State == RunState.Airborne) && PlayerController.I) anchor = PlayerController.I.transform;
            bool showStam = anchor;
            Vector2 stamLocal = Vector2.zero;
            if (showStam)
            {
                var sp = cam.WorldToScreenPoint(anchor.position + Vector3.up * up + cam.transform.right * side);
                showStam = sp.z > 0;
                if (showStam) RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, sp, null, out stamLocal);
            }
            if (stamRoot.gameObject.activeSelf != showStam) stamRoot.gameObject.SetActive(showStam);
            if (showStam)
            {
                stamRoot.anchoredPosition = stamLocal;
                float s = Mathf.Clamp01(rc.Stamina01);
                stamFill.fillAmount = s;
                bool danger = rc.LosingGrip || s < 0.25f;
                bool flash = danger && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f;
                stamFill.color = flash ? new Color(1f, 0.3f, 0.25f) : Color.Lerp(new Color(1f, 0.55f, 0.2f), new Color(0.45f, 0.95f, 0.3f), Mathf.InverseLerp(0.15f, 0.6f, s));
                stamText.text = rc.Struggling ? $"STAMINA x{rc.DrainMultiplier:0}" : "STAMINA";
                stamText.color = rc.Struggling ? new Color(1f, 0.45f, 0.35f) : new Color(0.7f, 1f, 0.6f);
                stamRoot.localScale = Vector3.one * (flash ? 1.12f : 1f);
            }

            // ---- small pink heart donut: taming progress, left of the stamina donut;
            //      when aiming at a monster that's too strong it turns into a red warning ring on that monster
            PetAgent pet = null; float k = 0; bool red = false; string msg = "";
            bool taming = rc.State == RunState.Riding && rc.Capturing && rc.Mount;
            if (taming) { pet = rc.Mount; k = rc.Capture01; red = rc.LosingGrip; msg = rc.LosingGrip ? "LOSING GRIP!" : rc.Struggling ? "TOO STRONG!" : ""; }
            else if (warnPet && Time.time < warnUntil) { pet = warnPet; red = true; k = 1f - (warnUntil - Time.time) / 1.8f; msg = "Not enough stamina"; }
            else if ((rc.State == RunState.Airborne || rc.State == RunState.Riding) && rc.PredictedTarget && !GameManager.I.CanRide(rc.PredictedTarget.Config, rc.PredictedTarget.Size))
            { pet = rc.PredictedTarget; red = true; k = 1f; msg = "TOO STRONG!"; }
            bool show = pet;
            Vector2 local = Vector2.zero;
            if (show && taming && showStam) local = stamLocal + new Vector2(-96f, -10f);
            else if (show)
            {
                var sp = cam.WorldToScreenPoint(pet.transform.position + Vector3.up * (pet.Height + 0.4f) + cam.transform.right * (pet.Length * 0.45f + 0.8f));
                show = sp.z > 0;
                if (show) RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, sp, null, out local);
            }
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            root.anchoredPosition = local;
            fill.fillAmount = Mathf.Clamp01(k);
            bool rflash = red && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f;
            fill.color = red ? (rflash ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.3f, 0.25f)) : new Color(1f, 0.45f, 0.75f);
            heartIcon.color = red ? new Color(1f, 0.4f, 0.35f) : new Color(1f, 0.55f, 0.8f);
            warn.enabled = msg != "";
            warn.text = msg;
            root.localScale = Vector3.one * (rflash ? 1.15f : 1f);
        }
    }
}
