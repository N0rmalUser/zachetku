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
            Ui.Txt(archive, "По плану: " + VerdictName(st.script), 24, 190, 338, 32, 21, Ui.Hex(0x7a2c20), TextAnchor.MiddleLeft, null, FontStyle.Bold);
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
            yield return Line(Krug, "Ёлку вот купил. Каждый год покупаю, а наряжать почему-то не успеваю.");
            var o = new List<string> { "«По кофейку» (нервы +3)", "«Она каждый год рано»" }; if (s.cycle > 0) o.Add("Сказать это вместе с ним, слово в слово");
            yield return Pick(o.ToArray());
            if (picked == 0) { Nerves(3); yield return Line(Krug, "Вот это я понимаю. Ладно, побежал. Двадцать лет бегу."); }
            else if (picked == 1) yield return Line(Krug, "Да? А я каждый год удивляюсь. Ладно, побежал. Двадцать лет бегу.");
            else { Nerves(-3); StartCoroutine(Glitch(.4f)); yield return Line(Krug, "...бегу. Ха. Как это вы... Ну что, по кофейку и... Извините. Голова."); Note("Вы знали, что скажет Круглов. Слово в слово."); }
            Note("Сосед по коридору, доцент Круглов, поздравил с повышением. Каждый год покупает ёлку и ни разу её не нарядил."); yield return Leave(true);
        }

        IEnumerator Archive2()
        {
            yield return Enter("zina");
            yield return Line(Zina, "Вам по новой должности положен архив. Рядовым преподавателям его не показывают. Распишитесь за доступ.");
            yield return Line("", "Ведомости за три прошлых декабря. Те же фамилии, те же оценки, та же клякса в углу.");
            yield return Line(Zina, "Копирка, наверное, сбилась. Листки буду прикладывать к студентам. Там прошлые годы и оценка на этот раз. Уже вписана.");
            yield return Pick("«Вписана? Студент же ещё не приходил»", "«А кто был ответственным до меня?» (−5 минут)");
            if (picked == 0) yield return Line(Zina, "Деканат любит заранее. Но печать у вас. Вы посмотрите, как человек сдаст, и сами решите.");
            else { Spend(5); yield return Line(Zina, "Был кто-то. Вежливый, в пальто. А фамилию не помню. Странно: я двадцать лет всех помню."); }
            Sfx.Play("paper"); Note("В архиве ведомости за три года совпадают до кляксы. Оценки на этот год уже вписаны в листки."); yield return Leave(false);
        }

        IEnumerator Krug3()
        {
            yield return Enter("krug");
            yield return Line(Krug, KrugLine);
            yield return Line("", "Та же фраза, та же пауза, та же рука на дверной ручке. Так было в понедельник. И вчера, в коридоре.");
            yield return Pick("Договорить за него", "Кивнуть и промолчать (нервы +3)");
            if (picked == 0)
            {
                s.krug = 2; yield return Line("Вы", "«Ладно, побежал. Двадцать лет бегу». Вы ведь это сейчас скажете?");
                StartCoroutine(Glitch(.6f)); yield return Line(Krug, "Двадцать лет бе... Подождите. А дальше что? У меня там дальше ничего нет.");
                Note("Круглов каждый день говорит одно и то же. Вы договорили за него, и он сам этого испугался.");
            }
            else { s.krug = 1; Nerves(3); yield return Line(Krug, "Ладно, побежал. Двадцать лет бегу."); Note("Круглов третий день говорит одну и ту же фразу. С той же паузой."); }
            yield return Leave(true);
        }

        IEnumerator Krug5()
        {
            yield return Enter("krug");
            yield return Line(Krug, s.krug == 2 ? "Я вас искал. Вы в среду договорили за меня фразу, и я с тех пор не сплю." : "Коллега, странное дело. Я вчера записал, что скажу сегодня жене. И сказал. Слово в слово.");
            yield return Line(Krug, "Я проверил: у меня каждый день один и тот же. И каждый год. Ёлка куплена, а Нового года я ни одного не помню.");
            yield return Line(Krug, "Завтра сделаю что-нибудь не так. Скажу «чай» вместо «кофе». Как думаете, можно?");
            yield return Pick("«Можно. Начните прямо сейчас»", "«Лучше не надо. Не выделяйтесь»");
            if (picked == 0) { s.krug = 2; Nerves(4); StartCoroutine(Glitch(.4f)); yield return Line(Krug, "Чай. Ча-ай. Слушайте, а ведь это другое слово! Завтра зайду, расскажу, как пошло."); }
            else yield return Line(Krug, "Не выделяться... Я двадцать лет не выделялся. Нет, я всё-таки скажу. Завтра зайду, расскажу.");
            Note("Круглов понял, что его дни повторяются. Завтра он решил сказать «чай» вместо «кофе» и потом зайти."); yield return Leave(true);
        }

        IEnumerator Krug6()
        {
            yield return Line("", "Круглов не зашёл. На двери 213-й нет таблички, только четыре дырочки от шурупов.");
            yield return Enter("zina");
            yield return Line(Zina, "Круглов? Не знаю такого. Там кладовка. Я туда двадцать лет швабры ставлю.");
            yield return Line("", "На вашем подоконнике стоит его стакан, с монограммой. Кофе ещё горячий.");
            yield return Pick("«Это его стакан. Вспомните» (нервы −4)", "Сделать вид, что так и надо (нервы +4)");
            if (picked == 0) { Nerves(-4); Proof("krug"); yield return Line(Zina, "Кладовка, говорю. ...А почему у меня в блокноте записано: «Круглову без сахара»?"); Note("Круглов сделал что-то не по плану, и его вычеркнули. Никто его не помнит. Остался стакан. Улика."); }
            else { Nerves(4); yield return Line(Zina, "Вот и хорошо. Стакан я вымою. Кто-то же его тут забыл."); Note("Круглов сделал что-то не по плану и пропал. Никто его не помнит, стакан унесла Зина."); }
            yield return Leave(false);
        }

        IEnumerator Deja7()
        {
            const string Deja = "Павел Дежавин, ИС-21"; bool passed = s.woken.Contains("Дежавин");
            yield return Enter("dejavin");
            yield return Line(Deja, passed ? "Здравствуйте. Вы мне во вторник поставили зачёт. А я все прошлые годы на этом месте вылетал." : "Здравствуйте. Вы мне во вторник поставили незачёт. Четвёртый год подряд. И я все четыре помню.");
            yield return Line(Deja, "Я вспомнил прошлый декабрь. И позапрошлый. Я не один такой. Вспоминают те, у кого хоть что-то вышло не как записано.");
            yield return Line(Deja, "Сотрудников вычёркивают сразу, а студентов всех разом, сводной ведомостью. У нас есть время до двадцать восьмого.");
            yield return Line(Deja, "Мы пишем об этом курсовые. Деканат скажет, что таких тем не бывает. Нам нужен руководитель.");
            yield return Pick("«Я буду вашим руководителем»", "«Сначала докажите, что год повторяется»", "«Это опасно. Возьмите другую тему»");
            if (picked == 0) { s.principle++; yield return Line(Deja, "Спасибо! Тогда ставьте всем по-честному, а не по листку. Кому поставите, тот вспомнит и придёт на защиту."); }
            else if (picked == 1) { Nerves(-3); yield return Line(Deja, "Вспомните двадцать девятое декабря. Любое. Хоть одно."); yield return Line("", "Вы вспоминаете ёлочные базары, метель, двадцать восьмое. Дальше сразу сентябрь."); }
            else yield return Line(Deja, "Другую мы уже писали. Каждый год. Мы всё равно придём, двадцать восьмого.");
            Note("Дежавин и ещё несколько студентов помнят прошлые годы. 28 декабря они защищают об этом курсовые."); Note("Кому вы ставите по-честному, а не по листку, тот вспоминает и приходит на защиту."); yield return Leave(true);
        }
    }
}
