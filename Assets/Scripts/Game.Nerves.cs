using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>Расходники: стоят на кафедре, съедаются щелчком прямо во время приёма. Запас пополняют вечером.</summary>
    public class Items
    {
        public const int Max = 4;
        public string sprite, name, about; public int price, nerves, minutes;
        public static readonly Items[] All = {
            new Items { sprite = "item_tea", name = "Чай", about = "нервы +8, 3 минуты", price = 90, nerves = 8, minutes = 3 },
            new Items { sprite = "item_choco", name = "Шоколад", about = "нервы +14, 2 минуты", price = 170, nerves = 14, minutes = 2 },
            new Items { sprite = "item_drops", name = "Валерьянка", about = "нервы +26, 10 минут. Кот учует", price = 330, nerves = 26, minutes = 10 },
            new Items { sprite = "item_plugs", name = "Беруши", about = "до вечера помех меньше", price = 260 } };
        public static int Count(SaveState s, int i) { return i == 0 ? s.tea : i == 1 ? s.choco : i == 2 ? s.drops : s.plugs; }
        public static void Add(SaveState s, int i, int n) { if (i == 0) s.tea += n; else if (i == 1) s.choco += n; else if (i == 2) s.drops += n; else s.plugs += n; }
    }

    // Нервы тратятся весь день, а когда их мало, начинает мешать собственная голова:
    // до 60 лезут посторонние мысли, до 40 плывут пятна и вздрагивают бумаги, до 20 дрожат руки и дёргается веко.
    public partial class Game
    {
        static readonly float[] StrainByMode = { .7f, 1, 1.25f };
        static readonly int[] Steps = { 60, 40, 20 };            // пороги помех
        float strain, thoughtAt, lidAt, shakeAt; int warned; bool plugsIn;
        RectTransform nervesLayer; Image lidTop, lidBottom; readonly List<Image> spots = new List<Image>();
        class Thought { public RectTransform r; public float born, tilt; public bool gone; }
        readonly List<Thought> thoughts = new List<Thought>();
        readonly Button[] itemButtons = new Button[4]; readonly Text[] itemCounts = new Text[4]; Image itemTip; Text itemTipText;

        /// <summary>Насколько сдали нервы: 0 — помех нет, 3 — на пределе. Беруши снимают одну ступень.</summary>
        int NerveLevel { get { int n = 0; foreach (int at in Steps) if (s.nerves <= at) n++; return Mathf.Max(0, n - (plugsIn ? 1 : 0)); } }

        /// <summary>Тихая трата нервов: копится по долям, лицо не морщится.</summary>
        void Strain(float x)
        {
            if (!shiftOn || over) return;
            strain += x * StrainByMode[s.mode]; int n = (int)strain; if (n <= 0) return;
            strain -= n; s.nerves = Mathf.Max(0, s.nerves - n); if (s.nerves == 0) over = true; RefreshStatus();
        }

        // ---------------------------------------------------------------- расходники на кафедре
        void BuildItems()
        {
            for (int i = 0; i < 4; i++)
            {
                int n = i; float x = 206 + i * 56;
                var img = Ui.Img(front, Items.All[i].sprite, x, 536, 54, 66, null, true); itemButtons[i] = img.gameObject.AddComponent<Button>(); itemButtons[i].onClick.AddListener(() => UseItem(n));
                var plate = Ui.Img(img.transform, null, 26, 46, 32, 22, new Color(.07f, .08f, .08f, .85f)); itemCounts[i] = Ui.Txt(plate.transform, "", 0, 0, 32, 22, 17, Ui.Lamp, TextAnchor.MiddleCenter, null, FontStyle.Bold);
            }
            itemTip = Ui.Img(front, "ui_panel", 200, 494, 460, 38, Ui.Paper); itemTipText = Ui.Fit(Ui.Txt(itemTip.transform, "", 12, 2, 436, 32, 19, Ui.Ink, TextAnchor.MiddleLeft), 13); itemTip.gameObject.SetActive(false);
        }
        void RefreshItems()
        {
            for (int i = 0; i < 4; i++) { int n = Items.Count(s, i); itemButtons[i].gameObject.SetActive(n > 0); itemCounts[i].text = "×" + n; }
        }
        void UseItem(int i)
        {
            if (!shiftOn || pauses > 0 || paused || ragHeld || over || Items.Count(s, i) <= 0) return;
            var it = Items.All[i]; if (i == 3 && plugsIn) { Say("Вы", "Беруши уже в ушах. Вторая пара держаться не будет."); return; }
            Items.Add(s, i, -1); RefreshItems(); Spend(it.minutes); if (it.nerves > 0) Nerves(it.nerves); React("warm", 2.5f);
            if (i == 0) { Sfx.Play("coin", .3f, .7f); coffeeRest += 8; ShowSlip("Чай из термоса. Горячий, крепкий, свой. Нервы +8.", Ui.Green); }
            else if (i == 1) { Sfx.Play("paper"); ShowSlip("Шоколад съеден вместе с фольгой. Почти. Нервы +14.", Ui.Green); }
            else if (i == 2) { Sfx.Play("good", .5f); ShowSlip("Двадцать капель на стакан. Мир стал мягче и пахнет аптекой. Нервы +26.", Ui.Green); if (!cat && canAct) StartMid(MidEvent.Cat); }
            else { plugsIn = true; Sfx.Play("click"); ShowSlip("Беруши в ушах. Свои мысли тоже стали тише.", Ui.Green); }
        }

        // ---------------------------------------------------------------- помехи
        void BuildNerves()
        {
            nervesLayer = Ui.Rect(root, "Nerves", 0, 0, 1920, 1080);
            for (int i = 0; i < 4; i++) { float z = 260 + i * 46; var b = Ui.Centered(Ui.Img(nervesLayer, "blot", 0, 0, z, z, Color.clear)); spots.Add(b); }
            lidTop = Ui.Img(nervesLayer, null, 0, 0, 10, 10, Color.black); lidBottom = Ui.Img(nervesLayer, null, 0, 0, 10, 10, Color.black);
        }
        void CalmDown()
        {
            foreach (var t in thoughts) if (t.r) Destroy(t.r.gameObject); thoughts.Clear(); foreach (var b in spots) b.color = Color.clear; if (docs) docs.anchoredPosition = Vector2.zero;
            thoughtAt = Time.time + 8; lidAt = Time.time + 6; shakeAt = Time.time + 4; lidTop.enabled = lidBottom.enabled = false;
        }
        void StartNerves() { strain = 0; warned = 0; plugsIn = false; CalmDown(); RefreshItems(); }

        void AnimateNerves()
        {
            bool on = shiftOn && !blackout && !tutorialPanel && !(storyPanel && storyPanel.gameObject.activeSelf); if (nervesLayer.gameObject.activeSelf != on) nervesLayer.gameObject.SetActive(on);
            int tip = -1; if (on && pauses == 0 && !ragHeld) { var p = Pointer(); for (int i = 0; i < 4; i++) if (itemButtons[i].gameObject.activeSelf && Around(2, itemButtons[i]).Contains(p)) tip = i; }
            if (itemTip.gameObject.activeSelf != tip >= 0) itemTip.gameObject.SetActive(tip >= 0); if (tip >= 0) itemTipText.text = Items.All[tip].name + ": " + Items.All[tip].about;
            if (!on || paused) return;
            int level = NerveLevel; float now = Time.time;
            if (level > warned && pauses == 0 && canAct) { warned = level; ShowSlip(Content.NerveSlips[level - 1], Ui.Red); }
            AnimateThoughts(level, now);
            // пятна перед глазами
            for (int i = 0; i < spots.Count; i++)
            {
                float a = (level >= 3 || level == 2 && i < 2) ? .62f : 0; var b = spots[i]; b.color = new Color(1, 1, 1, Mathf.MoveTowards(b.color.a, a, Time.deltaTime * .5f)); if (b.color.a <= 0) continue;
                float w = Layout.W - 300; b.rectTransform.anchoredPosition = new Vector2(150 + w * (.5f + .5f * Mathf.Sin(now * (.11f + i * .023f) + i * 2.1f)), -(330 + 270 * Mathf.Sin(now * (.17f + i * .019f) + i * 1.3f)));
            }
            // бумаги вздрагивают, на пределе дрожат всё время
            if (docs)
            {
                if (now > shakeAt + 1.1f) shakeAt = now + Random.Range(4f, 8f); bool jolt = level >= 2 && now > shakeAt; float amp = (level >= 3 ? 2.2f : 0) + (jolt ? 3.5f : 0);
                docs.anchoredPosition = amp > 0 ? new Vector2(Mathf.Sin(now * 31) * amp, Mathf.Sin(now * 23 + 1) * amp * .7f) : Vector2.zero;
            }
            // веко
            float lid = 0; if (level < 3) lidAt = now + 6; else if (now > lidAt) { lid = Mathf.Sin(Mathf.Clamp01((now - lidAt) / .55f) * Mathf.PI); if (now > lidAt + .55f) lidAt = now + Random.Range(7f, 13f); }
            lidTop.enabled = lidBottom.enabled = lid > .01f; float half = Layout.H / 2 * lid * .86f;
            lidTop.rectTransform.anchoredPosition = new Vector2(0, Layout.Top); lidTop.rectTransform.sizeDelta = new Vector2(Layout.W, half); lidBottom.rectTransform.anchoredPosition = new Vector2(0, Layout.Top - Layout.H + half); lidBottom.rectTransform.sizeDelta = new Vector2(Layout.W, half);
        }

        void AnimateThoughts(int level, float now)
        {
            int most = level == 0 ? 0 : level == 1 ? 2 : level == 2 ? 4 : 6;
            if (canAct && pauses == 0 && now > thoughtAt)
            {
                if (level > 0 && thoughts.Count < most) AddThought();
                thoughtAt = now + (level <= 1 ? Random.Range(18f, 28f) : level == 2 ? Random.Range(10f, 16f) : Random.Range(5f, 9f));
            }
            for (int i = thoughts.Count - 1; i >= 0; i--)
            {
                var t = thoughts[i]; float age = now - t.born;
                if (!t.gone && age > 24) { t.gone = true; t.born = now; age = 0; Strain(1.5f); }   // от мысли не отмахнулись, она своё взяла
                float k = t.gone ? 1 - age / .2f : Mathf.Min(1, age / .18f);
                if (t.gone && k <= 0) { Destroy(t.r.gameObject); thoughts.RemoveAt(i); continue; }
                t.r.localScale = Vector3.one * Mathf.Max(.01f, k); t.r.localRotation = Quaternion.Euler(0, 0, t.tilt + Mathf.Sin(now * 1.7f + t.tilt) * 1.5f);
            }
        }
        void AddThought()
        {
            float w = Random.Range(270f, 340f), h = 118; bool overDesk = Random.value < .8f;   // пульт с печатями мысли не закрывают
            float x = overDesk ? Random.Range(SceneW + 10, Layout.W - w - 10) : Random.Range(40f, 700f), y = overDesk ? Random.Range(50f, 860f + Layout.Bottom) : Random.Range(200f, 380f);
            var p = Ui.Centered(Ui.Img(nervesLayer, "ui_panel", x, y, w, h, Ui.Hex(new[] { 0xf2e27a, 0xf0c0a0, 0xc8dcc0 }[Random.Range(0, 3)]), true)); var t = new Thought { r = p.rectTransform, born = Time.time, tilt = Random.Range(-9f, 9f) }; t.r.localScale = Vector3.one * .01f;
            Ui.Fit(Ui.Txt(p.transform, PickLine(Content.Thoughts), 16, 10, w - 32, h - 22, 24, Ui.Ink, TextAnchor.MiddleCenter, Ui.Hand), 14);
            p.gameObject.AddComponent<Button>().onClick.AddListener(() => WaveOff(t)); thoughts.Add(t); Sfx.Play("paper", .4f, 1.3f);
        }
        void WaveOff(Thought t) { if (t.gone) return; t.gone = true; t.born = Time.time; Sfx.Play("swing", .5f, 1.4f); }

        // ---------------------------------------------------------------- сверка ведомости: купленные улучшения сами подсвечивают строку и бумаги
        readonly List<GameObject> checks = new List<GameObject>(); readonly Dictionary<string, Vector2> rowAt = new Dictionary<string, Vector2>();
        void RefreshChecks()
        {
            foreach (var g in checks) if (g) Destroy(g); checks.Clear(); Vector2 row; if (cur == null || !card || !work || !rows_) return;
            if (!rowAt.TryGetValue(cur.ShortName, out row)) return;
            if (s.upWork) { bool ok = cur.workAuthor == cur.ShortName; Check(rows_, 16, row, 190, ok); Check(work, WorkW - 300, new Vector2(80, 30), 284, ok); }
            if (s.upVariant) { bool ok = cur.workVariant == cur.listVariant; Check(rows_, 300, row, 52, ok); Check(work, WorkW / 2 - 150, new Vector2(16, 32), 300, ok); }
            if (s.upGroup)
            {
                var c = cur.certificate; bool ok = cur.cardGroup == cur.listGroup || cert && c.sealed_ && c.to == cur.listGroup && c.from == cur.cardGroup;   // справка с печатью всё исправляет
                Check(rows_, 206, row, 92, ok); Check(card, 200, new Vector2(180, 34), 150, ok); if (cert) Check(cert, 20, new Vector2(98, 34), 250, ok);
            }
        }
        /// <summary>at: верх и высота строки.</summary>
        void Check(Transform on, float x, Vector2 at, float w, bool ok)
        {
            var c = ok ? Ui.Hex(0x3f9a4a) : Ui.Hex(0xd23a2c); c.a = ok ? .26f : .38f; var i = Ui.Img(on, null, x, at.x, w, at.y, c); checks.Add(i.gameObject);
        }
    }
}
