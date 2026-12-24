using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>Текст двоится и плывёт волной. power: 0 — обычный, 1 — почти не прочесть.</summary>
    public class Blur : BaseMeshEffect
    {
        public float power;
        static readonly List<UIVertex> from = new List<UIVertex>(), to = new List<UIVertex>();
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || power < .02f) return;
            from.Clear(); to.Clear(); vh.GetUIVertexStream(from); float t = Time.time; int ghosts = from.Count * 3 > 60000 ? 1 : 3;   // в одной сетке не больше 65 тысяч точек
            for (int g = 0; g < ghosts; g++)
            {
                float dx = g == 0 ? 0 : (g == 1 ? -7 : 7) * power, dy = g == 0 ? 0 : (g == 1 ? 3 : -4) * power, a = g == 0 ? 1 - .5f * power : .42f * power;
                foreach (var v0 in from)
                {
                    var v = v0; var p = v.position;
                    v.position = new Vector3(p.x + dx + Mathf.Sin(p.y * .045f + t * 2.3f + g) * 6 * power, p.y + dy + Mathf.Sin(p.x * .035f + t * 1.7f + g * 2) * 5 * power, p.z);
                    v.color.a = (byte)(v.color.a * a); to.Add(v);
                }
            }
            vh.Clear(); vh.AddUIVertexTriangleStream(to);
        }
    }

    /// <summary>Буклет: падает на экран, таскается мышью, а над корзиной улетает в неё.</summary>
    public class Flyer : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public Vector2 home, bin; public float landAt, tilt; public System.Func<Vector2, bool> overBin; public System.Action<Flyer> dropped, thrown;
        RectTransform r; bool held, gone; float goneAt, size = 1; Vector2 goneFrom;
        void Awake() { r = (RectTransform)transform; }
        bool Local(PointerEventData e, out Vector2 p) { return RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)r.parent, e.position, e.pressEventCamera, out p); }
        public void OnPointerDown(PointerEventData e) { if (gone) return; held = true; landAt = 0; transform.SetAsLastSibling(); Sfx.Play("paper", .6f); OnDrag(e); }
        public void OnDrag(PointerEventData e) { Vector2 p; if (!gone && held && Local(e, out p)) home = p; }
        public void OnPointerUp(PointerEventData e) { if (gone || !held) return; held = false; if (overBin(home)) Throw(); else dropped(this); }
        public void Throw() { if (gone) return; gone = true; held = false; goneAt = Time.time; goneFrom = r.anchoredPosition; GetComponent<Graphic>().raycastTarget = false; Sfx.Play("swing", .5f, 1.3f); thrown(this); }
        void Update()
        {
            if (gone)
            {
                float k = (Time.time - goneAt) / .28f; if (k >= 1) { Destroy(gameObject); return; }
                r.anchoredPosition = Vector2.Lerp(goneFrom, bin, k) + new Vector2(0, Mathf.Sin(k * Mathf.PI) * 70); r.localScale = Vector3.one * Mathf.Lerp(size, .08f, k); r.localRotation = Quaternion.Euler(0, 0, tilt + k * 300); return;
            }
            float fall = Mathf.Clamp01((landAt - Time.time) / .45f); size = Mathf.MoveTowards(size, held ? .42f : 1, Time.deltaTime * 7);   // в руке буклет меньше: видно, куда нести
            r.anchoredPosition = home + new Vector2(0, fall * fall * 1500); r.localScale = Vector3.one * size; r.localRotation = Quaternion.Euler(0, 0, held ? 0 : tilt + fall * 40);
        }
    }

    // Гости: коллега с анекдотом, дед с буклетами и студент, от которого буквы плывут. Приходят раз в несколько дней.
    public partial class Game
    {
        const string Belykh = "Сергей Владимирович Белых", Lubomir = "Любомир Теодорович";
        int jokeAt, flyersAt, flyersWait; float low;   // после какого по счёту студента придут; сколько буклетов ждёт следующего; насколько посетитель ниже обычного
        bool SmellDay { get { return s.smellDay == Cycle; } }

        /// <summary>День следующего визита. −1 — не придёт.</summary>
        int Visit(int day, int first, int min, int max) { return day < 0 || day >= Cycle ? day : day == 0 ? (Cycle <= first ? first + Random.Range(0, 2) : Cycle + Random.Range(0, 3)) : Mathf.Max(Cycle, day + Random.Range(min, max + 1)); }
        void PlanGuests() { s.jokeDay = Visit(s.jokeDay, 2, 2, 3); s.flyerDay = Visit(s.flyerDay, 3, 3, 4); s.smellDay = Visit(s.smellDay, 4, 4, 5); }
        void StartGuests() { flyersWait = 0; jokeAt = s.jokeDay == Cycle ? Random.Range(1, 4) : -1; flyersAt = s.flyerDay == Cycle ? Random.Range(2, 5) : -1; }

        /// <summary>Заходят только тогда, когда следом стоит студент: буклеты должны кому-то помешать.</summary>
        IEnumerator Guests(QueueItem served)
        {
            int at = queue.IndexOf(served) + 1; if (over || blackout || at >= queue.Count || queue[at].kind != ItemKind.Student || clock >= DayEnd - 20) yield break;
            if (jokeAt >= 0 && dayServed >= jokeAt) { jokeAt = -1; yield return StoryScene("joke"); }
            else if (flyersAt >= 0 && dayServed >= flyersAt) { flyersAt = -1; yield return StoryScene("flyers"); }
        }

        // ---------------------------------------------------------------- Белых
        IEnumerator JokeVisit()
        {
            if (s.jokes == 0) s.jokes = 1 + Random.Range(0, Content.Jokes.Length) + Content.Jokes.Length; bool first = !s.jokeMet; s.jokeMet = true; var j = Content.Jokes[s.jokes++ % Content.Jokes.Length];
            yield return Enter("belykh"); yield return Line(Belykh, first ? "Белых, Сергей Владимирович, соседняя аудитория. У меня перерыв и один анекдот." : PickLine(Content.JokeHello));
            yield return Line(Belykh, j[0]); yield return Line(Belykh, j[1]);
            yield return Pick("Посмеяться из вежливости (нервы +5, −6 минут)", "Молча смотреть (нервы −2)", "«Только студентам это не рассказывайте»");
            if (picked == 0) { Nerves(5); Spend(6); React("glad", 1.5f); } else if (picked == 1) Nerves(-2);
            yield return Line(Belykh, PickLine(picked == 0 ? Content.JokeLaugh : picked == 1 ? Content.JokeSilence : Content.JokeStop)); yield return Leave(true);
        }

        // ---------------------------------------------------------------- Любомир Теодорович
        IEnumerator FlyerVisit()
        {
            yield return Enter("lubomir"); yield return Line(Lubomir, s.flyerMet ? "Это снова я, Любомир Теодорович! Буклеты новые, а бумага та же, плотная." : "Здравствуйте, голубчик! Любомир Теодорович. Я с буклетами. Есть ещё брошюрки, они потолще."); s.flyerMet = true;
            yield return Pick("«Оставьте один, посмотрю»", "«Спасибо, мне не нужно»", "«А что у вас есть?»");
            yield return Line(Lubomir, picked == 0 ? "Один так один! Ой. Они у меня все сцеплены." : picked == 1 ? "Не нужно, а глаза-то загорелись! Кладу вам каждого по одному." : "Всё есть! Сейчас покажу. Всё сразу и покажу.");
            flyersWait = picked == 2 ? 15 : 12; yield return Leave(false);
        }

        RectTransform flyersLayer; readonly List<Flyer> flyers = new List<Flyer>(); Image bin; Text flyersLeft; Vector2 binAt;
        bool OverBin(Vector2 p) { return Mathf.Abs(p.x - binAt.x) < 190 && p.y < binAt.y + 190; }
        /// <summary>Буклеты закрывают весь экран. Время идёт, студент ждёт, печати под бумагой.</summary>
        IEnumerator FlyerRain(int count)
        {
            while (blackout || asking || choicePanel) yield return null;
            CalmDown(); slip.gameObject.SetActive(false); if (lensInHand) ToggleLens();
            flyersLayer = Ui.Rect(root, "Flyers", 0, 0, 1920, 1080); flyersLayer.SetSiblingIndex(vignette.transform.GetSiblingIndex()); flyers.Clear();
            float cw = Layout.W / 4, ch = Layout.H / 3, w = cw * 1.3f, h = ch * 1.38f, started = Time.time; binAt = new Vector2(Layout.W / 2, -(1080 + Layout.Bottom - 130));
            bin = Ui.Centered(Ui.Img(flyersLayer, "bin", binAt.x - 126, -binAt.y - 133, 252, 266)); var plate = Ui.Img(bin.transform, "ui_panel", 16, 96, 220, 66, Ui.Paper);
            flyersLeft = Ui.Txt(plate.transform, "", 6, 2, 208, 60, 22, Ui.Ink, TextAnchor.MiddleCenter, null, FontStyle.Bold);
            var ads = Content.Leaflets.OrderBy(x => Random.value).ToArray(); var cells = Enumerable.Range(0, 12).OrderBy(x => Random.value).ToArray();
            for (int i = 0; i < count; i++)
            {
                int c = i < 12 ? cells[i] : Random.Range(0, 12); float x = Mathf.Clamp((c % 4 + .5f) * cw, w / 2 - 34, Layout.W - w / 2 + 34) + Random.Range(-6f, 6f), y = Mathf.Clamp((c / 4 + .5f) * ch, h / 2 - 34, Layout.H - h / 2 + 34) - Layout.Top + Random.Range(-6f, 6f);   // крайние почти целиком на экране
                var f = MakeFlyer(ads[i % ads.Length], w, h); f.home = new Vector2(x, -y); f.bin = binAt + new Vector2(0, 90); f.tilt = Random.Range(-5f, 5f); f.landAt = Time.time + .45f + i * .09f; flyers.Add(f);
            }
            bin.transform.SetAsLastSibling(); CountFlyers(); React("shock"); for (int i = 0; i < 4; i++) { Sfx.Play("paper", .8f, .8f + i * .15f); yield return new WaitForSeconds(.3f); }
            while (flyers.Count > 0 && !over) yield return null;
            if (!over) yield return new WaitForSeconds(.35f);
            Destroy(flyersLayer.gameObject); flyers.Clear(); if (over) yield break;
            if (Time.time - started < 30) { Nerves(4); ShowSlip("Все буклеты в корзине, и быстро. Нервы +4.", Ui.Green); Sfx.Play("good", .6f); } else ShowSlip("Все буклеты в корзине. Под ними нашёлся студент.", Ui.Lamp);
        }
        void CountFlyers() { flyersLeft.text = "Тащите сюда\nОсталось: " + flyers.Count; }
        Flyer MakeFlyer(Content.Leaflet ad, float w, float h)
        {
            var p = Ui.Centered(Ui.Img(flyersLayer, "ui_panel", 0, 0, w, h, Ui.Hex(ad.color), true)); var t = p.transform; float pad = 34, head = h * .2f, art = h * .36f;
            Ui.Img(t, null, 12, 12, w - 24, head, new Color(.16f, .12f, .12f, .82f)); Ui.Fit(Ui.Txt(t, ad.title, pad, 14, w - pad * 2, head - 4, 40, Ui.Paper, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Bold), 20);
            var pic = Ui.Img(t, ad.art, pad, head + 34, art * 1.15f, art); pic.preserveAspect = true;
            Ui.Fit(Ui.Txt(t, ad.text, pad + art * 1.15f + 24, head + 28, w - pad * 2 - art * 1.15f - 24, h * .44f, 30, Ui.Ink, TextAnchor.MiddleLeft, Ui.Serif), 16);
            Ui.Fit(Ui.Txt(t, ad.foot, pad, h * .74f, w - pad * 2, h * .17f, 28, Ui.Hex(0x8a2f28), TextAnchor.MiddleCenter, null, FontStyle.Bold), 14);
            var f = p.gameObject.AddComponent<Flyer>(); f.overBin = OverBin; f.dropped = x => bin.transform.SetAsLastSibling(); f.thrown = x => { flyers.Remove(x); CountFlyers(); x.transform.SetAsLastSibling(); }; return f;
        }

        // ---------------------------------------------------------------- Су Ло Янов: пока он у стола, буквы плывут
        bool smellOn; float blurAt, airedUntil; readonly List<Image> wisps = new List<Image>();
        float SmellPower { get { return (.2f + .8f * (.5f + .5f * Mathf.Sin(Time.time * .8f))) * (MaskDay ? .6f : 1) * (Time.time < airedUntil ? .12f : 1); } }
        void AnimateSmell()
        {
            bool on = shiftOn && cur != null && cur.smelly;
            if (on != smellOn)
            {
                smellOn = on; airedUntil = blurAt = 0; foreach (var i in wisps) if (i) Destroy(i.gameObject); wisps.Clear();
                if (on) for (int i = 0; i < 6; i++) wisps.Add(Ui.Img(actors, "stink", 0, 0, 56, 154, Color.clear)); else foreach (var b in desk.GetComponentsInChildren<Blur>(true)) Destroy(b);
            }
            if (!on || paused) return;
            float x0 = student.rectTransform.anchoredPosition.x;
            for (int i = 0; i < wisps.Count; i++)
            {
                float k = Mathf.Repeat(Time.time * .22f + i / 6f, 1); wisps[i].rectTransform.anchoredPosition = new Vector2(x0 + 10 + i * 78 + Mathf.Sin(Time.time * 1.4f + i) * 14, -(430 - k * 330));
                wisps[i].color = new Color(1, 1, 1, Mathf.Sin(k * Mathf.PI) * (Time.time < airedUntil ? .2f : .75f));
            }
            if (Time.time < blurAt) return;
            blurAt = Time.time + .06f; float power = SmellPower;
            foreach (var t in desk.GetComponentsInChildren<Text>()) { var b = t.GetComponent<Blur>(); if (!b) b = t.gameObject.AddComponent<Blur>(); b.power = power; t.SetVerticesDirty(); }
        }
        /// <summary>Щелчок по окну: минута свежего воздуха.</summary>
        bool OpenWindow()
        {
            if (!smellOn || Time.time < airedUntil) return false;
            airedUntil = Time.time + 15; Spend(2); Sfx.Play("swing", .6f, .7f); ShowSlip("Форточка открыта. Пока сквозит, буквы стоят на месте.", Ui.Green); return true;
        }
    }
}
