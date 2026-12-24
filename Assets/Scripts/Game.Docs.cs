using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    // Правый стол: билет, ведомость, работа, методичка, справка.
    public partial class Game
    {
        enum BookPage { Rules, Answers, Ai, Inspect }
        BookPage page;
        RectTransform docs, card, work, sheet, book, cert; RawImage photoPic; Transform rows_;
        ScrollText bookView; Student bookOf; Text workBody, detectorText;
        readonly Image[] tabs = new Image[4];
        bool detectorUsed;

        void BuildDesk()
        {
            foreach (Transform t in desk) Destroy(t.gameObject);
            card = work = cert = archive = null; detectorUsed = false;
            docs = Ui.Rect(desk, "Docs", 0, 0, desk.sizeDelta.x, desk.sizeDelta.y);

            // ведомость: кого сегодня ждём
            sheet = Doc("paper", 452, 12, 368, 330);
            Ui.Txt(sheet, Final ? "СВОДНАЯ ВЕДОМОСТЬ" : "ВЕДОМОСТЬ", 0, 10, 368, 28, 22, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Bold);
            Ui.Txt(sheet, (Final ? "Защита курсовых" : Today.name) + ", " + Content.Date(s.day), 0, 36, 368, 24, 18, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif);
            FillSheet(false);

            // методичка преподавателя
            book = Doc("book", 432, 354, 392, 716);
            string[] names = { "Правила", "Ответы", "ИИ", "Осмотр" };
            float[] w = { 98, 90, 60, 88 }; float x = 24;
            for (int i = 0; i < 4; i++)
            {
                var p = (BookPage)i;
                tabs[i] = Ui.Btn(book, names[i], x, 24, w[i], 42, Ui.Steel, () => RefreshBook(p), 17).GetComponent<Image>(); x += w[i] + 4;
            }
            bookView = Ui.Scroll(book, 30, 78, 342, 616, 20, Ui.Ink, Ui.Serif); bookView.keys = true;
            RefreshBook(BookPage.Rules); ArrangeDesk();
        }
        // ширина реферата и методички, высота обоих зависят от формы экрана
        float WorkW { get { return 412 + Mathf.Min(130, Layout.Wide * .3f); } }
        float BookW { get { return 392 + Mathf.Min(260, Layout.Wide * .6f); } }
        void ArrangeDesk()
        {
            desk.anchoredPosition = new Vector2(SceneW, Layout.Top); desk.sizeDelta = new Vector2(832 + Layout.Wide, Layout.H);
            if (!docs) return;
            docs.sizeDelta = desk.sizeDelta;
            if (sheet) sheet.anchoredPosition = new Vector2(WorkW + 40, -12);
            if (book)
            {
                book.anchoredPosition = new Vector2(WorkW + 20, -354); book.sizeDelta = new Vector2(BookW, 716 + Layout.Tall); 
                float k = BookW / 392; bookView.at.x = 30 * k; bookView.Resize(342 * k, 616 + Layout.Tall); PlaceZones();   // поля обложки растут вместе с книгой
                float[] x = { 24, 126, 220, 284 }; for (int i = 0; i < 4; i++) tabs[i].rectTransform.anchoredPosition = new Vector2(x[i] + 24 * (k - 1), -24);
            }
            if (folder) folder.rectTransform.anchoredPosition = FolderPlace;
            SizeWork();
        }
        RectTransform[] workHead = new RectTransform[0];
        void SizeWork()
        {
            if (!work) return;
            float e = WorkW - 412; work.anchoredPosition = new Vector2(12, -320); work.sizeDelta = new Vector2(WorkW, 748 + Layout.Tall);
            for (int i = 0; i < workHead.Length; i++) workHead[i].sizeDelta = new Vector2(new[] { 412, 380, 364, 364 }[i] + e, workHead[i].sizeDelta.y);
            workBody.rectTransform.sizeDelta = new Vector2(356 + e, 560 + Layout.Tall);
            detectorText.rectTransform.sizeDelta = new Vector2(364 + e, 36); detectorText.rectTransform.anchoredPosition = new Vector2(24, -696 - Layout.Tall);
            if (archive) archive.anchoredPosition = new Vector2(26, -ArchiveY);
        }
        /// <summary>Строки ведомости; extra — с фамилией, которой утром не было.</summary>
        void FillSheet(bool extra)
        {
            if (rows_) Destroy(rows_.gameObject);
            rows_ = Ui.Rect(sheet, "Rows", 0, 0, 368, 330); rowAt.Clear();
            var l = queue.Where(q => q.kind == ItemKind.Student).Select(q => new[] { q.student.ShortName, q.student.listGroup, Final ? "—" : q.student.listVariant.ToString() }).ToList();
            if (extra) l.Add(PickLine(Content.ExtraNames));
            l = l.OrderBy(x => x[0]).ToList(); float step = Mathf.Min(28, 212f / l.Count);
            Row(66, "Студент", "Группа", "Вар.", true);
            for (int i = 0; i < l.Count; i++)
            {
                Row(94 + i * step, l[i][0], l[i][1], l[i][2], false); rowAt[l[i][0]] = new Vector2(95 + i * step, step - 1);
                Ui.Img(rows_, null, 16, 94 + i * step, 336, step, Color.clear, true).gameObject.AddComponent<Button>().onClick.AddListener(extra && l[i][2] == "0" ? (UnityEngine.Events.UnityAction)(() => LookAt(Quirk.Name)) : () => { });
            }
            RefreshChecks();
        }
        void Row(float y, string a, string b, string c, bool head)
        {
            var st = head ? FontStyle.Bold : FontStyle.Normal;
            Ui.Txt(rows_, a, 20, y, 186, 28, 19, Ui.Ink, TextAnchor.MiddleLeft, Ui.Serif, st);
            Ui.Txt(rows_, b, 210, y, 84, 28, 19, Ui.Ink, TextAnchor.MiddleLeft, Ui.Serif, st);
            Ui.Txt(rows_, c, 300, y, 50, 28, 19, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, st);
            Ui.Img(rows_, null, 16, y + 27, 336, 1, new Color(.2f, .15f, .1f, .35f));
        }
        RectTransform Doc(string sprite, float x, float y, float w, float h)
        {
            var r = Ui.Img(docs, sprite, x, y, w, h, null, true).rectTransform;
            var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .45f); sh.effectDistance = new Vector2(6, -6);
            r.gameObject.AddComponent<DragDoc>();
            return r;
        }

        const string RightColor = "#1c4f27", WrongColor = "#b01e1e";   // верно, неверно: красит только купленный ключ к ответам

        void RefreshBook(BookPage p)
        {
            bool keep = page == p && bookOf == cur; page = p; bookOf = cur;
            for (int i = 0; i < 4; i++) tabs[i].color = i == (int)p ? Ui.Lamp : Ui.Hex(0xb8ab88);
            foreach (var z in askZones) Destroy(z.Value.gameObject); askZones.Clear(); zoneEnds.Clear();
            var b = new StringBuilder();
            if (p == BookPage.Ai) b.Append(Content.AiGuide);
            else if (p == BookPage.Inspect) b.Append(s.secret ? Content.InspectGuide.Replace(Content.FurryRule, "<color=#34507a>Исправлено вашей рукой: кто-то из них прячется от плана. Сначала выслушайте, потом решайте.</color>") : Content.InspectGuide);
            else if (Final) b.Append(p == BookPage.Rules ? Content.DefenceRules : "<b>СЕГОДНЯ БЕЗ БИЛЕТОВ</b>\n\nНа защите спрашивает не методичка, а рецензент. Чем ему отвечать, написано на вкладке «Правила».");
            else if (p == BookPage.Rules)
            {
                foreach (var x in Bulletins()) b.Append("<color=#5a2f7a>").Append(x).Append("</color>\n\n");
                b.Append("<b>КАКУЮ ПЕЧАТЬ СТАВИТЬ</b>\n").Append(Content.WhereTo(s.day)).Append("\n\n");
                if (s.day > 1) { b.Append("<color=#9a2f26><b>НОВОЕ СЕГОДНЯ, ").Append(Content.Date(s.day)).Append("</b></color>\n\n"); foreach (var r in Content.NewRules[s.day - 1]) b.Append(r).Append("\n\n"); }
                b.Append("<b>").Append(s.day > 1 ? "ЧТО ПРОВЕРЯТЬ КАК РАНЬШЕ" : "ЧТО ПРОВЕРЯТЬ").Append("</b>\n\n");
                int n = 1; foreach (var r in Content.NewRules.Take(s.day > 1 ? Mathf.Min(s.day - 1, 4) : 1).SelectMany(x => x)) b.Append(n++).Append(". ").Append(r).Append("\n\n");
            }
            else
            {
                if (cur != null) bookQuestions = cur.book;
                b.Append("<b>").Append(Today.name.ToUpper()).Append(cur == null ? ": ВЕРНЫЕ ОТВЕТЫ" : cur.AsksLeft > 0 ? ": СПРОСИТЕ ЕЩЁ " + cur.AsksLeft : ": ВСЁ СПРОСИЛИ").Append("</b>"); if (cur != null) b.Append(cur.AsksLeft == 3 ? "\nЩёлкните по любым трём вопросам." : s.upAnswers ? "\nНеверный ответ отмечен красным." : "\n► уже спросили. Сверьте ответ сами."); zoneEnds.Add(b.Length); b.Append("\n\n");
                int n = 0;
                foreach (var q in bookQuestions)
                {
                    var asked = cur != null ? cur.asked.FirstOrDefault(a => a.done && a.question == q) : null; bool wrong = s.upAnswers && asked != null && !asked.correct;
                    b.Append(wrong ? "<color=" + WrongColor + ">" : "").Append(++n).Append(asked != null ? ". ► " : ". ").Append(q.text).Append(wrong ? "</color>" : "").Append("\n<b><color=" + RightColor + ">").Append(q.right).Append("</color></b>"); zoneEnds.Add(b.Length); b.Append("\n\n");
                    if (cur != null) askZones.Add(new KeyValuePair<Question, Button>(q, MakeZone(q)));
                }
            }
            bookView.Set(b.ToString(), keep); PlaceZones();
        }

        // Щелчок по вопросу в методичке задаёт его. Поверх текста лежат полупрозрачные кнопки и прокручиваются вместе с ним.
        readonly List<KeyValuePair<Question, Button>> askZones = new List<KeyValuePair<Question, Button>>();
        readonly List<int> zoneEnds = new List<int>();   // где в тексте кончается заголовок и каждый вопрос
        Button MakeZone(Question q)
        {
            var b = Ui.Img(bookView.text.transform, null, 0, 0, 0, 0, Color.white, true).gameObject.AddComponent<Button>();
            var c = b.colors; c.normalColor = c.selectedColor = new Color(.42f, .29f, .2f, .13f); c.highlightedColor = new Color(.93f, .7f, .2f, .38f); c.pressedColor = new Color(.93f, .6f, .1f, .55f); c.disabledColor = Color.clear; c.fadeDuration = .05f; b.colors = c;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.interactable = canAct && cur.CanAsk(q);
            b.onClick.AddListener(() => { Sfx.Play("click"); book.SetAsLastSibling(); AskQuestion(cur != null ? cur.book.IndexOf(q) : 0); });
            return b;
        }
        void PlaceZones()
        {
            if (askZones.Count == 0) return;
            var t = bookView.text; float w = t.rectTransform.sizeDelta.x; var set = t.GetGenerationSettings(new Vector2(w, 0));
            System.Func<int, float> bottom = i => t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text.Substring(0, zoneEnds[i]), set) / t.pixelsPerUnit;
            float from = bottom(0);
            for (int i = 0; i < askZones.Count; i++)
            {
                // между вопросами пустая строка: верх кнопки на её нижней трети
                float to = bottom(i + 1), gap = t.fontSize * 1.15f; var r = (RectTransform)askZones[i].Value.transform;
                r.anchoredPosition = new Vector2(0, -(from + gap * .7f)); r.sizeDelta = new Vector2(w, to - from - gap * .4f); from = to;
            }
        }

        // ---------------------------------------------------------------- бумаги студента
        void LayDocuments(Student st)
        {
            ClearDocuments(); detectorUsed = false;
            bool lib = st.library; card = Doc(lib ? "card_library" : "card", 12, 12, 428, 296);   // читательский билет другого цвета
            Ui.Txt(card, st.cardTitle ?? "СТУДЕНЧЕСКИЙ БИЛЕТ № " + st.cardNumber, 14, 6, 404, 38, 20, Ui.Paper, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            Ui.Img(card, null, 14, 60, 168, 208, Ui.Hex(0xe8e8dc));
            var photo = Ui.Raw(card, "Photo", st.photoSprite != null ? Resources.Load<Texture2D>("Art/" + st.photoSprite) : Keep(Portrait.Photo(st.photo)), 18, 64, 160, 200);
            photo.raycastTarget = true; photoPic = photo;
            Ui.Img(card, "seal", 126, 214, 76, 76, lib ? new Color(.62f, .16f, .12f, .6f) : new Color(.2f, .25f, .55f, .6f));
            string[] l = { "Фамилия, имя", "Группа", "Действителен до" };
            string[] v = { st.last + "\n" + st.first + "\n" + (st.Foreign ? st.country : st.patronymic), st.cardGroup, st.cardExpiry };
            float[] y = { 56, 160, 222 };
            for (int i = 0; i < 3; i++)
            {
                Ui.Txt(card, l[i], 206, y[i], 210, 22, 16, Ui.Hex(lib ? 0x7a4a2c : 0x4c5a60));
                Ui.Txt(card, v[i], 206, y[i] + 20, 214, i == 0 ? 80 : 32, i == 0 ? 20 : 25, Ui.Ink, TextAnchor.UpperLeft, null, i == 0 ? FontStyle.Normal : FontStyle.Bold);
            }

            work = Doc("paper", 12, 320, 412, 748);
            var h0 = Ui.Txt(work, Final ? "КУРСОВАЯ РАБОТА" : (st.workTitle != null ? st.workTitle.ToUpper() : "РЕФЕРАТ") + ". Вариант " + st.workVariant, 0, 16, 412, 32, 23, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Bold);
            var h1 = Ui.Fit(Ui.Txt(work, "«" + st.workTopic + "»", 16, 46, 380, 32, 22, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Italic), 14);
            var h2 = Ui.Txt(work, "Выполнил" + (st.female ? "а" : "") + ": " + st.workAuthor, 24, 80, 364, 30, 20, Ui.Ink, TextAnchor.MiddleRight, Ui.Serif);
            var h3 = Ui.Img(work, null, 24, 114, 364, 2, new Color(.2f, .15f, .1f, .5f));
            workBody = Ui.Fit(Ui.Txt(work, Plain(st.workText), 28, 128, 356, 560, 21, Ui.Ink, TextAnchor.UpperLeft, Ui.Serif), 14);
            detectorText = Ui.Txt(work, "", 24, 696, 364, 36, 22, Ui.Ink, TextAnchor.MiddleCenter, null, FontStyle.Bold);
            workHead = new[] { h0.rectTransform, h1.rectTransform, h2.rectTransform, h3.rectTransform }; SizeWork();
            RefreshBook(page); RefreshChecks();
            if (st.archive != null) LayArchive(st);
            if (furOnDocs) ScatterFur();
            StartCoroutine(Drop(card, 0)); StartCoroutine(Drop(work, .1f));
        }
        static string Plain(string t) { return t.Replace("[[[", "[").Replace("]]]", "]").Replace("[[", "").Replace("]]", ""); }
        static string Marked(string t)
        {
            return t.Replace("[[[", "<color=#b02a20><b>[").Replace("]]]", "]</b></color>").Replace("[[", "<color=#b02a20><b>").Replace("]]", "</b></color>");
        }
        IEnumerator Drop(RectTransform r, float delay)
        {
            var to = r.anchoredPosition; r.anchoredPosition = to + new Vector2(-560, 0);
            yield return new WaitForSeconds(delay); Sfx.Play("paper", .7f);
            for (float t = 0; t < 1 && r; t += Time.deltaTime / .22f) { r.anchoredPosition = Vector2.Lerp(to + new Vector2(-560, 0), to, 1 - (1 - t) * (1 - t)); yield return null; }
            if (r) r.anchoredPosition = to;
        }
        void LayCertificate(Student st)
        {
            if (cert != null) { cert.SetAsLastSibling(); return; }
            cert = Doc("paper", 40, 560, 380, 236);
            var c = st.certificate;
            Ui.Txt(cert, "СПРАВКА", 0, 12, 380, 32, 24, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Bold);
            Ui.Txt(cert, st.ShortName + "\nпереведён" + (st.female ? "а" : "") + " из группы " + c.from + "\nв группу <b>" + c.to + "</b>", 24, 54, 332, 90, 21, Ui.Ink, TextAnchor.UpperLeft, Ui.Serif);
            Ui.Txt(cert, "Деканат", 24, 176, 120, 30, 19, Ui.Ink, TextAnchor.MiddleLeft, Ui.Serif);
            if (c.sealed_) Ui.Img(cert, "seal", 236, 120, 100, 100, new Color(.2f, .25f, .6f, .85f));
            else Ui.Txt(cert, "М. П.", 256, 172, 80, 30, 19, Ui.Hex(0x8a8068), TextAnchor.MiddleCenter, Ui.Serif);
            RefreshChecks(); StartCoroutine(Drop(cert, 0));
        }
        void ClearDocuments()
        {
            ClearAssist(); foreach (var r in new[] { card, work, cert, archive }) if (r) Destroy(r.gameObject);
            card = work = cert = archive = null; photoPic = null;
            foreach (var f in furTufts) if (f) Destroy(f); furTufts.Clear();
        }

        void RunDetector() { if (canAct && detectorCharges > 0 && !blackout && !detectorUsed) StartCoroutine(Detect(cur)); }
        IEnumerator Detect(Student st)
        {
            detectorUsed = true; detectorCharges--; Spend(5); RefreshActions(); Sfx.Play("scan");
            work.SetAsLastSibling();
            var bar = Ui.Img(work, null, 8, 120, WorkW - 16, 8, new Color(.3f, .9f, .75f, .8f));
            for (float t = 0; t < 1.3f && bar; t += Time.deltaTime)
            {
                bar.rectTransform.anchoredPosition = new Vector2(8, -120 - Mathf.PingPong(t * 900, 560));
                detectorText.text = "Анализ... " + Random.Range(1, 99) + "%"; yield return null;
            }
            if (!bar || cur != st) yield break;
            Destroy(bar.gameObject);
            workBody.text = Marked(st.workText);
            bool ai = st.aiPercent >= 60;
            detectorText.text = "ИИ: " + st.aiPercent + "%  " + (ai ? "МАШИНА" : "ЧЕЛОВЕК"); detectorText.color = ai ? Ui.Red : Ui.Hex(0x3c7038);
            Sfx.Play(ai ? "bad" : "good", .6f);
        }

        IEnumerator StampAnimation(Verdict v)
        {
            work.SetAsLastSibling();
            var c = v == Verdict.Pass ? Ui.Hex(0x2f7a34) : v == Verdict.Fail ? Ui.Hex(0xb02a20) : Ui.Hex(0x2f4f8c); c.a = .88f;
            var f = Ui.Centered(Ui.Img(work, "ui_frame", 36, 420, 340, 110, c));
            Ui.Txt(f.transform, v == Verdict.Pass ? "ЗАЧЁТ" : v == Verdict.Fail ? "НЕЗАЧЁТ" : "ОХРАНА", 0, 0, 340, 104, 62, c, TextAnchor.MiddleCenter, null, FontStyle.Bold);
            f.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(6f, 14f));
            for (float t = 0; t < 1; t += Time.deltaTime / .13f) { f.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1, t * t); yield return null; }
            f.transform.localScale = Vector3.one; Sfx.Play("stamp");
            var home = root.anchoredPosition;
            for (int i = 0; i < 5; i++) { root.anchoredPosition = home + Random.insideUnitCircle * (6 - i); yield return null; }
            root.anchoredPosition = home;
            yield return new WaitForSeconds(.55f);
        }
    }
}
