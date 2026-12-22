using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    // Титул, утренний вестник, итоги дня, концовки.
    public partial class Game
    {
        RectTransform screenPanel;
        bool next;

        RectTransform OpenScreen(float shade)
        {
            next = false;
            OpenPicture("title");
            if (shade > 0) Ui.Fill(screenPanel, new Color(.04f, .05f, .05f, shade));
            return screenPanel;
        }
        Image backdrop;
        /// <summary>Страница с картинкой на весь экран. То, что должно совпасть с картинкой, кладётся в backdrop.</summary>
        void OpenPicture(string sprite)
        {
            screenPanel = Ui.Page(root, Color.black); backdrop = Stretch.Add(Ui.Img(screenPanel, sprite, 0, 0, 1920, 1080, null, true), Stretch.Mode.Cover);
        }
        void MenuButton() { Ui.Btn(screenPanel, "В меню", 1690, 18, 200, 54, Ui.Steel, AskLeave, 24); }
        IEnumerator CloseScreen() { yield return Fade(1); Destroy(screenPanel.gameObject); }

        IEnumerator TitleScreen()
        {
            var p = OpenScreen(0); Sfx.Music(true);
            Ui.Txt(p, "ЗАЧЁТКУ,", 96, 90, 1100, 130, 116, Ui.Lamp, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            Ui.Txt(p, "ПОЖАЛУЙСТА", 96, 206, 1100, 130, 116, Ui.Paper, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            Ui.Txt(p, "Шесть дней зачётной недели. Вы — преподаватель.\nНе все в очереди студенты. Не все в очереди люди.", 100, 350, 1000, 80, 27, Ui.Dim);
            float y = 448;
            if (HasSave)
            {
                var old = JsonUtility.FromJson<SaveState>(PlayerPrefs.GetString(SaveKey));
                Ui.Btn(p, "Продолжить: день " + old.day, 100, y, 460, 76, Ui.Lamp, () => { s = old; next = true; }, 30); y += 86;
            }
            Ui.Btn(p, "Новая неделя", 100, y, 460, 76, HasSave ? Ui.Steel : Ui.Lamp, () => ShowModes(p, false), 30); y += 86;
            int record = PlayerPrefs.GetInt(RecordKey, 0);
            Ui.Btn(p, "Бесконечная суббота" + (record > 0 ? ", рекорд " + record : ""), 100, y, 460, 76, Ui.Steel, () => ShowModes(p, true), 26); y += 86;
            Ui.Btn(p, "Концовки: " + AllEndings.Count(e => Seen(e[0])) + " из " + AllEndings.Count(), 100, y, 460, 64, Ui.Steel, () => ShowGallery(p), 24); y += 74;
            Ui.Btn(p, "Настройки", 100, y, 460, 64, Ui.Steel, () => ShowSettings(p), 24); y += 74;
            Ui.Btn(p, "Выход", 100, y, 460, 64, Ui.Steel, Application.Quit, 26);
            yield return Fade(0);
            while (!next) yield return null;
            Sfx.Music(false);
            yield return CloseScreen();
        }

        static string RecordKey { get { return SaveKey + ".record"; } }
        void ShowSettings(Transform parent)
        {
            var bg = Ui.Page(parent, new Color(.03f, .04f, .04f, 1));
            Ui.Txt(bg, "НАСТРОЙКИ", 100, 90, 900, 80, 56, Ui.Lamp, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            SettingButtons(bg, 100, 210, 560);
            Button t = null; t = Ui.Btn(bg, "Показать обучение заново", 100, 366, 560, 66, Ui.Steel, () => { PlayerPrefs.DeleteKey(TutorialKey); Ui.Label(t).text = "Обучение включено"; }, 24);
            Ui.Btn(bg, "Назад", 100, 480, 560, 82, Ui.Lamp, () => { PlayerPrefs.Save(); Destroy(bg.gameObject); }, 30);
        }
        void ShowModes(Transform parent, bool endless)
        {
            var bg = Ui.Page(parent, new Color(.03f, .04f, .04f, 1));
            Ui.Txt(bg, endless ? "БЕСКОНЕЧНАЯ СУББОТА" : "КАКАЯ БУДЕТ НЕДЕЛЯ?", 100, 80, 1700, 80, 56, Ui.Lamp, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            Ui.Txt(bg, endless ? "Без сюжета. Все правила сразу, каждый раз новый предмет, ипотека растёт. Сколько верных решений продержитесь?" : HasSave ? "Прошлое сохранение будет заменено новой неделей." : "Сюжет одинаковый, отличается только темп.", 100, 168, 1700, 40, 26, Ui.Dim);
            string[] n = { "Спокойно", "Как положено", "Строго" }, d = { "Время идёт медленнее. Увольняют после девяти выговоров. Удобно следить за сюжетом.", "Обычный темп. Шесть выговоров до увольнения.", "Время летит. Четыре выговора, и вы свободны. От работы." }; Color[] c = { Ui.Green, Ui.Lamp, Ui.Red };
            for (int i = 0; i < 3; i++)
            {
                int m = i; var b = Ui.Btn(bg, "", 100 + i * 580, 260, 550, 420, Ui.Paper, () => { s = new SaveState { mode = m, endless = endless }; if (endless) s.day = Content.Days; next = true; });
                Ui.Img(b.transform, null, 12, 12, 526, 14, c[i]);
                Ui.Txt(b.transform, n[i], 36, 60, 480, 60, 42, Ui.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold); Ui.Txt(b.transform, d[i], 36, 140, 480, 240, 28, Ui.Ink, TextAnchor.UpperLeft, Ui.Serif);
            }
            Ui.Btn(bg, "Назад", 100, 760, 420, 82, Ui.Steel, () => Destroy(bg.gameObject), 30);
        }

        // ---------------------------------------------------------------- обучение на первом студенте
        static string TutorialKey { get { return SaveKey + ".tutorial"; } }
        bool NeedTutorial { get { return s.day == 1 && !s.endless && PlayerPrefs.GetInt(TutorialKey, 0) == 0; } }
        GameObject tutorialPanel; bool teaching;
        IEnumerator Tutorial()
        {
            pauses++; yield return new WaitForSeconds(.5f); RefreshBook(BookPage.Answers); teaching = true; RefreshActions();
            // x, y, ширина, высота подсветки; где стоит табличка; текст
            var steps = new[] {
                new object[] { Around(0, student), new Vector2(1130, 420), "Это студент. Сравните лицо с фото в билете. Причёска и очки могут измениться, а форма лица, глаза и нос нет." },
                new object[] { Around(6, card), new Vector2(180, 380), "Билет. Кроме фото, важны группа и имя." },
                new object[] { Around(6, sheet), new Vector2(480, 380), "Ведомость. Найдите фамилию студента: группа должна совпасть с билетом." },
                new object[] { Around(6, work), new Vector2(180, 380), "Реферат. Два и больше машинных оборота выдают ИИ. Признаки записаны в методичке, вкладка «ИИ». Сомневаетесь — включите ИИ-детектор." },
                new object[] { Around(6, qButtons[0], qButtons[2]), new Vector2(180, 380), "Задайте вопросы по предмету. Неверный ответ станет красным, верный тёмно-зелёным. Нужно хотя бы два верных из трёх." },
                new object[] { Around(6, book), new Vector2(480, 380), "Методичка. В ней верные ответы на вопросы этого студента. Заданный вопрос отмечен стрелкой, а если ответ неверный, он красный. Вкладки сверху: правила, ИИ, осмотр." },
                new object[] { Around(6, stamps[0], stamps[2]), new Vector2(180, 480), "Решайте. Всё верно — ЗАЧЁТ. Не знает предмет — НЕЗАЧЁТ. Другое нарушение — ОХРАНА. Этот студент честный, можно не бояться." } };
            for (int i = 0; i < steps.Length; i++)
            {
                var r = (Rect)steps[i][0]; var at = (Vector2)steps[i][1]; bool go = false, skip = false; var shadeColor = new Color(.02f, .03f, .03f, .72f);
                var bg = Ui.Rect(root, "Tutorial", 0, 0, 1920, 1080); Ui.Fill(bg, Color.clear, true); tutorialPanel = bg.gameObject;
                float vt = -Layout.Top, vb = 1080 + Layout.Bottom, vw = Layout.W;
                Ui.Img(bg, null, 0, vt, vw, r.y - vt, shadeColor); Ui.Img(bg, null, 0, r.yMax, vw, vb - r.yMax, shadeColor); Ui.Img(bg, null, 0, r.y, r.x, r.height, shadeColor); Ui.Img(bg, null, r.xMax, r.y, vw - r.xMax, r.height, shadeColor);
                Ui.Img(bg, "ui_frame", r.x, r.y, r.width, r.height, Ui.Lamp);
                var box = Ui.Img(bg, "ui_panel", at.x, at.y, 700, 270, Ui.Paper).transform;
                Ui.Txt(box, (i + 1) + " из " + steps.Length, 30, 18, 300, 32, 21, Ui.Hex(0x7a6a50)); Ui.Fit(Ui.Txt(box, (string)steps[i][2], 30, 52, 640, 126, 28, Ui.Ink, TextAnchor.UpperLeft, Ui.Serif), 20);
                Ui.Btn(box, i == steps.Length - 1 ? "Начать" : "Дальше", 440, 188, 230, 62, Ui.Lamp, () => go = true, 25); if (i < steps.Length - 1) Ui.Btn(box, "Пропустить", 30, 188, 230, 62, Ui.Steel, () => skip = true, 22);
                yield return null;
                while (!go && !skip && !(Input.GetKeyDown(KeyCode.Space) && !paused)) yield return null;
                Destroy(tutorialPanel); tutorialPanel = null; if (skip) break;
            }
            teaching = false; RefreshActions(); PlayerPrefs.SetInt(TutorialKey, 1); pauses = Mathf.Max(0, pauses - 1);
        }

        IEnumerator BriefingScreen()
        {
            var p = OpenScreen(.72f); var endlessNews = s.endless ? PickLine(Content.EndlessNews) : null;
            var n = Ui.Img(p, "paper", 110, 90, 900, 850).transform;
            Ui.Txt(n, "ВЕСТНИК УНИВЕРСИТЕТА № 13", 50, 34, 800, 40, 27, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Bold);
            Ui.Txt(n, Content.DayNames[s.day - 1] + ", " + Content.Date(s.day) + ". Предмет: " + Today.name.ToLower(), 50, 76, 800, 34, 23, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Italic);
            Ui.Img(n, null, 50, 116, 800, 3, Ui.Ink);
            Ui.Fit(Ui.Txt(n, s.endless ? endlessNews[0] : Content.Headlines[s.day - 1], 50, 130, 800, 130, 54, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Bold), 30);
            Ui.Fit(Ui.Txt(n, s.endless ? endlessNews[1] : Content.News[s.day - 1], 60, 280, 780, 220, 33, Ui.Ink, TextAnchor.UpperLeft, Ui.Serif), 20);
            Ui.Img(n, null, 50, 512, 800, 2, Ui.Ink);
            var hot = Bulletins();
            Ui.Txt(n, s.day == 1 ? "КАК ПРИНИМАТЬ" : hot.Count > 0 ? "СРОЧНО В НОМЕР" : "ПОГОДА И ПРОЧЕЕ", 60, 526, 780, 36, 25, Ui.Ink, TextAnchor.MiddleLeft, Ui.Serif, FontStyle.Bold);
            Ui.Fit(Ui.Txt(n, s.day == 1
                ? "Сравните лицо с фото, билет с ведомостью, прочитайте работу и задайте три вопроса. Верные ответы лежат в методичке, она на столе справа. Потом ставьте печать.\n\nВремя идёт с 9:00 до 17:00, каждый вопрос его тратит. Первая ошибка дня прощается, дальше штраф и выговор. Наберёте выговоров: " + StrikeLimit + " — уволят.\n\nКлавиши: 1–3 вопросы, Tab и колесо мыши листают методичку, Esc пауза. Бумаги можно двигать."
                : hot.Count > 0 ? string.Join("\n\n", hot.ToArray())
                : "−" + (7 + s.day * 3) + " °C, снег. В буфете кончились сосиски, осталось тесто.\n\nНервы на нуле — конец недели. Их лечат кофе, кот, еда и тёплая квартира.\n\n" + (s.day >= 3 ? "Осмотр разрешён приказом ректора: глаза, зубы, руки." : "Тряпку просьба не стирать: чистая не работает."),
                60, 570, 780, 250, 25, Ui.Ink, TextAnchor.UpperLeft, Ui.Serif), 17);

            var r = Ui.Img(p, "book", 1060, 90, 750, 700).transform; bool notes = s.notes.Count > 0; float rulesH = notes ? 250 : 570;
            Ui.Txt(r, s.day == 1 ? "ПРАВИЛА ДОПУСКА" : "ЧТО НОВОГО В ПРАВИЛАХ", 64, 36, 650, 44, 31, Ui.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            var b = new StringBuilder(); foreach (var x in Content.NewRules[s.day - 1]) b.Append("— ").Append(x).Append("\n\n");
            if (s.day == 1) b.Append(Content.WhereTo(1)).Append("\n<b>ЗАЧЁТ</b> — всё в порядке.");
            else b.Append("Старые правила действуют. Все они в методичке, раздел «Правила».");
            Ui.Scroll(Ui.Img(r, null, 56, 90, 652, rulesH + 6, Color.clear, true).rectTransform, 8, 6, 640, rulesH, 27, Ui.Ink, Ui.Serif).Set(b.ToString());
            if (notes)
            {
                Ui.Img(r, null, 64, 358, 636, 2, Ui.Ink);
                Ui.Txt(r, "МОЙ БЛОКНОТ" + (s.evidence > 0 ? ". Улик: " + s.evidence : ""), 64, 368, 636, 38, 26, Ui.Hex(0x34507a), TextAnchor.MiddleLeft, null, FontStyle.Bold);
                Ui.Scroll(Ui.Img(r, null, 56, 406, 652, 262, Color.clear, true).rectTransform, 8, 6, 640, 252, 21, Ui.Hex(0x20365a), Ui.Hand).Set(string.Join("\n", s.notes.ToArray()), false, true);
            }
            MenuButton();
            Ui.Btn(p, "Впустить первого", 1060, 830, 750, 110, Ui.Lamp, () => next = true, 38);
            yield return Fade(0);
            while (!next) yield return null;
            yield return CloseScreen();
        }

        IEnumerator SummaryScreen()
        {
            const int Food = 350, Heat = 300; int Rent = 850 + (s.endless ? (s.wave - 1) * 100 : 0);
            bool food = true, heat = true;
            var p = OpenScreen(.78f);
            var n = Ui.Img(p, "paper", 110, 90, 800, 850).transform;
            Ui.Txt(n, s.endless ? "СУББОТА № " + s.wave + " ОКОНЧЕНА" : "ДЕНЬ " + s.day + " ОКОНЧЕН", 50, 34, 700, 56, 42, Ui.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            var left = Ui.Txt(n, "", 50, 110, 460, 360, 27, Ui.Ink); var right = Ui.Txt(n, "", 510, 110, 240, 360, 27, Ui.Ink, TextAnchor.UpperRight);
            left.text = "Принято студентов\nОшибок\nЗаработано\nШтрафы\n\nВ кошельке\nИпотека";
            Ui.Img(n, null, 50, 372, 700, 2, Ui.Ink);
            Button bFood = null, bHeat = null; Text total = null, mood = null; Transform shop = null;
            System.Action refresh = null;
            refresh = () =>
            {
                right.text = dayServed + "\n" + mistakesToday + "\n" + dayIncome + " ₽\n" + (dayFines > 0 ? "−" : "") + dayFines + " ₽\n\n" + s.money + " ₽\n−" + Rent + " ₽";
                Ui.Label(bFood).text = (food ? "Ужин: −" + Food + " ₽" : "Без ужина (нервы −12)"); bFood.image.color = food ? Ui.Green : Ui.Steel;
                Ui.Label(bHeat).text = (heat ? "Отопление: −" + Heat + " ₽" : "Без отопления (нервы −10)"); bHeat.image.color = heat ? Ui.Green : Ui.Steel;
                int rest = s.money - Rent - (food ? Food : 0) - (heat ? Heat : 0);
                total.text = "К утру останется: " + rest + " ₽"; total.color = rest < 0 ? Ui.Red : Ui.Ink;
                int d = Night(food, heat); mood.text = "Нервы: " + s.nerves + " → " + Mathf.Clamp(s.nerves + d, 0, 100) + (rest < 0 ? "\nДенег меньше нуля — неделя закончится." : "");
                foreach (Transform t in shop) Destroy(t.gameObject);
                ShopItem(shop, 0, "Батарейки для детектора", "5 зарядов в день вместо 3", 700, s.upBattery, () => s.upBattery = true, refresh);
                ShopItem(shop, 1, "Кофеварка на кафедру", "каждую ночь нервы +10", 900, s.upCoffee, () => s.upCoffee = true, refresh);
                ShopItem(shop, 2, "Тряпка из столовой", "грязнее, фурри уходят быстрее", 500, s.upRag, () => s.upRag = true, refresh);
                ShopItem(shop, 3, "Лупа", "клик по фото в билете увеличит его", 600, s.upLoupe, () => s.upLoupe = true, refresh);
            };
            bFood = Ui.Btn(n, "", 50, 400, 700, 72, Ui.Green, () => { food = !food; refresh(); }, 25, Color.white);
            bHeat = Ui.Btn(n, "", 50, 484, 700, 72, Ui.Green, () => { heat = !heat; refresh(); }, 25, Color.white);
            total = Ui.Txt(n, "", 50, 584, 700, 44, 32, Ui.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            mood = Ui.Txt(n, "", 50, 634, 700, 80, 25, Ui.Ink);
            Ui.Txt(n, "Выговоры: " + s.strikes + " из " + StrikeLimit + (EgorDay ? "\nУдержано из-за Егора: " + s.egorDebt + " ₽, вернут за папку" : "") + (s.envelopes > 0 ? "\nКонвертов в ящике: " + s.envelopes + " на " + s.dirty + " ₽. Полиция придёт завтра" : ""), 50, 722, 700, 110, 24, Ui.Ink);
            Ui.Txt(p, "ХОЗТОВАРЫ", 960, 90, 800, 56, 38, Ui.Paper, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            shop = Ui.Rect(p, "Shop", 960, 160, 850, 620);
            MenuButton();
            Ui.Btn(p, s.endless ? "Ещё одна суббота" : s.day == Content.Days ? "Сдать ведомости" : "Лечь спать", 960, 830, 850, 110, Ui.Lamp, () => next = true, 38);
            refresh();
            yield return Fade(0);
            while (!next) yield return null;
            s.money -= Rent + (food ? Food : 0) + (heat ? Heat : 0); s.nerves = Mathf.Clamp(s.nerves + Night(food, heat), 0, 100);
            s.tired = Mathf.Clamp(s.tired * .6f + 4 + (food ? 0 : 14) + (heat ? 0 : 14) - (s.upCoffee ? 6 : 0), 0, 45);
            if (s.money < 0 || s.nerves <= 0) over = true;
            yield return CloseScreen();
        }
        int Night(bool food, bool heat) { return (food && heat ? 18 : 6) - (food ? 0 : 12) - (heat ? 0 : 10) + (s.upCoffee ? 10 : 0); }
        void ShopItem(Transform shop, int i, string name, string about, int price, bool owned, System.Action buy, System.Action refresh)
        {
            var box = Ui.Img(shop, "ui_panel", 0, i * 152, 850, 138, Ui.Hex(0xcfc4a0)).transform;
            Ui.Txt(box, name, 28, 18, 540, 44, 28, Ui.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            Ui.Txt(box, about, 28, 66, 540, 50, 22, Ui.Ink);
            var b = Ui.Btn(box, owned ? "Куплено" : price + " ₽", 590, 30, 232, 78, Ui.Lamp, () => { s.money -= price; buy(); Sfx.Play("coin"); refresh(); }, 28);
            b.interactable = !owned && s.money >= price;
        }

        /// <summary>Копия лица для экрана концовки: исходную текстуру уберёт HideStudent.</summary>
        Texture2D CopyFace()
        {
            var t = new Texture2D(Portrait.W, Portrait.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; t.SetPixels32(faceIdle.GetPixels32()); t.Apply(); return t;
        }

        IEnumerator EndingScreen()
        {
            inWeek = false; string title, text; Color c = Ui.Paper; string[] cast = new string[0];
            float acc = s.checkedTotal > 0 ? s.correctTotal / (float)s.checkedTotal : 0;
            Ending story;
            if (s.nerves <= 0) { title = "АКАДЕМИЧЕСКИЙ ОТПУСК"; c = Ui.Red; text = "Вы встали, аккуратно сложили ведомость самолётиком и запустили его в окно. Врач прописал тишину, чай и ни одного студента до весны."; }
            else if (s.strikes >= StrikeLimit) { title = "УВОЛЕНЫ"; c = Ui.Red; text = "Шестой выговор. Декан молча забрал печать. На вашем месте теперь сидит молодой специалист. Он ни разу не моргнул за всё собеседование."; }
            else if (s.money < 0) { title = "НОВАЯ КАРЬЕРА"; c = Ui.Red; text = "Ипотека победила. Теперь вы курьер: ноги болят, зато платят вовремя. Первый заказ — пицца в общежитие. Дверь открыл ваш студент. Чаевых не дал."; }
            else if (StoryEndings.TryGetValue(s.ending, out story)) { title = story.title; text = story.text; c = story.color; cast = story.cast; }
            else if (s.corruption >= 3) { title = "ПРОВЕРКА"; c = Ui.Red; text = "В субботу вечером в дверь постучали. Комиссия сложила ваши конверты в один большой конверт. Студенты, купившие зачёт, пришли поддержать вас. Свою фамилию без ошибок написали двое."; }
            else if (s.doublesPassed >= 2) { title = "КАФЕДРА ДВОЙНИКОВ"; c = Ui.Red; text = "Вы пропустили их: " + s.doublesPassed + ". К вечеру субботы коллеги в преподавательской повернулись к вам одновременно. У всех прекрасные зубы. Очень много прекрасных зубов."; }
            else if (s.furryLost >= 3) { title = "ПОЧЁТНЫЙ ЧЛЕН СТАИ"; c = Ui.Lamp; text = "Вас обнимали слишком часто. В понедельник вы нашли на столе пушистые уши с вашим именем. Самое странное: они вам идут."; }
            else if (acc >= .88f && s.corruption == 0) { title = "ЗАСЛУЖЕННЫЙ ПРЕПОДАВАТЕЛЬ"; c = Ui.Lamp; text = "Ни одного купленного зачёта и почти ни одной ошибки. Студенты боятся вас и рассказывают о вас первокурсникам. Кот перебрался жить на ваш стол. Это высшая награда кафедры."; }
            else { title = "НЕДЕЛЯ ПОЗАДИ"; c = Ui.Green; text = "Ведомости сданы, снег падает, в коридоре наконец пусто. Впереди экзамены. Те же лица, те же рефераты. Но это уже после праздников."; }
            string extra = s.goshaDone ? "\nГоша Пересдачин: сдал" : s.day == Content.Days ? "\nГоша Пересдачин: придёт летом" : "";
            if (s.endless)
            {
                int best = PlayerPrefs.GetInt(RecordKey, 0); bool newRecord = s.correctTotal > best; if (newRecord) PlayerPrefs.SetInt(RecordKey, s.correctTotal);
                title = newRecord ? "НОВЫЙ РЕКОРД: " + s.correctTotal : "СУББОТА КОНЧИЛАСЬ"; c = newRecord ? Ui.Lamp : Ui.Paper;
                text = (s.nerves <= 0 ? "Кончились нервы." : s.money < 0 ? "Кончились деньги." : "Кончилось терпение деканата.") + " Вы продержались суббот: " + s.wave + ". Верных решений: " + s.correctTotal + ", рекорд: " + Mathf.Max(best, s.correctTotal) + ".\n\nГде-то в коридоре уже занимают очередь на следующую."; extra = "";
            }
            else { Unlock(title); PlayerPrefs.DeleteKey(SaveKey); } PlayerPrefs.Save();
            StopMidEvents(); HideStudent(); cur = null;
            var p = OpenScreen(.82f); Sfx.Music(true);
            Ui.Txt(p, title, 160, 110, 1600, 120, 84, c, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            Ui.Fit(Ui.Txt(p, text, 164, 250, 1500, 300, 33, Ui.Paper, TextAnchor.UpperLeft, Ui.Serif), 22);
            for (int i = 0; i < cast.Length; i++) { BuildActor(cast[i]); var pic = Ui.Raw(p, cast[i], CopyFace(), 1470 - (cast.Length - 1 - i) * 335, 590, 420, 490); Stretch.Add(pic, Stretch.Mode.Bottom); if (i % 2 == 1) pic.transform.SetSiblingIndex(3); }
            HideStudent();
            Ui.Txt(p, "Проверено студентов: " + s.checkedTotal + "\nВерных решений: " + Mathf.RoundToInt(acc * 100) + "%\nВзяток и услуг декану: " + s.corruption + (s.kickbacks > 0 ? ", откатов полиции: " + s.kickbacks : "") + "\nФурри изгнано: " + s.furryBeaten + ", обняли вас: " + s.furryLost + "\nДвойников пропущено: " + s.doublesPassed + extra, 164, 580, 700, 250, 27, Ui.Dim);
            Ui.Btn(p, "В главное меню", 164, 850, 480, 92, Ui.Lamp, () => next = true, 32);
            yield return Fade(0);
            while (!next) yield return null;
            Sfx.Music(false);
            yield return CloseScreen();
        }
    }
}
