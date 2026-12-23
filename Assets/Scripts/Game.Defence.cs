using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>
    /// Последний день, понедельник 28 декабря: защита курсовых. Приходят те, кто понял, что год повторяется.
    /// Декан возражает дважды: сначала про бумаги, потом про год. Ошиблись с ответом — он крепче держит печать, и её приходится перетягивать.
    /// Тексты лежат в Content.Defence.cs, что бывает потом — в Finale (Game.Story.cs).
    /// </summary>
    public partial class Game
    {
        const int PassNeeded = 3, VeraThesis = 11;
        RawImage rival; Texture2D rivalIdle, rivalBlink, rivalTalk; float rivalTalkUntil, rivalBlinkAt;
        bool tugging, tugWon; float grip;     // перетягивание печати; grip — насколько крепко держит декан

        /// <summary>Кто придёт: Дежавин, ещё до троих из тех, кого вы оценили вопреки листку, и Вера. Меньше троих не бывает.</summary>
        List<int> Defenders()
        {
            var all = Enumerable.Range(1, Content.ArchivedStudents.Length - 1).ToList(); var l = new List<int> { 0 };
            var woken = all.Where(i => s.woken.Contains(Content.ArchivedStudents[i].last)).ToList(); int skip = Mathf.Max(0, woken.Count - 3);
            l.AddRange(woken.Skip(skip)); if (l.Count == 1) l.Add(5);   // Понедельникова вспоминает и без вас
            l.Add(VeraThesis); return l;
        }

        IEnumerator DefenceDay()
        {
            s.passed = 0; var gen = new Generator(seed != 0 ? seed + s.day : System.Environment.TickCount, decks); var who = Defenders();
            queue = who.Select(i => new QueueItem { kind = ItemKind.Student, student = gen.MakeDefender(i, i == VeraThesis ? ActorLook("vera") : null) }).ToList(); bookQuestions = queue[0].student.book;
            clock = DayStart; pauses = 0; noticedToday = missedToday = mistakesToday = dayIncome = dayFines = dayServed = inspectorLeft = detectorCharges = 0; queueLeft = queue.Count; policeIn = egorHelpIn = -1;
            SetupShift(); PlaceCoat(); StartNerves(); thoughtAt = float.MaxValue;
            shiftOn = true; Sfx.Loop("gloom", .5f); yield return Fade(0);
            yield return StoryScene("defence"); if (!over) yield return StoryScene("finale");
            shiftOn = false; yield return new WaitForSeconds(.8f); StopMidEvents(); CalmDown(); Sfx.Loop(null, 0); yield return Fade(1);
        }

        IEnumerator Defence()
        {
            ShowRival(true); for (float t = 0; t < 1; t += Time.deltaTime / .7f) { rival.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(1100, 752, Mathf.SmoothStep(0, 1, t)), -176); yield return null; }
            yield return Line(Dean, "Сидите, сидите. Защита курсовых. Я послушаю. И возражу.");
            yield return Line(Dean, "Этих тем в плане нет. Этих студентов после двадцать восьмого тоже нет. Так что это недолго.");
            if (s.press == 2) yield return Line("", "Объявление в газете сработало: в дверях стоят студенты со всех курсов. Декан поправляет галстук.");
            else if (s.woken.Count > 3) yield return Line("", "За дверью стоят и остальные, кому вы ставили не по листку. Они молчат, но декан их слышит.");
            if (s.tail >= 4) yield return Line("", "На задней парте сидит профессор Незабудкин и ест пирожок. Почему-то становится спокойнее.");
            var year = Enumerable.Range(0, Content.YearObjections.Length).OrderBy(x => Random.value).ToList(); year.Remove(0); year.Insert(0, 0);   // первым всегда «год не повторяется»
            var paper = Enumerable.Range(0, Content.PaperObjections.Length).OrderBy(x => Random.value).ToList(); int n = 0;
            foreach (var item in queue)
            {
                if (over) break;
                yield return Defend(item.student, Content.PaperObjections[paper[n % paper.Count]], Content.YearObjections[year[n % year.Count]]); n++;
            }
            ShowRival(false);
        }

        IEnumerator Defend(Student st, Content.Objection a, Content.Objection b)
        {
            cur = st; ShowStudent(st); Sfx.Play("steps"); yield return SlideStudent(-420, 0, .7f); LayDocuments(st); ShowHands(st); clock = Mathf.Min(DayEnd - 30, clock + 70);
            grip = 2 - (s.ready ? 1 : 0) - (s.press == 2 ? .7f : 0) - (s.tail >= 4 ? .5f : 0) - Mathf.Min(4, s.woken.Count) * .15f;
            yield return Line(st.FullName, st.lines[0]);
            // возражение про бумаги: ответ лежит на столе
            yield return Line(Dean, Fill(a.say, st)); yield return Pick(Content.PaperNames);
            if (picked.ToString() == a.proofs[0]) { grip -= .5f; Sfx.Play("good"); yield return Line("", Fill(a.show, st)); yield return Line(Dean, Fill(a.yes, st)); }
            else { grip += 1; Nerves(-4); Sfx.Play("bad"); yield return Line(Dean, PickLine(Content.DeanWrong)); if (over) yield break; }
            // возражение про год: ответ в блокноте
            yield return Line(Dean, b.say);
            var have = s.proofs.Concat(new[] { "archive" }).Where(Content.ProofNames.ContainsKey).ToList(); var good = have.Where(x => b.proofs.Contains(x)).ToList();
            var ids = good.Take(2).Concat(have.Where(x => !good.Contains(x)).OrderBy(x => Random.value)).Take(4).OrderBy(x => Random.value).ToList();
            yield return Pick(ids.Select(x => Content.ProofNames[x]).Concat(new[] { "Ответить своими словами (нервы −6)" }).ToArray());
            if (picked == ids.Count) { Nerves(-6); if (over) yield break; yield return Line("Вы", "Человек учился, пришёл и защитился. Для зачёта этого хватает."); yield return Line(Dean, "Для зачёта хватает. Для плана нет."); }
            else if (b.proofs.Contains(ids[picked])) { grip -= .5f; Sfx.Play("good"); StartCoroutine(Glitch(.4f)); yield return Line("", Content.ProofShow[ids[picked]]); yield return Line(Dean, b.yes); }
            else { grip += 1; Nerves(-4); Sfx.Play("bad"); yield return Line("", Content.ProofShow[ids[picked]]); yield return Line(Dean, PickLine(Content.DeanWrong)); if (over) yield break; }
            yield return Line("", "Вы берёте печать. Декан хватается за неё с другой стороны.");
            storyPanel.gameObject.SetActive(false); yield return Tug(); storyPanel.gameObject.SetActive(true); ClearOptions(); storyWho.text = storyText.text = "";
            queueLeft--; dayServed++; s.checkedTotal++;
            if (tugWon) { s.passed++; s.correctTotal++; Nerves(4); yield return StampAnimation(Verdict.Pass); StartCoroutine(Glitch(.5f)); yield return Line(st.FullName, st.lines[4]); }
            else { Nerves(-6); yield return StampAnimation(Verdict.Fail); Sfx.Play("dread"); if (over) yield break; yield return Line(st.FullName, st.lines[5]); yield return Line("", "Фамилия в ведомости бледнеет. Через минуту вы уже не уверены, что там кто-то стоял."); }
            Sfx.Play("steps", .7f); yield return SlideStudent(0, -620, .6f); ClearDocuments(); HideStudent(); cur = null;
            ShowSlip(s.passed >= PassNeeded ? "Зачётов: " + s.passed + ". Ведомость уже не сойдётся!" : "Зачётов: " + s.passed + " из " + PassNeeded + " нужных." + (queueLeft > 0 ? " Впереди ещё: " + queueLeft + "." : ""), tugWon ? Ui.Green : Ui.Red);
        }
        static string Fill(string t, Student st) { return Generator.Speak(t.Replace("{S}", st.last).Replace("{G}", st.cardGroup).Replace("{E}", st.cardExpiry), st.female); }

        /// <summary>Печать тянут двое. Каждый щелчок или пробел двигает её к вам, декан тянет всё время и иногда дёргает.</summary>
        IEnumerator Tug()
        {
            tugging = true; tugWon = false; fakeClick = false; float at = 50, pull = 8 + 4 * Mathf.Max(0, grip) + (s.mode - 1) * 2.5f, yank = 1.6f, jerk = 0, kick = 0, shout = .4f, limit = 25; int hits = 0;
            var p = Ui.Img(root, "ui_panel", 0, SceneH, SceneW, ConsoleH, Ui.Hex(0x3b413e), true).transform;
            Ui.Txt(p, "ПЕРЕТЯНИТЕ ПЕЧАТЬ!", 0, 18, SceneW, 50, 38, Ui.Lamp, TextAnchor.MiddleCenter, null, FontStyle.Bold);
            Ui.Txt(p, "Щёлкайте мышью или жмите пробел, часто-часто. Отпустите — победит декан", 0, 68, SceneW, 34, 24, Ui.Paper, TextAnchor.MiddleCenter);
            var said = Ui.Txt(p, "", 0, 106, SceneW, 36, 25, Ui.Dim, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Italic);
            Ui.Txt(p, "НЕЗАЧЁТ", 60, 156, 300, 40, 28, Ui.Red, TextAnchor.MiddleLeft, null, FontStyle.Bold); Ui.Txt(p, "ЗАЧЁТ", SceneW - 360, 156, 300, 40, 28, Ui.Green, TextAnchor.MiddleRight, null, FontStyle.Bold);
            Ui.Img(p, null, 60, 206, SceneW - 120, 34, Ui.Hex(0x1c201e)); Ui.Img(p, null, SceneW / 2 - 2, 200, 4, 46, Ui.Dim); var bar = Ui.Img(p, null, 60, 206, 10, 34, Ui.Lamp);
            var stamp = Ui.Centered(Ui.Img(p, "ui_button", SceneW / 2 - 90, 268, 180, 96, Ui.Green)); Ui.Txt(stamp.transform, "ЗАЧЁТ", 0, 0, 180, 90, 36, Color.white, TextAnchor.MiddleCenter, null, FontStyle.Bold);
            while (at > 0 && at < 100 && limit > 0 && !over)
            {
                if (paused) { yield return null; continue; }
                float dt = Time.deltaTime; limit -= dt; yank -= dt; jerk -= dt; shout -= dt; kick = Mathf.Max(0, kick - dt * 8);
                if (yank <= 0) { yank = Random.Range(2f, 3.2f); jerk = .4f; Sfx.Play("swing", .6f, .7f); }
                if (Clicked() || Input.GetKeyDown(KeyCode.Space)) { hits++; at += 4.2f; kick = 1; Sfx.Play("slap", .35f, Random.Range(1.1f, 1.5f)); }
                at -= pull * (jerk > 0 ? 2.2f : 1) * dt;
                if (shout <= 0) { shout = 2.4f; said.text = "Декан: «" + PickLine(Content.DeanPull) + "»"; rivalTalkUntil = Time.time + 1; }
                float x = Mathf.Clamp01(at / 100) * (SceneW - 120); bar.rectTransform.sizeDelta = new Vector2(x, 34); bar.color = at > 66 ? Ui.Green : at > 33 ? Ui.Lamp : Ui.Red;
                stamp.rectTransform.anchoredPosition = new Vector2(150 + x * .81f + (jerk > 0 ? Random.Range(-5f, 5f) : 0), stamp.rectTransform.anchoredPosition.y); stamp.rectTransform.localScale = Vector3.one * (1 + .12f * kick);
                rival.rectTransform.anchoredPosition = new Vector2(752 - (jerk > 0 ? 14 : 0) - (at < 50 ? 0 : (at - 50) * .5f), -176);
                yield return null;
            }
            tugWon = !over && (at >= 100 || at > 50 && limit <= 0); tugging = false; Destroy(p.gameObject); rival.rectTransform.anchoredPosition = new Vector2(752, -176);
        }

        void ShowRival(bool on)
        {
            if (!on) { if (rival) Destroy(rival.gameObject); rival = null; foreach (var t in new[] { rivalIdle, rivalBlink, rivalTalk }) if (t) Destroy(t); return; }
            var l = ActorLook("dean"); rivalIdle = Portrait.Bust(l, FaceMode.Idle, false); rivalBlink = Portrait.Bust(l, FaceMode.Blink, false); rivalTalk = Portrait.Bust(l, FaceMode.Talk, false);
            rival = Ui.Raw(actors, "Rival", rivalIdle, 752, 176, 330, 385); rival.transform.SetAsFirstSibling(); rivalBlinkAt = Time.time + 5;
        }
        void AnimateRival()
        {
            if (!rival) return;
            if (Time.time > rivalBlinkAt + .14f) rivalBlinkAt = Time.time + Random.Range(7f, 11f);
            rival.texture = Time.time < rivalTalkUntil && (int)(Time.time * 9) % 2 == 0 ? rivalTalk : Time.time > rivalBlinkAt ? rivalBlink : rivalIdle;
        }
    }
}
