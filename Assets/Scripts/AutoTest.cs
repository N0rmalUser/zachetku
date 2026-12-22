#if GAME_AUTOTEST
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    // Автопроверка: бот проходит неделю и снимает экран. В обычную сборку не попадает.
    public partial class Game
    {
        string shots; string mode = "good"; int shot; bool wantShot;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-autotest");
            if (i < 0) return;
            var g = FindAnyObjectByType<Game>(); g.shots = a[i + 1]; g.mode = a[i + 2]; g.path = System.Environment.GetEnvironmentVariable("ZPATH") ?? ""; SaveKey = "autotest." + g.mode + g.path + System.Environment.GetEnvironmentVariable("ZDAY"); Directory.CreateDirectory(g.shots);
            PlayerPrefs.DeleteKey(SaveKey); Application.runInBackground = true;
            if (g.path.StartsWith("size")) { PlayerPrefs.SetInt(TutorialKey, 1); g.StartCoroutine(g.SizeBot()); return; }
            if (g.path.StartsWith("new")) { PlayerPrefs.SetInt(TutorialKey, 1); g.StartCoroutine(g.NewBot()); return; }
            if (g.path != "menu") { g.StartCoroutine(g.Bot()); return; }
            // выход в меню перезагружает сцену: каждая загрузка продолжает проверку со следующего шага
            string dir = g.shots; PlayerPrefs.DeleteKey(RecordKey); PlayerPrefs.SetInt(TutorialKey, 1); g.StartCoroutine(g.MenuBot(0)); int stage = 0;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (sc, m) => { var n = FindAnyObjectByType<Game>(); n.shots = dir; n.path = "menu"; n.shot = ++stage * 10; n.StartCoroutine(n.MenuBot(stage)); };
        }
        static float leftAt; static Application.LogCallback menuLog;
        void Must(bool ok, string what) { Log((ok ? "да   " : "НЕТ  ") + what); if (!ok) File.AppendAllText(Path.Combine(shots, "errors.txt"), "НЕ ТАК: " + what + "\n"); }
        Button Find(Transform p, string label) { foreach (var b in p.GetComponentsInChildren<Button>()) if (Ui.Label(b) && Ui.Label(b).text.StartsWith(label)) return b; Must(false, "есть кнопка " + label); return null; }
        IEnumerator Until(System.Func<bool> f, string what) { float t = Time.realtimeSinceStartup; while (!f() && Time.realtimeSinceStartup - t < 20) yield return null; Must(f(), what); }
        bool Screen_(string head) { return screenPanel && !fader.gameObject.activeSelf && screenPanel.GetComponentInChildren<Text>().text.StartsWith(head); }
        IEnumerator Leave_(string what) { Must(leavePanel.gameObject.activeInHierarchy && Time.timeScale == 0, what + ": вопрос открыт, время стоит"); yield return Shot("leave"); leftAt = Time.realtimeSinceStartup; Click(Find(leavePanel, "Выйти в меню"), "выйти"); }
        IEnumerator MenuBot(int stage)
        {
            if (menuLog != null) Application.logMessageReceived -= menuLog;
            string file = Path.Combine(shots, "errors.txt"); menuLog = (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(file, m + "\n" + st + "\n"); }; Application.logMessageReceived += menuLog;
            yield return Until(() => Screen_("ЗАЧЁТКУ,"), "шаг " + stage + ": титул");
            if (stage > 0) Log("     выход занял " + (Time.realtimeSinceStartup - leftAt).ToString("0.0") + " с");
            Must(Time.timeScale == 1 && Cursor.visible && !paused && !pausePanel.gameObject.activeSelf && !leavePanel.gameObject.activeSelf, "меню чистое"); AskLeave(); TogglePause(); Must(!paused, "в самом меню паузы нет");
            if (stage == 0)
            {
                s = new SaveState { day = 3, money = 777, egorDay = -1, assistDay = -1 }; for (int i = 0; i < 9; i++) s.notes.Add("Запись " + (i + 1) + ": Вера ищет, что стало с Лёшей, и просит никому не говорить."); next = true;
                yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); yield return Shot("news"); Click(Find(screenPanel, "Впустить"), "впустить");
                yield return Until(() => canAct && pauses == 0, "студент у стола"); yield return Shot("hud"); Click(menuButton, "в меню"); yield return null;
                Must(paused && leavePanel.gameObject.activeSelf, "вопрос открылся"); Click(Find(leavePanel, "Остаться"), "остаться"); yield return null; Must(!paused && Time.timeScale == 1 && canAct, "остались, игра идёт");
                s.money = 5; StopMidEvents(); StartCoroutine(FurryVisit()); yield return new WaitForSeconds(1); RagClick(); yield return new WaitForSeconds(.3f); Must(ragHeld, "тряпка в руке");
                TogglePause(); yield return null; yield return Shot("pause"); Click(Find(pausePanel, "В меню"), "в меню из паузы"); yield return null; yield return Leave_("посреди драки");
            }
            else if (stage == 1)
            {
                yield return Shot("title"); var c = Find(screenPanel, "Продолжить: день 3"); if (c) Click(c, "продолжить"); yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); Must(s.money == 777 && s.day == 3, "утро дня 3 цело, денег " + s.money);
                Click(Find(screenPanel, "В меню"), "в меню"); yield return null; yield return Leave_("из вестника");
            }
            else if (stage == 2)
            {
                s = new SaveState { endless = true, day = Content.Days }; next = true; yield return Until(() => canAct && pauses == 0, "бесконечная суббота идёт"); s.correctTotal = 5;
                Click(menuButton, "в меню"); yield return null; yield return Leave_("из бесконечной");
            }
            else
            {
                Must(PlayerPrefs.GetInt(RecordKey, 0) == 5, "рекорд записан"); Must(HasSave, "сохранение недели не тронуто");
                s = new SaveState { day = 6, egorDay = -1, assistDay = -1 }; next = true; yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); Click(Find(screenPanel, "Впустить"), "впустить"); yield return Until(() => canAct && pauses == 0, "студент у стола");
                foreach (BookPage bp in new[] { BookPage.Rules, BookPage.Answers, BookPage.Ai, BookPage.Inspect })
                {
                    RefreshBook(bp); yield return null; Log("     " + bp + ": шрифт " + bookView.text.fontSize + ", не влезло " + bookView.Max); yield return Shot(bp + "_top");
                    if (bookView.Max <= 0) continue;
                    var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = book.TransformPoint(book.rect.center) }; var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); UnityEngine.EventSystems.EventSystem.current.RaycastAll(ev, hits);
                    ev.scrollDelta = new Vector2(0, -1); for (int i = 0; i < 12; i++) UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, ev, UnityEngine.EventSystems.ExecuteEvents.scrollHandler);
                    yield return null; Must(Mathf.Abs(bookView.Position - bookView.Max) < 1, bp + ": колесо докрутило до конца"); yield return Shot(bp + "_end");
                    bookView.bar.value = 0; Must(bookView.Position == 0, bp + ": полоса вернула в начало"); bookView.bar.value = 1; RefreshBook(bp); Must(bookView.Position > 0, bp + ": место не сбилось");
                }
                Log("ГОТОВО"); PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.DeleteKey(RecordKey); PlayerPrefs.DeleteKey(TutorialKey); PlayerPrefs.Save(); Application.Quit();
            }
        }
        // ---------------------------------------------------------------- форма экрана: всё на месте, всё нажимается, углы не пустые
        IEnumerator Look_(string name, Transform buttonsOf, bool corners = true)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            string empty = ""; float barX = (Screen.width - Layout.W * canvas.scaleFactor) / 2, barY = (Screen.height - Layout.H * canvas.scaleFactor) / 2;
            if (corners) for (int i = 0; i < 9; i++) { if (i == 4) continue; float u = i % 3 * .5f, v = i / 3 * .5f; int x = (int)Mathf.Lerp(barX + 5, Screen.width - barX - 6, u), y = (int)Mathf.Lerp(barY + 5, Screen.height - barY - 6, v); float light = 0; for (int k = -2; k < 3; k++) light = Mathf.Max(light, t.GetPixel(x + k, y + k).maxColorComponent); if (light <= 0) empty += " " + u + ":" + v; }
            if (corners) Must(empty == "", name + ": края закрашены" + empty); Destroy(t);
            int bad = 0, n = 0; string which = "";
            if (buttonsOf) foreach (var b in buttonsOf.GetComponentsInChildren<Button>())
            {
                if (!b.interactable || !Ui.Label(b)) continue; n++; var q = (RectTransform)b.transform; var c = new Vector3[4]; q.GetWorldCorners(c); bool inside = c[0].x > -1 && c[0].y > -1 && c[2].x < Screen.width + 1 && c[2].y < Screen.height + 1;
                var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = q.TransformPoint(q.rect.center) }; var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); UnityEngine.EventSystems.EventSystem.current.RaycastAll(ev, hits);
                if (!inside || hits.Count == 0 || UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(hits[0].gameObject) != b.gameObject) { bad++; which += " «" + Ui.Label(b).text.Split('\n')[0] + "»"; }
            }
            if (buttonsOf) Must(bad == 0 && n > 0, name + ": кнопок " + n + ", не нажать " + bad + which);
            yield return Shot(name);
        }
        void Quiet() { foreach (var c in mids) StopCoroutine(c); mids.Clear(); ClearDread(); }
        IEnumerator SizeBot()
        {
            string file = Path.Combine(shots, "errors.txt"); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(file, m + "\n" + st + "\n"); };
            yield return Until(() => Screen_("ЗАЧЁТКУ,"), "титул"); Log("экран " + Screen.width + "x" + Screen.height + ", макет " + Layout.W + "x" + Layout.H + ", сверху " + Layout.Top + ", снизу " + Layout.Bottom); yield return Look_("title", screenPanel);
            ShowModes(screenPanel, false); yield return Look_("modes", screenPanel.GetChild(screenPanel.childCount - 1)); ShowGallery(screenPanel); yield return Look_("gallery", screenPanel.GetChild(screenPanel.childCount - 1));
            s = new SaveState { day = 4, money = 3000, nerves = 70, egorDay = 3, egorState = 1, egorFound = 9, egorDebt = 900, assistDay = 4 }; s.notes.Add("ПН. Вера ищет Лёшу."); next = true;
            yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); yield return Look_("news", screenPanel); Click(Find(screenPanel, "Впустить"), "впустить");
            Time.timeScale = 4; yield return Until(() => storyPanel && storyOptions.childCount > 0, "сцена"); Time.timeScale = 1; yield return Look_("story", storyPanel); Time.timeScale = 6; yield return Talk_(null, null, () => canAct && pauses == 0); Quiet(); yield return new WaitForSeconds(1.5f);
            LayFolder(); AskQuestion(0); detectorCharges = 3; yield return new WaitForSeconds(1); yield return Look_("desk", console); Must(folder && Around(0, folder).xMin < 1920, "папка на столе"); foreach (var tb in tabs) Must(Around(0, tb).Overlaps(Around(0, book)), "вкладка на методичке");
            Must(Around(0, work).yMax <= 1081 + Layout.Bottom && Around(0, book).xMax <= Layout.W && Around(0, detectorText).yMax <= Around(0, work).yMax, "бумаги не вылезают: " + Around(0, work) + " " + Around(0, book));
            var pv = page; StartCoroutine(Tutorial()); for (int i = 0; i < 7; i++) { yield return Until(() => tutorialPanel, "обучение " + i); yield return null; if (i == 1 || i == 3 || i == 6) yield return Look_("teach" + i, tutorialPanel.transform); var go = Find(tutorialPanel.transform, i == 6 ? "Начать" : "Дальше"); if (go) Click(go, "дальше"); yield return null; yield return null; }
            StartCoroutine(Ask("Вопрос", "Окно посередине экрана.", "Да", "Нет")); yield return Until(() => choicePanel, "окно"); yield return Look_("ask", choicePanel.transform); choice = 0; yield return new WaitForSeconds(.2f);
            TogglePause(); yield return Look_("pause", pausePanel); TogglePause(); yield return null;
            StartMid(MidEvent.Blackout); Time.timeScale = 6; yield return Until(() => blackout, "темнота"); Time.timeScale = 1;
            foreach (var at in new[] { new Vector2(0, -Layout.Top), new Vector2(Layout.W, 1080 + Layout.Bottom) }) { fakePointer = at; yield return null; yield return null; var d = Around(0, dark); Must(d.xMin <= 0 && d.xMax >= Layout.W && d.yMin <= -Layout.Top && d.yMax >= 1080 + Layout.Bottom, "темнота закрывает всё: " + d); } fakePointer = new Vector2(700, 300); yield return Shot("dark"); fuseHits = 3; yield return new WaitForSeconds(.3f); fakePointer = null;
            // окно меняют посреди смены
            string text = workBody.text; int w0 = Screen.width, h0 = Screen.height, ver = Layout.Version; Screen.SetResolution(1280, 720, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(1); yield return Look_("live169", console, false); Must(Layout.W == 1920 && Layout.H == 1080 && root.anchoredPosition == Vector2.zero, "на ходу стало 16:9"); Must(Around(0, work).yMax <= 1081 && workBody.text == text, "реферат ужался");
            Screen.SetResolution(w0, h0, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(1); yield return Look_("live_back", console); Must(folder && Around(0, work).yMax <= 1081 + Layout.Bottom, "вернулось, папка на месте");
            // ночь, итоги, концовка
            ClearDocuments(); cur = null; HideStudent(); s.day = 5; bool done = false; System.Func<IEnumerator> night = () => Night_(() => done = true); StartCoroutine(night()); Time.timeScale = 6; yield return Until(() => screenPanel && storyPanel && storyOptions.GetComponentsInChildren<Button>().Length == 3 || Next_(), "ночь"); Time.timeScale = 1; yield return Look_("night", storyOptions); Time.timeScale = 6; yield return Talk_(null, null, () => done); Time.timeScale = 1;
            StartCoroutine(SummaryScreen()); yield return new WaitForSeconds(1); yield return Look_("summary", screenPanel); next = true; yield return new WaitForSeconds(1.2f);
            s.ending = "all"; StartCoroutine(EndingScreen()); yield return new WaitForSeconds(1.2f); yield return Look_("ending", screenPanel);
            Log("ГОТОВО"); PlayerPrefs.DeleteKey(GalleryKey); PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.DeleteKey(TutorialKey); PlayerPrefs.Save(); Application.Quit();
        }
        /// <summary>Листает реплики, пока не появится выбор.</summary>
        bool Next_() { if (storyPanel && !fader.gameObject.activeSelf) { var b = storyOptions.GetComponentsInChildren<Button>(); if (b.Length == 1) advance = true; } return false; }
        // ---------------------------------------------------------------- Егор, ассистент, полиция, ужасы: каждое событие по отдельности
        IEnumerator Talk_(string answer, string shotName, System.Func<bool> end)
        {
            bool shotDone = false; float t0 = Time.realtimeSinceStartup;
            while (!end() && Time.realtimeSinceStartup - t0 < 40)
            {
                yield return null; if (ragWanted) { Time.timeScale = 1; if (shotName != null && ragHeld && !shotDone) { shotDone = true; for (float t = 0; t < 1.2f; t += Time.deltaTime) { BotStrike(); yield return null; } yield return Shot(shotName + "_fight"); } BotStrike(); continue; }
                if (!storyPanel || !storyPanel.gameObject.activeSelf || fader.gameObject.activeSelf) continue;
                var bs = storyOptions.GetComponentsInChildren<Button>(); if (bs.Length == 0) continue;
                Button want = bs[0]; if (bs.Length > 1) { foreach (var b in bs) if (answer != null && Ui.Label(b).text.Contains(answer)) want = b; Time.timeScale = 1; yield return null; if (shotName != null) yield return Shot(shotName); Time.timeScale = 6; Must(answer == null || Ui.Label(want).text.Contains(answer), "есть ответ «" + answer + "»: " + Ui.Label(want).text); }
                if (want) Click(want, "ответ"); yield return null; yield return null;
            }
            Must(end(), "сцена закончилась: " + shotName); Time.timeScale = 1;
        }
        IEnumerator Scene_(string id, string answer, string shotName) { bool done = false; System.Func<IEnumerator> run = null; run = () => Run_(id, () => done = true); StartCoroutine(run()); Time.timeScale = 6; yield return Talk_(answer, shotName, () => done); }
        IEnumerator Run_(string id, System.Action then) { yield return StoryScene(id); then(); }
        IEnumerator NewBot()
        {
            string file = Path.Combine(shots, "errors.txt"); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(file, m + "\n" + st + "\n"); };
            yield return Until(() => Screen_("ЗАЧЁТКУ,"), "титул");
            s = new SaveState { day = 4, money = 3000, nerves = 70, egorDay = 4, assistDay = 4, envelopes = 2, dirty = 2100, egorFound = 5 }; next = true;
            yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); Must(EgorDay && AssistDay, "Егор и ассистент сегодня"); yield return Shot("news"); Click(Find(screenPanel, "Впустить"), "впустить");
            Time.timeScale = 6; yield return Talk_(null, "morning", () => canAct && pauses == 0); foreach (var c in mids) StopCoroutine(c); mids.Clear();
            Must(assistNote && assistTotal > 0, "ассистент оставил замечания: " + assistTotal); yield return new WaitForSeconds(1); yield return Shot("assistant");
            // половина платы и долг
            int was = s.money; Judge(cur, cur.Expected); Must(s.money - was == Pay / 2 && s.egorDebt == Pay / 2, "плата половинная: +" + (s.money - was) + ", долг " + s.egorDebt);
                        // иностранец у стола
            var real = cur; if (path == "new") {
            var gen = new Generator(5); gen.BuildDay(4); int k = 0;
            foreach (var fl in new[] { new Flaw[0], new[] { Flaw.AiWork }, new Flaw[0] })
            {
                cur = gen.MakeStudent(4, fl, true); cur.accent = k; ShowStudent(cur); LayDocuments(cur); AssistMarks(cur); StudentSays(PickLine(Content.HelloForeign)); canAct = true; RefreshActions(); yield return new WaitForSeconds(2.2f); AskQuestion(0); yield return new WaitForSeconds(1.5f); yield return Shot("foreign" + k++);
            }
            // двойник
            cur = gen.MakeStudent(4, new[] { Flaw.Double }); ShowStudent(cur); LayDocuments(cur); RefreshActions(); stareAt = Time.time; yield return null; yield return null; stareUntil = Time.time + 1; yield return null; yield return Shot("stare"); StartCoroutine(DoubleReveal()); yield return new WaitForSeconds(.4f); yield return Shot("reveal"); yield return new WaitForSeconds(1);
            // за окном: прогнать и проспать
            fakePointer = new Vector2(1500, 900); int n0 = s.nerves; StartMid(MidEvent.Watcher); Time.timeScale = 4; yield return Until(() => dreadThings.Count > 0, "пришёл к окну"); yield return new WaitForSeconds(6); Time.timeScale = 1; yield return Shot("watcher"); Click(dreadThings[0].GetComponent<Button>(), "стекло"); yield return new WaitForSeconds(1); Must(s.nerves == n0 + 3, "прогнали: нервы " + n0 + " → " + s.nerves);
            n0 = s.nerves; dreadThings.Clear(); StartMid(MidEvent.Watcher); Time.timeScale = 10; yield return Until(() => s.nerves < n0, "не прогнали"); Time.timeScale = 1; yield return new WaitForSeconds(1); yield return Shot("handprint");
            // гость: не смотреть и посмотреть
            n0 = s.nerves; dreadThings.Clear(); StartMid(MidEvent.Tall); Time.timeScale = 6; yield return Until(() => dreadThings.Count > 0, "гость пришёл"); yield return new WaitForSeconds(4); Time.timeScale = 1; yield return Shot("tall"); Time.timeScale = 6; yield return Until(() => s.nerves != n0, "гость ушёл"); Must(s.nerves == n0 + 5, "не смотрели: +" + (s.nerves - n0));
            n0 = s.nerves; dreadThings.Clear(); StartMid(MidEvent.Tall); yield return Until(() => dreadThings.Count > 0, "гость снова"); fakePointer = new Vector2(150, 300); yield return new WaitForSeconds(2.6f); Time.timeScale = 1; float wait = Time.time; while (dreadThings[0] && dreadThings[0].transform.parent != front && Time.time - wait < 6) yield return null; yield return new WaitForSeconds(.2f); yield return Shot("jump"); yield return new WaitForSeconds(1); Must(s.nerves == n0 - 12, "посмотрели: " + (s.nerves - n0));
            // темнота
            fakePointer = new Vector2(700, 700); StartMid(MidEvent.Blackout); Time.timeScale = 6; yield return Until(() => blackout, "темнота"); Time.timeScale = 1; yield return new WaitForSeconds(1); yield return Shot("eyes"); fakePointer = new Vector2(260, 240); yield return new WaitForSeconds(.2f); for (int i = 0; i < 3; i++) { Click(fuse, "щиток"); yield return null; } yield return new WaitForSeconds(.4f); Must(!blackout && GameObject.Find("Eyes") == null, "свет и без глаз");
            // звонок
            StartMid(MidEvent.PhoneDead); Time.timeScale = 4; yield return Until(() => phone.transform.localRotation != Quaternion.identity, "звонок"); phoneAnswered = true; yield return Until(() => choicePanel, "взяли трубку"); Time.timeScale = 1; yield return Shot("deadcall"); choice = 1; yield return new WaitForSeconds(.5f);
            s.nerves = 14; RefreshStatus(); yield return new WaitForSeconds(.4f); yield return Shot("panic"); s.nerves = 70; RefreshStatus();
            } else {
            // полиция: четыре исхода
            ClearDocuments(); cur = null; HideStudent(); fakePointer = null;
            s.money = 5000; int kick = Kickback; s.corruption = 2; yield return Scene_("police", "откат", "police"); Must(s.envelopes == 0 && s.money == 5000 - kick && s.kickbacks == 1 && s.corruption == 2, "откат " + kick);
            s.envelopes = 2; s.dirty = 2100; Must(Kickback > kick, "второй откат дороже: " + Kickback); int fine = OfficialFine; s.money = 5000; yield return Scene_("police", "Заплатить штраф", null); Must(s.envelopes == 0 && s.money == 5000 - fine && s.corruption == 0, "штраф " + fine);
            s.envelopes = 1; s.dirty = 900; s.money = 100; yield return Scene_("police", "Отдать всё", "police_poor"); Must(s.envelopes == 0 && s.money == 0, "отдали всё");
            int caught = 0, lucky = 0; for (int i = 0; i < 6; i++) { s.envelopes = 3; s.dirty = 900; s.money = 5000; s.strikes = 0; s.nerves = 80; yield return Scene_("police", "отрицать", null); if (s.strikes == 1 && s.money == 5000 - Round50(OfficialFineFor(900) * 1.3f)) caught++; else if (s.strikes == 0 && s.money == 5000) lucky++; } Must(caught + lucky == 6, "отрицание: попались " + caught + ", пронесло " + lucky);
            // папка: лежит на столе, находится, Егор получает своё
            s.day = 5; Must(FolderDay && !EgorDay, "день находки"); s.egorDebt = 1000; s.nerves = 40; s.money = 0; LayFolder(); cur = real; ShowStudent(cur); LayDocuments(cur); yield return new WaitForSeconds(1); yield return Shot("folder"); Click(folder.GetComponent<Button>(), "папка"); yield return new WaitForSeconds(.4f); Must(egorComes && !folder, "папка найдена"); yield return Shot("found"); ClearDocuments(); cur = null; HideStudent();
            yield return Scene_("egor2", "папкой", "egor"); Must(s.egorState == 2 && s.money == 1300 && s.nerves >= 46, "Егор: деньги " + s.money + ", нервы " + s.nerves + ", победа " + ragWon); Must(rag.enabled && weapon == "rag" && Cursor.visible, "тряпка на месте"); yield return Shot("egor_after");
            yield return Scene_("assist2", "Незачёт", "assist2");
            foreach (int d in new[] { 2, 4, 5 }) { s.day = d; s.key = false; bool done = false; System.Func<IEnumerator> night = () => Night_(() => done = true); StartCoroutine(night()); Time.timeScale = 6; yield return Talk_(null, "dream" + d, () => done); }
            // план недели для нового и старого сохранения
            int badPlans = 0; for (int i = 0; i < 400; i++) { int from = 1 + i % 6; s = new SaveState { day = from }; int lost = 0, half = 0, help = 0, found = 0; for (; s.day <= 6; s.day++) { PlanWeek(); if (EgorDay) { lost++; half = s.day; } if (AssistDay) { help++; if (s.day == half) badPlans++; } if (FolderDay) { found++; s.egorState = 2; if (s.day <= half) badPlans++; } } if (lost != (from < 6 ? 1 : 0) || found != lost || help != 1) badPlans++; } Must(badPlans == 0, "план недели, плохих " + badPlans);
            badPlans = 0; for (int i = 0; i < 100; i++) { s = new SaveState { endless = true, day = 6 }; int lost = 0, found = 0, help = 0; for (; s.wave <= 40; s.wave++) { PlanWeek(); if (EgorDay) lost++; if (AssistDay) help++; if (FolderDay) { found++; s.egorState = 2; } } if (lost < 5 || lost - found > 1 || help < 8) badPlans++; } Must(badPlans == 0, "план бесконечной субботы, плохих " + badPlans);
            }
            Log("ГОТОВО"); PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.DeleteKey(TutorialKey); PlayerPrefs.Save(); Application.Quit();
        }
        static float OfficialFineFor(int dirty) { return Round50(dirty + 300); }
        IEnumerator Night_(System.Action then) { yield return Fade(1); yield return NightScene(); then(); }
        float strikeAt;
        void BotStrike() { fakePointer = new Vector2(fightX + Mathf.Sin(Time.time * 5) * 90, 330 + Mathf.Cos(Time.time * 3) * 130); if (Time.time < strikeAt) return; strikeAt = Time.time + .45f; fakeClick = true; }
        IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(shots, (shot++).ToString("00") + "_" + name + ".png")); yield return null; yield return null; }
        // Честный клик: луч из центра кнопки должен попасть именно в неё
        void Click(Component c, string what)
        {
            var r = (RectTransform)c.transform; var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = r.TransformPoint(r.rect.center), button = 0 };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); UnityEngine.EventSystems.EventSystem.current.RaycastAll(ev, hits);
            var top = hits.Count > 0 ? UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(hits[0].gameObject) : null;
            clicks++;
            if (top != c.gameObject) { File.AppendAllText(Path.Combine(shots, "errors.txt"), "КЛИК МИМО: " + what + (c.gameObject.activeInHierarchy ? "" : " (кнопка уже убрана)") + " depth " + c.GetComponent<Graphic>().depth + " cull " + c.GetComponent<Graphic>().canvasRenderer.cull + " pos " + ev.position + " sib " + c.transform.parent.name + " panel " + (storyPanel ? storyPanel.position + "" : "-") + " scr " + Screen.width + ", день " + s.day + ", попал в " + (hits.Count > 0 ? hits[0].gameObject.name + " < " + hits[0].gameObject.transform.parent.name : "пустоту") + "\n"); return; }
            UnityEngine.EventSystems.ExecuteEvents.Execute(top, ev, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        }
        int clicks; string path = "";
        static readonly System.Collections.Generic.Dictionary<string, string> Paths = new System.Collections.Generic.Dictionary<string, string> {
            { "", "" }, { "endless", "" },
            { "wolf", "Рассказывайте|мелкий|выслушать|помочь|Открыть|Взять ключ|Отвести|Лечь спать|Взять костюм|пригодится|Идите домой, Зина|Надеть костюм|Выпустить" },
            { "all", "Рассказывайте|мелкий|выслушать|ободок|Открыть|Взять ключ|Отвести|Спуститься|Сфотограф|Взять костюм|оригиналы|копии|свистнуть|Выпустить" },
            { "rescue", "Рассказывайте|Отказаться|выслушать|Допустим|Открыть|Взять ключ|Спрятать|Спуститься|Разбудить|останусь|пригодится|копии|Достать ключ|Взять тряпку (" },
            { "face", "сообщить декану|Подписать|Замахнуться|Открыть|отдать его декану|Позвонить|слепок (|Идите домой, Зина|Пожать" },
            { "clean", "Сессия|Отказаться|Замахнуться|Не открывать|Спрятать|пригодится|хлорке|с хлоркой" },
            { "faceless", "Сессия|Отказаться|выслушать|Допустим|Не открывать|Спрятать|пригодится|копии|Взять тряпку" },
            { "plain", "Рассказывайте|Отказаться|выслушать|Допустим|Открыть|просто преподаватель|Спрятать|пригодится|копии|Уйти домой|Выпустить" } };
        IEnumerator BotStory(System.Collections.Generic.HashSet<string> seen, float fast)
        {
            var bs = storyOptions.GetComponentsInChildren<Button>(); if (bs.Length == 0) yield break;
            if (bs.Length == 1) { bool shoot = path == "all" && storyWho.text != "" && seen.Add("line" + s.day + actor); if (shoot) { Time.timeScale = 1; yield return new WaitForSecondsRealtime(.15f); yield return Shot("line_" + actor); Time.timeScale = fast; } if (bs[0]) Click(bs[0], "дальше"); yield return null; yield break; }
            Button want = null; foreach (var key in Paths[path].Split('|')) { foreach (var b in bs) if (key != "" && Ui.Label(b).text.Contains(key)) { want = b; break; } if (want) break; }
            if (!want) { want = bs[0]; if (path != "") Log("нет ответа для: " + storyText.text); }
            if ((path == "all" || path == "face" || path == "clean" && s.day == 6) && seen.Add("pick" + storyText.text)) { Time.timeScale = 1; yield return null; yield return Shot("pick" + s.day + "_" + actor); Time.timeScale = fast; }
            Log("  д" + s.day + " " + Ui.Label(want).text); Click(want, "ответ"); yield return null; yield return null;
        }
        IEnumerator Bot()
        {
            Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(Path.Combine(shots, "errors.txt"), m + "\n" + st + "\n"); };
            bool good = mode == "good"; float fast = path != "" ? 24 : good ? 6 : 10;
            yield return new WaitForSecondsRealtime(1.2f);
            if (good && path == "") { yield return Shot("title"); Unlock("СТЕПНОЙ ВОЛК"); Unlock("УВОЛЕНЫ"); ShowGallery(screenPanel); yield return Shot("gallery"); ShowSettings(screenPanel); yield return Shot("settings"); ShowModes(screenPanel, false); yield return Shot("modes"); }
            s = new SaveState(); int askDay = int.Parse(System.Environment.GetEnvironmentVariable("ZDAY") ?? "1"), stopDay = int.Parse(System.Environment.GetEnvironmentVariable("ZSTOP") ?? "9"); s.upLoupe = good && askDay > 2; if (!good) s.money = 9000; s.day = askDay; if (path == "" && good) { if (askDay == 2) { s.egorDay = 2; s.egorFound = 6; s.assistDay = 9; } if (askDay == 3) { s.assistDay = 3; s.egorDay = 6; } if (askDay == 5) { s.egorDay = 4; s.egorState = 1; s.egorFound = 5; s.egorDebt = 900; s.envelopes = 1; s.dirty = 900; } } if (path == "endless") { s.endless = true; s.day = Content.Days; s.mode = 2; } next = true;
            var seen = new System.Collections.Generic.HashSet<string>();
            float t0 = Time.realtimeSinceStartup; Student doneFor = null; int lastDay = 0; bool finished = false;
            while (Time.realtimeSinceStartup - t0 < 90)
            {
                yield return null;
                if (tutorialPanel) { var tb = tutorialPanel.GetComponentInChildren<Button>(); if (path == "" && s.day == 1) { float ts = Time.timeScale; Time.timeScale = 1; yield return null; yield return Shot("tutorial"); Time.timeScale = ts; } if (tb) Click(tb, "обучение"); yield return null; yield return null; continue; }
                if (roach && roach.GetComponent<Button>()) { if (seen.Add("roach")) { Time.timeScale = 1; yield return new WaitForSeconds(1.2f); yield return Shot("roach"); } if (roach && roach.GetComponent<Button>() && !choicePanel) roach.GetComponent<Button>().onClick.Invoke(); }
                if (plane && plane.transform.localPosition.x > 200) { if (seen.Add("plane")) { Time.timeScale = 1; yield return Shot("plane"); if (plane && !choicePanel) Click(plane.GetComponent<Button>(), "самолётик"); yield return new WaitForSeconds(.5f); yield return Shot("note"); } else if (!choicePanel) Click(plane.GetComponent<Button>(), "самолётик"); Time.timeScale = fast; }
                if (folder && !choicePanel && !storyPanel) { if (path == "" && seen.Add("folder")) { Time.timeScale = 1; yield return Shot("folder"); } if (folder) TakeFolder(); }
                if (storyPanel && storyPanel.gameObject.activeSelf && !choicePanel && !fader.gameObject.activeSelf) { yield return BotStory(seen, fast); continue; }
                if (choicePanel) { if (good && path == "" && seen.Add("choice" + choicePanel.GetComponentInChildren<Text>().text)) { Time.timeScale = 1; yield return Shot("choice"); } choice = good ? 1 : 0; yield return null; continue; }
                if (screenPanel && !next && !fader.gameObject.activeSelf)
                {
                    if (s.day > stopDay) { finished = true; break; }
                    string head = screenPanel.GetComponentInChildren<Text>().text;
                    if (seen.Add(s.day + head)) { if (path == "" || path == "all" && s.day > 2 || head.Length > 0 && !head.StartsWith("ДЕНЬ") && !head.StartsWith("ВЕСТНИК")) { if (head != "ЗАЧЁТКУ,") { Time.timeScale = 1; yield return Shot("screen"); } } }
                    if (head == "ЗАЧЁТКУ,") { finished = true; break; }
                    if (head.StartsWith("ДЕНЬ")) Log("день " + s.day + ": принято " + dayServed + ", ошибок " + mistakesToday + ", деньги " + s.money + ", нервы " + s.nerves + ", часы " + stClock.text + ", выговоры " + s.strikes);
                    else if (!head.StartsWith("ВЕСТНИК")) Log("концовка: " + head + " | проверено " + s.checkedTotal + ", верно " + s.correctTotal + ", фурри " + s.furryBeaten + "/" + s.furryLost);
                    var bs = screenPanel.GetComponentsInChildren<Button>(); foreach (var q in bs) if (Ui.Label(q).text == "Впустить первого" || Ui.Label(q).text == "Ещё одна суббота" || Ui.Label(q).text == "Лечь спать" || Ui.Label(q).text == "Сдать ведомости" || Ui.Label(q).text == "В главное меню") Click(q, "экран"); Time.timeScale = fast; yield return null; continue;
                }
                if (ragWanted && path == "faceless" && s.day == 6 && (storyPanel && !storyPanel.gameObject.activeSelf)) { yield return null; continue; }
                if (path != "" && !ragWanted && Time.timeScale == 3) Time.timeScale = fast;
                if (ragWanted && path != "")
                {
                    if (!ragHeld) { Time.timeScale = 3; Click(rag, "тряпка"); yield return null; }
                    BotStrike();
                    if ((storyPanel && !storyPanel.gameObject.activeSelf)) { Time.timeScale = 2; if (path == "clean" && student.texture != faceIdle && seen.Add("boss")) yield return Shot("boss"); }
                    continue;
                }
                if (ragWanted)
                {
                    if (!ragHeld && good) { Time.timeScale = 1; yield return new WaitForSeconds(.7f); if (seen.Add("furry0")) yield return Shot("furry_enter"); if (!choicePanel && !blackout) Click(rag, "тряпка"); else if (!choicePanel) RagClick(); }
                    if (good) { BotStrike(); if (held && seen.Add("furryT")) { for (float t = 0; t < 1.3f; t += Time.deltaTime) { BotStrike(); yield return null; } yield return Shot("furry_rag"); } }
                    else { Time.timeScale = fast; if (seen.Add("hugwait")) { while (ragWanted) yield return null; Time.timeScale = 1; yield return new WaitForSeconds(.5f); yield return Shot("hug"); } }
                    continue;
                }
                if (blackout) { fakePointer = new Vector2(300, 260); if (seen.Add("dark")) { Time.timeScale = 1; yield return new WaitForSeconds(.6f); yield return Shot("blackout"); } if (!choicePanel) Click(fuse, "щиток"); yield return new WaitForSeconds(.2f); continue; }
                if (cat && seen.Add("cat")) { Time.timeScale = 1; yield return new WaitForSeconds(1.2f); yield return Shot("cat"); }
                if (cat) { if (!choicePanel && Time.frameCount % 5 == 0 && ((RectTransform)cat.transform).anchoredPosition.x < 100) Click(cat.GetComponent<Button>(), "кот"); }
                if (good && phone.transform.localRotation != Quaternion.identity) { Click(phone, "телефон"); yield return null; }
                if (path == "" && good && s.day == 1 && canAct && !choicePanel && seen.Add("faces"))
                {
                    float ts = Time.timeScale, wasTired = s.tired; int wasNerves = s.nerves; Time.timeScale = 1;
                    int[] ns = { 90, 60, 60, 40, 20, 8, 80, 80 }; float[] ts2 = { 0, 0, 55, 85, 30, 60, 60, 0 }; string[] rs = { "", "", "", "", "", "", "yawn", "glad" };
                    for (int i = 0; i < ns.Length; i++) { s.nerves = ns[i]; s.tired = ts2[i]; RefreshStatus(); reactionUntil = 0; if (rs[i] == "yawn") yawnAt = 0; else if (rs[i] != "") React(rs[i]); yield return new WaitForSeconds(.4f); yield return Shot("face"); }
                    s.nerves = wasNerves; s.tired = wasTired; reactionUntil = 0; RefreshStatus(); Time.timeScale = ts;
                }
                if (canAct && cur != doneFor)
                {
                    doneFor = cur; bool detail = path == "" && good && (lastDay != s.day); if (furTufts.Count > 0 && seen.Add("fur")) { Time.timeScale = 1; yield return new WaitForSeconds(.8f); yield return Shot("fur"); } Time.timeScale = detail ? 1.5f : fast; lastDay = s.day;
                    yield return new WaitForSeconds(.6f);
                    if (cur != null && cur.gosha && path == "") { if (tutorialPanel == null) { Time.timeScale = 1; yield return new WaitForSeconds(1.6f); yield return Shot("gosha" + s.day); Time.timeScale = fast; } }
                    bool lose = path == "endless" && s.wave > 2;
                    if (path != "") { while (choicePanel || !canAct && cur != null) { if (choicePanel) choice = 1; yield return null; } if (cur != null) { yield return null; while (canAct && verdict == Verdict.None && !choicePanel && !storyPanel) { Click(stamps[lose ? (cur.Expected == Verdict.Pass ? 1 : 0) : (int)cur.Expected - 1], "печать"); yield return null; } if (canAct && verdict == Verdict.None) doneFor = null; } continue; }
                    if (detail) { yield return new WaitForSeconds(1); yield return Shot("day" + s.day); }
                    for (int i = 0; i < 3; i++) { if (canAct && !choicePanel && !fader.gameObject.activeSelf) { if (page != BookPage.Answers) RefreshBook(BookPage.Answers); int zone = (i * 3 + s.day) % askZones.Count; bookView.Dragged(zone / (askZones.Count - 1f)); yield return null; if (canAct && !choicePanel && zone < askZones.Count) { int left = cur.AsksLeft; Click(askZones[zone].Value, "вопрос"); Must(cur.AsksLeft == left - 1, "вопрос из методички задан"); } } yield return new WaitForSeconds(.5f); }
                    if (cur == null) continue;
                    if (good && (detail || cur.flaws.Contains(Flaw.AiWork) && seen.Add("ai"))) { RunDetector(); yield return new WaitForSeconds(2f); yield return Shot("detector"); }
                    if (cur != null && good && cur.certificate != null && seen.Add("cert")) { AskGroup(); yield return new WaitForSeconds(1.2f); yield return Shot("cert"); }
                    if (cur != null && good && s.day >= 3 && detail) { Inspect(s.day % 3); RefreshBook(BookPage.Inspect); yield return new WaitForSeconds(.5f); yield return Shot("inspectA"); Inspect(2); yield return new WaitForSeconds(.3f); yield return Shot("inspect"); RefreshBook(BookPage.Rules); yield return Shot("rules"); RefreshBook(BookPage.Ai); yield return Shot("aiguide"); }
                    float w = 0; while (w < 9 && cur != null && canAct && (cat || blackout) == false && s.day > 0 && w < (good ? 3 : 1)) { w += Time.deltaTime; yield return null; }
                    Time.timeScale = good ? 3 : fast;
                    var want = cur == null ? Verdict.None : good ? cur.Expected : (cur.Expected == Verdict.Pass ? Verdict.Fail : Verdict.Pass);
                    if (cur != null && good && cur.flaws.Contains(Flaw.Impostor) && s.upLoupe && seen.Add("loupe")) { Time.timeScale = 1; card.SetAsLastSibling(); yield return null; Click(card.Find("Photo").GetComponent<Button>(), "лупа"); yield return new WaitForSeconds(.4f); yield return Shot("loupe"); }
                    while (choicePanel || !canAct && cur != null) { if (choicePanel) choice = good ? 1 : 0; yield return null; }
                    if (cur != null) Click(stamps[(int)want - 1], "печать");
                    if (good && seen.Add("stamp" + s.day)) { yield return new WaitForSeconds(.9f); yield return Shot("stamped"); }
                    Time.timeScale = fast;
                }
            }
            Log("рекорд " + PlayerPrefs.GetInt(RecordKey, 0) + ", Гоша " + s.goshaDone); PlayerPrefs.DeleteKey(GalleryKey); PlayerPrefs.DeleteKey(RecordKey); PlayerPrefs.DeleteKey(TutorialKey); Log("кликов " + clicks + ", сохранение: " + (HasSave ? "день " + JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(SaveKey)).day : "нет")); Log(finished ? "ГОТОВО" : "НЕ ДОШЁЛ ДО КОНЦА, день " + s.day);
            PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.Save(); Application.Quit();
        }
        void Log(string m) { File.AppendAllText(Path.Combine(shots, "log.txt"), m + "\n"); }
    }
}
#endif
