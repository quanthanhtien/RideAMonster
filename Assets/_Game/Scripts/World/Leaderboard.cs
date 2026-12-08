using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RideADino
{
    /// <summary>
    /// "Top Earners" board by the START ZONE (like the original). Lists 8 players (you + the other players' names) with
    /// their earnings; every 30 s the earnings change and the rows slide to their new ranks with a flash.
    /// </summary>
    public class Leaderboard : MonoBehaviour
    {
        public float shuffleEvery = 30f;
        const int Rows = 8;
        const float RowH = 58f, Top = -112f;

        class Entry { public string name; public double value; public bool isPlayer; public RectTransform row; public Text rank, nameT, valueT; public Image bg; public int slot; }
        readonly List<Entry> entries = new List<Entry>();
        float nextShuffle, animT = 1f;
        RectTransform list;
        Text timerText;

        static readonly string[] ExtraNames = { "TurboBlade47", "Bao_2012", "NoobMaster", "RexRider", "MegaStomp", "PetHunter7" };

        void Start()
        {
            Build();
            var rnd = new System.Random(7);
            var names = new List<string>(NpcManager.Names);
            names.AddRange(ExtraNames);
            for (int i = 0; i < Rows - 1; i++)
                entries.Add(new Entry { name = names[i % names.Count], value = 2e6 * System.Math.Pow(1.9, Rows - i) * (0.8 + rnd.NextDouble() * 0.4) });
            entries.Add(new Entry { name = "You", isPlayer = true });
            foreach (var e in entries) MakeRow(e);
            Sort(true);
            nextShuffle = Time.time + shuffleEvery;
        }

        void Build()
        {
            // stone frame with two glowing lamps (lego style)
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.SetColor("_BaseColor", new Color(0.32f, 0.4f, 0.38f));
            var lamp = new Material(Shader.Find("Universal Render Pipeline/Unlit")); lamp.SetColor("_BaseColor", new Color(1f, 0.9f, 0.3f));
            void Box(Vector3 pos, Vector3 size, Material m)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(transform, false); b.transform.localPosition = pos; b.transform.localScale = size;
                b.GetComponent<MeshRenderer>().sharedMaterial = m;
            }
            Box(new Vector3(-3.5f, 4.2f, 0.25f), new Vector3(0.8f, 8.4f, 0.8f), mat);
            Box(new Vector3(3.5f, 4.2f, 0.25f), new Vector3(0.8f, 8.4f, 0.8f), mat);
            Box(new Vector3(0, 8.6f, 0.25f), new Vector3(8.0f, 0.8f, 0.9f), mat);
            Box(new Vector3(0, 0.25f, 0.4f), new Vector3(8.2f, 0.5f, 1.6f), mat);
            Box(new Vector3(-2.9f, 0.85f, -0.2f), new Vector3(0.5f, 0.7f, 0.5f), lamp);
            Box(new Vector3(2.9f, 0.85f, -0.2f), new Vector3(0.5f, 0.7f, 0.5f), lamp);

            var cgo = new GameObject("Board", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            cgo.transform.localPosition = new Vector3(0, 4.6f, 0);
            cgo.transform.localScale = Vector3.one * 0.0115f;
            cgo.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cgo.transform; rt.sizeDelta = new Vector2(560, 640);
            UIKit.Image(rt, "Bg", null, new Color(0.04f, 0.05f, 0.06f, 0.97f)).rectTransform.Stretch();
            var t = UIKit.Text(rt, "Title", "Top Earners", 46, Color.white); t.fontStyle = FontStyle.Bold;
            t.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(540, 56));
            var st = UIKit.Text(rt, "Sub", "All time", 22, new Color(0.7f, 0.7f, 0.75f));
            st.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -68), new Vector2(540, 28));
            list = UIKit.Rect(rt, "List").Stretch();
            timerText = UIKit.Text(rt, "Timer", "", 20, new Color(1f, 0.85f, 0.3f));
            timerText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(540, 28));
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        void MakeRow(Entry e)
        {
            var bg = UIKit.Image(list, "Row", null, new Color(1, 1, 1, 0.06f));
            bg.raycastTarget = false;
            e.row = bg.rectTransform; e.bg = bg;
            e.row.anchorMin = e.row.anchorMax = new Vector2(0.5f, 1); e.row.pivot = new Vector2(0.5f, 1);
            e.row.sizeDelta = new Vector2(520, RowH - 6);
            e.rank = UIKit.Text(e.row, "Rank", "", 26, Color.white); e.rank.fontStyle = FontStyle.Bold;
            e.rank.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(44, 44));
            e.nameT = UIKit.Text(e.row, "Name", e.name, 26, Color.white, TextAnchor.MiddleLeft); e.nameT.fontStyle = FontStyle.Bold;
            e.nameT.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(64, 0), new Vector2(280, 44));
            e.valueT = UIKit.Text(e.row, "Value", "", 26, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleRight); e.valueT.fontStyle = FontStyle.Bold;
            e.valueT.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(170, 44));
            foreach (var g in e.row.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        static Color RankColor(int i) => i == 0 ? new Color(1f, 0.82f, 0.2f) : i == 1 ? new Color(0.82f, 0.85f, 0.9f) : i == 2 ? new Color(0.85f, 0.55f, 0.3f) : Color.white;

        void Sort(bool snap)
        {
            var g = GameManager.I;
            foreach (var e in entries) if (e.isPlayer) e.value = g ? System.Math.Max(g.Data.cash, g.Data.cash + g.IncomePerSecond() * 3600) : 0;
            entries.Sort((a, b) => b.value.CompareTo(a.value));
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                bool moved = e.slot != i;
                e.slot = i;
                e.rank.text = (i + 1).ToString();
                e.rank.color = RankColor(i);
                e.valueT.text = Fmt.Cash(e.value);
                e.bg.color = e.isPlayer ? new Color(0.3f, 0.75f, 0.25f, 0.45f) : (moved && !snap ? new Color(1f, 0.9f, 0.3f, 0.45f) : new Color(1, 1, 1, 0.06f));
                if (snap) e.row.anchoredPosition = new Vector2(0, Top - i * RowH);
            }
            animT = snap ? 1f : 0f;
        }

        void Update()
        {
            if (entries.Count == 0) return;
            float left = nextShuffle - Time.time;
            if (timerText) timerText.text = $"Updates in {Mathf.CeilToInt(Mathf.Max(0, left))}s";
            if (left <= 0f)
            {
                // other players keep earning (some faster than others): ranks change
                foreach (var e in entries) if (!e.isPlayer) e.value *= 1.0 + Random.Range(0.02f, 0.6f);
                Sort(false);
                nextShuffle = Time.time + shuffleEvery;
            }
            if (animT < 1f)
            {
                animT = Mathf.Min(1f, animT + Time.deltaTime / 0.8f);
                float k = 1f - Mathf.Pow(1f - animT, 3f);
                foreach (var e in entries)
                {
                    var target = new Vector2(0, Top - e.slot * RowH);
                    e.row.anchoredPosition = Vector2.Lerp(e.row.anchoredPosition, target, k);
                    e.row.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(animT * Mathf.PI));
                    if (animT >= 1f && !e.isPlayer) e.bg.color = new Color(1, 1, 1, 0.06f);
                }
            }
        }
    }
}
