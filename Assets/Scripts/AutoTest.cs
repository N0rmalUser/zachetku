#if GAME_AUTOTEST
using System.Collections;
using System.IO;
using System.Linq;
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
            if (g.path == "cycle") { PlayerPrefs.SetInt(TutorialKey, 1); g.StartCoroutine(g.CycleBot()); return; }
            if (g.path == "nerves") { PlayerPrefs.SetInt(TutorialKey, 1); g.StartCoroutine(g.NervesBot()); return; }
            if (g.path.StartsWith("second")) { PlayerPrefs.SetInt(TutorialKey, 1); g.StartCoroutine(g.SecondBot()); return; }
            if (g.path.StartsWith("new")) { PlayerPrefs.SetInt(TutorialKey, 1); g.StartCoroutine(g.NewBot()); return; }
            if (g.path == "guests") { PlayerPrefs.SetInt(TutorialKey, 1); g.StartCoroutine(g.GuestsBot()); return; }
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
                s = new SaveState { day = 3, money = 777, egorDay = -1, assistDay = -1 }; for (int i = 0; i < 9; i++) s.notes.Add("Запись " + (i + 1) + ": Вера ищет, кто пропал прошлой зимой, и просит никому не говорить."); next = true;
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
                s = new SaveState { day = Content.Days, egorDay = -1, assistDay = -1 }; next = true; yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); Click(Find(screenPanel, "Впустить"), "впустить"); yield return Until(() => canAct && pauses == 0, "студент у стола");
                foreach (BookPage bp in new[] { BookPage.Rules, BookPage.Answers, BookPage.Ai, BookPage.Inspect })
                {
                    RefreshBook(bp); yield return null; Log("     " + bp + ": шрифт " + bookView.text.fontSize + ", не влезло " + bookView.Max); yield return Shot(bp + "_top");
                    if (bookView.Max <= 0) continue;
                    var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = book.TransformPoint(book.rect.center) }; var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); UnityEngine.EventSystems.EventSystem.current.RaycastAll(ev, hits);
                    ev.scrollDelta = new Vector2(0, -1); for (int i = 0; i < 40; i++) UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, ev, UnityEngine.EventSystems.ExecuteEvents.scrollHandler);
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
        void Quiet() { foreach (var c in mids) StopCoroutine(c); mids.Clear(); SetQuirk(Quirk.None); }
        IEnumerator SizeBot()
        {
            string file = Path.Combine(shots, "errors.txt"); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(file, m + "\n" + st + "\n"); };
            yield return Until(() => Screen_("ЗАЧЁТКУ,"), "титул"); Log("экран " + Screen.width + "x" + Screen.height + ", макет " + Layout.W + "x" + Layout.H + ", сверху " + Layout.Top + ", снизу " + Layout.Bottom); yield return Look_("title", screenPanel);
            ShowModes(screenPanel, false); yield return Look_("modes", screenPanel.GetChild(screenPanel.childCount - 1)); ShowGallery(screenPanel); yield return Look_("gallery", screenPanel.GetChild(screenPanel.childCount - 1));
            s = new SaveState { day = 4, money = 3000, nerves = 70, egorDay = 3, egorState = 1, egorFound = 9, egorDebt = 900, assistDay = 4 }; s.notes.Add("ПН. Вера ищет пропавших."); next = true;
            yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); yield return Look_("news", screenPanel); Click(Find(screenPanel, "Впустить"), "впустить");
            Time.timeScale = 4; yield return Until(() => storyPanel && storyOptions.childCount > 0, "сцена"); Time.timeScale = 1; yield return Look_("story", storyPanel); Time.timeScale = 6; yield return Talk_(null, null, () => canAct && pauses == 0); Quiet(); yield return new WaitForSeconds(1.5f);
            LayFolder(); AskQuestion(0); detectorCharges = 3; yield return new WaitForSeconds(1); yield return Look_("desk", console); Must(folder && Around(0, folder).xMin < 1920, "папка на столе"); foreach (var tb in tabs) Must(Around(0, tb).Overlaps(Around(0, book)), "вкладка на методичке");
            Must(Around(0, work).yMax <= 1081 + Layout.Bottom && Around(0, book).xMax <= Layout.W && Around(0, detectorText).yMax <= Around(0, work).yMax, "бумаги не вылезают: " + Around(0, work) + " " + Around(0, book));
            var pv = page; StartCoroutine(Tutorial()); for (int i = 0; i < 8; i++) { yield return Until(() => tutorialPanel, "обучение " + i); yield return null; if (i == 1 || i == 3 || i == 6 || i == 7) yield return Look_("teach" + i, tutorialPanel.transform); var go = Find(tutorialPanel.transform, i == 7 ? "Начать" : "Дальше"); if (go) Click(go, "дальше"); yield return null; yield return null; }
            s.nerves = 12; for (int i = 0; i < 5; i++) AddThought(); Time.timeScale = 3; yield return new WaitForSeconds(4); Time.timeScale = 1; yield return Look_("nerves", console); foreach (var th in thoughts) Must(Around(0, th.r).xMin >= -30 && Around(0, th.r).xMax <= Layout.W + 30 && !Around(0, th.r).Overlaps(Around(0, stamps[0], stamps[2])), "мысль не закрывает печати: " + Around(0, th.r)); s.nerves = 70; CalmDown();
            StartCoroutine(Ask("Вопрос", "Окно посередине экрана.", "Да", "Нет")); yield return Until(() => choicePanel, "окно"); yield return Look_("ask", choicePanel.transform); choice = 0; yield return new WaitForSeconds(.2f);
            TogglePause(); yield return Look_("pause", pausePanel); TogglePause(); yield return null;
            StartMid(MidEvent.Blackout); Time.timeScale = 6; yield return Until(() => blackout, "темнота"); Time.timeScale = 1;
            foreach (var at in new[] { new Vector2(0, -Layout.Top), new Vector2(Layout.W, 1080 + Layout.Bottom) }) { fakePointer = at; yield return null; yield return null; var d = Around(0, dark); Must(d.xMin <= 0 && d.xMax >= Layout.W && d.yMin <= -Layout.Top && d.yMax >= 1080 + Layout.Bottom, "темнота закрывает всё: " + d); } fakePointer = new Vector2(700, 300); yield return Shot("dark"); fuseHits = 3; yield return new WaitForSeconds(.3f); fakePointer = null;
            // окно меняют посреди смены
            string text = workBody.text; int w0 = Screen.width, h0 = Screen.height, ver = Layout.Version; Screen.SetResolution(1280, 720, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(1); yield return Look_("live169", console, false); Must(Layout.W == 1920 && Layout.H == 1080 && root.anchoredPosition == Vector2.zero, "на ходу стало 16:9"); Must(Around(0, work).yMax <= 1081 && workBody.text == text, "реферат ужался");
            Screen.SetResolution(w0, h0, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(1); yield return Look_("live_back", console); Must(folder && Around(0, work).yMax <= 1081 + Layout.Bottom, "вернулось, папка на месте");
            // ночь, итоги, концовка
            ClearDocuments(); cur = null; HideStudent(); s.day = 8; bool done = false; System.Func<IEnumerator> night = () => Night_(() => done = true); StartCoroutine(night()); Time.timeScale = 6; yield return Until(() => screenPanel && storyPanel && storyOptions.GetComponentsInChildren<Button>().Length == 3 || Next_(), "ночь"); Time.timeScale = 1; yield return Look_("night", storyOptions); Time.timeScale = 6; yield return Talk_(null, null, () => done); Time.timeScale = 1;
            StartCoroutine(SummaryScreen()); yield return new WaitForSeconds(1); yield return Look_("summary", screenPanel); next = true; yield return new WaitForSeconds(1.2f);
            s.ending = "all"; StartCoroutine(EndingScreen()); yield return new WaitForSeconds(1.2f); yield return Look_("ending", screenPanel); next = true; yield return new WaitForSeconds(1.2f);
            StartCoroutine(OrderScreen()); yield return new WaitForSeconds(1); yield return Look_("order", screenPanel);
            PlayerPrefs.DeleteKey(CyclesKey); Log("ГОТОВО"); PlayerPrefs.DeleteKey(GalleryKey); PlayerPrefs.DeleteKey(CyclesKey); PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.DeleteKey(TutorialKey); PlayerPrefs.Save(); Application.Quit();
        }
        /// <summary>Листает реплики, пока не появится выбор.</summary>
        bool Next_() { if (storyPanel && !fader.gameObject.activeSelf) { var b = storyOptions.GetComponentsInChildren<Button>(); if (b.Length == 1) advance = true; } return false; }
        // ---------------------------------------------------------------- Егор, ассистент, полиция, ужасы: каждое событие по отдельности
        IEnumerator Talk_(string answer, string shotName, System.Func<bool> end)
        {
            bool shotDone = false; float t0 = Time.realtimeSinceStartup; var nums = new System.Collections.Generic.Queue<string>(answer != null && answer[0] == '#' ? answer.Substring(1).Split('#') : new string[0]); if (nums.Count > 0) answer = null;
            while (!end() && Time.realtimeSinceStartup - t0 < 40)
            {
                yield return null; if (ragWanted) { Time.timeScale = 1; if (shotName != null && ragHeld && !shotDone) { shotDone = true; for (float t = 0; t < 1.2f; t += Time.deltaTime) { BotStrike(); yield return null; } yield return Shot(shotName + "_fight"); } BotStrike(); continue; }
                if (!storyPanel || !storyPanel.gameObject.activeSelf || fader.gameObject.activeSelf) continue;
                var bs = storyOptions.GetComponentsInChildren<Button>(); if (bs.Length == 0) continue;
                Button want = bs[0]; if (bs.Length > 1) { foreach (var b in bs) if (answer != null && Ui.Label(b).text.Contains(answer)) want = b; if (nums.Count > 0) { int k = int.Parse(nums.Dequeue()); lastCount = Mathf.Max(lastCount, bs.Length); want = bs[Mathf.Min(k, bs.Length - 1)]; } Time.timeScale = 1; yield return null; if (shotName != null) yield return Shot(shotName); Time.timeScale = talkFast; Must(answer == null || Ui.Label(want).text.Contains(answer), "есть ответ «" + answer + "»: " + Ui.Label(want).text); }
                if (want) Click(want, "ответ"); yield return null; yield return null;
            }
            Must(end(), "сцена закончилась: " + shotName); Time.timeScale = 1;
        }
        IEnumerator Scene_(string id, string answer, string shotName) { bool done = false; System.Func<IEnumerator> run = null; run = () => Run_(id, () => done = true); StartCoroutine(run()); Time.timeScale = talkFast; yield return Talk_(answer, shotName, () => done); }
        /// <summary>Два студента подряд прошли: на втором приходит Егор с долгом.</summary>
        IEnumerator Then_(System.Action then) { int p = policeIn; policeIn = -1; egorComes = false; yield return Between(true); Must(s.egorHelp == 1, "после первого студента рано"); yield return Between(true); policeIn = p; then(); }
        IEnumerator Run_(string id, System.Action then) { yield return StoryScene(id); then(); }
        float talkFast = 6; int lastCount;
        // ---------------------------------------------------------------- вторая неделя: каждая сцена с каждым ответом
        string State_() { return "breaks " + s.breaks + " улики " + string.Join("+", s.proofs.ToArray()) + " dean " + s.dean + " spare " + s.spare + " press " + s.press + " fox " + s.fox + " vera " + s.vera + " krug " + s.krug + " coat " + s.coat + " tail " + s.tail + " nerves " + s.nerves + " ₽ " + s.money; }
        IEnumerator SecondBot()
        {
            string file = Path.Combine(shots, "errors.txt"); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(file, m + "\n" + st + "\n"); };
            yield return Until(() => Screen_("ЗАЧЁТКУ,"), "титул"); s = new SaveState { day = 7, egorDay = -1, assistDay = -1, maskDay = -1, flirtDay = -1, hired = true }; next = true;
            yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); Must(Content.News[6] != Content.News[0] && Content.Headlines[6] != Content.Headlines[0] && Diary().Contains("вторая неделя"), "вторая неделя начинается по-своему"); yield return Shot("news7"); Click(Find(screenPanel, "Впустить"), "впустить"); yield return Until(() => canAct && pauses == 0, "студент у стола"); Quiet(); pauses++; canAct = false; ClearDocuments(); cur = null; HideStudent(); CalmDown(); talkFast = 14;
            var all = new[] { "dean1", "krug1", "krug1 again", "coat1", "archive2", "pair2", "krug3", "vera3", "vera3 again", "vera4", "vera4 cold", "krug5", "krug5 krug2", "krug6", "dean6", "night6 coat", "night6 post", "night6", "dean7", "dean7 obey", "deja7", "deja7 obey", "fox8", "tail9 coat", "tail9", "spare9", "vera10", "dean11", "fox11", "fox11 shy", "fox11 rag", "pair11", "zina12", "tail12", "night12" };
            for (int i = 0; i < all.Length; i++)
            {
                if (i % 3 != path[path.Length - 1] - '0') continue; var w = all[i].Split(' '); string v = w.Length > 1 ? w[1] : ""; lastCount = 1; bool night = w[0].StartsWith("night");
                for (int k = 0; k < lastCount; k++)
                {
                    int day = int.Parse(new string(w[0].Where(char.IsDigit).ToArray())); s = new SaveState { day = day, money = 1000, nerves = 60, hired = true, coat = v == "coat" ? 1 : v == "post" ? 3 : day > 1 ? 2 : 0, tail = day > 9 ? 1 : 0, pair = day > 2 ? 1 : 0, secret = v != "rag", fox = v == "shy" ? 0 : 2, krug = v == "krug2" ? 2 : 1, vera = v == "cold" ? -1 : 1, cycle = v == "again" ? 1 : 0, breaks = v == "obey" ? 0 : 3 };
                    if (v != "obey") s.woken.AddRange(new[] { "Дежавин", "Нечаева", "Копиркин" }); if (day > 6) { s.proofs.Add("paper"); s.proofs.Add("krug"); s.evidence = 2; }
                    string a0 = State_(); bool done = false; string ans = "#" + k + "#" + k + "#" + k;
                    if (night) { System.Func<IEnumerator> n = () => Night_(() => done = true); StartCoroutine(n()); } else { System.Func<IEnumerator> r = () => Run_(w[0], () => done = true); StartCoroutine(r()); }
                    Time.timeScale = talkFast; yield return Talk_(ans, w[0] + v + "_" + k, () => done); if (night) yield return Fade(0);
                    Log(all[i] + " ответ " + (k + 1) + "/" + lastCount + "\n   было  " + a0 + "\n   стало " + State_() + "\n   " + string.Join(" | ", s.notes.ToArray())); Must(s.notes.Count >= 1, all[i] + ": запись в блокноте"); Must(!storyPanel || night, all[i] + ": панель закрыта");
                }
            }
            Log("ГОТОВО"); PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.DeleteKey(TutorialKey); PlayerPrefs.Save(); Application.Quit();
        }
        // ---------------------------------------------------------------- нервы, расходники, автосверка, ключ к ответам, магазин, газеты
        bool Red_(int from) { return checks.Skip(from).Take(2).All(g => g.GetComponent<Image>().color.r > .6f); }
        IEnumerator NervesBot()
        {
            string file = Path.Combine(shots, "errors.txt"); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(file, m + "\n" + st + "\n"); };
            yield return Until(() => Screen_("ЗАЧЁТКУ,"), "титул"); s = new SaveState { day = 8, money = 5000, nerves = 90, jokeDay = -1, flyerDay = -1, smellDay = -1, egorDay = -1, assistDay = -1, maskDay = -1, flirtDay = -1, hired = true, choco = 2, drops = 1, plugs = 2 }; next = true;
            yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); Click(Find(screenPanel, "Впустить"), "впустить"); yield return Until(() => canAct && pauses == 0, "студент у стола"); Quiet(); thoughtAt = float.MaxValue;
            // сверка
            var gen = new Generator(8); gen.BuildDay(8); System.Action<Student> put = st => { var q = queue.First(x => x.student != null); q.student = st; cur = st; FillSheet(false); ShowStudent(st); LayDocuments(st); ShowHands(st); canAct = true; RefreshActions(); };
            var bad = gen.MakeStudent(8, new[] { Flaw.ForeignWork, Flaw.Variant, Flaw.Group }); put(bad); yield return new WaitForSeconds(1.5f); Must(checks.Count == 0, "без улучшений ничего не подсвечено"); yield return Shot("check_none");
            s.upWork = true; RefreshChecks(); Must(checks.Count == 2 && Red_(0), "фамилия: чужая, красным"); s.upVariant = true; RefreshChecks(); Must(checks.Count == 4 && Red_(2), "вариант: не тот, красным"); s.upGroup = true; RefreshChecks(); Must(checks.Count >= 6 && Red_(4), "группа: не та, красным"); yield return null; yield return Shot("check_red");
            for (int i = 0; i < 40; i++) { var st = gen.MakeStudent(8, new Flaw[0]); if (i < 39 && st.certificate == null) continue; put(st); yield return new WaitForSeconds(1.2f); if (st.certificate != null) { yield return Shot("check_cert0"); AskGroup(); yield return new WaitForSeconds(1.5f); } Must(checks.Count >= 6 && !checks.Any(g => g.GetComponent<Image>().color.r > .6f), "всё верно, зелёным, справка: " + (st.certificate != null)); yield return Shot("check_green"); break; }
            // ответы
            var ig = gen.MakeStudent(8, new[] { Flaw.Ignorant }); put(ig); RefreshBook(BookPage.Answers); yield return null; yield return Shot("choose"); Must(askZones.Count == Generator.BookSize, "в методичке восемь вопросов: " + askZones.Count); foreach (int z in new[] { 7, 0, 4 }) { bookView.Dragged(z / 7f); yield return null; var q = askZones[z].Key; Click(askZones[z].Value, "вопрос " + (z + 1)); yield return null; Must(ig.asked.Any(x => x.question == q), "спросили именно его: " + (z + 1)); } Must(ig.AsksLeft == 0 && askZones.All(z => !z.Value.interactable), "четвёртый не спросить"); var clockWas = clock; AskQuestion(2); Must(ig.asked.All(x => x.question != ig.book[2]) && Mathf.Abs(clock - clockWas) < 1, "лишний вопрос не тратит время"); yield return new WaitForSeconds(1.5f); string all = string.Concat(console.GetComponentsInChildren<Text>().Select(x => x.text).ToArray()); Must(!all.Contains(RightColor) && !all.Contains(WrongColor) && !all.Contains("✗") && !bookView.text.text.Contains(WrongColor), "без ключа ответы не выдают себя"); yield return Shot("answers_plain");
            s.upAnswers = true; RefreshActions(); RefreshBook(BookPage.Answers); yield return null; all = string.Concat(console.GetComponentsInChildren<Text>().Select(x => x.text).ToArray()); Must(all.Contains(WrongColor) && all.Contains("✗"), "с ключом неверный виден"); yield return Shot("answers_key");
            // расходники
            for (int i = 0; i < 4; i++) { s.nerves = 50; strain = -100000; int had = Items.Count(s, i); fakePointer = Around(0, itemButtons[i]).center; yield return null; yield return null; Must(itemTip.gameObject.activeSelf, "подсказка: " + itemTipText.text); if (i == 1) yield return Shot("item_tip"); fakePointer = null; Click(itemButtons[i], Items.All[i].name); yield return null; Must(Items.Count(s, i) == had - 1 && s.nerves == 50 + Items.All[i].nerves, Items.All[i].name + ": осталось " + Items.Count(s, i) + ", нервы " + s.nerves); }
            Quiet(); if (cat) { Destroy(cat.gameObject); cat = null; } Must(plugsIn, "беруши в ушах"); Click(itemButtons[3], "беруши"); yield return null; Must(s.plugs == 1, "вторая пара не тратится"); Must(!itemButtons[2].gameObject.activeSelf, "пустой пузырёк убран");
            s.nerves = 60; Must(NerveLevel == 0, "беруши снимают ступень"); plugsIn = false; Must(NerveLevel == 1, "первая ступень");
            // помехи по ступеням
            foreach (int n in new[] { 55, 35, 12 })
            {
                s.nerves = n; RefreshStatus(); warned = NerveLevel - 1; thoughtAt = 0; Time.timeScale = 2; yield return new WaitForSeconds(1.2f); Must(thoughts.Count > 0, "нервы " + n + ": мысль появилась"); if (n < 40) { for (int i = 0; i < 2; i++) AddThought(); yield return new WaitForSeconds(3); Must(spots[0].color.a > .3f, "пятна видны"); } Time.timeScale = 1;
                yield return Shot("nerves" + n); if (n == 12) { lidAt = 0; yield return null; yield return new WaitForSeconds(.25f); yield return Shot("lid"); }
                while (thoughts.Any(x => !x.gone)) { var t = thoughts.Last(x => !x.gone); int c0 = thoughts.Count(x => !x.gone); Click(t.r.GetComponent<Button>(), "мысль"); yield return null; if (thoughts.Count(x => !x.gone) >= c0) { Must(false, "мысль отмахнулась"); break; } } yield return new WaitForSeconds(.4f); Must(thoughts.Count == 0, "мыслей не осталось"); thoughtAt = float.MaxValue;
            }
            s.nerves = 90; Time.timeScale = 3; yield return new WaitForSeconds(3); Time.timeScale = 1; Must(spots.All(b => b.color.a <= 0) && docs.anchoredPosition == Vector2.zero, "успокоились: помех нет");
            strain = 0; int was = s.nerves; for (int i = 0; i < 8; i++) Strain(2.5f + .12f * 8); Must(was - s.nerves == 27 || was - s.nerves == 28, "восемь студентов стоят нервов: " + (was - s.nerves)); s.nerves = 1; Strain(5); Must(over && s.nerves == 0, "нервы кончились"); over = false;
            // вечер
            pauses++; canAct = false; ClearDocuments(); cur = null; HideStudent(); CalmDown(); Quiet(); shiftOn = false; s = new SaveState { day = 8, money = 7000, nerves = 60 }; StartCoroutine(SummaryScreen()); yield return new WaitForSeconds(1); yield return Shot("shop");
            string[] prices = { "900 ₽", "700 ₽", "800 ₽", "2200 ₽" }; int money = s.money; foreach (var pr in prices) { Click(Find(screenPanel, pr), "купить за " + pr); yield return null; yield return null; } Must(s.upWork && s.upVariant && s.upGroup && s.upAnswers && s.money == money - 4600, "четыре улучшения куплены, денег " + s.money);
            foreach (var pr in new[] { "90 ₽", "170 ₽", "330 ₽", "260 ₽" }) for (int i = 0; i < 2; i++) { Click(Find(screenPanel, pr), "расходник " + pr); yield return null; yield return null; } Must(s.tea == 3 && s.choco == 3 && s.drops == 2 && s.plugs == 2 && s.money == 700, "расходники куплены: " + s.tea + s.choco + s.drops + s.plugs + ", денег " + s.money); yield return Shot("shop_after"); next = true; yield return new WaitForSeconds(1.2f);
            // газеты двух недель
            for (int d = 1; d <= Content.Days + 1; d++) { s = new SaveState { day = d, press = d == 11 ? 2 : 0, tail = 1, egorDay = -1, assistDay = -1, maskDay = -1, flirtDay = -1 }; s.notes.Add("ПН 14. Приказ подписан."); if (d > 4) { s.proofs.AddRange(new[] { "paper", "photos", "krug", "form", "book" }); s.evidence = 5; s.woken.AddRange(new[] { "Дежавин", "Нечаева", "Копиркин", "Шпорин" }); } next = false; StartCoroutine(BriefingScreen()); yield return new WaitForSeconds(.9f); yield return Shot("paper" + d); next = true; yield return new WaitForSeconds(.9f); }
            Log("ГОТОВО"); PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.DeleteKey(TutorialKey); PlayerPrefs.Save(); Application.Quit();
        }
        Verdict got; IEnumerator OfferAside() { yield return FlirtOffer(); got = verdict; verdict = Verdict.None; }   // приём за столом бота этого решения не видит
        // ---------------------------------------------------------------- главный сюжет: приказ, архив, Круглов, финал и снова понедельник
        GameObject TopAt(Vector2 screen) { var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = screen }; var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); UnityEngine.EventSystems.EventSystem.current.RaycastAll(ev, hits); return hits.Count > 0 ? hits[0].gameObject : null; }
        IEnumerator DragFlyer(Vector2 from, Vector2 to)
        {
            var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = from }; var o = TopAt(from); var f = o ? o.GetComponentInParent<Flyer>() : null; if (!f) { Must(false, "под мышью буклет"); yield break; }
            f.OnPointerDown(ev); for (int i = 1; i <= 6; i++) { ev.position = Vector2.Lerp(from, to, i / 6f); f.OnDrag(ev); yield return null; } if (shot % 7 == 0) yield return Shot("flyer_held"); f.OnPointerUp(ev); yield return null;
        }
        /// <summary>Гости: Белых, Любомир Теодорович с настоящим перетаскиванием буклетов, Су Ло Янов и форточка.</summary>
        IEnumerator GuestsBot()
        {
            string file = Path.Combine(shots, "errors.txt"); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(file, m + "\n" + st + "\n"); };
            yield return Until(() => Screen_("ЗАЧЁТКУ,"), "титул"); s = new SaveState { day = 4, egorDay = -1, assistDay = -1, maskDay = -1, flirtDay = -1, hired = true, jokeDay = 4, flyerDay = 4, smellDay = 4 }; next = true;
            yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); yield return Shot("news"); Click(Find(screenPanel, "Впустить"), "впустить"); yield return Until(() => canAct && pauses == 0, "студент у стола"); Quiet();
            Must(jokeAt > 0 && flyersAt > 0 && queue.Count(q => q.student != null && q.student.smelly) == 1, "все трое в плане дня"); jokeAt = flyersAt = -1;
            // расписание визитов на две недели
            int bad = 0; for (int i = 0; i < 300; i++) { var keep = s; s = new SaveState(); int j = 0, f = 0, y = 0; for (s.day = 1; s.day <= Content.Days; s.day++) { PlanGuests(); if (s.jokeDay == s.day) j++; if (s.flyerDay == s.day) f++; if (s.smellDay == s.day) y++; if (s.day == 1 && j + f + y > 0) bad++; } if (j < 3 || j > 6 || f < 2 || f > 4 || y < 2 || y > 3) bad++; s = keep; } Must(bad == 0, "визиты по расписанию, сбоев " + bad);
            pauses++; canAct = false; ClearDocuments(); HideStudent(); cur = null;
            // анекдоты
            for (int k = 0; k < 3; k++)
            {
                s.nerves = 50; float c0 = clock; int left = s.jokes; StartCoroutine(StoryScene("joke")); int lines = 0;
                yield return Until(() => { if (storyPanel && storyOptions && storyOptions.GetComponentsInChildren<Button>().Length == 1) { lines++; advance = true; storyOptions.GetComponentInChildren<Button>().onClick.Invoke(); } return storyPanel && storyOptions && storyOptions.GetComponentsInChildren<Button>().Length == 3; }, "анекдот " + k);
                yield return Shot("joke" + k); if (k == 0) Must(Mathf.Abs(student.rectTransform.anchoredPosition.y + StudentY + 76) < 1, "Белых ниже остальных"); var bs = storyOptions.GetComponentsInChildren<Button>(); Click(bs[k], "ответ " + k); yield return new WaitForSeconds(.4f); Must(s.nerves == (k == 0 ? 55 : k == 1 ? 48 : 50), "нервы после анекдота " + s.nerves);
                yield return Until(() => { if (storyPanel && storyOptions && storyOptions.GetComponentsInChildren<Button>().Length == 1) storyOptions.GetComponentInChildren<Button>().onClick.Invoke(); return !storyPanel || !storyPanel.gameObject.activeSelf; }, "ушёл"); Must(s.jokes != left && low == 0, "один анекдот за раз");
            }
            // дед с буклетами
            StartCoroutine(StoryScene("flyers")); yield return Until(() => { if (storyOptions && storyOptions.GetComponentsInChildren<Button>().Length == 1) storyOptions.GetComponentInChildren<Button>().onClick.Invoke(); return storyOptions && storyOptions.GetComponentsInChildren<Button>().Length == 3; }, "Любомир Теодорович"); yield return Shot("lubomir");
            Click(storyOptions.GetComponentsInChildren<Button>()[2], "что есть"); yield return Until(() => { if (storyOptions && storyOptions.GetComponentsInChildren<Button>().Length == 1) storyOptions.GetComponentInChildren<Button>().onClick.Invoke(); return !storyPanel || !storyPanel.gameObject.activeSelf; }, "ушёл"); Must(flyersWait == 15, "буклетов " + flyersWait);
            pauses = 0; cur = gen0.MakeStudent(4, new Flaw[0]); ShowStudent(cur); LayDocuments(cur); s.nerves = 50; bool rained = false; StartCoroutine(Rain(() => rained = true)); yield return new WaitForSeconds(3.2f); yield return Shot("flyers_all");
            int open = 0; for (int x = 0; x < 24; x++) for (int y = 0; y < 14; y++) { var o = TopAt(new Vector2((x + .5f) / 24 * Screen.width, (y + .5f) / 14 * Screen.height)); if (!o || !o.GetComponentInParent<Flyer>()) open++; } Must(open <= 3, "экран закрыт целиком, просветов " + open + " из 336");
            foreach (var b in stamps) Must(TopAt(((RectTransform)b.transform).TransformPoint(((RectTransform)b.transform).rect.center)).GetComponentInParent<Flyer>(), "печать под буклетом");
            Vector2 binS = bin.transform.position; int n0 = flyers.Count; yield return DragFlyer(new Vector2(Screen.width * .5f, Screen.height * .55f), new Vector2(Screen.width * .2f, Screen.height * .7f)); Must(flyers.Count == n0, "мимо корзины не считается"); yield return new WaitForSeconds(.3f); yield return Shot("flyers_moved");
            float c1 = clock; int guard = 0; while (flyers.Count > 0 && guard++ < 60) { var f = flyers[flyers.Count - 1]; f.transform.SetAsLastSibling(); yield return DragFlyer(f.transform.position, binS); if (flyers.Count == 7) yield return Shot("flyers_half"); }
            Must(flyers.Count == 0, "все в корзине"); yield return Until(() => rained, "приём продолжается"); Must(s.nerves >= 53 && !flyersLayer && clock > c1, "экран чистый, нервы " + s.nerves); yield return Shot("flyers_done");
            // Су Ло Янов
            ClearDocuments(); cur = gen0.MakeSmelly(4); verdict = Verdict.None; ShowStudent(cur); yield return SlideStudent(-420, 0, .3f); ShowHands(cur); LayDocuments(cur); canAct = true; RefreshActions(); StudentSays(cur.lines[0]); RefreshBook(BookPage.Answers); yield return new WaitForSeconds(1.5f);
            Must(desk.GetComponentsInChildren<Blur>().Length > 10, "буквы плывут"); yield return Until(() => SmellPower > .97f, "самое сильное"); yield return Shot("smell_max"); yield return Until(() => SmellPower < .25f, "самое слабое"); yield return Shot("smell_min");
            var window = scene.GetComponentsInChildren<Button>().First(b => Mathf.Abs(((RectTransform)b.transform).anchoredPosition.x - 850) < 1 && Mathf.Abs(((RectTransform)b.transform).sizeDelta.x - 208) < 1); Click(window, "окно"); Must(SmellPower < .13f, "проветрили"); yield return new WaitForSeconds(.3f); yield return Shot("smell_aired"); AskQuestion(0); yield return new WaitForSeconds(.3f); Must(cur.AsksLeft == 2, "вопрос задаётся");
            Click(stamps[(int)cur.Expected - 1], "печать"); Must(verdict == cur.Expected, "печать работает"); yield return Until(() => cur == null, "Су Ло Янов ушёл"); yield return null; yield return null; Must(desk.GetComponentsInChildren<Blur>(true).Length == 0 && wisps.Count == 0, "ушёл — всё читается"); yield return Shot("smell_gone"); yield return Until(() => canAct || storyPanel || choicePanel || ragWanted, "очередь идёт дальше"); if (choicePanel) { choice = 1; yield return new WaitForSeconds(2); }
            // лицо декана до и после разоблачения
            pauses++; ClearDocuments(); cur = null; OpenStory(root, 0, SceneH, SceneW, ConsoleH); yield return Enter("dean"); yield return Shot("dean_kind"); yield return Enter("deanbad"); yield return Shot("dean_bad"); CloseStory();
            Log("ГОТОВО"); PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.Save(); Application.Quit();
        }
        Generator gen0 = new Generator(77);
        IEnumerator Rain(System.Action done) { int n = flyersWait; flyersWait = 0; yield return FlyerRain(n); done(); }
        IEnumerator CycleBot()
        {
            string file = Path.Combine(shots, "errors.txt"); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(file, m + "\n" + st + "\n"); };
            PlayerPrefs.DeleteKey(CyclesKey); PlayerPrefs.DeleteKey(GalleryKey); yield return Until(() => Screen_("ЗАЧЁТКУ,"), "титул"); Must(Cycles == 0, "первый круг");
            s = NewWeek(1); s.egorDay = 12; s.assistDay = 12; s.maskDay = s.flirtDay = -1; next = true; yield return Until(() => Screen_("ПРИКАЗ"), "приказ"); yield return Shot("order"); var go = Find(screenPanel, "Расписаться и"); Click(go, "расписаться"); yield return null; Must(!go.interactable, "второй раз не подписать"); yield return new WaitForSeconds(.5f); yield return Shot("signed");
            yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); Must(HasSave && JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(SaveKey)).hired, "приказ сохранён"); yield return Shot("news1"); Click(Find(screenPanel, "Впустить"), "впустить"); yield return Until(() => canAct && pauses == 0, "студент у стола"); Quiet();
            pauses++; canAct = false;   // приём за столом стоит, дальше каждая часть отдельно
            for (int d = 2; d <= Content.Days; d++)
            {
                s.day = d; var g = new Generator(40 + d); queue = g.BuildDay(d); var a = queue.First(q => q.student != null && q.student.archive != null).student; FillSheet(false); HideStudent(); cur = a; ShowStudent(a); LayDocuments(a); ShowHands(a); StudentSays(a.lines[0]); yield return new WaitForSeconds(1.5f);
                Must(archive && Around(0, archive).yMax <= Around(0, detectorText).yMin + 1, "листок не закрывает детектор"); yield return Shot("archive" + d);
                int b = s.breaks, o = s.obeyed, m0 = s.money, st0 = s.strikes; Judge(a, a.Expected); Must(s.breaks == b + 1 && s.money > m0, "вопреки архиву"); yield return new WaitForSeconds(.2f); yield return Shot("glitch" + d); m0 = s.money;
                Judge(a, a.script); Must(s.obeyed == o + 1 && s.money > m0 && s.strikes == st0, "как в архиве"); if (d == 3) yield return Shot("obeyed"); yield return new WaitForSeconds(1);
            }
            Must(s.doublesPassed == 2, "двойники по плану посчитаны"); ClearDocuments(); cur = null; HideStudent(); s.breaks = 8; s.obeyed = 0;
            s.day = 3; lastHello = null; echoed = false; dayServed = 2; var plain = new Generator(3).MakeStudent(3, new Flaw[0]); Must(Greeting(plain, "первое") == "первое" && Greeting(plain, "второе") == "первое" && Greeting(plain, "третье") == "третье", "эхо одно в день");
            s.day = 1; s.cycle = 1; yield return Scene_("krug1", "слово в слово", "krug1"); s.day = 3; int ev = s.evidence; yield return Scene_("vera3", "Я это помню", "vera3"); Must(s.vera == 3 && s.evidence == ev + 1 && s.proofs.Contains("paper"), "Вера поверила");
            s.day = 2; yield return Scene_("archive2", "ответственным", "archive2"); s.day = 3; yield return Scene_("krug3", "Договорить", "krug3"); Must(s.krug == 2, "Круглов сбился");
            s.day = 6; yield return Scene_("krug6", "Вспомните", "krug6"); Must(s.proofs.Contains("krug"), "стакан у вас"); s.day = 11; yield return Scene_("dean11", "Круглова", "dean11");
            s.day = Content.Days + 1; s.dean = 4; s.spare = 2; s.suit = true; s.fox = 4; s.vera = 3; s.bleach = true; s.proofs.Clear(); s.proofs.AddRange(new[] { "paper", "krug", "form" }); s.evidence = 3; ResetShiftFor13();
            foreach (var f in new[] { "Вписать обратно|break|3", "позвать Лиса|all|3", "Вычеркнуть себя|vacancy|0", "Забрать|author|3", "Уступить|swap|0", "Подписать|hundred|0", "Подписать|loop|3", "Согласиться|face|0", "Надеть|wolf|3", "Отложить|few|1", "Отложить|home|0" }) { var w = f.Split('|'); s.ending = ""; s.passed = int.Parse(w[2]); s.breaks = w[1] == "hundred" ? 0 : 5; s.doublesPassed = 0; yield return Scene_("finale", w[0], "fin_" + w[1]); Must(s.ending == w[1], "финал " + w[1] + ": " + s.ending); }
            s.ending = "break"; PlayerPrefs.SetInt(CyclesKey, 4); StartCoroutine(EndingScreen()); yield return new WaitForSeconds(1.2f); Must(Cycles == 0, "сломанный сценарий обнуляет круг"); yield return Shot("end_break"); next = true; yield return new WaitForSeconds(1.2f);
            foreach (var e in new[] { "few", "vacancy", "author", "swap", "hundred", "all", "wolf", "face", "clean", "faceless" }) { s.ending = e; StartCoroutine(EndingScreen()); yield return new WaitForSeconds(1.2f); yield return Shot("end_" + e); next = true; yield return new WaitForSeconds(1.2f); }
            Must(Cycles == 1, "круг считается: " + Cycles); shiftOn = false; s.ending = "loop"; s.mode = 2; StopAllCoroutinesButBot(); over = false; StartCoroutine(AgainWeek()); yield return Until(() => Screen_("НОВЫЙ УЧЕБНЫЙ"), "концовка круга"); yield return Shot("end_loop"); Click(Find(screenPanel, "Снова понедельник"), "снова");
            yield return Until(() => Screen_("ПРИКАЗ"), "снова приказ"); Must(s.cycle == 2 && s.day == 1 && s.mode == 2 && s.evidence == 0, "неделя с начала, круг " + s.cycle); yield return Shot("order_again");
            Log("ГОТОВО"); foreach (var k in new[] { GalleryKey, CyclesKey, SaveKey, TutorialKey }) PlayerPrefs.DeleteKey(k); PlayerPrefs.Save(); Application.Quit();
        }
        void ResetShiftFor13() { queue.Clear(); ClearDocuments(); cur = null; HideStudent(); }
        void StopAllCoroutinesButBot() { foreach (var c in mids) StopCoroutine(c); mids.Clear(); }
        /// <summary>Как в Start(): после концовки сразу новая неделя.</summary>
        IEnumerator AgainWeek() { yield return EndingScreen(); if (again) { again = false; yield return Week(); } }
        IEnumerator NewBot()
        {
            string file = Path.Combine(shots, "errors.txt"); Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(file, m + "\n" + st + "\n"); };
            yield return Until(() => Screen_("ЗАЧЁТКУ,"), "титул");
            s = new SaveState { day = 4, money = 3000, nerves = 70, egorDay = 4, assistDay = 4, envelopes = 2, dirty = 2100, egorFound = 5 }; next = true;
            yield return Until(() => Screen_("ВЕСТНИК"), "вестник"); Must(EgorDay && AssistDay, "Егор и ассистент сегодня"); yield return Shot("news"); Click(Find(screenPanel, "Впустить"), "впустить");
            Time.timeScale = 6; yield return Talk_(null, "morning", () => canAct && pauses == 0); foreach (var c in mids) StopCoroutine(c); mids.Clear();
            Must(assistNote && assistTotal > 0, "ассистент оставил замечания: " + assistTotal); yield return new WaitForSeconds(1); yield return Shot("assistant"); assistRight = assistTotal = 0; for (int i = 0; i < 400; i++) AssistMarks(cur); Must(assistRight * 100 / assistTotal > 73 && assistRight * 100 / assistTotal < 87, "ассистент прав в " + assistRight * 100 / assistTotal + "% случаев"); assistRight = 1; assistTotal = 2;
            strain = -100000; thoughtAt = float.MaxValue;   // дальше нервы считаем точно
            // половина платы и долг
            int was = s.money; Judge(cur, cur.Expected); Must(s.money - was == Pay / 2 && s.egorDebt == Pay / 2, "плата половинная: +" + (s.money - was) + ", долг " + s.egorDebt);
                        // иностранец у стола
            var real = cur; if (path == "new") {
            var gen = new Generator(5); gen.BuildDay(4); int k = 0;
            foreach (var fl in new[] { new Flaw[0], new[] { Flaw.AiWork }, new Flaw[0] })
            {
                cur = gen.MakeStudent(4, fl, true); cur.accent = k; ShowStudent(cur); LayDocuments(cur); AssistMarks(cur); StudentSays(PickLine(Content.HelloForeign)); canAct = true; RefreshActions(); yield return new WaitForSeconds(2.2f); AskQuestion(0); yield return new WaitForSeconds(1.5f); yield return Shot("foreign" + k++);
            }
            // лупа: глаза, рот, руки, ухо, фото; двойное стекло; убрать и взять
            s.maskDay = 9; cur = gen.MakeStudent(4, new[] { Flaw.Double }); cur.eyes = EyesState.Odd; cur.teeth = TeethState.Odd; cur.hands = HandsState.Odd; cur.earpiece = true; ShowStudent(cur); ShowHands(cur); LayDocuments(cur); RefreshActions(); yield return new WaitForSeconds(1);
            s.upLoupe = false; string[] zn = { "eyes", "eyes", "teeth", "hands", "face", "photo" }; float phx = Around(0, photoPic).center.x, phy = Around(0, photoPic).center.y; Vector2[] zp = { new Vector2(500, 254), new Vector2(544, 254), new Vector2(544, 362), new Vector2(544, 596), new Vector2(640, 270), new Vector2(phx, phy) };
            for (int z = 0; z < zn.Length; z++) { fakePointer = zp[z]; yield return new WaitForSeconds(.5f); Must(lensZone == zn[z] && lens.gameObject.activeSelf, "лупа над " + zn[z] + ": " + lensZone); yield return Shot("lens_" + zn[z]); }
            s.upLoupe = true; yield return null; yield return null; Must(twinClip.gameObject.activeSelf, "двойное стекло"); yield return Shot("lens_twin"); fakePointer = new Vector2(600, 150); yield return null; yield return null; yield return Shot("lens_twin2");
            Click(lensButton, "лупа"); yield return null; yield return null; Must(!lens.gameObject.activeSelf, "лупа убрана"); Click(lensButton, "лупа"); yield return null; yield return null; Must(lens.gameObject.activeSelf, "лупа снова в руке");
            work.SetAsLastSibling(); work.anchoredPosition = new Vector2(12, -12); fakePointer = zp[5]; yield return null; yield return null; Must(lensZone == "", "фото под рефератом в лупу не видно"); s.upLoupe = false;
            // карантин
            s.maskDay = 4; for (int k2 = 0; k2 < 3; k2++) { cur = gen.MakeStudent(4, new Flaw[0]); cur.mask = k2; ShowStudent(cur); ShowHands(cur); LayDocuments(cur); RefreshActions(); fakePointer = new Vector2(1500, 900); yield return new WaitForSeconds(.6f); if (k2 == 0) yield return Shot("mask"); fakePointer = zp[2]; yield return new WaitForSeconds(.3f); Must(lensZone == "face", "под маской рта не видно"); if (k2 == 1) yield return Shot("mask_lens"); Click(maskButton, "снять маску"); yield return new WaitForSeconds(.5f); Must(cur.maskDown && lensZone == "teeth" && !maskButton.interactable, "маска снята"); fakePointer = new Vector2(1500, 900); yield return null; yield return null; if (k2 != 1) yield return Shot("mask_down"); } s.maskDay = 9; RefreshActions();
            // странности: замечена каждая, одна пропущена
            foreach (Quirk qk in AllQuirks)
            {
                s.nerves = 50; int q0 = s.noticed; mids.Add(StartCoroutine(Strange(qk))); yield return new WaitForSeconds(1.5f); Must(quirk == qk, "странность " + qk); yield return Shot("quirk_" + qk);
                Component at = qk == Quirk.Mug ? mug.GetComponents<Button>().First(x => { x.onClick.Invoke(); return quirk == Quirk.None; }) : qk == Quirk.Name ? rows_.GetComponentsInChildren<Button>().First(x => { x.onClick.Invoke(); return quirk == Quirk.None; }) : scene.GetComponentsInChildren<Button>().First(x => { x.onClick.Invoke(); return quirk == Quirk.None; });
                Must(s.noticed == q0 + 1 && s.nerves == 54, qk + " замечена: нервы " + s.nerves); if (qk != Quirk.Name) { SetQuirk(qk); Click(at, "место " + qk); Must(quirk == Quirk.None, qk + ": щелчок попадает"); }
            }
            s.nerves = 50; int m0 = s.missed; Time.timeScale = 12; yield return Strange(Quirk.Clock); Time.timeScale = 1; Must(s.missed == m0 + 1 && s.nerves == 43 && quirk == Quirk.None, "пропущена: нервы " + s.nerves); Click(mug.GetComponent<Button>(), "кружка"); Must(s.nerves == 43, "обычная вещь ничего не меняет");
            // студентка с комплиментами: три ответа
            for (int f = 0; f < 3; f++)
            {
                cur = gen.MakeFlirt(4); verdict = Verdict.None; canAct = true; ShowStudent(cur); ShowHands(cur); LayDocuments(cur); RefreshActions(); StudentSays(cur.lines[0]); yield return new WaitForSeconds(1.8f); if (f == 0) { AskQuestion(0); AskQuestion(1); yield return new WaitForSeconds(1.8f); yield return Shot("flirt"); }
                got = Verdict.None; if (f == 2) Click(stamps[1], "незачёт"); else StartCoroutine(OfferAside()); yield return Until(() => choicePanel, "предложила кофе"); if (f == 0) yield return Shot("flirt_choice"); choice = f; yield return new WaitForSeconds(.6f);
                Must(f == 0 ? got == Verdict.Pass && cur.Expected == Verdict.Fail : f == 1 ? got == Verdict.Fail : verdict == Verdict.None && canAct && cur.Expected == Verdict.Pass && cur.asked.All(x => !x.done), "ответ " + f + ": " + got); if (f == 2) yield return Shot("flirt_ready");
            }
            verdict = Verdict.None; cur = gen.MakeStudent(4, new Flaw[0]); ShowStudent(cur); LayDocuments(cur); canAct = true; RefreshActions();
            // темнота: после неё что-то меняется
            fakePointer = new Vector2(700, 700); StartMid(MidEvent.Blackout); Time.timeScale = 6; yield return Until(() => blackout, "темнота"); Time.timeScale = 1; yield return new WaitForSeconds(1); yield return Shot("dark"); fakePointer = new Vector2(260, 240); yield return new WaitForSeconds(.2f); for (int i = 0; i < 3; i++) { Click(fuse, "щиток"); yield return null; } yield return new WaitForSeconds(.4f); Must(!blackout && quirk != Quirk.None, "свет, и что-то не так: " + quirk); LookAt(quirk);
            // звонок
            StartMid(MidEvent.PhoneOdd); Time.timeScale = 4; yield return Until(() => phone.transform.localRotation != Quaternion.identity, "звонок"); phoneAnswered = true; yield return Until(() => choicePanel, "взяли трубку"); Time.timeScale = 1; yield return Shot("oddcall"); choice = 1; yield return new WaitForSeconds(.5f);
            s.nerves = 14; RefreshStatus(); yield return new WaitForSeconds(.4f); yield return Shot("panic"); s.nerves = 70; RefreshStatus();
            } else {
            // полиция: четыре исхода
            ClearDocuments(); cur = null; HideStudent(); fakePointer = null;
            s.money = 5000; int kick = Kickback; s.corruption = 2; yield return Scene_("police", "откат", "police"); Must(s.envelopes == 0 && s.money == 5000 - kick && s.kickbacks == 1 && s.corruption == 2, "откат " + kick);
            s.envelopes = 2; s.dirty = 2100; Must(Kickback > kick, "второй откат дороже: " + Kickback); int fine = OfficialFine; s.money = 5000; yield return Scene_("police", "Заплатить штраф", null); Must(s.envelopes == 0 && s.money == 5000 - fine && s.corruption == 0, "штраф " + fine);
            s.envelopes = 1; s.dirty = 900; s.money = 100; yield return Scene_("police", "Отдать всё", "police_poor"); Must(s.envelopes == 0 && s.money == 0, "отдали всё");
            int caught = 0, lucky = 0; for (int i = 0; i < 6; i++) { s.envelopes = 3; s.dirty = 900; s.money = 5000; s.strikes = 0; s.nerves = 80; yield return Scene_("police", "отрицать", null); if (s.strikes == 1 && s.money == 5000 - Round50(OfficialFineFor(900) * 1.3f)) caught++; else if (s.strikes == 0 && s.money == 5000) lucky++; } Must(caught + lucky == 6, "отрицание: попались " + caught + ", пронесло " + lucky);
            // папка: лежит на столе, находится, три исхода с Егором, потом долг
            s.day = 5; Must(FolderDay && !EgorDay, "день находки"); s.egorDebt = 1000; s.nerves = 40; s.money = 0; LayFolder(); cur = real; ShowStudent(cur); LayDocuments(cur); yield return new WaitForSeconds(1); yield return Shot("folder"); Click(folder.GetComponent<Button>(), "папка"); yield return new WaitForSeconds(.4f); Must(egorComes && !folder, "папка найдена"); yield return Shot("found"); ClearDocuments(); cur = null; HideStudent();
            yield return Scene_("egor2", "Отчитать", "egor"); Must(s.egorState == 2 && s.money == 1300 && s.nerves == 52 && s.egorHelp == 0, "отчитали: деньги " + s.money + ", нервы " + s.nerves);
            s.egorState = 1; s.egorDebt = 1000; s.money = 0; int pr = s.principle; yield return Scene_("egor2", "от руки", null); Must(s.egorState == 2 && s.money == 1700 && s.principle == pr + 1, "переписал: деньги " + s.money);
            s.egorState = 1; s.egorDebt = 1000; s.money = 0; yield return Scene_("egor2", "креветок", null); Must(s.egorState == 2 && s.money == 1300 && s.egorHelp == 1 && egorHelpIn == 2, "простили: деньги " + s.money + ", долг " + s.egorHelp);
            s.strikes = 2; bool came = false; System.Func<IEnumerator> next2 = () => Then_(() => came = true); StartCoroutine(next2()); Time.timeScale = 6; yield return Talk_(null, "egor_help", () => came); Must(s.strikes == 1 && s.egorHelp == 0, "потерял выговор, осталось " + s.strikes);
            s.strikes = 0; s.money = 0; yield return Scene_("egor3", null, null); Must(s.money == 600, "скинулись на чай"); Must(JsonUtility.FromJson<SaveState>("{\"day\":3}").egorHelp == 0, "старое сохранение читается");
            // чужие фото рядом с живыми лицами: верхние два ряда чужие, нижний ряд свои
            var gen = new Generator(5); gen.BuildDay(4); var sheetOf = Ui.Img(root, null, 0, 0, 1920, 1080, Ui.Hex(0x8a8468)).transform;
            for (int i = 0; i < 18; i++) { var st = gen.MakeStudent(4, i < 12 ? new[] { Flaw.Impostor } : new Flaw[0]); Must((st.look.PermanentDifferences(st.photo) >= 7) == i < 12, "фото " + i); float px = i % 6 * 318 + 10, py = i / 6 * 356 + 8; Ui.Raw(sheetOf, "a", Keep(Portrait.Bust(st.look, FaceMode.Idle, false)), px - 40, py, 240, 280); Ui.Raw(sheetOf, "b", Keep(Portrait.Photo(st.photo)), px + 160, py + 40, 144, 180); }
            yield return Shot("faces"); Destroy(sheetOf.gameObject); foreach (var card4 in new[] { new Generator(9).BuildDay(4).First(q => q.student != null && q.student.gosha).student, real }) { cur = card4; ShowStudent(cur); LayDocuments(cur); yield return new WaitForSeconds(1); yield return Shot(card4.gosha ? "library" : "student_card"); } ClearDocuments(); cur = null; HideStudent();
            yield return Scene_("assist2", "Незачёт", "assist2");
            foreach (int d in new[] { 3, 8, 10 }) { s.day = d; bool done = false; System.Func<IEnumerator> night = () => Night_(() => done = true); StartCoroutine(night()); Time.timeScale = 6; yield return Talk_(null, "dream" + d, () => done); }
            // план недели для нового и старого сохранения
            int badPlans = 0; for (int i = 0; i < 400; i++) { int from = 1 + i % Content.Days; s = new SaveState { day = from }; int lost = 0, half = 0, help = 0, found = 0; for (; s.day <= Content.Days; s.day++) { PlanWeek(); if (EgorDay) { lost++; half = s.day; } if (AssistDay) { help++; if (s.day == half) badPlans++; } if (FolderDay) { found++; s.egorState = 2; if (s.day <= half) badPlans++; } } if (lost != (from < Content.Days ? 1 : 0) || found != lost || help != 1) badPlans++; } Must(badPlans == 0, "план недели, плохих " + badPlans);
            badPlans = 0; for (int i = 0; i < 100; i++) { s = new SaveState { endless = true, day = Content.Days }; int lost = 0, found = 0, help = 0; for (; s.wave <= 40; s.wave++) { PlanWeek(); if (EgorDay) lost++; if (AssistDay) help++; if (FolderDay) { found++; s.egorState = 2; } } if (lost < 5 || lost - found > 1 || help < 8) badPlans++; } Must(badPlans == 0, "план бесконечной субботы, плохих " + badPlans);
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
        int clicks, lowest = 100, eaten, thoughtsGone; string path = "";
        static readonly System.Collections.Generic.Dictionary<string, string> Paths = new System.Collections.Generic.Dictionary<string, string> {
            { "", "" }, { "endless", "" },
            { "wolf", "Оставьте мне|Опустить|Чем вам|Взять костюм|Надеть костюм|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "all", "двадцать девятого|Оставьте мне|Оставьте снимки|стакан. Вспомните|мелкий шрифт|Опустить|ободок|Взять костюм|Соберите копии|Объявление|помните доцента|Позвонить Вере|позвать Лиса|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "few", "Спрячьте|Сделать вид|после защиты|Выспаться|Это опасно|Кыш|Погоду|Повесьте обратно|распишусь|спросите меня|ещё приметы|что вы о нём знаете|Лечь пораньше|Отложить ручку|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "face", "Вопросов нет|сообщить декану|передам их|Подписать не глядя|как записано|Показать ему|подумаю над|Согласиться на|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "clean", "Совпадение|Замахнуться|Взять тряпку (|хлорке|с хлоркой|на дачу|Почему именно|Шпаргалка есть|бюро знакомств|только через деканат|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "faceless", "Совпадение|Допустим|Взять тряпку|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "plain", "Оставьте мне|Допустим|Лечь пораньше|Идите домой|Отложить ручку|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "tails", "Оставьте мне|Допустим|Отложить ручку|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "loop", "Совпадение|Спрячьте|Подписать. Как|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "break", "Я это помню|слово в слово|Оставьте снимки|стакан. Вспомните|мелкий шрифт|помните доцента|Соберите копии|Вписать обратно|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "vacancy", "Оставьте мне|Оставьте снимки|стакан. Вспомните|мелкий шрифт|Вычеркнуть себя|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "swap", "Оставьте мне|А чего хотите|Уступить стул|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "hundred", "Совпадение|Спрячьте|как записано|Погоду|Подписать. Как|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" },
            { "author", "Вопросов нет|сообщить декану|Подписать не глядя|подумаю над|Забрать у декана|Выпустить|Оставить пальто|сдадите свой хвост|Зачёт, Аристарх|Оставьте рисунок|Митин рисунок" } };
        /// <summary>Чем ответить декану на защите: номер верного ответа, а если улики нет, то последний, своими словами.</summary>
        int RightAnswer(Button[] bs)
        {
            if (cur == null || !rival) return -1; string t = storyText.text;
            foreach (var x in Content.Theses) if (Fill(x.paper.say, cur) == t) return int.Parse(x.paper.proofs[0]);
            foreach (var o in Content.YearObjections) if (o.say == t) { for (int i = 0; i < bs.Length; i++) foreach (var p in o.proofs) if (Ui.Label(bs[i]).text.EndsWith(Content.ProofNames[p])) return i; return bs.Length - 1; }
            return -1;
        }
        static readonly string[] Losers = { "face", "faceless", "plain", "tails", "vacancy", "hundred" };
        bool WantsStamp { get { return !Losers.Contains(path) && (path != "few" || s.passed == 0) && mode == "good"; } }
        IEnumerator BotStory(System.Collections.Generic.HashSet<string> seen, float fast)
        {
            var bs = storyOptions.GetComponentsInChildren<Button>(); if (bs.Length == 0) yield break;
            if (bs.Length == 1) { bool last = Final && (path == "" || path == "break"), shoot = (path == "all" || path == "tails" || path == "break" || last) && (storyWho.text != "" || last) && seen.Add("line" + s.day + actor + (last ? storyText.text : "")); if (shoot) { Time.timeScale = 1; yield return new WaitForSecondsRealtime(.15f); yield return Shot("line_" + actor); Time.timeScale = fast; } if (bs[0]) Click(bs[0], "дальше"); yield return null; yield break; }
            Button want = null; foreach (var key in (Paths[path] + "|Посмеяться из|Оставьте один|По кофейку|ещё не приходил|принимал зачёты|Договорить|Начните прямо|Вспомните|мелкий шрифт|Оставьте снимки|Оставьте мне|Дорисовать|точно приеду|Помахать|Выписать всех|как сдадут|вашим руководителем|Опустить|Чем вам|А чего хотите|Сорок три|Сначала защита|останусь человеком|Соберите копии|Повторить|Хорошо. Но решаю|Отчитать|Поставить зачёт за|потерять двести|Отложить ручку|Подписать. Как").Split('|')) { foreach (var b in bs) if (key != "" && Ui.Label(b).text.Contains(key)) { want = b; break; } if (want) break; }
            int right = RightAnswer(bs); if (right >= 0) want = bs[mode == "good" ? right : (right + 1) % bs.Length]; if (!want) { want = bs[0]; if (path != "") Log("нет ответа для: " + storyText.text); }
            if ((path == "all" || path == "break" || path == "author" || path == "swap" || path == "hundred" || path == "vacancy" || path == "face" || Final) && seen.Add("pick" + storyText.text)) { Time.timeScale = 1; yield return null; yield return Shot("pick" + s.day + "_" + actor); Time.timeScale = fast; }
            Log("  д" + s.day + " " + Ui.Label(want).text); Click(want, "ответ"); yield return null; yield return null;
        }
        IEnumerator Bot()
        {
            Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(Path.Combine(shots, "errors.txt"), m + "\n" + st + "\n"); };
            bool good = mode == "good"; if (path != "") { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 150; } float fast = path != "" ? 50 : good ? 6 : 10;
            yield return new WaitForSecondsRealtime(1.2f);
            if (good && path == "") { yield return Shot("title"); Unlock("СТЕПНОЙ ВОЛК"); Unlock("УВОЛЕНЫ"); ShowGallery(screenPanel); yield return Shot("gallery"); ShowSettings(screenPanel); yield return Shot("settings"); ShowModes(screenPanel, false); yield return Shot("modes"); }
            s = new SaveState { cycle = path == "break" ? 1 : 0 }; int askDay = int.Parse(System.Environment.GetEnvironmentVariable("ZDAY") ?? "1"), stopDay = int.Parse(System.Environment.GetEnvironmentVariable("ZSTOP") ?? "99"); s.upLoupe = good && askDay > 2; if (!good) s.money = 9000; s.day = askDay; if (askDay > Content.Days) { s.proofs.AddRange(new[] { "paper", "photos", "krug", "form", "book" }); s.evidence = 5; s.woken.AddRange(new[] { "Дежавин", "Пустовалов", "Нечаева", "Шпорин" }); s.tail = 4; s.fox = 3; s.suit = true; } if (path == "" && good) { if (askDay == 2) { s.egorDay = 2; s.egorFound = 6; s.assistDay = 9; } if (askDay == 3) { s.assistDay = 3; s.egorDay = 6; } if (askDay == 5) { s.egorDay = 4; s.egorState = 1; s.egorFound = 5; s.egorDebt = 900; s.envelopes = 1; s.dirty = 900; } } if (path == "endless") { s.endless = true; s.day = Content.Days; s.mode = 2; } next = true;
            var seen = new System.Collections.Generic.HashSet<string>();
            float t0 = Time.realtimeSinceStartup; Student doneFor = null; int lastDay = 0; bool finished = false;
            while (Time.realtimeSinceStartup - t0 < 230)
            {
                yield return null; if (path == "tails") s.corruption = 1; if (path == "all" && s.maskDay != 2) s.maskDay = 2; if (path == "wolf" && s.maskDay != 5) s.maskDay = 5; if (path == "few" && s.maskDay != 12) s.maskDay = 12; if (path == "plain" && s.maskDay != 3) s.maskDay = 3; if (path == "face" && s.maskDay != 9) s.maskDay = 9;
                if (tutorialPanel) { var tb = tutorialPanel.GetComponentInChildren<Button>(); if (path == "" && s.day == 1) { float ts = Time.timeScale; Time.timeScale = 1; yield return null; yield return Shot("tutorial"); Time.timeScale = ts; } if (tb) Click(tb, "обучение"); yield return null; yield return null; continue; }
                if (roach && roach.GetComponent<Button>()) { if (seen.Add("roach")) { Time.timeScale = 1; yield return new WaitForSeconds(1.2f); yield return Shot("roach"); } if (roach && roach.GetComponent<Button>() && !choicePanel) roach.GetComponent<Button>().onClick.Invoke(); }
                if (plane && plane.transform.localPosition.x > 200) { if (seen.Add("plane")) { Time.timeScale = 1; yield return Shot("plane"); if (plane && !choicePanel) Click(plane.GetComponent<Button>(), "самолётик"); yield return new WaitForSeconds(.5f); yield return Shot("note"); } else if (!choicePanel) Click(plane.GetComponent<Button>(), "самолётик"); Time.timeScale = fast; }
                if (shiftOn) lowest = Mathf.Min(lowest, s.nerves); foreach (var th in thoughts.ToArray()) if (!th.gone && nervesLayer.gameObject.activeInHierarchy && !choicePanel && !screenPanel && !paused && Time.time - th.born > .4f) { if (path == "" && seen.Add("thought")) { float ts = Time.timeScale; Time.timeScale = 1; yield return Shot("thought"); Time.timeScale = ts; } if (th.r) { thoughtsGone++; WaveOff(th); } break; }
                if (good && shiftOn && canAct && pauses == 0 && !choicePanel && !storyPanel && !ragHeld && !blackout && s.nerves < 42 && s.tea + s.choco + s.drops > 0) { int it = s.drops > 0 && s.nerves < 30 ? 2 : s.choco > 0 ? 1 : s.tea > 0 ? 0 : 2; eaten++; Click(itemButtons[it], "расходник"); yield return null; continue; }
                if (cur != null && cur.smelly && seen.Add("smelly")) Log("Су Ло Янов, день " + s.day + ": надо " + cur.Expected);
                if (flyers.Count > 0 && !choicePanel) { if (seen.Add("flyers")) { float ts = Time.timeScale; Time.timeScale = 1; yield return new WaitForSeconds(2); yield return Shot("flyers"); Time.timeScale = ts; Log("буклеты, день " + s.day); } if (flyers.Count > 0) flyers[0].Throw(); continue; }
                if (folder && !choicePanel && !storyPanel) { if (path == "" && seen.Add("folder")) { Time.timeScale = 1; yield return Shot("folder"); } if (folder) TakeFolder(); }
                if (tugging)
                {
                    if (seen.Add("tug" + s.passed) && (path == "" || path == "break")) { Time.timeScale = 1; for (float t = 0; t < .9f && tugging; t += Time.deltaTime) { if (Time.time >= strikeAt) { strikeAt = Time.time + .16f; fakeClick = true; } yield return null; } yield return Shot("tug"); }
                    Time.timeScale = path == "" ? 2 : 4; if (WantsStamp && Time.time >= strikeAt) { strikeAt = Time.time + .17f; fakeClick = true; } continue;
                }
                if (storyPanel && storyPanel.gameObject.activeSelf && !choicePanel && !fader.gameObject.activeSelf) { yield return BotStory(seen, fast); continue; }
                if (choicePanel) { if (good && path == "" && seen.Add("choice" + choicePanel.GetComponentInChildren<Text>().text)) { Time.timeScale = 1; yield return Shot("choice"); } choice = good ? 1 : 0; yield return null; continue; }
                if (screenPanel && !next && !fader.gameObject.activeSelf)
                {
                    if (s.day > stopDay) { finished = true; break; }
                    string head = screenPanel.GetComponentInChildren<Text>().text;
                    if (seen.Add(s.day + head)) { if (path == "" || path == "all" && s.day > 2 || head.Length > 0 && !head.StartsWith("ДЕНЬ") && !head.StartsWith("ВЕСТНИК") && !head.StartsWith("ПРИКАЗ")) { if (head != "ЗАЧЁТКУ,") { Time.timeScale = 1; yield return Shot("screen"); } } }
                    if (head == "ЗАЧЁТКУ,") { finished = true; break; }
                    if (head.StartsWith("ДЕНЬ")) Log("день " + s.day + ": принято " + dayServed + ", ошибок " + mistakesToday + ", деньги " + s.money + ", нервы " + s.nerves + " (ниже всего " + lowest + ", съедено " + eaten + ", мыслей " + thoughtsGone + "), часы " + stClock.text + ", выговоры " + s.strikes);
                    else if (!head.StartsWith("ВЕСТНИК") && !head.StartsWith("ПРИКАЗ")) Log("концовка: " + head + " | вопреки архиву " + s.breaks + "/" + (s.breaks + s.obeyed) + ", улик " + s.evidence + ", защитили " + s.passed + ", вспомнили " + s.woken.Count + " | проверено " + s.checkedTotal + ", верно " + s.correctTotal + ", фурри " + s.furryBeaten + "/" + s.furryLost);
                    if (head.StartsWith("ДЕНЬ")) { lowest = 100; eaten = thoughtsGone = 0; if (good) foreach (int it in new[] { 1, 0, 2 }) for (int g = 0; g < 2 && Items.Count(s, it) < 2 && s.money > 2100 + Items.All[it].price; g++) { var buy = screenPanel.GetComponentsInChildren<Button>().FirstOrDefault(b => Ui.Label(b).text.StartsWith(Items.All[it].price + " ₽") && b.interactable && b.transform.parent.GetComponentsInChildren<Text>().Any(x => x.text == Items.All[it].name)); if (!buy) break; Click(buy, "купить " + Items.All[it].name); yield return null; yield return null; } }
                    var bs = screenPanel.GetComponentsInChildren<Button>(); foreach (var q in bs) if (Ui.Label(q) && Ui.Label(q).text.EndsWith("риступить") && q.interactable || Ui.Label(q).text == "Впустить первого" || Ui.Label(q).text == "Ещё одна суббота" || Ui.Label(q).text == "Лечь спать" || Ui.Label(q).text == "В главное меню") Click(q, "экран"); Time.timeScale = fast; yield return null; continue;
                }
                if (ragWanted && path == "faceless" && Final && (storyPanel && !storyPanel.gameObject.activeSelf)) { yield return null; continue; }
                if (path != "" && !ragWanted && Time.timeScale == 8) Time.timeScale = fast;
                if (ragWanted && path != "")
                {
                    if (!ragHeld) { Time.timeScale = 8; Click(rag, "тряпка"); yield return null; }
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
                if (quirk != Quirk.None && good && canAct && pauses == 0 && clock > quirkFrom + 3) { if (path == "" && seen.Add("quirk" + quirk)) { Time.timeScale = 1; yield return Shot("quirk"); Time.timeScale = fast; } LookAt(quirk); }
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
                    if (path != "") { while (choicePanel || !canAct && cur != null) { if (choicePanel) choice = 1; yield return null; } if (cur != null) { yield return null; while (canAct && verdict == Verdict.None && !choicePanel && !storyPanel) { Click(stamps[lose ? (cur.Expected == Verdict.Pass ? 1 : 0) : (int)(path == "hundred" && cur.archive != null ? cur.script : cur.Expected) - 1], "печать"); yield return null; } if (canAct && verdict == Verdict.None) doneFor = null; } continue; }
                    if (detail) { yield return new WaitForSeconds(1); yield return Shot("day" + s.day); }
                    for (int i = 0; i < 3; i++) { if (canAct && !choicePanel && !fader.gameObject.activeSelf) { CalmDown(); if (page != BookPage.Answers) RefreshBook(BookPage.Answers); int zone = (i * 3 + s.day) % askZones.Count; bookView.Dragged(zone / (askZones.Count - 1f)); yield return null; if (canAct && !choicePanel && zone < askZones.Count) { int left = cur.AsksLeft; Click(askZones[zone].Value, "вопрос"); Must(cur.AsksLeft == left - 1, "вопрос из методички задан"); } } yield return new WaitForSeconds(.5f); }
                    if (cur == null) continue;
                    if (good && (detail || cur.flaws.Contains(Flaw.AiWork) && seen.Add("ai"))) { RunDetector(); yield return new WaitForSeconds(2f); yield return Shot("detector"); }
                    if (cur != null && good && cur.certificate != null && seen.Add("cert")) { AskGroup(); yield return new WaitForSeconds(1.2f); yield return Shot("cert"); }
                    if (cur != null && good && s.day >= 3 && detail) { fakePointer = s.day % 2 == 0 ? new Vector2(520, 254) : new Vector2(544, 596); RefreshBook(BookPage.Inspect); yield return new WaitForSeconds(.5f); yield return Shot("inspect"); fakePointer = null; RefreshBook(BookPage.Rules); yield return Shot("rules"); RefreshBook(BookPage.Ai); yield return Shot("aiguide"); }
                    float w = 0; while (w < 9 && cur != null && canAct && (cat || blackout) == false && s.day > 0 && w < (good ? 3 : 1)) { w += Time.deltaTime; yield return null; }
                    Time.timeScale = good ? 3 : fast;
                    var want = cur == null ? Verdict.None : good ? cur.Expected : (cur.Expected == Verdict.Pass ? Verdict.Fail : Verdict.Pass);
                    if (cur != null && good && cur.flaws.Contains(Flaw.Impostor) && s.upLoupe && seen.Add("loupe")) { Time.timeScale = 1; card.SetAsLastSibling(); fakePointer = Around(0, photoPic).center; yield return new WaitForSeconds(.4f); yield return Shot("loupe"); fakePointer = null; }
                    while (choicePanel || !canAct && cur != null) { if (choicePanel) choice = good ? 1 : 0; yield return null; }
                    if (cur != null) Click(stamps[(int)want - 1], "печать");
                    if (good && seen.Add("stamp" + s.day)) { yield return new WaitForSeconds(.9f); yield return Shot("stamped"); }
                    Time.timeScale = fast;
                }
            }
            Log("рекорд " + PlayerPrefs.GetInt(RecordKey, 0) + ", Гоша " + s.goshaDone); PlayerPrefs.DeleteKey(GalleryKey); PlayerPrefs.DeleteKey(CyclesKey); PlayerPrefs.DeleteKey(RecordKey); PlayerPrefs.DeleteKey(TutorialKey); Log("кликов " + clicks + ", сохранение: " + (HasSave ? "день " + JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(SaveKey)).day : "нет")); Log(finished ? "ГОТОВО" : "НЕ ДОШЁЛ ДО КОНЦА, день " + s.day);
            PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.Save(); Application.Quit();
        }
        void Log(string m) { File.AppendAllText(Path.Combine(shots, "log.txt"), m + "\n"); }
    }
}
#endif
