using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    // Тихая тревога: никто не выскакивает и не кричит, просто в аудитории иногда что-то не так. Это надо заметить и щёлкнуть.
    public partial class Game
    {
        public enum Quirk { None, Clock, Name, Mug, Portrait, Snow, Board, Door }
        static readonly Quirk[] AllQuirks = { Quirk.Clock, Quirk.Name, Quirk.Mug, Quirk.Portrait, Quirk.Snow, Quirk.Board, Quirk.Door };
        const float QuirkTime = 48, QuirkHint = 20;
        Image gloom, vignette, mug, oddPortrait, oddDoor; Text oddBoard; RectTransform[] panes;
        Quirk quirk; float quirkFrom, nextBeat; int noticedToday, missedToday;

        bool IsDouble(Student st) { return st != null && st.flaws.Contains(Flaw.Double); }

        /// <summary>Места, на которые можно щёлкнуть. Стоят позади студента.</summary>
        void BuildQuirks()
        {
            oddBoard = Ui.Txt(scene, "", 296, 68, 432, 30, 25, Ui.Hex(0xc8dccc), TextAnchor.MiddleCenter, Ui.Hand); oddBoard.enabled = false;
            oddPortrait = Ui.Img(scene, "q_portrait", 232, 64, 36, 76); oddPortrait.enabled = false;
            oddDoor = Ui.Img(scene, "q_door", 152, 144, 68, 496); oddDoor.enabled = false;
            Hotspot(Quirk.Board, 280, 56, 464, 268); Hotspot(Quirk.Door, 32, 144, 188, 400); Hotspot(Quirk.Portrait, 226, 58, 48, 88);
            Hotspot(Quirk.Snow, 850, 46, 208, 316); Hotspot(Quirk.Clock, 750, 58, 92, 92);
        }
        void Hotspot(Quirk q, float x, float y, float w, float h) { Ui.Img(scene, null, x, y, w, h, Color.clear, true).gameObject.AddComponent<Button>().onClick.AddListener(() => LookAt(q)); }

        void LookAt(Quirk q)
        {
            if (!shiftOn || pauses > 0 || paused) return;
            if (q == Quirk.Snow && quirk != q && OpenWindow()) return;
            if (quirk != q || q == Quirk.None) { if (q != Quirk.Name) Say("Вы", Content.Calm[(int)q]); return; }
            SetQuirk(Quirk.None); s.noticed++; noticedToday++; Nerves(4); Sfx.Play("good", .5f); ShowSlip(Content.Noticed[(int)q] + " Нервы +4.", Ui.Green);
        }
        /// <summary>Меняет одну вещь в аудитории, прежнюю возвращает на место.</summary>
        void SetQuirk(Quirk q)
        {
            var was = quirk; quirk = q; quirkFrom = clock;
            mug.rectTransform.anchoredPosition = q == Quirk.Mug ? new Vector2(998, -290) : new Vector2(800, -500);
            oddPortrait.enabled = q == Quirk.Portrait; oddDoor.enabled = q == Quirk.Door; oddBoard.enabled = q == Quirk.Board; if (q == Quirk.Board) oddBoard.text = PickLine(Content.BoardWords);
            if (sheet && (q == Quirk.Name || was == Quirk.Name)) FillSheet(q == Quirk.Name);
        }
        IEnumerator QuirkVisit() { yield return new WaitForSeconds(Random.Range(4f, 9f)); yield return Strange(PickLine(AllQuirks)); }
        IEnumerator Strange(Quirk q)
        {
            while (quirk != Quirk.None) yield return null;
            SetQuirk(q); bool hint = false;
            for (float t = 0; t < QuirkTime && quirk == q;)
            {
                if (pauses == 0) t += Time.deltaTime;
                if (t > QuirkHint && !hint) { hint = true; React("shock"); ShowSlip(PickLine(Content.QuirkHints), Ui.Steel); }
                yield return null;
            }
            if (quirk != q) yield break;
            SetQuirk(Quirk.None); s.missed++; missedToday++; Nerves(-7); ShowSlip(Content.Missed[(int)q] + " Нервы −7.", Ui.Red);
        }

        void AnimateQuiet()
        {
            float now = Time.time, day = Mathf.Clamp01((clock - DayStart) / (DayEnd - DayStart));
            gloom.color = new Color(.02f, .03f, .06f, shiftOn ? Mathf.Min(.12f, .012f * s.day) + .15f * day * day : 0);   // к вечеру темнеет
            // на последних нервах темнеет по краям и слышно сердце
            float a = .45f;
            if (shiftOn && s.nerves <= 35)
            {
                float period = Mathf.Lerp(.8f, 1.3f, s.nerves / 35f); if (now > nextBeat) { nextBeat = now + period; Sfx.Play("heart", .5f); }
                a = Mathf.Lerp(.95f, .6f, s.nerves / 35f) - .12f * (nextBeat - now < period * .7f ? 1 : 0);
            }
            vignette.color = new Color(1, 1, 1, a);
        }

        // ---------------------------------------------------------------- тихие ночи
        IEnumerator NightQuiet()
        {
            var d = Content.Nights[System.Array.IndexOf(QuietNights, s.day)]; OpenStory(screenPanel, 210, 700, 1500, 350);
            Ui.Img(backdrop.transform, null, 0, 0, 1920, 1080, new Color(0, 0, .04f, .4f)); yield return Fade(0);
            foreach (var t in d.text) yield return Line("", t);
            yield return Pick(d.replies.Select(x => x.text).ToArray()); var a = d.replies[picked];
            Nerves(a.nerves); yield return Line("", a.result);
        }
    }
}
