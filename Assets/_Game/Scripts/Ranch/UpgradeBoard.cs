using UnityEngine;
using UnityEngine.UI;

namespace RideADino
{
    /// <summary>What an upgrade sign shows (machine / pen), like the original's boards outside the pen.</summary>
    public interface IUpgradeBoard
    {
        string BoardTitle { get; }
        Sprite BoardIcon { get; }
        string BoardName { get; }
        string BoardInfo { get; }
        string BoardPrice { get; }
        bool BoardAffordable { get; }
        Color BoardPriceColor { get; }
        /// <summary>Key of the current level's one FREE (rewarded ad) upgrade; null when none.</summary>
        string BoardAdKey { get; }
        void BoardAdUpgrade();
    }

    /// <summary>
    /// A dark sign board on a post with a world-space canvas: title, icon + name, info line and a price button.
    /// It reads its content from the station's <see cref="IUpgradeBoard"/> and refreshes when the game state changes.
    /// </summary>
    public class UpgradeBoard : MonoBehaviour
    {
        IUpgradeBoard src;
        Text title, nameText, info, price;
        Image icon, priceBg, freeBg;

        void Start()
        {
            src = GetComponent<IUpgradeBoard>();
            if (src == null) { enabled = false; return; }
            Build();
            if (GameManager.I) GameManager.I.OnChanged += Refresh;
            Refresh();
        }

        void OnDestroy() { if (GameManager.I) GameManager.I.OnChanged -= Refresh; }

        float nextRefresh;
        void Update() { if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + 0.5f; Refresh(); } }   // stations may init after us

        void Build()
        {
            // post
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(post.GetComponent<Collider>());
            post.name = "Post";
            post.transform.SetParent(transform, false);
            post.transform.localPosition = new Vector3(0, 0.9f, -0.12f);   // behind the board, ends at its bottom edge
            post.transform.localScale = new Vector3(0.22f, 1.8f, 0.22f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.14f));
            post.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // solid back panel so the sign doesn't show mirrored text from behind
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(back.GetComponent<Collider>());
            back.name = "Back";
            back.transform.SetParent(transform, false);
            back.transform.localPosition = new Vector3(0, 2.9f, -0.07f);
            back.transform.localScale = new Vector3(3.45f, 2.25f, 0.1f);
            back.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // board canvas (3.4 m x 2.2 m)
            var cgo = new GameObject("Board", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            cgo.transform.localPosition = new Vector3(0, 2.9f, 0);
            cgo.transform.localRotation = Quaternion.Euler(0, 180f, 0);   // readable from the front (the station's +z side)
            cgo.transform.localScale = Vector3.one * 0.01f;
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cgo.transform;
            rt.sizeDelta = new Vector2(340, 220);

            // Steal-an-Egg style: blue board, purple "Level 1 > Level 2" header, grey $ button + orange FREE (ad) button
            Sprite E(string n) => Resources.Load<Sprite>("UI/Egg/" + n);
            Text T(Transform p, string n, int size, Color col)
            {
                var t = UIKit.Text(p, n, "", size, col); t.fontStyle = FontStyle.Bold;
                var o = t.GetComponent<Outline>(); if (o) { o.effectColor = new Color(0.05f, 0.05f, 0.12f); o.effectDistance = new Vector2(2, -2); }
                return t;
            }
            var bg = UIKit.Image(rt, "Bg", E("frame_blue_shop"), new Color(0.35f, 0.62f, 1f));
            bg.type = Image.Type.Sliced; bg.rectTransform.Stretch();
            var head = UIKit.Image(rt, "Head", E("frame_purplel_shop"), Color.white);
            head.type = Image.Type.Sliced;
            head.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(326, 56));
            title = T(head.transform, "Title", 28, Color.white); title.rectTransform.Stretch(4, 0, 4, 0);
            icon = UIKit.Image(rt, "Icon", null, Color.white); icon.preserveAspect = true;
            icon.rectTransform.Place(new Vector2(0, 1), new Vector2(14, -66), new Vector2(60, 60));
            nameText = T(rt, "Name", 26, new Color(0.55f, 1f, 0.4f));
            nameText.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(30, -66), new Vector2(260, 32));
            info = T(rt, "Info", 21, Color.white);
            info.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(30, -98), new Vector2(270, 28));
            priceBg = UIKit.Image(rt, "Price", E("frame_white_shop"), new Color(0.62f, 0.66f, 0.72f));
            priceBg.type = Image.Type.Sliced;
            priceBg.rectTransform.Place(new Vector2(0, 0), new Vector2(12, 12), new Vector2(150, 64));
            price = T(priceBg.transform, "T", 30, Color.white); price.rectTransform.Stretch();
            freeBg = UIKit.Image(rt, "Free", E("frame_yellow_shop"), new Color(1f, 0.55f, 0.25f));
            freeBg.type = Image.Type.Sliced;
            freeBg.rectTransform.Place(new Vector2(1, 0), new Vector2(-12, 12), new Vector2(160, 64));
            var pl = UIKit.Image(freeBg.transform, "Play", E("ic_ads") ? E("ic_ads") : E("ic_play"), Color.white); pl.preserveAspect = true;
            pl.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(44, 44));
            var ft = T(freeBg.transform, "T", 22, Color.white); ft.text = "FREE\n(0/1)"; ft.rectTransform.Stretch(48, 0, 4, 0);
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        void Refresh()
        {
            if (src == null || !title) return;
            title.text = src.BoardTitle;
            nameText.text = src.BoardName;
            info.text = src.BoardInfo;
            price.text = src.BoardPrice;
            icon.sprite = src.BoardIcon; icon.enabled = src.BoardIcon;
            nameText.rectTransform.anchoredPosition = new Vector2(src.BoardIcon ? 30 : 0, -66);
            info.rectTransform.anchoredPosition = new Vector2(src.BoardIcon ? 30 : 0, -98);
            var c = src.BoardPriceColor;
            priceBg.color = src.BoardAffordable ? c : Color.Lerp(c, new Color(0.35f, 0.35f, 0.38f), 0.5f);
            var key = src.BoardAdKey;
            bool free = key != null && GameManager.I && !GameManager.I.Data.adUpgradeKeys.Contains(key);
            freeBg.gameObject.SetActive(free);
            priceBg.rectTransform.sizeDelta = new Vector2(free ? 150 : 316, 64);
            priceBg.rectTransform.anchoredPosition = new Vector2(12, 12);
        }
    }
}
