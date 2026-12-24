using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>Главный объект игры: ход недели, смена, приём студента. Остальные части: Game.Hud, Game.Docs, Game.Events, Game.Screens.</summary>
    public partial class Game : MonoBehaviour
    {
        static string SaveKey = "zachetku.save";
        const int DayStart = 9 * 60, DayEnd = 17 * 60, Pay = 350;
        // Сложность: спокойно, как положено, строго
        static readonly int[] StrikeLimits = { 14, 10, 6 };
        static readonly float[] MinuteLengths = { 1.4f, .9f, .65f };   // сколько реальных секунд длится игровая минута
        int StrikeLimit { get { return StrikeLimits[s.mode]; } }
        float SecondsPerMinute { get { return MinuteLengths[s.mode]; } }
        Subject Today { get { return Content.Subjects[s.endless ? (s.wave - 1) % Content.Subjects.Length : Mathf.Min(s.day, Content.Days) - 1]; } }
        static readonly Decks decks = new Decks(); List<Question> bookQuestions = new List<Question>();

        [Tooltip("0 — каждый раз новая неделя")] public int seed;

        SaveState s = new SaveState();
        Student cur;
        List<QueueItem> queue;
        int queueLeft, mistakesToday, dayIncome, dayFines, dayServed, inspectorLeft, detectorCharges;
        float clock; int pauses; bool shiftOn, over, paused;
        Verdict verdict; bool canAct;
        readonly List<Object> temp = new List<Object>();

        void Awake()
        {
            Application.targetFrameRate = Web.On ? -1 : 60; Time.timeScale = 1; Cursor.visible = true;   // сюда же приходит выход в меню
            BuildRoot();
            Sfx.Init(gameObject); LoadSettings();
            BuildHud();
        }
        IEnumerator Start()
        {
            while (true)
            {
                if (!again) yield return TitleScreen();
                again = false;
                yield return Week();
            }
        }

        IEnumerator Week()
        {
            over = false; inWeek = true;
            while (s.endless)
            {
                PlanWeek(); yield return Shift();
                if (!over) yield return SummaryScreen();
                if (over) { yield return EndingScreen(); yield break; }
                s.wave++;
            }
            while (s.day <= Content.Days)
            {
                if (s.day == 1 && !s.hired) yield return OrderScreen();
                PlanWeek(); Save();
                morning = true; yield return BriefingScreen(); morning = false;
                yield return Shift();
                if (over || s.ending != "") { yield return EndingScreen(); yield break; }
                yield return SummaryScreen();
                if (over) { yield return EndingScreen(); yield break; }
                yield return NightScene();
                if (over) { yield return EndingScreen(); yield break; }
                s.day++;
            }
            // последний день: очереди нет, только защита курсовых
            Save(); morning = true; yield return BriefingScreen(); morning = false;
            yield return DefenceDay(); yield return EndingScreen();
        }
        /// <summary>Понедельник 28 декабря, когда зачёты уже кончились.</summary>
        bool Final { get { return !s.endless && s.day > Content.Days; } }

        /// <summary>Сюжет переписан: старое сохранение продолжается с того же дня, деньги и покупки целы, а прежние зацепки забыты.</summary>
        const int PlotVersion = 2;
        static void Upgrade(SaveState o)
        {
            if (o.plot >= PlotVersion) return;
            o.plot = PlotVersion; o.fox = o.vera = o.dean = o.evidence = o.coat = o.tail = o.pair = o.krug = o.spare = o.press = 0; o.secret = o.suit = o.ears = o.bleach = false; o.hired = o.hired || o.day > 1; o.ending = "";
            o.proofs.Clear(); o.woken.Clear(); o.notes.Clear();
        }

        void Save() { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(s)); PlayerPrefs.Save(); }
        static bool HasSave { get { return PlayerPrefs.HasKey(SaveKey); } }

        // ---------------------------------------------------------------- смена
        IEnumerator Shift()
        {
            var gen = new Generator(seed != 0 ? seed + s.day : System.Environment.TickCount, decks);
            queue = gen.BuildDay(s.day, s.endless ? s.wave : 0); bookQuestions = queue.First(q => q.student != null).student.book;
            if (s.flirtDay == Cycle) queue.Insert(queue.FindIndex(q => q.kind == ItemKind.Student) + 1 + Random.Range(1, 3), new QueueItem { kind = ItemKind.Student, student = gen.MakeFlirt(s.day) });
            if (SmellDay) queue.Insert(queue.FindIndex(q => q.kind == ItemKind.Student) + 1 + Random.Range(1, 4), new QueueItem { kind = ItemKind.Student, student = gen.MakeSmelly(s.day) });
            lastHello = null; echoed = false; HandOutMasks(); clock = DayStart; noticedToday = missedToday = mistakesToday = dayIncome = dayFines = dayServed = inspectorLeft = 0; pauses = 0;
            detectorCharges = s.upBattery ? 5 : 3;
            queueLeft = queue.Count(q => q.kind == ItemKind.Student);
            SetupShift(); PlaceCoat(); StartWeekEvents(); StartNerves();
            shiftOn = true; Sfx.Loop(s.day >= 4 ? "gloom" : "ambient", .5f);
            yield return Fade(0);
            yield return MorningVisits();
            var played = new HashSet<QueueItem>();
            foreach (var item in queue)
            {
                if (clock >= DayEnd || over) break;
                switch (item.kind)
                {
                    case ItemKind.Story: played.Add(item); if (StoryReady(item.story)) yield return StoryScene(item.story); break;
                    case ItemKind.Student: yield return Serve(item); break;
                    case ItemKind.Furry: yield return FurryVisit(); break;
                    case ItemKind.Coffee: yield return CoffeeVisit(); break;
                    case ItemKind.Fire: yield return FireAlarm(); break;
                    case ItemKind.Inspector: InspectorArrives(); yield return new WaitForSeconds(.6f); break;
                }
                yield return new WaitForSeconds(.35f);
                yield return Between(item.kind == ItemKind.Student); yield return Guests(item);
            }
            if (AssistDay && !over && assistTotal > 0) yield return StoryScene("assist2");
            // Сюжет не пропадает, даже если день кончился раньше
            foreach (var item in queue) if (item.story != null && !played.Contains(item) && !over && StoryReady(item.story)) yield return StoryScene(item.story);
            shiftOn = false;
            if (!over && s.ending == "") Say("ЗВОНОК", queueLeft > 0 ? "17:00. Остальные придут на пересдачу: " + queueLeft + "." : "Очередь кончилась. Можно идти домой.");
            yield return new WaitForSeconds(over || s.ending != "" ? .8f : 1.8f);
            StopMidEvents(); CalmDown();
            Sfx.Loop(null, 0);
            yield return Fade(1);
            inspector.gameObject.SetActive(false);
        }

        IEnumerator Serve(QueueItem item)
        {
            cur = item.student; verdict = Verdict.None; canAct = false;
            ShowStudent(cur);
            Sfx.Play("steps");
            yield return SlideStudent(-420, 0, .7f);
            LayDocuments(cur);
            ShowHands(cur);
            StudentSays(cur.lines != null ? (cur.gosha && s.goshaPassed && s.day > 1 ? "Тот зачёт в деканате аннулировали. " : "") + cur.lines[0] : Greeting(cur, PickLine(MaskDay && !cur.Foreign && Random.value < .5f ? Content.HelloMask : IsDouble(cur) ? Content.HelloDouble : cur.Foreign ? Content.HelloForeign : Content.Hello)));
            if (NeedTutorial) yield return Tutorial();
            if (cur.vip) ShowSlip("Это тот самый протеже декана: " + cur.ShortName, Ui.Lamp);
            if (cur.archive != null) ShowSlip("Зина приложила листок из архива. В нём прошлые годы. Решать всё равно вам, по сегодняшнему.", Ui.Lamp);
            if (cur.smelly) ShowSlip("Буквы поплыли! Дело в сумке. Щёлкните по окну, чтобы проветрить.", Ui.Lamp);
            if (flyersWait > 0) { int n = flyersWait; flyersWait = 0; yield return FlyerRain(n); if (over) yield break; }
            AssistMarks(cur); canAct = true; RefreshActions();
            if (item.mid != MidEvent.None) StartMid(item.mid);
            while (verdict == Verdict.None && !over) yield return null;
            canAct = false; RefreshActions();
            if (over) yield break;
            yield return StampAnimation(verdict);
            Judge(cur, verdict); Strain(2.5f + .12f * s.day + (verdict == Verdict.Security ? 1.5f : 0));   // каждый приём чего-то стоит
            queueLeft--; dayServed++;
            ClearDocuments();
            yield return new WaitForSeconds(.9f);
            Sfx.Play("steps", .7f);
            yield return SlideStudent(0, verdict == Verdict.Pass ? 620 : -620, .6f);
            HideStudent();
            if (inspectorLeft > 0 && --inspectorLeft == 0) { inspector.gameObject.SetActive(false); ShowSlip("Комиссия ушла пить чай с ректором.", Ui.Steel); }
            cur = null; RefreshActions();
        }

        /// <summary>Решение по студенту: деньги, нервы, выговоры.</summary>
        void Judge(Student st, Verdict v)
        {
            s.checkedTotal++;
            bool isDouble = st.flaws.Contains(Flaw.Double);
            string[] bye = v == Verdict.Pass ? (st.Foreign ? Content.ByePassForeign : Content.ByePass) : v == Verdict.Fail ? (st.Foreign ? Content.ByeFailForeign : Content.ByeFail)
                : isDouble ? Content.ByeDouble : st.Foreign ? Content.ByeSecurityForeign : st.flaws.Contains(Flaw.Impostor) ? Content.ByeSecurity : st.NeedsSecurity ? Content.ByeSecurityPapers : Content.ByeSecurityWrong;
            StudentSays(st.lines != null ? st.lines[v == Verdict.Pass ? 4 : 5] : PickLine(bye));
            if (st.gosha && v == Verdict.Pass) { s.goshaPassed = true; if (st.Expected == Verdict.Pass) { s.goshaDone = true; s.correctTotal++; int paid = EarnPay(1); Nerves(15); Sfx.Play("good"); ShowSlip("Гоша сдал. Спустя четыре года. Вахтёр вытирает глаза шарфом. Нервы +15, +" + paid + " ₽.", Ui.Green); return; } }
            int k = inspectorLeft > 0 ? 2 : 1;

            if (st.bought)
            {
                ShowSlip("Конверт в ящике стола, в ведомости «зачёт». Вы оба сделаете вид, что так и было.", Ui.Lamp); return;
            }
            if (st.vip && v == Verdict.Pass)
            {
                s.corruption++; s.dean++; Earn(900); Sfx.Play("coin");
                ShowSlip("От декана передали конверт и печенье: +900 ₽. В ведомости стало на одну ложь больше.", Ui.Lamp); return;
            }
            if (st.archive != null && JudgeArchived(st, v, k)) return;
            if (v == st.Expected)
            {
                s.correctTotal++; int got = EarnPay(k); Sfx.Play("good"); React("glad", 1.2f);
                if (st.vip) { s.principle++; s.dean--; Nerves(-8); ShowSlip("Верно, протеже ничего не знал. +" + got + " ₽. Декан вздохнул, но спорить не стал.", Ui.Green); }
                else ShowSlip("Верно. +" + got + " ₽" + HalfNote + (st.flaws.Count > 0 ? "\nПричина: " + Reasons(st) : ""), Ui.Green);
                return;
            }
            if (st.NeedsSecurity && v == Verdict.Fail)
            {
                ShowSlip("Не допущен, но ушёл сам. Надо было звать охрану: " + Reasons(st) + ". Оплаты нет.", Ui.Lamp); return;
            }
            if (isDouble && v == Verdict.Pass) { s.doublesPassed++; Sfx.Play("dread"); }
            else Sfx.Play("bad");
            mistakesToday++;
            string why = st.flaws.Count == 0 ? (st.certificate != null ? "нарушений не было, справка настоящая" : "нарушений не было") : Reasons(st);
            why += ".\nНадо было: " + (st.Expected == Verdict.Pass ? "ЗАЧЁТ" : st.Expected == Verdict.Fail ? "НЕЗАЧЁТ" : "ОХРАНА");
            Nerves(-8);
            if (mistakesToday == 1 && k == 1) ShowSlip("ОШИБКА: " + why + ".\nПервая за день, без штрафа.", Ui.Red);
            else
            {
                int fine = 200 * k; s.strikes += k; s.money -= fine; dayFines += fine;
                ShowSlip("ОШИБКА: " + why + ".\nШтраф " + fine + " ₽ и выговор" + (k > 1 ? ", двойной из-за комиссии." : "."), Ui.Red);
                if (s.strikes >= StrikeLimit) over = true;
            }
            RefreshStatus();
        }
        static string Reasons(Student st) { return st.flawText ?? string.Join("; ", st.flaws.Select(Content.Describe).ToArray()); }

        void Earn(int sum) { s.money += sum; dayIncome += sum; RefreshStatus(); }
        void Nerves(int d)
        {
            s.nerves = Mathf.Clamp(s.nerves + d, 0, 100); if (d >= 3) React("glad"); else if (d <= -3) React("hurt", 2.2f);
            if (s.nerves <= 0) over = true;
            RefreshStatus();
        }
        void Spend(float minutes) { clock = Mathf.Min(clock + minutes, DayEnd); }
        static readonly Decks lines = new Decks(); static readonly System.Random lineRandom = new System.Random();
        /// <summary>Реплика из колоды: не повторится, пока не прозвучат остальные.</summary>
        static T PickLine<T>(T[] a) { return lines.Draw(lineRandom, a); }

        // ---------------------------------------------------------------- действия игрока
        /// <summary>Вопрос из методички по его номеру в списке, считая с нуля.</summary>
        void AskQuestion(int i)
        {
            if (!canAct || i >= cur.book.Count) return;
            var a = cur.Ask(cur.book[i]); if (a == null) return; Spend(4); if (!a.correct) Strain(1);
            StudentSays(a.answer, a.question.text, true);
            RefreshBook(BookPage.Answers); RefreshActions();
        }
        void AskPhoto()
        {
            if (!canAct) return; Spend(3);
            bool restyled = cur.look.hair != cur.photo.hair || cur.look.hairColor != cur.photo.hairColor || cur.look.glasses != cur.photo.glasses || cur.look.beard != cur.photo.beard;
            StudentSays(cur.lines != null ? cur.lines[1] : PickLine(cur.flaws.Contains(Flaw.Double) ? Content.PhotoDouble : cur.flaws.Contains(Flaw.Impostor) ? Content.PhotoImpostor : restyled ? Content.PhotoRestyled : Content.PhotoSame), PickLine(Content.AskPhotoLines));
        }
        void AskGroup()
        {
            if (!canAct) return; Spend(3);
            bool mismatch = cur.cardGroup != cur.listGroup;
            if (mismatch && cur.certificate != null)
            {
                StudentSays(PickLine(Content.GroupCert), "Почему группа не та?");
                LayCertificate(cur);
            }
            else StudentSays(cur.lines != null ? cur.lines[2] : PickLine(mismatch ? Content.GroupBad : Content.GroupOk).Replace("{G}", cur.cardGroup), PickLine(Content.AskGroupLines));
        }
        void AskWork()
        {
            if (!canAct) return; Spend(3);
            var pool = cur.flaws.Contains(Flaw.ForeignWork) ? Content.WorkForeign : cur.flaws.Contains(Flaw.AiWork) ? (cur.Foreign ? Content.WorkAiForeign : Content.WorkAi) : cur.flaws.Contains(Flaw.Variant) ? Content.WorkVariant : cur.Foreign ? Content.WorkOkForeign : Content.WorkOk;
            StudentSays(cur.lines != null ? cur.lines[3] : PickLine(pool), PickLine(Content.AskWorkLines));
        }
        void Stamp(Verdict v)
        {
            if (!canAct) return;
            if (v == Verdict.Fail && cur.flirt) { StartCoroutine(FlirtOffer()); return; }
            if (v == Verdict.Fail && cur.bribe) { cur.bribe = false; StartCoroutine(BribeOffer()); return; }
            verdict = v;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            if (Layout.Measure(((RectTransform)canvas.transform).rect.size)) Arrange();
            AnimateHud();
            if (!shiftOn || paused) return;
            if (pauses == 0) { clock = Mathf.Min(DayEnd, clock + Time.deltaTime / SecondsPerMinute); Strain(Time.deltaTime / SecondsPerMinute / 45); }
            RefreshClock();
            if (canAct && pauses == 0)
            {
                if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Q)) ToggleLens();
                for (int i = 0; i < Generator.BookSize; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) AskQuestion(i);
                if (Input.GetKeyDown(KeyCode.Tab)) RefreshBook((BookPage)(((int)page + 1) % 4));
            }
        }

        // ---------------------------------------------------------------- пауза и выход в меню
        bool inWeek, morning, leaving;   // идёт неделя; утренний вестник, день уже сохранён; уже уходим
        void TogglePause()
        {
            if (!inWeek || leaving) return;
            SetPaused(!paused, pausePanel);
        }
        void AskLeave()
        {
            if (!inWeek || leaving) return;
            leaveText.text = s.endless ? "Бесконечная суббота не сохраняется, в следующий раз начнёте с первой.\nВерных решений сейчас: " + s.correctTotal + ". Если это рекорд, он запишется."
                : morning ? "День " + s.day + " сохранён. Продолжите с этого же утра." : "Сохранено утро дня " + s.day + ". Всё, что было сегодня после него, придётся пройти заново.";
            SetPaused(true, leavePanel);
        }
        void SetPaused(bool on, RectTransform panel)
        {
            paused = on; Time.timeScale = on ? 0 : 1; Cursor.visible = on || !ragHeld;
            pausePanel.gameObject.SetActive(on && panel == pausePanel); leavePanel.gameObject.SetActive(on && panel == leavePanel); panel.SetAsLastSibling();
        }
        /// <summary>Сцена загружается заново: так от прерванной смены ничего не остаётся.</summary>
        IEnumerator LeaveToMenu()
        {
            if (leaving) yield break;
            leaving = true;
            if (s.endless && s.correctTotal > PlayerPrefs.GetInt(RecordKey, 0)) PlayerPrefs.SetInt(RecordKey, s.correctTotal);
            PlayerPrefs.Save(); Sfx.Loop(null, 0);
            yield return Fade(1);
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }
}
