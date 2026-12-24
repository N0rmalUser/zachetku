using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Zachetku
{
    // Аудитория слева сверху, пульт преподавателя под ней.
    public partial class Game
    {
        const float SceneW = 1088, SceneH = 640, StudentX = 304, StudentY = 24;
        Canvas canvas;
        RectTransform frame, statusBar, root, scene, desk, console, actors, front, pausePanel, leavePanel; Text leaveText; Button menuButton;
        RawImage student; Image inspector, shade, rag, phone, fuse, slip, fader, nervesBar;
        Text slipText, sayName, sayText, stDay, stClock, stMoney, stStrikes, stQueue;
        Button[] qButtons = new Button[3], askButtons = new Button[3], stamps = new Button[3];
        Button detectorButton;
        Texture2D faceIdle, faceBlink, faceTalk;
        string sayFull = ""; float sayShown, blinkAt, slipHideAt, talkUntil;

        void BuildRoot()
        {
            var cam = Camera.main;
            if (cam == null) { cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>(); cam.tag = "MainCamera"; }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.orthographic = true;
            if (EventSystem.current == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = canvas.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            frame = Ui.Rect(canvas.transform, "Frame", 0, 0, 1920, 1080); frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(.5f, .5f); frame.anchoredPosition = Vector2.zero; frame.gameObject.AddComponent<RectMask2D>();
            root = Ui.Rect(frame, "Root", 0, 0, 1920, 1080);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f); root.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases(); Layout.Measure(((RectTransform)canvas.transform).rect.size);
        }

        void BuildHud()
        {
            desk = Ui.Img(root, "desk", SceneW, 0, 832, 1080, null, true).rectTransform;
            desk.gameObject.AddComponent<RectMask2D>();

            scene = Ui.Rect(root, "Scene", 0, 0, SceneW, SceneH); scene.gameObject.AddComponent<RectMask2D>();
            Ui.Img(scene, "ceiling", 0, -240, SceneW, 240); Ui.Img(scene, "room", 0, 0, SceneW, SceneH);
            BuildWindowAndClock(); BuildQuirks();
            coat = Ui.Img(scene, "coat", 812, 300, 184, 256); coat.enabled = false;
            fuse = Ui.Img(scene, "fuse", 222, 190, 78, 96, null, true);
            fuse.gameObject.AddComponent<Button>().onClick.AddListener(FuseClick);
            actors = Ui.Rect(scene, "Actors", 0, 0, SceneW, SceneH);
            inspector = Ui.Img(actors, null, 0, 0, 10, 10); inspector.enabled = false; BuildInspector();
            student = Ui.Raw(actors, "Student", null, StudentX, StudentY, 480, 560); student.gameObject.SetActive(false);
            Ui.Img(scene, "counter", 0, 548, SceneW, 96);
            BuildHands();
            mug = Ui.Img(scene, "mug", 800, 500, 72, 72, null, true); mug.gameObject.AddComponent<Button>().onClick.AddListener(() => LookAt(Quirk.Mug));
            gloom = Ui.Img(scene, null, 0, -240, SceneW, SceneH + 240, Color.clear);
            front = Ui.Rect(scene, "Front", 0, 0, SceneW, SceneH);
            rag = Ui.Img(front, "rag", 30, 492, 168, 132, null, true); Ui.Centered(rag); rag.gameObject.AddComponent<Button>().onClick.AddListener(RagClick);
            phone = Ui.Img(front, "phone", 896, 474, 156, 108, null, true); Ui.Centered(phone); phone.gameObject.AddComponent<Button>().onClick.AddListener(() => phoneAnswered = true);

            slip = Ui.Img(front, "ui_panel", 16, 60, 400, 124, Ui.Paper);
            slipText = Ui.Fit(Ui.Txt(slip.transform, "", 16, 10, 368, 100, 21, Ui.Ink, TextAnchor.MiddleLeft), 14);
            slip.gameObject.SetActive(false);

            BuildItems();
            // верхняя строка состояния
            statusBar = Ui.Rect(scene, "Status", 0, 0, SceneW, 44);
            Ui.Img(statusBar, null, 0, 0, SceneW, 44, new Color(.07f, .08f, .08f, .92f));
            stDay = Ui.Txt(statusBar, "", 16, 0, 190, 44, 22, Ui.Paper, TextAnchor.MiddleLeft);
            stClock = Ui.Txt(statusBar, "", 212, 0, 90, 44, 26, Ui.Lamp, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            stMoney = Ui.Txt(statusBar, "", 316, 0, 150, 44, 22, Ui.Paper, TextAnchor.MiddleLeft);
            Ui.Txt(statusBar, "Нервы", 474, 0, 74, 44, 22, Ui.Dim, TextAnchor.MiddleLeft);
            Ui.Img(statusBar, null, 550, 14, 156, 16, Ui.Hex(0x2e3432)); nervesBar = Ui.Img(statusBar, null, 552, 16, 152, 12, Ui.Green);
            stStrikes = Ui.Txt(statusBar, "", 718, 0, 156, 44, 22, Ui.Dim, TextAnchor.MiddleLeft);
            stQueue = Ui.Txt(statusBar, "", 868, 0, 124, 44, 22, Ui.Dim, TextAnchor.MiddleRight);
            menuButton = Ui.Btn(statusBar, "В меню", 1000, 4, 84, 36, Ui.Steel, AskLeave, 17);

            BuildConsole();

            BuildFace(); BuildNerves(); BuildLens();

            // поверх всего
            vignette = Ui.Fill(root, new Color(1, 1, 1, .45f), false, "vignette");
            fader = Ui.Fill(root, Color.black, true);
            pausePanel = Ui.Page(root, new Color(0, 0, 0, .82f));
            Ui.Txt(pausePanel, "ПЕРЕМЕНА", 0, 330, 1920, 100, 72, Ui.Paper, TextAnchor.MiddleCenter, null, FontStyle.Bold);
            Ui.Btn(pausePanel, "Продолжить", 760, 480, 400, 76, Ui.Lamp, TogglePause, 28);
            SettingButtons(pausePanel, 760, 568, 400);
            Ui.Btn(pausePanel, "В меню", 760, 724, 400, 66, Ui.Steel, AskLeave, 24);
            if (!Web.On) Ui.Btn(pausePanel, "Выйти из игры", 760, 802, 400, 66, Ui.Steel, Application.Quit, 24);
            Ui.Txt(pausePanel, "День начнётся заново с утра: игра сохраняется перед каждой сменой.", 0, 890, 1920, 40, 22, Ui.Dim, TextAnchor.MiddleCenter);
            pausePanel.gameObject.SetActive(false);
            leavePanel = Ui.Page(root, new Color(0, 0, 0, .82f));
            Ui.Txt(leavePanel, "ВЫЙТИ В МЕНЮ?", 0, 330, 1920, 100, 64, Ui.Paper, TextAnchor.MiddleCenter, null, FontStyle.Bold);
            leaveText = Ui.Txt(leavePanel, "", 360, 440, 1200, 110, 28, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Btn(leavePanel, "Остаться", 540, 590, 400, 84, Ui.Lamp, TogglePause, 28);
            Ui.Btn(leavePanel, "Выйти в меню", 980, 590, 400, 84, Ui.Steel, () => StartCoroutine(LeaveToMenu()), 28);
            leavePanel.gameObject.SetActive(false);
            Arrange();
        }

        // ---------------------------------------------------------------- форма экрана
        class Part { public RectTransform r; public float y, h; public List<RectTransform> texts = new List<RectTransform>(); public List<float> heights = new List<float>(); }
        readonly List<Part> consoleParts = new List<Part>();
        float ConsoleH { get { return 440 + Layout.Bottom; } }
        /// <summary>Раскладывает смену по экрану. Вызывается при запуске и при каждом изменении окна.</summary>
        void Arrange()
        {
            frame.sizeDelta = new Vector2(Layout.W, Layout.H);
            root.anchoredPosition = new Vector2(-Layout.Wide / 2, Layout.Tall / 2 - Layout.Top);
            scene.GetComponent<RectMask2D>().padding = new Vector4(0, 0, 0, -Layout.Top);
            statusBar.anchoredPosition = new Vector2(0, Layout.Top);
            // пульт: кнопки становятся выше вместе с ним
            float k = ConsoleH / 440; console.sizeDelta = new Vector2(SceneW, ConsoleH);
            foreach (var p in consoleParts)
            {
                p.r.anchoredPosition = new Vector2(p.r.anchoredPosition.x, -p.y * k); p.r.sizeDelta = new Vector2(p.r.sizeDelta.x, p.h * k);
                for (int i = 0; i < p.texts.Count; i++) p.texts[i].sizeDelta = new Vector2(p.texts[i].sizeDelta.x, p.heights[i] + p.h * (k - 1));
            }
            if (storyPanel && storyPanel.parent == root) SizeStory(ConsoleH);
            ArrangeDesk();
        }
        void RememberConsole()
        {
            foreach (RectTransform r in console)
            {
                var p = new Part { r = r, y = -r.anchoredPosition.y, h = r.sizeDelta.y }; consoleParts.Add(p);
                foreach (var t in r.GetComponentsInChildren<Text>(true)) if (t.rectTransform.sizeDelta.y > r.sizeDelta.y * .5f) { p.texts.Add(t.rectTransform); p.heights.Add(t.rectTransform.sizeDelta.y); }
            }
        }
        /// <summary>Где элемент находится в координатах макета.</summary>
        Rect Around(float pad, params Component[] what)
        {
            float x0 = 9999, y0 = 9999, x1 = -9999, y1 = -9999; var c = new Vector3[4];
            foreach (var w in what) { ((RectTransform)w.transform).GetWorldCorners(c); foreach (var v in c) { var p = root.InverseTransformPoint(v); x0 = Mathf.Min(x0, p.x + 960); x1 = Mathf.Max(x1, p.x + 960); y0 = Mathf.Min(y0, 540 - p.y); y1 = Mathf.Max(y1, 540 - p.y); } }
            return Rect.MinMaxRect(x0 - pad, y0 - pad, x1 + pad, y1 + pad);
        }

        void BuildConsole()
        {
            console = Ui.Img(root, "console", 0, SceneH, SceneW, 440, null, true).rectTransform;
            var box = Ui.Img(console, "ui_inset", 12, 12, 1064, 106).transform;
            sayName = Ui.Txt(box, "", 18, 8, 850, 28, 19, Ui.Dim);
            sayText = Ui.Fit(Ui.Txt(box, "", 18, 36, 850, 60, 25, Ui.Paper), 17);
            for (int i = 0; i < 3; i++)
            {
                qButtons[i] = Ui.Btn(console, "", 12 + i * 358, 126, 348, 116, Ui.Paper, () => RefreshBook(BookPage.Answers), 19);   // сюда ложатся ответы, а вопросы выбирают в методичке
                var l = Ui.Label(qButtons[i]); l.alignment = TextAnchor.UpperLeft; l.fontStyle = FontStyle.Normal; ((RectTransform)l.transform).anchoredPosition = new Vector2(20, -18); ((RectTransform)l.transform).sizeDelta = new Vector2(310, 86);
            }
            string[] ask = { "Про фото", "Про группу", "Про работу" }; System.Action[] act = { AskPhoto, AskGroup, AskWork };
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                askButtons[i] = Ui.Btn(console, ask[i], 12 + i * 148, 250, 142, 62, Ui.Steel, () => act[n](), 20);
            }
            lensButton = Ui.Btn(console, "", 464, 250, 366, 62, Ui.Hex(0xb79a78), ToggleLens, 20); maskButton = Ui.Btn(console, "", 652, 250, 178, 62, Ui.Hex(0x8abace), AskMask, 20);
            detectorButton = Ui.Btn(console, "", 844, 250, 232, 62, Ui.Hex(0x6fb0a4), RunDetector, 20);
            string[] names = { "ЗАЧЁТ", "НЕЗАЧЁТ", "ОХРАНА" }; Color[] col = { Ui.Green, Ui.Red, Ui.Blue }; Verdict[] vs = { Verdict.Pass, Verdict.Fail, Verdict.Security };
            for (int i = 0; i < 3; i++) { var v = vs[i]; stamps[i] = Ui.Btn(console, names[i], 12 + i * 358, 322, 348, 104, col[i], () => Stamp(v), 40, Color.white); }
            RememberConsole();
        }

        // ---------------------------------------------------------------- состояние
        void SetupShift()
        {
            HideStudent(); ClearDocuments(); BuildDesk(); dirtyFace = furryFace = false; coffeeRest = 0; reactionUntil = 0;
            slip.gameObject.SetActive(false); inspector.gameObject.SetActive(false);
            sayName.text = ""; sayFull = ""; sayText.text = "";
            stDay.text = s.endless ? "Суббота № " + s.wave : Content.DayNames[s.day - 1] + " " + Content.Date(s.day);
            RefreshStatus(); RefreshClock(); RefreshActions();
        }
        void RefreshStatus()
        {
            stMoney.text = s.money + " ₽"; stMoney.color = EgorDay ? Ui.Lamp : Ui.Paper;
            nervesBar.rectTransform.sizeDelta = new Vector2(152 * s.nerves / 100f, 12);
            nervesBar.color = s.nerves > 50 ? Ui.Green : s.nerves > 25 ? Ui.Lamp : Ui.Red;
            stStrikes.text = "Выговоры " + s.strikes + "/" + StrikeLimit; stStrikes.color = s.strikes >= StrikeLimit - 2 ? Ui.Red : Ui.Dim;
        }
        void RefreshClock()
        {
            float wall = quirk == Quirk.Clock ? quirkFrom - (clock - quirkFrom) * 7 : clock;   // стенные часы иногда идут назад
            minuteHand.localRotation = Quaternion.Euler(0, 0, -wall % 60 * 6); hourHand.localRotation = Quaternion.Euler(0, 0, -wall / 2);
            int m = (int)clock; stClock.text = (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
            stClock.color = clock > DayEnd - 60 ? Ui.Red : Ui.Lamp; stQueue.text = "Очередь " + queueLeft;
        }
        void RefreshActions()
        {
            for (int i = 0; i < 3; i++)
            {
                var a = cur != null ? cur.asked[i] : null;
                qButtons[i].interactable = canAct && !a.done;
                Ui.Label(qButtons[i]).text = a == null ? "" : a.done ? "<color=#4e463c>" + a.question.text + "</color>\n<b><color=" + (!s.upAnswers ? "#2a2420" : a.correct ? RightColor : WrongColor) + ">" + (!s.upAnswers ? "— " : a.correct ? "✓ " : "✗ ") + (cur.Foreign && !IsDouble(cur) ? Accent.Letters(a.answer, cur.accent) : a.answer) + "</color></b>" : "<color=#4e463c>Ответ " + (i + 1) + "\nВыберите вопрос в методичке справа, вкладка «Ответы».</color>";
                var c = qButtons[i].colors; c.disabledColor = a != null && (a.done || teaching) ? Ui.Hex(0xe2e2e2) : new Color(.45f, .45f, .45f); qButtons[i].colors = c;
                askButtons[i].interactable = canAct; stamps[i].interactable = canAct;
            }
            bool masks = MaskDay; float lensW = masks ? 178 : 366; var lb = (RectTransform)lensButton.transform; lb.sizeDelta = new Vector2(lensW, lb.sizeDelta.y); var lt = Ui.Label(lensButton).rectTransform; lt.sizeDelta = new Vector2(lensW - 12, lt.sizeDelta.y);
            Ui.Label(lensButton).text = masks ? (lensInHand ? "Лупа в руке" : "Взять лупу") : lensInHand ? "Лупа в руке: ведите по студенту" : "Взять лупу"; maskButton.gameObject.SetActive(masks);
            maskButton.interactable = canAct && cur != null && cur.mask >= 0 && !cur.maskDown; Ui.Label(maskButton).text = cur != null && cur.maskDown ? "Маска снята" : "Снять маску";
            foreach (var z in askZones) z.Value.interactable = canAct && cur.CanAsk(z.Key);
            detectorButton.interactable = canAct && detectorCharges > 0 && !blackout && !detectorUsed;
            Ui.Label(detectorButton).text = blackout ? "Нет света" : "ИИ-детектор: " + detectorCharges;
        }

        /// <summary>exact: ответ по предмету, у иностранца меняется только произношение.</summary>
        void StudentSays(string line, string professor = null, bool exact = false)
        {
            line = Generator.Speak(line, cur != null && cur.female); if (cur != null && cur.Foreign && !IsDouble(cur)) line = exact || line.Length > 90 ? Accent.Letters(line, cur.accent) : Accent.Talk(line, cur.accent);
            Say(cur != null ? cur.FullName : "Студент", line, professor);
            talkUntil = Time.time + Mathf.Min(2.2f, .4f + line.Length * .03f);
        }
        void Say(string who, string line, string professor = null)
        {
            sayName.text = professor != null ? "Вы: " + professor : who; sayFull = line; sayShown = 0; sayText.text = "";
        }
        void ShowSlip(string text, Color c)
        {
            slip.rectTransform.anchoredPosition = new Vector2(16, -60); slip.gameObject.SetActive(true); slipText.text = text; slip.color = Color.Lerp(Ui.Paper, c, .42f); slipHideAt = Time.time + 8; Sfx.Play("paper");
        }

        // ---------------------------------------------------------------- студент у стола
        void ShowStudent(Student st)
        {
            actor = null;
            PaintFaces(st); student.gameObject.SetActive(true); blinkAt = Time.time + 2;
        }
        void PaintFaces(Student st)
        {
            faceIdle = Keep(Portrait.Bust(st.look, FaceMode.Idle, st.earpiece, st.eyes == EyesState.Red, st.mask, st.maskDown));
            faceBlink = Keep(Portrait.Bust(st.look, FaceMode.Blink, st.earpiece, st.eyes == EyesState.Red, st.mask, st.maskDown));
            faceTalk = Keep(Portrait.Bust(st.look, FaceMode.Talk, st.earpiece, st.eyes == EyesState.Red, st.mask, st.maskDown)); student.texture = faceIdle;
        }
        Texture2D Keep(Texture2D t) { temp.Add(t); return t; }
        void HideStudent()
        {
            actor = null; low = 0; student.gameObject.SetActive(false); student.texture = null; ShowHands(null);
            foreach (var t in temp) Destroy(t); temp.Clear();
        }
        IEnumerator SlideStudent(float from, float to, float time)
        {
            for (float t = 0; t < 1; t += Time.deltaTime / time)
            {
                float k = Mathf.SmoothStep(0, 1, t), x = Mathf.Lerp(from, to, k);
                student.rectTransform.anchoredPosition = new Vector2(StudentX + x, -StudentY - low - Mathf.Abs(Mathf.Sin(t * 9)) * 12);
                student.color = Color.Lerp(Color.white, Color.black, Mathf.Abs(x) / 700);
                yield return null;
            }
            student.rectTransform.anchoredPosition = new Vector2(StudentX + to, -StudentY - low); student.color = Color.white;
        }

        // ---------------------------------------------------------------- живая аудитория и настройки
        RectTransform minuteHand, hourHand; RectTransform[] snow; float[] snowSpeed;
        void BuildWindowAndClock()
        {
            snow = new RectTransform[44]; snowSpeed = new float[snow.Length];
            panes = new RectTransform[2];
            for (int i = 0; i < 2; i++) { panes[i] = Ui.Rect(scene, "Pane", i == 0 ? 864 : 960, 56, 84, 292); panes[i].gameObject.AddComponent<RectMask2D>(); }
            for (int i = 0; i < snow.Length; i++)
            {
                float z = i % 3 == 0 ? 8 : 4; snow[i] = Ui.Img(panes[i % 2], null, Random.Range(0f, 84f), Random.Range(0f, 292f), z, z, new Color(.9f, .94f, 1, z > 4 ? .95f : .6f)).rectTransform; snowSpeed[i] = z * Random.Range(7f, 13f);
            }
            Ui.Img(scene, null, 864, 160, 180, 8, Ui.Hex(0xc4bea8));
            hourHand = Hand(6, 17); minuteHand = Hand(4, 26); Ui.Img(scene, null, 794, 102, 8, 8, Ui.Red);
        }
        RectTransform Hand(float w, float h)
        {
            var r = Ui.Img(scene, null, 0, 0, w, h, Ui.Ink).rectTransform; r.pivot = new Vector2(.5f, 0); r.anchoredPosition = new Vector2(798, -106); return r;
        }
        void AnimateSnow()
        {
            for (int i = 0; i < snow.Length; i++)
            {
                var p = snow[i].anchoredPosition; p.y -= snowSpeed[i] * Time.deltaTime * (quirk == Quirk.Snow ? -1.6f : 1); p.x += Mathf.Sin(Time.time * .8f + i) * 9 * Time.deltaTime;
                if (p.y < -296) p = new Vector2(Random.Range(0f, 84f), 6); else if (p.y > 8) p = new Vector2(Random.Range(0f, 84f), -292); snow[i].anchoredPosition = p;
            }
        }
        void LoadSettings() { AudioListener.volume = PlayerPrefs.GetInt("volume", 4) / 5f; }
        void SettingButtons(Transform parent, float x, float y, float w)
        {
            Button v = null, f = null;
            v = Ui.Btn(parent, "", x, y, w, 66, Ui.Steel, () => { int n = (PlayerPrefs.GetInt("volume", 4) + 1) % 6; PlayerPrefs.SetInt("volume", n); AudioListener.volume = n / 5f; Ui.Label(v).text = VolumeText; }, 24);
            Ui.Label(v).text = VolumeText;
            if (Web.On) { Ui.Btn(parent, "Во весь экран и обратно", x, y + 78, w, 66, Ui.Steel, Web.Fullscreen, 24); return; }
            f = Ui.Btn(parent, "", x, y + 78, w, 66, Ui.Steel, () => { bool full = !Screen.fullScreen; if (full) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow); else Screen.SetResolution(Display.main.systemWidth * 2 / 3, Display.main.systemHeight * 2 / 3, FullScreenMode.Windowed); Ui.Label(f).text = full ? "Экран: полный" : "Экран: окно"; }, 24);
            Ui.Label(f).text = Screen.fullScreen ? "Экран: полный" : "Экран: окно";
        }
        static string VolumeText { get { int n = PlayerPrefs.GetInt("volume", 4); return n == 0 ? "Звук выключен" : "Громкость: " + n * 20 + "%"; } }

        void AnimateHud()
        {
            AnimateSnow(); AnimateFace(); AnimateFolder(); AnimateRival();
            if (sayShown < sayFull.Length)
            {
                int before = (int)sayShown; sayShown = Mathf.Min(sayFull.Length, sayShown + Time.deltaTime * 48);
                sayText.text = sayFull.Substring(0, (int)sayShown);
                if ((int)sayShown / 3 != before / 3) Sfx.Play("talk", .8f, cur != null && cur.female ? 1.5f : 1);
            }
            if (student.gameObject.activeSelf && student.texture != null && (cur != null || actor != null))
            {
                bool talk = Time.time < talkUntil && (int)(Time.time * 9) % 2 == 0, blink = Time.time > blinkAt;
                if (Time.time > blinkAt + .14f) blinkAt = Time.time + ((cur != null ? cur.flaws.Contains(Flaw.Double) : actorStill) ? Random.Range(7f, 11f) : Random.Range(1.6f, 4.5f));
                student.texture = talk ? faceTalk : blink ? faceBlink : faceIdle;
            }
            AnimateQuiet(); AnimateNerves(); AnimateLens(); AnimateSmell();
            if (slip.gameObject.activeSelf && Time.time > slipHideAt) slip.gameObject.SetActive(false);
        }

        IEnumerator Fade(float to)
        {
            fader.transform.SetAsLastSibling(); fader.raycastTarget = true; fader.gameObject.SetActive(true);
            float from = fader.color.a;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .35f) { fader.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t)); yield return null; }
            fader.color = new Color(0, 0, 0, to); fader.gameObject.SetActive(to > 0);
        }
    }
}
