using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    // Ужасы: свет, сердце, гримаса двойника, фигура за окном, гость без лица, глаза в темноте, сны.
    public partial class Game
    {
        Image gloom, vignette; RectTransform[] panes; Texture2D faceScare;
        float flickerUntil, nextFlicker = 30, stareAt, stareUntil, nextBeat; bool dreamSeen;
        readonly List<GameObject> dreadThings = new List<GameObject>();

        bool IsDouble(Student st) { return st != null && st.flaws.Contains(Flaw.Double); }

        /// <summary>Лампы мигают не чаще двух с половиной раз в секунду: частое мигание опасно для глаз.</summary>
        void Flicker(float seconds) { flickerUntil = Time.time + seconds; Sfx.Play("buzz", .6f); }

        void AnimateDread()
        {
            float now = Time.time, day = Mathf.Clamp01((clock - DayStart) / (DayEnd - DayStart));
            if (shiftOn && s.day >= 2 && now > nextFlicker) { nextFlicker = now + Random.Range(25f, 60f) - s.day * 2; Flicker(Random.Range(.8f, 1.6f)); }
            float dark = shiftOn ? .03f * s.day + .17f * day * day : 0; if (now < flickerUntil && (int)(now * 5) % 2 == 0) dark += .4f;
            gloom.color = new Color(.02f, .03f, .06f, dark);
            // на последних нервах темнеет по краям и слышно сердце
            float a = .45f;
            if (shiftOn && s.nerves <= 35)
            {
                float period = Mathf.Lerp(.65f, 1.15f, s.nerves / 35f); if (now > nextBeat) { nextBeat = now + period; Sfx.Play("heart", .9f); }
                a = Mathf.Lerp(1, .6f, s.nerves / 35f) - .22f * Mathf.Clamp01((nextBeat - now < period * .7f ? 1 : 0));
            }
            vignette.color = new Color(1, 1, 1, a);
            // двойник на мгновение забывает держать лицо
            if (canAct && IsDouble(cur) && stareAt > 0 && now > stareAt && pauses == 0) { stareAt = 0; stareUntil = now + .28f; Sfx.Play("whisper", .9f); Flicker(.5f); }
            if (now < stareUntil && faceScare && student.gameObject.activeSelf) student.texture = faceScare;
        }
        void PrepareScare(Student st)
        {
            faceScare = null; stareAt = stareUntil = 0; if (!IsDouble(st)) return;
            var l = st.look.Clone(); l.extra = "scare"; l.glasses = -1; faceScare = Keep(Portrait.Bust(l, FaceMode.Idle, false)); stareAt = Time.time + Random.Range(8f, 15f);
        }
        /// <summary>Двойника раскрыли, прятаться больше незачем.</summary>
        IEnumerator DoubleReveal()
        {
            Sfx.Play("screech"); Flicker(.9f); React("shock"); stareUntil = Time.time + 1.6f; var home = student.rectTransform.anchoredPosition;
            for (float t = 0; t < .9f; t += Time.deltaTime)
            {
                float k = 1 + .22f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .9f)); student.rectTransform.localScale = new Vector3(k, k, 1);
                student.rectTransform.anchoredPosition = home + new Vector2(-240 * (k - 1), 200 * (k - 1)) + Random.insideUnitCircle * 5; yield return null;
            }
            student.rectTransform.localScale = Vector3.one; student.rectTransform.anchoredPosition = home;
        }

        // ---------------------------------------------------------------- за окном
        IEnumerator WatcherVisit()
        {
            yield return new WaitForSeconds(Random.Range(5f, 10f));
            var w = Ui.Img(panes[0], "watcher", 0, 292, 84, 291, null, true); w.transform.SetSiblingIndex(0); dreadThings.Add(w.gameObject); bool hit = false; w.gameObject.AddComponent<Button>().onClick.AddListener(() => hit = true);
            Sfx.Play("whisper"); ShowSlip(PickLine(Content.WatcherLines), Ui.Steel);
            for (float t = 0; t < 18 && !hit; t += Time.deltaTime) { w.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t * .7f) * 4, -Mathf.Lerp(292, 6, Mathf.Clamp01(t / 4))); yield return null; }
            if (hit)
            {
                Sfx.Play("knock"); float y = w.rectTransform.anchoredPosition.y; for (float t = 0; t < 1; t += Time.deltaTime * 3) { w.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(y, -300, t * t)); yield return null; }
                Destroy(w.gameObject); Nerves(3); ShowSlip("Вы постучали по стеклу. Он вежливо спустился. Нервы +3.", Ui.Green); yield break;
            }
            Destroy(w.gameObject); Flicker(.8f); Sfx.Play("knock", 1, .7f); React("shock"); Nerves(-7);
            dreadThings.Add(Ui.Img(panes[1], "handprint", 6, 120, 70, 80, new Color(1, 1, 1, .85f)).gameObject);
            ShowSlip("Стук. На стекле остался отпечаток ладони. С вашей стороны. Нервы −7.", Ui.Red);
        }

        // ---------------------------------------------------------------- гость без лица
        IEnumerator TallVisit()
        {
            yield return new WaitForSeconds(Random.Range(5f, 10f));
            Flicker(1.2f); yield return new WaitForSeconds(.5f);
            var g = Ui.Raw(actors, "Tall", Resources.Load<Texture2D>("Art/tall"), -30, 70, 420, 490); g.transform.SetSiblingIndex(0); dreadThings.Add(g.gameObject);
            Sfx.Play("breath"); ShowSlip(PickLine(Content.TallLines), Ui.Steel); slip.rectTransform.anchoredPosition = new Vector2(670, -60);   // записка не должна его закрывать
            float gaze = 0; bool caught = false;
            for (float t = 0; t < 13; t += Time.deltaTime)
            {
                if (choicePanel) { yield return null; continue; }
                var p = Pointer(); bool looks = t > 2.5f && !ragWanted && !storyPanel && !blackout && p.x < 330 && p.y > 80 && p.y < 545; gaze = looks ? gaze + Time.deltaTime : Mathf.Max(0, gaze - Time.deltaTime * .5f);
                if (looks && (int)(gaze * 10) % 4 == 0) Sfx.Play("whisper", .15f);
                g.color = Color.Lerp(new Color(0, 0, 0, 0), Color.Lerp(Ui.Hex(0x8a90a0), Color.white, gaze), Mathf.Clamp01(t / 1.5f));
                g.rectTransform.localScale = Vector3.one * (1 + gaze * .12f); g.rectTransform.anchoredPosition = new Vector2(-30 + (gaze > 0 ? Random.Range(-3f, 3f) : 0), -70);
                if (gaze > 1) { caught = true; break; }
                yield return null;
            }
            if (caught)
            {
                Sfx.Play("screech"); React("shock"); g.transform.SetParent(front, false); g.transform.SetAsLastSibling(); g.color = Color.white; Flicker(1);
                for (float t = 0; t < .55f; t += Time.deltaTime) { float k = Mathf.Lerp(1.3f, 3.2f, t / .55f); g.rectTransform.localScale = Vector3.one * k; g.rectTransform.anchoredPosition = new Vector2(544 - 210 * k, -(320 - 130 * k)) + Random.insideUnitCircle * 8; yield return null; }
                Destroy(g.gameObject); Nerves(-12); ShowSlip("Вы посмотрели. Он тоже. Нервы −12.", Ui.Red);
            }
            else
            {
                for (float t = 1; t > 0; t -= Time.deltaTime) { g.color = new Color(.5f, .55f, .6f, t); yield return null; }
                Destroy(g.gameObject); Nerves(5); ShowSlip("Он постоял и вышел сквозь закрытую дверь. Нервы +5.", Ui.Green);
            }
        }

        // ---------------------------------------------------------------- глаза в темноте
        class Eyes { public RectTransform r; public float until; }
        Eyes NewEyes()
        {
            var r = Ui.Rect(root, "Eyes", 0, 0, 60, 16); dreadThings.Add(r.gameObject);
            for (int i = 0; i < 2; i++) { Ui.Img(r, null, i * 34, 0, 18, 14, Ui.Hex(0xe8e6cc)); Ui.Img(r, null, i * 34 + 7, 3, 5, 8, Ui.Hex(0x7a1c1c)); }
            var e = new Eyes { r = r }; MoveEyes(e); return e;
        }
        void MoveEyes(Eyes e)
        {
            var p = Pointer(); Vector2 at; int n = 0;
            do at = new Vector2(Random.Range(80f, 1780f), Random.Range(80f, 980f)); while ((at - p).magnitude < 420 && ++n < 40);
            e.r.anchoredPosition = new Vector2(at.x, -at.y); e.until = Time.time + Random.Range(1.5f, 4f); float z = Random.Range(.7f, 1.5f); e.r.localScale = new Vector3(z, z, 1);
        }
        /// <summary>Глаза видны только там, куда не светят, и исчезают, когда свет подходит близко.</summary>
        void AnimateEyes(List<Eyes> eyes)
        {
            var p = Pointer();
            foreach (var e in eyes)
            {
                var at = new Vector2(e.r.anchoredPosition.x + 26, -e.r.anchoredPosition.y); if (Time.time > e.until || (at - p).magnitude < 300) MoveEyes(e);
                bool blink = Time.time % 2.7f < .12f; e.r.localScale = new Vector3(e.r.localScale.x, blink ? .1f : e.r.localScale.x, 1);
                if (storyPanel) e.r.gameObject.SetActive(false); else if (!e.r.gameObject.activeSelf) e.r.gameObject.SetActive(true);
            }
        }

        void ClearDread() { foreach (var g in dreadThings) if (g) Destroy(g); dreadThings.Clear(); if (slip) slip.rectTransform.anchoredPosition = new Vector2(16, -60); }

        // ---------------------------------------------------------------- сны
        IEnumerator NightDream()
        {
            var d = PickLine(Content.Dreams); OpenStory(screenPanel, 210, 700, 1500, 350); yield return Fade(0); Sfx.Play("knock", .9f);
            Ui.Img(backdrop.transform, null, 0, 0, 1920, 1080, new Color(0, 0, .04f, .5f));
            yield return Line("", d.text[0]);
            var hole = Ui.Img(backdrop.transform, null, 688, 120, 544, 580, Ui.Hex(0x15191f)); hole.gameObject.AddComponent<RectMask2D>(); bool tall = d.sprite == "tall";
            var g = Ui.Img(hole.transform, d.sprite, tall ? 32 : 188, tall ? 30 : 0, tall ? 480 : 168, tall ? 560 : 582); storyPanel.SetAsLastSibling(); Sfx.Play("breath");
            yield return Line(d.voice, d.text[1]);
            yield return Pick(d.replies.Select(x => x.text).ToArray()); var a = d.replies[picked];
            Sfx.Play(a.nerves < 0 ? "dread" : "good"); Nerves(a.nerves);
            for (float t = 1; t > 0; t -= Time.deltaTime * 1.5f) { g.color = new Color(1, 1, 1, t); yield return null; }
            yield return Line("", a.result);
        }
    }
}
