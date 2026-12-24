using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    // Всё, что мешает принимать зачёт.
    public partial class Game
    {
        bool ragHeld, ragWanted, phoneAnswered, blackout; bool asking; int fuseHits, choice; bool furOnDocs;
        Image held; RawImage dark; Text darkHint; GameObject cat, choicePanel;
        readonly List<Coroutine> mids = new List<Coroutine>();
        readonly List<GameObject> furTufts = new List<GameObject>();
        Vector2? fakePointer;   // подставной курсор для автопроверки

        /// <summary>Курсор в координатах макета (0..1920, 0..1080, ось Y вниз).</summary>
        Vector2 Pointer()
        {
            if (fakePointer.HasValue) return fakePointer.Value;
            Vector2 p; RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Input.mousePosition, null, out p);
            return new Vector2(p.x + 960, 540 - p.y);
        }

        IEnumerator Ask(string title, string body, params string[] options)
        {
            while (asking) yield return null;        // окна открываются строго по очереди
            asking = true; yield return null; yield return null;   // прошлый вопрос успевает прочитать свой ответ
            pauses++; choice = -1;
            var bg = Ui.Page(root, new Color(0, 0, 0, .55f)); choicePanel = bg.gameObject;
            var p = Ui.Img(bg, "ui_panel", 510, 270, 900, 250 + options.Length * 78, Ui.Paper, true).transform;
            Ui.Txt(p, title, 40, 26, 820, 48, 34, Ui.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            Ui.Fit(Ui.Txt(p, body, 40, 82, 820, 134, 25, Ui.Ink, TextAnchor.UpperLeft, Ui.Serif), 17);
            for (int i = 0; i < options.Length; i++) { int n = i; Ui.Btn(p, options[i], 40, 226 + i * 78, 820, 68, Ui.Hex(0xc9bd98), () => choice = n, 24); }
            while (choice < 0) yield return null;
            Destroy(bg.gameObject); choicePanel = null; asking = false; pauses--;
        }

        // ---------------------------------------------------------------- фурри и тряпка
        void RagClick()
        {
            if (!ragWanted) { Say("Вы", "Тряпка мокрая и очень грязная. Она ещё пригодится."); return; }
            if (ragHeld) return;
            ragHeld = true; rag.enabled = false; Sfx.Play("splat");
            held = Ui.Centered(Ui.Img(root, "rag", 0, 0, 224, 176)); held.rectTransform.anchorMin = held.rectTransform.anchorMax = new Vector2(0, 1);
            Cursor.visible = false;
        }
        void DropRag() { ragHeld = false; ragWanted = false; rag.enabled = true; rag.transform.localScale = Vector3.one; Cursor.visible = true; if (held) Destroy(held.gameObject); }

        bool ragWon; float fightX;
        bool fakeClick;   // подставной щелчок для автопроверки
        bool Clicked() { if (fakeClick) { fakeClick = false; return true; } return !paused && Input.GetMouseButtonDown(0); }

        /// <summary>Бой с тряпкой: бить по цели, пока не вышло время. Каждый удар оставляет развод. Результат в ragWon.</summary>
        IEnumerator RagFight(MaskableGraphic f, string name, float limit, float power, string[] hurt, System.Action<float> onHp, float enterX = 544, bool keepSmears = false)
        {
            const float Swing = .2f, Impact = .08f, HitDamage = 10.5f;
            var hud = Ui.Img(front, "ui_panel", 264, 52, 560, 84, Ui.Hex(0x3a3f3c)).transform;
            var hint = Ui.Txt(hud, "ХВАТАЙТЕ ТРЯПКУ!", 14, 6, 532, 32, 24, Ui.Lamp, TextAnchor.MiddleCenter, null, FontStyle.Bold);
            Ui.Img(hud, null, 16, 42, 528, 14, Ui.Hex(0x1c201e)); var hpBar = Ui.Img(hud, null, 16, 42, 528, 14, Ui.Hex(0xd07a3a));
            Ui.Img(hud, null, 16, 62, 528, 8, Ui.Hex(0x1c201e)); var timeBar = Ui.Img(hud, null, 16, 62, 528, 8, Ui.Steel);
            ragWanted = true; fakeClick = false;
            var mask = f.gameObject.AddComponent<Mask>();   // разводы не вылезают за силуэт
            var smears = new List<GameObject>();
            float cx = SceneW / 2, targetX = cx, nextDodge = 1.2f, hp = 100, left = limit, entered = 0, shout = 0, swing = Swing, flinch = 0, side = 1, kick = 0; bool landed = true; int hits = 0;
            while (left > 0 && hp > 0 && !over)
            {
                if (choicePanel) { yield return null; continue; }   // звонок ставит драку на паузу
                float dt = Time.deltaTime; entered = Mathf.Min(1, entered + dt * 2.5f); left -= dt; nextDodge -= dt; shout -= dt; flinch = Mathf.Max(0, flinch - dt * 5); kick = Mathf.Lerp(kick, 0, dt * 9);
                if (nextDodge <= 0) { nextDodge = Random.Range(.55f, 1.25f); targetX = Random.Range(290f, 800f); }
                if (ragHeld) cx = Mathf.Lerp(cx, targetX, dt * (2.4f + s.day * .13f));
                fightX = cx;
                float scale = Mathf.Lerp(.9f, 1.28f, 1 - left / limit);
                float cy = StudentY + 290 + Mathf.Abs(Mathf.Sin(Time.time * 7)) * -16;
                f.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(enterX, cx, entered) + kick, -cy);
                // от удара цель сплющивается и заваливается в сторону взмаха
                f.rectTransform.localScale = new Vector3(scale * (1 + .13f * flinch), scale * (1 - .13f * flinch), 1);
                f.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 5) * 4 - side * 13 * flinch);
                f.color = Color.Lerp(Color.white, Ui.Hex(0xd9b060), flinch * .7f);
                if (ragHeld)
                {
                    var p = Pointer(); bool click = Clicked();
                    if (click && swing >= Swing) { swing = 0; landed = false; side = -side; Sfx.Play("swing", .7f, Random.Range(.9f, 1.15f)); }
                    swing += dt; float k = Mathf.Clamp01(swing / Swing);
                    // замах с одной стороны, удар через курсор, следующий удар с другой
                    float arc = k < 1 ? Mathf.Lerp(1, -1, Mathf.SmoothStep(0, 1, k)) : -1;
                    held.transform.SetAsLastSibling(); held.rectTransform.anchoredPosition = new Vector2(p.x - side * arc * 105, -p.y + Mathf.Abs(arc) * 60);
                    held.rectTransform.localRotation = Quaternion.Euler(0, 0, side * arc * 52); held.rectTransform.localScale = k < 1 ? new Vector3(1.3f, .85f, 1) : Vector3.one;
                    if (!landed && swing >= Impact)
                    {
                        landed = true;
                        if (Mathf.Abs(p.x - cx) < 215 * scale && Mathf.Abs(p.y - cy) < 280 * scale && p.y < SceneH)
                        {
                            hits++; hp -= HitDamage * power; if (onHp != null) onHp(hp); flinch = 1; kick = side * 46;
                            Sfx.Play("slap", 1, Random.Range(.85f, 1.2f)); StartCoroutine(Spatter(p, side));
                            var local = (Vector2)f.rectTransform.InverseTransformPoint(root.TransformPoint(new Vector3(p.x - 960, 540 - p.y, 0)));
                            var sp = Ui.Centered(Ui.Img(f.transform, "smear" + hits % 4, 240 + local.x - 126, 280 - local.y - 84, 252, 168));
                            sp.rectTransform.localScale = new Vector3(side, 1, 1); sp.rectTransform.localRotation = Quaternion.Euler(0, 0, side * Random.Range(8f, 34f)); smears.Add(sp.gameObject);
                            targetX = Mathf.Clamp(cx + side * Random.Range(110f, 260f), 290, 800); nextDodge = Random.Range(.4f, .9f);
                            if (shout <= 0) { shout = 1.5f; Say(name, PickLine(hurt)); }
                        }
                    }
                    hint.text = hits == 0 ? "БЕЙТЕ! Щёлкайте мышью по цели" : "БЕЙТЕ! Ударов: " + hits;
                }
                else { float k = 1 + .12f * Mathf.Sin(Time.time * 12); rag.transform.localScale = new Vector3(k, k, 1); }
                hpBar.rectTransform.sizeDelta = new Vector2(528 * Mathf.Max(0, hp) / 100, 14); timeBar.rectTransform.sizeDelta = new Vector2(528 * left / limit, 8);
                timeBar.color = left < 4 ? Ui.Red : Ui.Steel;
                yield return null;
            }
            f.color = Color.white; DropRag(); Destroy(hud.gameObject); ragWon = hp <= 0; fightX = cx;
            if (!keepSmears) { foreach (var sp in smears) if (sp) Destroy(sp); Destroy(mask); }
        }

        /// <summary>Брызги с тряпки в сторону удара.</summary>
        IEnumerator Spatter(Vector2 at, float side)
        {
            var drops = new RectTransform[8]; var v = new Vector2[drops.Length];
            for (int i = 0; i < drops.Length; i++)
            {
                float z = Random.Range(12f, 30f); drops[i] = Ui.Centered(Ui.Img(front, "drop", at.x - z / 2, at.y - z / 2, z, z)).rectTransform;
                v[i] = new Vector2(side * Random.Range(60f, 620f), Random.Range(-60f, 520f));
            }
            for (float t = 0; t < .6f; t += Time.deltaTime)
            {
                for (int i = 0; i < drops.Length; i++) { v[i].y -= 1700 * Time.deltaTime; drops[i].anchoredPosition += v[i] * Time.deltaTime; }
                yield return null;
            }
            foreach (var d in drops) if (d) Destroy(d.gameObject);
        }

        IEnumerator FurryVisit()
        {
            string kind = PickLine(FurryKinds);
            if (s.secret)
            {
                // Теперь известно, кто под мехом, и тряпка становится выбором
                pauses++; OpenStory(root, 0, SceneH, SceneW, ConsoleH); slip.gameObject.SetActive(false);
                BuildActor("foxmask"); faceIdle = faceBlink = faceTalk = Resources.Load<Texture2D>("Art/furry_" + kind); student.texture = faceIdle; student.gameObject.SetActive(true);
                Sfx.Play("furry", .7f); yield return SlideStudent(-420, 0, .7f);
                yield return Line("Студент в костюме", PickLine(FurryPleas));
                yield return Pick("Выпустить через запасной выход (−10 минут, Лис это запомнит)", "Правила есть правила. Взять тряпку (+150 ₽)"); int c = picked;
                if (c == 0)
                {
                    s.fox++; Spend(10); yield return Line("Студент в костюме", "Спасибо! Я вам потом курсовую сдам. Сам напишу!");
                    if (s.day == Content.Days && !s.suit && s.fox >= 2) { s.suit = true; yield return Line("Студент в костюме", "И вот. Лис просил передать. Молния на спине."); Note("Стая передала вам костюм степного волка."); ShowSlip("У вас костюм степного волка.", Ui.Lamp); }
                    yield return Leave(true);
                }
                HideStudent(); CloseStory(); pauses = Mathf.Max(0, pauses - 1);
                if (c == 0) yield break;
                s.fox--;
            }
            var f = Ui.Centered(Ui.Img(actors, "furry_" + kind, StudentX, StudentY, 480, 560));
            Sfx.Play("furry"); slip.gameObject.SetActive(false); React("shock");
            sayName.text = ""; Say("НЕ СТУДЕНТ", PickLine(Content.FurryLines));
            yield return RagFight(f, "НЕ СТУДЕНТ", 13 - s.day * .28f, s.upRag ? 1.6f : 1, Content.FurryHurt, null, -300, true);
            float cx = fightX; if (ragWon) dirtyFace = true;
            if (ragWon)
            {
                s.furryBeaten++; Earn(150); Nerves(4); Say("НЕ СТУДЕНТ", PickLine(Content.FurryLeave));
                ShowSlip("Аудитория очищена. +150 ₽ за санитарию.", Ui.Green); Sfx.Play("good");
                float x = cx;
                for (float t = 0; t < 1; t += Time.deltaTime / .8f)
                {
                    f.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(x, -420, t * t), -StudentY - 290 + Mathf.Abs(Mathf.Sin(t * 18)) * 30);
                    f.rectTransform.localScale = new Vector3(-1, 1, 1); yield return null;
                }
            }
            else if (!over)
            {
                s.furryLost++; furOnDocs = true; Spend(30); Sfx.Play("bad"); Say("НЕ СТУДЕНТ", "*обнимает* Вы такой колючий! Я ещё приду!");
                ShowSlip("Вас обняли. Полчаса ушло на чистку пиджака, на бумагах шерсть.", Ui.Red);
                for (float t = 0; t < 1; t += Time.deltaTime / 1.1f)
                {
                    float k = 1.3f + t * .9f; f.rectTransform.localScale = new Vector3(k, k, 1);
                    f.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(cx, SceneW / 2, t) + Random.Range(-6, 6), -StudentY - 290 - t * 120); yield return null;
                }
                furryFace = true; Nerves(-18);
            }
            Destroy(f.gameObject);
        }
        static readonly string[] FurryKinds = { "fox", "wolf", "cat", "bunny", "dog" };
        static readonly string[] FurryPleas = { "Я Синицына с задней парты. У меня снаружи хвост, а внутри паспорт!", "Пожалуйста! Один из них уже ходит с моей причёской!", "Мне только до запасного выхода. Я даже линять не буду!",  "За мной идут двое. Не моргают. Пожалуйста, без тряпки!", "Это я, Комаров, вторая парта! Только лицо не просите показать!", "Они стоят у лестницы и улыбаются. Можно я через вас?" };
        void ScatterFur()
        {
            furOnDocs = false;
            for (int i = 0; i < 12; i++)
            {
                var t = Ui.Centered(Ui.Img(desk, "fur", Random.Range(20, 660), Random.Range(20, 940), 150, 112, null, true)); t.rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
                var g = t.gameObject; g.AddComponent<Button>().onClick.AddListener(() => { Sfx.Play("paper"); Destroy(g); }); furTufts.Add(g);
            }
        }

        // ---------------------------------------------------------------- события между студентами
        IEnumerator CoffeeVisit()
        {
            BuildActor("zina"); student.texture = faceIdle; student.gameObject.SetActive(true); blinkAt = Time.time + 2; Sfx.Play("steps");
            yield return SlideStudent(-420, 0, .6f);
            yield return Ask("Лаборантка Зина", PickLine(Content.CoffeeOffers),
                "Взять кофе (−150 ₽, нервы +14)", "Не сейчас, спасибо");
            int drink = choice; yield return SlideStudent(0, -620, .5f); HideStudent();
            if (drink != 0) yield break;
            s.money -= 150; Nerves(14); Spend(5); coffeeRest += 25; React("warm", 2.5f); ShowSlip(PickLine(Content.CoffeeDone), Ui.Lamp);
        }
        IEnumerator FireAlarm()
        {
            Sfx.Play("alarm"); React("shock"); yield return new WaitForSeconds(.5f);
            yield return Ask("Пожарная тревога", PickLine(Content.FireOffers),
                "Выйти на улицу (−40 минут, нервы +8)", "Остаться и принимать дальше");
            if (choice == 0) { Spend(40); Nerves(8); ShowSlip(PickLine(Content.FireOut), Ui.Steel); }
            else if (Random.value < .4f) { Nerves(-16); s.money -= 200; Sfx.Play("bad"); ShowSlip("Это была не учебная. Штраф 200 ₽, пиджак пахнет костром.", Ui.Red); }
            else ShowSlip("Тревога и правда учебная. Вы сэкономили сорок минут.", Ui.Green);
        }
        void BuildInspector()
        {
            var l = new Look { head = 2, eyes = 1, nose = 2, mouth = 2, brows = 1, hair = 5, hairColor = 4, skin = 0, body = 5, bodyColor = 4, glasses = 1 };
            var r = Ui.Raw(inspector.transform, "Commission", Portrait.Bust(l, FaceMode.Idle, false), 752, 176, 330, 385); r.color = Ui.Hex(0x9a9f9a);
            inspector.gameObject.SetActive(false);
        }
        void InspectorArrives()
        {
            inspectorLeft = 2; inspector.gameObject.SetActive(true); Sfx.Play("dread"); React("shock");
            Say("КОМИССИЯ", "Не обращайте на меня внимания. Я просто всё записываю.");
            ShowSlip("Комиссия смотрит на двух следующих студентов: и оплата, и штраф вдвое.", Ui.Blue);
        }
        IEnumerator FlirtOffer()
        {
            canAct = false; RefreshActions(); var st = cur;
            StudentSays("Подождите! Не надо печать. Давайте обсудим это за чашкой кофе? Я знаю место, где наливают без очереди.");
            yield return new WaitForSeconds(.9f);
            yield return Ask("Чашка кофе за зачёт", st.first + " наматывает на палец ленточку от зачётки и смотрит так, будто выучила хотя бы это. Билет при этом лежит вверх ногами.",
                "«Уговорили». Поставить зачёт за обаяние", "«Кофе пью один, пересдача в январе». Незачёт (нервы +4)", "«Вот методичка, вот час. Потом спрошу честно» (−20 минут)");
            if (choice == 0) { s.corruption++; verdict = Verdict.Pass; yield break; }
            if (choice == 1) { s.principle++; Nerves(4); verdict = Verdict.Fail; yield break; }
            Spend(20); Generator.Prepare(st); s.principle++; StudentSays("Серьёзно? Час? Ладно... Ого, а тут, оказывается, понятно написано. Спрашивайте, я готова.");
            ShowSlip("Она правда села и прочитала. Задайте вопросы заново и решайте по ответам.", Ui.Green); canAct = true; RefreshActions(); RefreshBook(BookPage.Answers);
        }
        IEnumerator BribeOffer()
        {
            canAct = false; RefreshActions(); var st = cur;
            int sum = 600 + s.day * 80;
            StudentSays(PickLine(Content.BribeStart));
            yield return new WaitForSeconds(.9f);
            yield return Ask("Конверт на столе", Generator.Speak(st.first + " пододвигает к вам конверт. Внутри " + sum + " ₽ и " + PickLine(Content.BribeThing) + "." + (s.envelopes > 0 ? " В ящике уже лежит конвертов: " + s.envelopes + ". Капитан Откатов это чует." : " За конвертами следит полиция."), st.female),
                "Взять " + sum + " ₽ и поставить зачёт", "Вернуть конверт, поставить незачёт", "Сообщить в деканат (премия 150 ₽, −15 минут)");
            if (choice == 0)
            {
                // Штрафа за купленный зачёт нет, но три таких приводят к проверке в конце недели
                TakeEnvelope(sum); st.bought = true; Earn(sum);
                Sfx.Play("coin"); verdict = Verdict.Pass;
            }
            else { s.principle++; if (choice == 2) { Earn(150); Spend(15); } verdict = Verdict.Fail; }
            RefreshStatus();
        }

        // ---------------------------------------------------------------- события во время ответа
        void StartMid(MidEvent e)
        {
            switch (e)
            {
                case MidEvent.Cat: mids.Add(StartCoroutine(CatVisit())); break;
                case MidEvent.Roach: mids.Add(StartCoroutine(RoachVisit())); break;
                case MidEvent.Plane: mids.Add(StartCoroutine(PaperPlane())); break;
                case MidEvent.Blackout: mids.Add(StartCoroutine(BlackoutEvent())); break;
                case MidEvent.Quirk: mids.Add(StartCoroutine(QuirkVisit())); break;
                default: mids.Add(StartCoroutine(PhoneCall(e))); break;
            }
        }
        void StopMidEvents()
        {
            foreach (var c in mids) if (c != null) StopCoroutine(c);
            mids.Clear(); SetQuirk(Quirk.None);
            if (cat) Destroy(cat); if (roach) Destroy(roach); if (plane) Destroy(plane); if (dark) Destroy(dark.gameObject); if (darkHint) Destroy(darkHint.gameObject); if (choicePanel) Destroy(choicePanel);
            blackout = false; asking = false; pauses = 0; phone.transform.localRotation = Quaternion.identity; phone.color = Color.white;
        }

        IEnumerator CatVisit()
        {
            yield return new WaitForSeconds(Random.Range(5f, 10f));
            var c = Ui.Img(desk, "cat", desk.sizeDelta.x, 470, 650, 320, null, true); cat = c.gameObject;
            int pets = 0; c.gameObject.AddComponent<Button>().onClick.AddListener(() => { pets++; Sfx.Play("purr"); React("warm", 1); });
            Sfx.Play("mew"); ShowSlip(PickLine(Content.CatLines), Ui.Lamp);
            for (float t = 0; t < 1; t += Time.deltaTime / .7f) { if (!c) yield break; c.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(desk.sizeDelta.x, 90, Mathf.SmoothStep(0, 1, t)), -470 + Mathf.Abs(Mathf.Sin(t * 12)) * 14); yield return null; }
            float wait = 35; int seen = 0; float squash = 0;
            while (pets < 6 && wait > 0)
            {
                if (!c) yield break;   // стол уже убрали вместе с котом
                wait -= Time.deltaTime; if (pets != seen) { seen = pets; squash = 1; } squash = Mathf.Max(0, squash - Time.deltaTime * 5);
                c.rectTransform.localScale = new Vector3(1 + squash * .05f, 1 - squash * .08f + Mathf.Sin(Time.time * 2) * .008f, 1); yield return null;
            }
            if (pets >= 6) { Nerves(8); Sfx.Play("mew"); ShowSlip("Кот доволен. Нервы +8.", Ui.Green); }
            for (float t = 0; t < 1; t += Time.deltaTime / .7f) { if (!c) yield break; c.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(90, desk.sizeDelta.x + 20, t), -470); yield return null; }
            Destroy(cat);
        }

        GameObject roach, plane;
        IEnumerator RoachVisit()
        {
            yield return new WaitForSeconds(Random.Range(4f, 9f));
            var r = Ui.Centered(Ui.Img(desk, "roach", 760, 900, 120, 80, null, true)); roach = r.gameObject; bool hit = false; r.gameObject.AddComponent<Button>().onClick.AddListener(() => hit = true);
            Sfx.Play("paper"); ShowSlip("По документам бежит таракан. Прихлопните его!", Ui.Lamp);
            Vector2 p = r.rectTransform.anchoredPosition, to = p; float pause = 0;
            for (float t = 0; t < 22 && !hit; t += Time.deltaTime)
            {
                pause -= Time.deltaTime;
                if ((to - p).magnitude < 20 && pause <= 0) { to = new Vector2(Random.Range(70f, 760f), -Random.Range(80f, 1000f)); pause = Random.Range(.1f, .6f); }
                if (pause <= 0) { var d = to - p; p += Vector2.ClampMagnitude(d, 430 * Time.deltaTime); r.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + Mathf.Sin(Time.time * 40) * 6); }
                r.rectTransform.anchoredPosition = p; yield return null;
            }
            Destroy(roach);
            if (!hit) { Nerves(-5); ShowSlip("Таракан ушёл с вашим бутербродом. Нервы −5.", Ui.Red); yield break; }
            Sfx.Play("splat"); Nerves(3); Earn(50); ShowSlip("Таракан повержен. +50 ₽ из фонда санитарии.", Ui.Green);
            var sp = Ui.Centered(Ui.Img(desk, "splat", p.x - 60, -p.y - 60, 120, 120)); roach = sp.gameObject;
            for (float t = 1; t > 0; t -= Time.deltaTime / 2) { sp.color = new Color(1, 1, 1, t); yield return null; }
            Destroy(roach);
        }

        /// <summary>Самолётик с запиской: если поймать, подскажет про кого-то из очереди.</summary>
        IEnumerator PaperPlane()
        {
            yield return new WaitForSeconds(Random.Range(4f, 9f));
            var a = Ui.Centered(Ui.Img(front, "plane", -180, 120, 160, 96, null, true)); plane = a.gameObject; bool hit = false; a.gameObject.AddComponent<Button>().onClick.AddListener(() => hit = true);
            Sfx.Play("paper");
            for (float t = 0; t < 1 && !hit; t += Time.deltaTime / 6.5f)
            {
                a.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-90, 1190, t), -(190 + Mathf.Sin(t * 11) * 70)); a.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Cos(t * 11) * 14); yield return null;
            }
            Destroy(plane); if (!hit) yield break;
            Sfx.Play("good", .6f);
            int at = queue.FindIndex(q => q.student != null && q.student == cur);
            var who = queue.Skip(at + 1).Select(q => q.student).FirstOrDefault(x => x != null && x.flaws.Count > 0 && !x.gosha);
            if (at >= 0 && who != null) ShowSlip("В самолётике записка: «" + who.ShortName + " — " + Content.Describe(who.flaws.First()) + "». Кто-то сдаёт своих.", Ui.Blue);
            else { Nerves(6); ShowSlip("В самолётике записка: «" + PickLine(Content.PlaneNotes) + "». Нервы +6.", Ui.Green); }
        }

        void FuseClick()
        {
            if (!blackout) { Say("Вы", "Электрощиток. Гудит, как первый курс."); return; }
            fuseHits++; Sfx.Play("stamp", .7f, 1.6f);
        }
        static Texture2D holeTexture;
        static Texture2D Hole()
        {
            if (holeTexture) return holeTexture;
            const int w = 660, h = 480; var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    float d = Mathf.Sqrt((x - w / 2f) * (x - w / 2f) + (y - h / 2f) * (y - h / 2f)) / 27f;
                    float a = Mathf.Clamp01((d - .55f) / .45f); a = Mathf.Floor(a * 5 + ((x + y) % 2) * .5f) / 5;
                    px[y * w + x] = new Color32(4, 6, 10, (byte)(Mathf.Clamp01(a) * 248));
                }
            holeTexture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; holeTexture.SetPixels32(px); holeTexture.Apply(); return holeTexture;
        }
        IEnumerator BlackoutEvent()
        {
            yield return new WaitForSeconds(Random.Range(6f, 12f));
            blackout = true; fuseHits = 0; Sfx.Play("power"); RefreshActions();
            dark = Ui.Centered(Ui.Raw(root, "Dark", Hole(), 0, 0, 5280, 3840));
            Say("ТЕМНОТА", "Свет погас.");
            darkHint = Ui.Txt(root, "Свет погас. Найдите щиток у двери и щёлкните по нему три раза.", 0, 560, SceneW, 60, 27, Ui.Lamp, TextAnchor.MiddleCenter);
            float t = 0; bool hurt = false;
            while (fuseHits < 3 && t < 60)
            {
                t += Time.deltaTime; var p = Pointer(); dark.rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
                if (choicePanel && !paused) choicePanel.transform.SetAsLastSibling();   // вопрос, открытый до темноты, тоже
                if (storyPanel && !paused && !choicePanel) storyPanel.SetAsLastSibling();   // разговор виден и в темноте
                if (t > 25 && !hurt) { hurt = true; Nerves(-8); darkHint.text = "Кажется, в аудитории стало на одного студента больше. Щиток у двери!"; }
                yield return null;
            }
            blackout = false; Destroy(dark.gameObject); Destroy(darkHint.gameObject); Sfx.Play("good"); RefreshActions();
            ShowSlip(PickLine(Content.LightBack), Ui.Lamp);
            if (s.day >= 2 && quirk == Quirk.None) yield return Strange(PickLine(AllQuirks));   // пока было темно, что-то изменилось
        }

        IEnumerator PhoneCall(MidEvent e)
        {
            yield return new WaitForSeconds(e == MidEvent.PhoneDean ? 4 : Random.Range(5f, 11f));
            phoneAnswered = false; float ring = 0;
            for (float t = 0; t < 14 && !phoneAnswered; t += Time.deltaTime)
            {
                ring -= Time.deltaTime; if (ring <= 0) { ring = 1.6f; Sfx.Play("ring", .8f); }
                bool shake = ring > .8f; phone.transform.localRotation = Quaternion.Euler(0, 0, shake ? Mathf.Sin(Time.time * 60) * 7 : 0); phone.color = shake ? Color.white : Ui.Hex(0xd8d8d8);
                yield return null;
            }
            phone.transform.localRotation = Quaternion.identity; phone.color = Color.white;
            if (!phoneAnswered)
            {
                if (e == MidEvent.PhoneDean) { Nerves(-6); ShowSlip("Звонил декан. Теперь вы весь день гадаете, что он хотел.", Ui.Red); }
                yield break;
            }
            Spend(4);
            if (e == MidEvent.PhoneDean)
            {
                var v = queue.Where(q => q.student != null && q.student.vip).Select(q => q.student).FirstOrDefault();
                yield return Ask("Декан", "«Коллега, выручайте, самому неловко. Сегодня придёт " + (v != null ? v.FullName : "один студент") + ". " + (v != null && v.female ? "Девочка способная, но скромная" : "Мальчик способный, но скромный") + ". Там родня в министерстве. Поставьте зачёт, а я выпишу вам премию?»",
                    "«Посмотрим, что можно сделать»", "«У меня в ведомости все равны» (нервы −4)");
                if (choice == 1) { Nerves(-4); s.principle++; }
                ShowSlip("Решать всё равно вам, когда " + (v != null && v.female ? "она" : "он") + " войдёт.", Ui.Lamp);
            }
            else
            {
                var call = PickLine(e == MidEvent.PhoneBank ? Content.ScamCalls : e == MidEvent.PhoneOdd ? Content.OddCalls : Content.MomCalls);
                yield return Ask(call.who, call.text, call.replies.Select(x => x.text).ToArray());
                var a = call.replies[choice]; int lost = a.money < 0 ? Mathf.Min(-a.money, Mathf.Max(0, s.money)) : 0;
                if (a.money > 0) Earn(a.money); s.money -= lost; if (a.minutes > 0) Spend(a.minutes); Nerves(a.nerves); if (lost > 0) Sfx.Play("bad");
                ShowSlip(a.result.Replace("{N}", lost.ToString()), a.nerves < 0 ? Ui.Red : a.nerves > 0 || a.money > 0 ? Ui.Green : Ui.Steel);
            }
            RefreshStatus();
        }
    }
}
