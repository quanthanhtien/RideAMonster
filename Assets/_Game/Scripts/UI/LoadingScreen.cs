using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RideADino
{
    /// <summary>
    /// Loading screen shown while the game starts: key art full screen, the "Ride a Monster" logo in the top-right
    /// corner, a progress bar with "Loading..." at the bottom, then a fade into the game. Built in code on its own
    /// top-most canvas, so it covers the world and HUD while everything initialises.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        public static bool Done { get; private set; }
        public float minSeconds = 3f;   // (kept for compatibility; timing is in Run)

        Image fill; Text pct, tip; CanvasGroup group;

        static readonly string[] Tips =
        {
            "Jump onto a monster and hold on to tame it!",
            "Rarer monsters run faster - try to catch them!",
            "Train on your Monster Machine to raise your Stamina.",
            "Auras multiply your Stamina.",
            "Fuse 3 of the same monster for a bigger one.",
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Done = false;
            new GameObject("LoadingScreen").AddComponent<LoadingScreen>();
        }

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();
            var root = (RectTransform)transform;

            // background: key art, cropped to fill any aspect ratio
            var bgTex = Resources.Load<Texture2D>("UI/Loading/loading_bg");
            var bg = new GameObject("Bg", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            bg.transform.SetParent(root, false);
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one; bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;
            bg.color = bgTex ? Color.white : new Color(0.35f, 0.65f, 1f);
            if (bgTex)
            {
                bg.texture = bgTex;
                var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = bgTex.width / (float)bgTex.height;
            }
            bg.raycastTarget = true;   // blocks taps on the game underneath

            // logo
            var logoSp = Resources.Load<Sprite>("UI/Loading/logo");
            var logo = UIKit.Image(root, "Logo", logoSp, Color.white); logo.preserveAspect = true;
            // right side, vertically centred (a bit above the bottom strip's centre), no animation
            logo.rectTransform.anchorMin = logo.rectTransform.anchorMax = new Vector2(1, 0.5f);
            logo.rectTransform.pivot = new Vector2(1, 0.5f);
            logo.rectTransform.sizeDelta = new Vector2(620, 333);
            logo.rectTransform.anchoredPosition = new Vector2(-40, 40);

            // bottom: dark strip with tip, progress bar and percentage
            var strip = UIKit.Image(root, "Strip", null, new Color(0, 0, 0, 0.35f));
            strip.rectTransform.anchorMin = new Vector2(0, 0); strip.rectTransform.anchorMax = new Vector2(1, 0);
            strip.rectTransform.pivot = new Vector2(0.5f, 0); strip.rectTransform.sizeDelta = new Vector2(0, 150); strip.rectTransform.anchoredPosition = Vector2.zero;
            tip = UIKit.Text(strip.transform, "Tip", Tips[Random.Range(0, Tips.Length)], 26, Color.white);
            tip.fontStyle = FontStyle.Bold;
            tip.rectTransform.anchorMin = new Vector2(0, 1); tip.rectTransform.anchorMax = new Vector2(1, 1);
            tip.rectTransform.pivot = new Vector2(0.5f, 1); tip.rectTransform.sizeDelta = new Vector2(-80, 44); tip.rectTransform.anchoredPosition = new Vector2(0, -10);

            var barBg = UIKit.Image(strip.transform, "Bar", GameUI.ES("frame_popup_bg2"), new Color(0.08f, 0.08f, 0.14f, 0.9f));
            barBg.rectTransform.anchorMin = barBg.rectTransform.anchorMax = new Vector2(0.5f, 0);
            barBg.rectTransform.pivot = new Vector2(0.5f, 0); barBg.rectTransform.sizeDelta = new Vector2(900, 46); barBg.rectTransform.anchoredPosition = new Vector2(0, 32);
            fill = UIKit.Image(barBg.transform, "Fill", null, new Color(0.45f, 0.95f, 0.25f));
            fill.rectTransform.anchorMin = new Vector2(0, 0); fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.pivot = new Vector2(0, 0.5f); fill.rectTransform.offsetMin = new Vector2(5, 5); fill.rectTransform.offsetMax = new Vector2(5, -5);
            pct = UIKit.Text(barBg.transform, "Pct", "Loading... 0%", 26, Color.white);
            pct.fontStyle = FontStyle.Bold;
            pct.rectTransform.anchorMin = Vector2.zero; pct.rectTransform.anchorMax = Vector2.one; pct.rectTransform.offsetMin = pct.rectTransform.offsetMax = Vector2.zero;

            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            // 0 -> 70% over ~2.5 s, hold ~2 s, then 70 -> 100% over ~1.2 s (and only once the game is ready).
            // dt is capped so the long first frames while the scene starts up don't skip the bar ahead.
            float Dt() => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float p = 0f;
            for (float t = 0f; t < 2.5f; t += Dt()) { p = Mathf.SmoothStep(0f, 0.7f, t / 2.5f); SetProgress(p); yield return null; }
            SetProgress(0.7f);
            for (float t = 0f; t < 2f; t += Dt()) { SetProgress(0.7f + 0.02f * (t / 2f)); yield return null; }   // waits around 70%
            while (!(GameManager.I && GameUI.I && WorldMap.I && PlayerController.I)) yield return null;
            for (float t = 0f; t < 1.2f; t += Dt()) { SetProgress(Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 1f, t / 1.2f))); yield return null; }
            SetProgress(1f);
            yield return new WaitForSecondsRealtime(0.35f);   // "Ready!" for a moment
            yield return new WaitForSecondsRealtime(0.15f);
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 2.5f) { group.alpha = a; yield return null; }
            Done = true;
            Destroy(gameObject);
        }

        void SetProgress(float p)
        {
            if (!fill) return;
            fill.rectTransform.sizeDelta = new Vector2((900f - 10f) * p, fill.rectTransform.sizeDelta.y);
            pct.text = p >= 0.999f ? "Ready!" : $"Loading... {Mathf.RoundToInt(p * 100f)}%";
        }
    }
}
