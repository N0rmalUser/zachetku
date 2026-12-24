using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>
    /// Главный сюжет: каждый учебный год повторяет предыдущий по плану, а вашего повышения в плане нет.
    /// Здесь приказ о назначении, листки из архива, доцент Круглов с одной фразой на все дни и помехи, когда план сбивается.
    /// Остальные сцены лежат в Game.Story.cs, последний день в Game.Defence.cs.
    /// </summary>
    public partial class Game
    {
        const string Krug = "Доцент Круглов, аудитория 213", KrugLine = "Ну что, по кофейку и в бой? Зима в этом году рано.";
        bool again;                     // концовка «Новый учебный год»: сразу снова понедельник

        // ---------------------------------------------------------------- который это круг
        static string CyclesKey { get { return SaveKey + ".cycles"; } }
        static int Cycles { get { return PlayerPrefs.GetInt(CyclesKey, 0); } }
        /// <summary>Год закончился. Если план не сломан, следующая игра помнит, что вы здесь уже были.</summary>
        static void CloseYear(string ending) { if (ending == "break" || ending == "all" || ending == "clean") PlayerPrefs.DeleteKey(CyclesKey); else PlayerPrefs.SetInt(CyclesKey, Cycles + 1); }
        static SaveState NewWeek(int mode) { return new SaveState { mode = mode, cycle = Cycles, plot = PlotVersion }; }

        // ---------------------------------------------------------------- приказ о назначении
        IEnumerator OrderScreen()
        {
            var p = OpenScreen(.8f); bool old = s.cycle > 0, signed = false;
            var n = Ui.Img(p, "paper", 150, 70, 900, 940).transform;
            Ui.Txt(n, "ПРИКАЗ № 1312", 60, 96, 780, 60, 46, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Bold);
            Ui.Txt(n, "Технический университет", 60, 44, 780, 40, 26, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif);
            Ui.Txt(n, "от " + Content.Date(1) + (old ? ", экземпляр № " + (s.cycle + 1) : ""), 60, 158, 780, 36, 25, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Italic);
            Ui.Img(n, null, 60, 208, 780, 2, Ui.Ink);
            Ui.Fit(Ui.Txt(n, Content.OrderText, 70, 232, 760, 430, 31, Ui.Ink, TextAnchor.UpperLeft, Ui.Serif), 22);
            Ui.Txt(n, "Декан Безликов", 70, 690, 400, 40, 28, Ui.Ink, TextAnchor.MiddleLeft, Ui.Serif); Ui.Img(n, "seal", 330, 640, 130, 130, new Color(.2f, .25f, .55f, .7f));
            Ui.Txt(n, "Ознакомлен(а):", 70, 800, 300, 40, 28, Ui.Ink, TextAnchor.MiddleLeft, Ui.Serif); Ui.Img(n, null, 330, 838, 400, 2, Ui.Ink);
            var sign = Ui.Txt(n, "Преподаватель", 340, 780, 390, 56, 40, old ? Ui.Hex(0x7a7468) : Ui.Hex(0x20365a), TextAnchor.MiddleLeft, Ui.Hand); sign.enabled = old;

            var r = Ui.Img(p, "book", 1110, 70, 700, 620).transform;
            Ui.Txt(r, "БЛОКНОТ", 64, 36, 580, 44, 31, Ui.Hex(0x34507a), TextAnchor.MiddleLeft, null, FontStyle.Bold);
            Ui.Fit(Ui.Txt(r, old ? Content.OrderAgain : Content.OrderThoughts, 64, 100, 576, 470, 29, Ui.Hex(0x20365a), TextAnchor.UpperLeft, Ui.Hand), 20);
            MenuButton(); Button go = null;
            go = Ui.Btn(p, old ? "Подпись уже стоит. Приступить" : "Расписаться и приступить", 1110, 760, 700, 110, Ui.Lamp, () => { if (signed) return; signed = true; go.interactable = false; sign.enabled = true; Sfx.Play("stamp"); }, 34);
            yield return Fade(0);
            while (!signed) yield return null;
            yield return new WaitForSeconds(1); s.hired = true;
            yield return CloseScreen();
        }

        // ---------------------------------------------------------------- листок из архива
        RectTransform archive; float ArchiveY { get { return 776 + Layout.Tall; } }   // над строкой детектора, под текстом реферата
        void LayArchive(Student st)
        {
            archive = Doc("paper", 26, ArchiveY, 384, 236); archive.GetComponent<Image>().color = Ui.Hex(0xe0cd95);
            Ui.Txt(archive, "АРХИВ. ЛИЧНЫЙ ЛИСТОК", 0, 10, 384, 28, 20, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Bold);
            Ui.Txt(archive, st.ShortName + ", " + st.cardGroup, 0, 36, 384, 26, 19, Ui.Ink, TextAnchor.MiddleCenter, Ui.Serif, FontStyle.Italic);
            Ui.Img(archive, null, 22, 64, 340, 1, new Color(.2f, .15f, .1f, .5f));
            Ui.Fit(Ui.Txt(archive, string.Join("\n", st.archive), 24, 72, 338, 112, 19, Ui.Ink, TextAnchor.UpperLeft, Ui.Hand), 14);
            Ui.Txt(archive, "По плану: " + VerdictName(st.script), 24, 190, 338, 32, 21, Ui.Hex(0x5b2f8f), TextAnchor.MiddleLeft, null, FontStyle.Bold);   // фиолетовые чернила декана: разгадка последнего дня
            StartCoroutine(Drop(archive, .25f));
        }
        static string VerdictName(Verdict v) { return v == Verdict.Pass ? "ЗАЧЁТ" : v == Verdict.Fail ? "НЕЗАЧЁТ" : "ОХРАНА"; }

        /// <summary>Решение по студенту, чья судьба записана в архиве. Возвращает false, если это обычная ошибка.</summary>
        bool JudgeArchived(Student st, Verdict v, int k)
        {
            if (v == st.Expected)
            {
                s.correctTotal++; s.breaks++; if (!s.woken.Contains(st.last)) s.woken.Add(st.last); int got = EarnPay(k); React("shock"); StartCoroutine(Glitch(.4f + .05f * s.day));
                ShowSlip("Верно. +" + got + " ₽" + HalfNote + (st.flaws.Count > 0 ? "\nПричина: " + Reasons(st) : "") + "\n" + st.breakNote, Ui.Green);
                Note(st.ShortName + ": в листке было другое, но вы поставили по-честному."); return true;
            }
            if (v != st.script) return false;
            s.obeyed++; int paid = EarnPay(k); if (st.flaws.Contains(Flaw.Double)) s.doublesPassed++;
            Sfx.Play("dread", .7f); ShowSlip("Всё как в листке. +" + paid + " ₽" + HalfNote + "\nПо правилам это ошибка (" + (st.flaws.Count > 0 ? Reasons(st) : "нарушений не было") + "), но её никто не заметил.", Ui.Lamp);
            Note(st.ShortName + ": вы поставили то, что записано в листке."); return true;
        }

        // ---------------------------------------------------------------- помехи: сценарий сбился
        IEnumerator Glitch(float time)
        {
            Sfx.Play("power", .6f); var bars = new List<Image>(); Color[] c = { Ui.Hex(0x2fb8a4), Ui.Hex(0x8a3fa0), Ui.Hex(0x0b0d0e) };
            for (int i = 0; i < 7; i++) bars.Add(Ui.Img(root, null, 0, 0, 10, 10, Color.clear));
            for (float t = 0, at = 0; t < time; t += Time.deltaTime)
            {
                if (t >= at)
                {
                    at = t + .11f;   // тонкие бледные полосы и не чаще девяти раз в секунду, чтобы не било по глазам
                    for (int i = 0; i < bars.Count; i++)
                    {
                        if (!bars[i]) continue;
                        var r = bars[i].rectTransform; r.SetAsLastSibling(); r.anchoredPosition = new Vector2(Random.Range(-60, 900), -Random.Range(0, 1060)); r.sizeDelta = new Vector2(Random.Range(300, 1500), Random.Range(3, 16));
                        var x = c[i % 3]; x.a = .3f; bars[i].color = x;
                    }
                }
                yield return null;
            }
            foreach (var b in bars) if (b) Destroy(b.gameObject);
        }

        // ---------------------------------------------------------------- одни и те же слова
        string lastHello; bool echoed;
        /// <summary>Со среды раз в день кто-то здоровается слово в слово как предыдущий.</summary>
        string Greeting(Student st, string line)
        {
            if (s.endless || st.lines != null || st.Foreign || st.vip || IsDouble(st)) return line;
            if (s.day >= 3 && !echoed && dayServed >= 2 && lastHello != null) { echoed = true; ShowSlip(PickLine(Content.EchoNotes), Ui.Steel); return lastHello; }
            lastHello = line; return line;
        }

        IEnumerator Krug1()
        {
            yield return Enter("krug");
            yield return Line(Krug, "С повышением, коллега! " + KrugLine);
            yield return Line(Krug, "Значит, в десять у меня в 213-й? Как обычно. Двадцать лет пьём кофе ровно в десять.");
            var o = new List<string> { "«По кофейку, но не в десять: у меня теперь приём» (нервы +3)", "«Не получится. На мне теперь весь поток»" }; if (s.cycle > 0) o.Add("Сказать это вместе с ним, слово в слово");
            yield return Pick(o.ToArray());
            if (picked == 0) { Nerves(3); yield return Line(Krug, "Не в десять?.. Хм. Ладно, побежал. Двадцать лет бегу."); }
            else if (picked == 1) yield return Line(Krug, "Весь поток... А мне что теперь делать в десять? Ладно, побежал. Двадцать лет бегу.");
            else { Nerves(-3); StartCoroutine(Glitch(.4f)); yield return Line(Krug, "...ровно в десять. Ха. Как это вы... Ну что, по кофейку и... Извините. Голова."); Note("Вы знали, что скажет Круглов. Слово в слово."); }
            yield return Line("", "В дверях он смотрит на часы. У него впервые за двадцать лет освободились десять минут, и он не знает, куда их деть.");
            Note("Двадцать лет вы с доцентом Кругловым пили кофе в десять. Теперь у вас приём, и он сидит один."); yield return Leave(true);
        }

        IEnumerator Archive2()
        {
            yield return Enter("zina");
            yield return Line(Zina, "Вам по новой должности положен архив. Рядовым преподавателям его не показывают. Распишитесь за доступ.");
            yield return Line("", "Ведомости за три прошлых декабря. Те же фамилии, те же оценки, та же фиолетовая клякса в углу.");
            yield return Line(Zina, "Копирка, наверное, сбилась. Листки буду прикладывать к студентам. Там прошлые годы и оценка на этот раз. Уже вписана.");
            yield return Pick("«Вписана? Студент же ещё не приходил»", "«А кто был ответственным до меня?» (−5 минут)");
            if (picked == 0) yield return Line(Zina, "Мне их такими приносят. Но печать у вас. Посмотрите, как человек сдаст, и решите сами.");
            else { Spend(5); yield return Line(Zina, "Говорят, профессор Незабудкин. На пенсии. А я его не помню. Странно: я двадцать лет всех помню."); }
            Sfx.Play("paper"); Note("В архиве ведомости за три года совпадают до кляксы. Оценки на этот год уже вписаны в листки. Кем, непонятно."); yield return Leave(false);
        }

        IEnumerator Krug3()
        {
            yield return Enter("krug");
            yield return Line(Krug, KrugLine);
            yield return Line("", "Та же фраза, та же рука на дверной ручке. Так было в понедельник. И вчера, в коридоре.");
            yield return Line(Krug, "Скучно без вас в десять. Я от скуки полистал прошлогодний ежедневник, а там эта же неделя! Снег в тот же час. Только в десять везде кофе с вами.");
            yield return Pick("Договорить за него: «Ладно, побежал. Двадцать лет бегу»", "«Совпадение. Мы люди привычки» (нервы +3)");
            if (picked == 0)
            {
                s.krug = 2; StartCoroutine(Glitch(.6f)); yield return Line(Krug, "Двадцать лет бе... Вы откуда знаете? Погодите. Я что, каждый раз это говорю?");
                Note("Круглов от скуки открыл прошлогодний ежедневник: там эта же неделя. Вы договорили за него фразу, и он испугался.");
            }
            else { s.krug = 1; Nerves(3); yield return Line(Krug, "Вот и я так решил. Ладно, побежал. Двадцать лет бегу."); Note("Круглов от скуки открыл прошлогодний ежедневник: там эта же неделя. Отличается одно: раньше вы в десять пили с ним кофе."); }
            yield return Leave(true);
        }

        IEnumerator Krug5()
        {
            yield return Enter("krug");
            yield return Line(Krug, s.krug == 2 ? "Вы в среду договорили за меня фразу. Я пришёл домой и достал ежедневники за все двадцать лет." : "Не успокоился я. Достал дома ежедневники за все двадцать лет.");
            yield return Line(Krug, "Там один и тот же декабрь. Двадцать раз. А после двадцать восьмого пустые страницы. Ёлку покупаю каждый год, а наряжал хоть раз? Не записано.");
            yield return Line(Krug, "Если бы вас не повысили, я бы в десять пил кофе и никогда туда не заглянул.");
            yield return Line(Krug, "Хочу завтра сделать то, чего нет ни в одном. Выпью чаю вместо кофе. Как думаете, можно?");
            yield return Pick("«Можно. Начните прямо сейчас»", "«Лучше не надо. Не выделяйтесь»");
            if (picked == 0) { s.krug = 2; Nerves(4); StartCoroutine(Glitch(.4f)); yield return Line(Krug, "Записываю: «Суббота. Чай». Первая новая строчка за двадцать лет! Завтра зайду, расскажу, как пошло."); }
            else yield return Line(Krug, "Не выделяться... Я двадцать лет не выделялся. Нет, всё-таки выпью. Завтра зайду, расскажу.");
            Note("В ежедневниках Круглова двадцать раз один и тот же декабрь, до 28-го числа. Завтра он выпьет чаю вместо кофе и зайдёт рассказать."); yield return Leave(true);
        }

        IEnumerator Krug6()
        {
            yield return Line("", "Круглов не зашёл. На двери 213-й нет таблички, только четыре дырочки от шурупов.");
            yield return Enter("zina");
            yield return Line(Zina, "Круглов? Не знаю такого. Там кладовка. Я туда двадцать лет швабры ставлю.");
            yield return Line("", "На вашем подоконнике стоит его стакан, с монограммой. В стакане чай. Ещё тёплый.");
            yield return Pick("«Это его стакан. Вспомните» (нервы −4)", "Сделать вид, что так и надо (нервы +4)");
            if (picked == 0) { Nerves(-4); Proof("krug"); yield return Line(Zina, "Кладовка, говорю. ...А почему у меня в тетрадке записано: «Круглову без сахара»?"); Note("Круглов выпил чаю вместо кофе и пропал. Никто, кроме вас, его не помнит. Остался стакан. Улика."); }
            else { Nerves(4); yield return Line(Zina, "Вот и хорошо. Стакан я вымою. Кто-то же его тут забыл."); Note("Круглов выпил чаю вместо кофе и пропал. Никто, кроме вас, его не помнит. Стакан унесла Зина."); }
            yield return Leave(false);
        }

        IEnumerator Deja7()
        {
            const string Deja = "Павел Дежавин, ИС-21"; bool passed = s.woken.Contains("Дежавин");
            yield return Enter("dejavin");
            yield return Line(Deja, passed ? "Здравствуйте. Вы мне во вторник поставили зачёт. А в прошлые годы я на этом месте вылетал." : "Здравствуйте. Вы мне во вторник поставили незачёт. Четвёртый год подряд.");
            yield return Line(Deja, "Раньше на вашем стуле сидел другой человек. Я увидел вас и вспомнил, как было. Прошлый декабрь, позапрошлый. Все одинаковые.");
            yield return Line(Deja, "Нас таких пока трое: я, Вера из газеты и Гоша Пересдачин. Гоша всё помнит давно, просто думал, что он один.");
            yield return Line(Deja, "Мы пишем об этом курсовые, на двадцать восьмое. Встретите ещё кого-то, кто помнит, — зовите. И нам нужен руководитель.");
            yield return Pick("«Я буду вашим руководителем»", "«Сначала докажите, что год повторяется»", "«Это опасно. Возьмите другую тему»");
            if (picked == 0) { s.principle++; yield return Line(Deja, "Спасибо! И ставьте всем по-честному, а не по листку. Кому поставите, тот тоже проснётся и придёт нас поддержать."); }
            else if (picked == 1) { Nerves(-3); yield return Line(Deja, "Вспомните двадцать девятое декабря. Любое. Хоть одно."); yield return Line("", "Вы вспоминаете ёлочные базары, метель, двадцать восьмое. Дальше сразу сентябрь."); }
            else yield return Line(Deja, "Другую мы уже писали. Каждый год. Мы всё равно придём, двадцать восьмого.");
            Note("Дежавин, Вера и Гоша помнят прошлые годы. 28 декабря они защищают об этом курсовые."); Note("Кому вы ставите по-честному, а не по листку, тот просыпается и придёт поддержать защиту."); yield return Leave(true);
        }
    }
}
