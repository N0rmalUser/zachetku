using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>
    /// Сюжет один: учебный год повторяется по плану, а ваше повышение в план не входило.
    /// Первая неделя: вы замечаете повторы и собираете улики. Вторая: вас находят те, кто тоже заметил. Последний день: защита курсовых (Game.Defence.cs).
    /// Каждая сцена — корутина из реплик Line(...) и выборов Pick(...); номер ответа лежит в picked.
    /// Решения копятся в SaveState: fox, vera, dean — отношение, proofs — улики, woken — кого вы оценили вопреки плану.
    /// </summary>
    public partial class Game
    {
        const string Vera = "Вера Строкова, газета «Последняя парта»", Dean = "Декан Безликов", Fox = "Феликс Рыжов, он же Лис", Zina = "Лаборантка Зина", Spare = "Запасной";
        string actor; bool actorStill;
        RectTransform storyPanel; Text storyWho, storyText; Transform storyOptions;
        int picked; bool advance, bossWon;

        /// <summary>Улика попадает в блокнот один раз. На защите ею можно ответить декану.</summary>
        static string ProofLow(string id) { var n = Content.ProofNames[id]; return char.ToLower(n[0]) + n.Substring(1); }
        void Proof(string id) { if (!s.proofs.Contains(id)) s.proofs.Add(id); s.evidence = s.proofs.Count; }

        // ================================================================ сцены в аудитории
        IEnumerator StoryScene(string id)
        {
            pauses++; canAct = false; RefreshActions(); slip.gameObject.SetActive(false);
            OpenStory(root, 0, SceneH, SceneW, ConsoleH);
            switch (id)
            {
                case "dean1": yield return Dean1(); break;
                case "krug1": yield return Krug1(); break;
                case "coat1": yield return Coat1(); break;
                case "archive2": yield return Archive2(); break;
                case "pair2": yield return Pair2(); break;
                case "krug3": yield return Krug3(); break;
                case "vera3": yield return Vera3(); break;
                case "vera4": yield return Vera4(); break;
                case "krug5": yield return Krug5(); break;
                case "krug6": yield return Krug6(); break;
                case "dean6": yield return Dean6(); break;
                case "deja7": yield return Deja7(); break;
                case "dean7": yield return Dean7(); break;
                case "fox8": yield return Fox8(); break;
                case "tail9": yield return Tail9(); break;
                case "spare9": yield return Spare9(); break;
                case "vera10": yield return Vera10(); break;
                case "dean11": yield return Dean11(); break;
                case "fox11": yield return Fox11(); break;
                case "pair11": yield return Pair11(); break;
                case "zina12": yield return Zina12(); break;
                case "tail12": yield return Tail12(); break;
                case "defence": yield return Defence(); break;
                case "finale": yield return Finale(); break;
                case "egor1": yield return EgorLost(); break;
                case "egor2": yield return EgorFoundScene(); break;
                case "egor3": yield return EgorHelps(); break;
                case "assist1": yield return AssistHello(); break;
                case "assist2": yield return AssistBye(); break;
                case "police": yield return PoliceVisit(); break;
            }
            CloseStory(); pauses = Mathf.Max(0, pauses - 1); RefreshStatus();
        }

        // ---------------------------------------------------------------- первая неделя: что-то повторяется
        IEnumerator Dean1()
        {
            yield return Enter("dean");
            yield return Line(Dean, "Сидите, сидите. Поздравляю с назначением. Две недели вы принимаете зачёты, а в понедельник, двадцать восьмого, защита курсовых.");
            yield return Line(Dean, "После защиты вы подпишете сводную ведомость, и год закрыт. Всё как всегда. Вопросы?");
            yield return Pick("«Вопросов нет» (нервы +3)", "«А кто принимал зачёты до меня?»", "«А что будет двадцать девятого?»");
            if (picked == 0) { s.dean++; Nerves(3); yield return Line(Dean, "Прекрасно. С вами будет легко."); Note("Декан дал две недели на зачёты. 28 декабря защита курсовых, потом он ждёт вашу подпись."); }
            else if (picked == 1) { yield return Line(Dean, "До вас? Никто. Место было свободно."); yield return Line("", "Он отвечает сразу, будто ждал. А в приказе сказано: «предыдущий ответственный»."); Note("Декан говорит, что до вас на этом месте никого не было. А в приказе есть «предыдущий ответственный»."); }
            else { yield return Line("", "Декан улыбается и молчит. Кажется, он не понял вопроса."); yield return Line(Dean, "Двадцать восьмого год закрыт. Я же сказал."); Note("Декан не смог ответить, что будет 29 декабря."); }
            yield return Leave(false);
        }

        IEnumerator Vera3()
        {
            yield return Enter("vera");
            yield return Line(Vera, "Здравствуйте. Я Вера, из студенческой газеты. Я не на зачёт. Разбирала шкаф и нашла наш декабрьский номер. Прошлогодний.");
            yield return Line(Vera, "А в нём вчерашний день. Снег, котлеты, Гоша с котом на билете. Всё сошлось. Нет только вашего повышения.");
            yield return Line(Vera, "И ещё. Подшивка за каждый год кончается двадцать восьмым декабря. Ни одного номера позже. Ни разу.");
            var o = new List<string> { "«Оставьте мне этот номер. Разберёмся»", "«Совпадение. Следующий!»", "«Об этом надо сообщить декану»" };
            if (s.cycle > 0) o.Insert(0, "«Вы Вера, у вас прошлогодний номер. Я это помню»");
            yield return Pick(o.ToArray()); int c = picked - (s.cycle > 0 ? 1 : 0);
            if (c < 0) { s.vera += 3; Proof("paper"); StartCoroutine(Glitch(.5f)); yield return Line(Vera, "Помните? Как это — помните? Тогда держите газету. Вы первый человек, который не сказал «совпадение»."); Note("Вы помните прошлый круг. Вера поверила сразу и отдала прошлогоднюю газету. Улика."); }
            else if (c == 0) { s.vera += 2; Proof("paper"); Sfx.Play("paper"); yield return Line(Vera, "Значит, не одной мне кажется. Я подниму фотографии за прошлые годы и завтра вернусь."); Note("Вера принесла прошлогоднюю газету. В ней описана эта неделя. Улика."); }
            else if (c == 1) { s.vera--; yield return Line(Vera, "Вот. Все так говорят. Ладно, завтра принесу кое-что посерьёзнее газеты."); Note("Вера показывала прошлогоднюю газету с этой неделей. Вы сказали, что это совпадение."); }
            else { s.dean++; s.vera -= 2; yield return Line(Vera, "Декану? Он эту газету и подписывает в печать. Ладно. Я ничего не приносила."); Note("Вы рассказали декану про газету Веры. Он не удивился."); }
            yield return Leave(false);
        }

        IEnumerator Vera4()
        {
            yield return Enter("vera");
            yield return Line(Vera, s.vera < 0 ? "Вчера вы мне не поверили. Тогда посмотрите сами: снимки первокурсников за восемь лет." : "Я обещала фотографии. Вот первокурсники за восемь лет. Смотрите.");
            yield return Line("", "Восемь снимков, восемь сентябрей. Одни и те же лица на тех же местах. Даже лужа у крыльца та же.");
            yield return Line(Vera, "В конце года кого-то вычёркивают, и его сразу все забывают. А в сентябре на том же месте стоит похожий, только зубов многовато.");
            yield return Line(Vera, "Человека нет, а место в списке осталось. Вот и ставят двойника. Сегодня такие есть и в вашей очереди, доставайте лупу.");
            yield return Pick("«Оставьте снимки мне»", "«Спрячьте и никому не показывайте» (нервы +3)", "«Я передам их декану»");
            if (picked == 0) { s.vera++; Proof("photos"); Sfx.Play("paper"); yield return Line(Vera, "Берите. Себя я там тоже нашла. Первый курс, третий ряд. Восемь раз."); Note("На снимках за восемь лет одни и те же первокурсники. Кого вычеркнули, того заменил двойник. Улика."); }
            else if (picked == 1) { Nerves(3); yield return Line(Vera, "Спрячу. Но если передумаете, копии всего есть у Зины. У неё всегда есть копии."); Note("Каждую осень в университете одни и те же лица. Снимки остались у Веры."); }
            else { s.dean++; s.vera -= 2; yield return Line(Vera, "Он поблагодарит и положит их в стол. Там уже лежат семь таких пачек."); Note("Снимки Веры вы отдали декану. Больше их никто не видел."); }
            yield return Leave(false);
        }

        IEnumerator Dean6()
        {
            yield return Enter("dean");
            yield return Line(Dean, "Сидите, сидите. Конец недели, а у меня уже всё готово. Вот сводная ведомость за год.");
            yield return Line("", "В ней стоят все оценки. Даже тем, кто придёт только на следующей неделе. Внизу графа «вычеркнуть»: сорок три фамилии.");
            yield return Pick("Подписать не глядя (+500 ₽)", "Прочитать мелкий шрифт", "«Подпишу после защиты, как положено» (нервы −4)");
            if (picked == 0) { s.dean += 2; Earn(500); Sfx.Play("coin"); yield return Line(Dean, "Прекрасно. Это черновик, чистовик подпишете двадцать восьмого. Рука у вас лёгкая."); Note("Итоги года готовы заранее, внизу сорок три фамилии на вычёркивание. Вы подписали черновик."); }
            else if (picked == 1)
            {
                Proof("form"); yield return Line("", "Год исправлен ручкой: был 2025-й. Под ним ещё правка. И ещё. Бумага там протёрта до дыры.");
                yield return Line(Dean, "Это экономия бланков. Год меняется, а итоги нет. Дайте сюда."); yield return Line("", "Один лист вы успеваете оставить себе.");
                Note("Итоги напечатаны много лет назад, в них только правят год. Один бланк у вас. Улика.");
            }
            else { s.dean--; Nerves(-4); yield return Line(Dean, "Как положено... По плану вы согласились сегодня. Ничего. Я подожду."); Note("Итоги года готовы заранее, внизу сорок три фамилии на вычёркивание. Вы отказались подписывать до срока."); }
            yield return Leave(false);
        }

        // ---------------------------------------------------------------- вторая неделя: вы не один
        IEnumerator Dean7()
        {
            yield return Enter("dean");
            yield return Line(Dean, s.breaks > 0 ? "Доброе утро. За прошлую неделю у вас расхождений с архивом: " + s.breaks + ". Раньше их не было ни одного. Ни в одном году."
                : "Доброе утро. За прошлую неделю ни одного расхождения с архивом. Так и продолжайте. На этой неделе будет труднее.");
            yield return Line(Dean, "Напомню. В листке уже записано, чем всё кончилось. Ваше дело поставить то же самое.");
            yield return Pick("«Хорошо, буду ставить как записано» (+300 ₽)", "«Буду ставить как сдадут» (нервы −4)", "«А если студент сдал, а в листке незачёт?»");
            if (picked == 0) { s.dean++; Earn(300); Sfx.Play("coin"); yield return Line(Dean, "Вот и чудесно. Меньше думать, раньше домой."); Note("Декан просит ставить то, что записано в листках. Вы пообещали."); }
            else if (picked == 1) { s.dean--; s.principle++; Nerves(-4); yield return Line(Dean, "Тогда на защите я буду сидеть рядом. И возражать."); Note("Декан требует ставить по листкам. Вы отказались. На защиту он придёт сам."); }
            else { yield return Line(Dean, "Значит, сдал по ошибке. Ошибки мы исправляем. Студентов тоже."); Note("Кто сдал вопреки листку, для декана ошибка. Ошибки он вычёркивает."); }
            yield return Leave(false);
        }

        IEnumerator Fox8()
        {
            yield return Enter("foxmask"); Sfx.Play("furry", .5f);
            yield return Line("Лис с поднятыми лапами", "Только не тряпкой! Я не обниматься. Я поговорить.");
            yield return Pick("Опустить тряпку и выслушать", "«Знаю я ваши разговоры!» Замахнуться тряпкой");
            if (picked == 1) { s.fox -= 2; Sfx.Play("splat"); yield return Line("Лис с поднятыми лапами", "Понял, понял! Тогда хотя бы не вычёркивайте меня. Меня уже вычёркивали."); Note("Приходил человек в костюме лиса, хотел поговорить. Вы прогнали его тряпкой."); yield return Leave(false); yield break; }
            yield return Enter("fox", false); Sfx.Play("paper");
            yield return Line(Fox, "Феликс Рыжов, ваш бывший аспирант. Вы меня не помните: меня вычеркнули в прошлом декабре.");
            yield return Line(Fox, "А я в тот день был в костюме, шёл с утренника. План ищет людей по лицу, а лисы в списках нет. Вот и не нашёл.");
            yield return Line(Fox, "С тех пор хожу так. И ещё трое наших. Остальным просто нравится, их можете гонять."); s.secret = true; s.fox++;
            Note("Феликса вычеркнули год назад, но он был в костюме лиса, и план его не нашёл. Теперь лучше сначала спросить, а потом браться за тряпку.");
            yield return Pick("«Чем вам помочь?»", "Взять у него ободок с ушками", "«Допустим. Но хвосты в аудитории запрещены»");
            if (picked == 0) { s.fox++; yield return Line(Fox, "Если придёт кто-то из наших, выпустите через запасной выход. А мы придём, когда понадобимся вам."); }
            else if (picked == 1) { s.fox++; s.ears = true; yield return Line(Fox, "Вам идёт. Нет, правда. Носите дома, начните с малого."); Note("Ободок с ушками лежит в портфеле. На всякий случай."); }
            else yield return Line(Fox, "Узнаю научного руководителя. Хорошо, хвост подержу в руках.");
            yield return Leave(false);
        }

        IEnumerator Spare9()
        {
            yield return Enter("spare"); Sfx.Play("dread", .6f);
            yield return Line(Spare, "Здравствуйте. Я запасной. Меня выдают, когда основной расходится с планом.");
            yield return Line("", "На нём ваш пиджак и ваши очки. Только пиджак без пятна от чая, а очки без царапины. Это двойник. Ваш.");
            yield return Line(Spare, "Мне велели посидеть рядом и запомнить. Если двадцать восьмого вы не подпишете, подпишу я.");
            yield return Pick("Показать ему, как ставить печать (+300 ₽)", "«А чего хотите вы сами?»", "«Кыш из аудитории» (нервы +4)");
            s.spare = picked + 1;
            if (picked == 0) { s.dean++; Earn(300); Sfx.Play("stamp"); yield return Line(Spare, "Спасибо. Я и так умел. Просто хотел, чтобы показали."); Note("Декан завёл вам двойника. Вы научили его ставить печать."); }
            else if (picked == 1) { yield return Line(Spare, "Сам?.. Этого мне не писали. Подождите."); yield return Line(Spare, "Снег потрогать. У меня в плане снег всегда за окном."); Note("Декан завёл вам двойника. Он хочет потрогать снег."); }
            else { Nerves(4); yield return Line(Spare, "Хорошо. Я подожду в коридоре. Я умею ждать."); Note("Декан завёл вам двойника. Он сидит в коридоре и ждёт."); }
            yield return Leave(false);
        }

        IEnumerator Vera10()
        {
            yield return Enter("vera");
            yield return Line(Vera, "Раньше мы печатали то, что присылал деканат. Завтра выйдет мой номер, я сама его набрала.");
            yield return Line(Vera, "Я тоже защищаюсь двадцать восьмого. Если меня вычеркнут, пусть хоть бумага останется. Что ставим наверх?");
            yield return Pick("«Сорок три фамилии тех, кого вычеркнули» (нервы −4)", "«Объявление: защита в понедельник, приходите все»", "«Погоду и котлеты. Не рискуйте» (нервы +4)");
            s.press = picked + 1;
            if (picked == 0) { s.vera++; Proof("names"); Nerves(-4); yield return Line(Vera, "Сорок три. Я учила их, как стихи. Первый экземпляр ваш."); Note("В завтрашней газете будут фамилии всех вычеркнутых. Первый экземпляр у вас. Улика."); }
            else if (picked == 1) { s.vera++; yield return Line(Vera, "При людях декану будет труднее. Хорошо. Крупно и с восклицательным знаком."); Note("Газета позовёт на защиту весь поток. При людях декану будет труднее."); }
            else { s.vera--; Nerves(4); yield return Line(Vera, "Погода у меня есть. Она каждый год одна. Ладно, поставлю котлеты."); Note("Вы попросили Веру не рисковать. В номере будут погода и котлеты."); }
            yield return Leave(false);
        }

        IEnumerator Dean11()
        {
            yield return Enter("dean");
            yield return Line(Dean, "Мне принесли темы курсовых. «О повторяемости учебного года». Такого явления нет.");
            yield return Line(Dean, "Поставьте им незачёт, и с сентября вы заведующий. Кабинет, кофемашина, ни одного студента. Мы впишем вас в план. Навсегда.");
            var o = new List<string> { "«Я подумаю над вашим предложением» (+1000 ₽)", "«Кто защитится, тому поставлю зачёт»" };
            if (s.evidence >= 2) o.Add("«А где те, кого вы вычеркнули?»");
            yield return Pick(o.ToArray());
            if (picked == 0) { s.dean += 2; Earn(1000); Sfx.Play("coin"); yield return Line(Dean, "Думайте. Это аванс. Место за вами уже закреплено, осталось согласиться."); Note("Декан предложил должность заведующего за проваленные курсовые. Вы взяли аванс."); }
            else if (picked == 1) { s.dean--; yield return Line(Dean, "Тогда увидимся в понедельник. Возражения у меня готовы. Они не меняются."); Note("Декан требует завалить курсовые. Вы сказали, что поставлю зачёт тем, кто защитится."); }
            else { s.dean -= 2; Nerves(-5); yield return Line(Dean, "Нигде. Вычеркнуть — значит, их и не было."); yield return Line("", "Он говорит спокойно. Только ручку в кармане сжимает так, что она трещит."); Note("Вычеркнутых, по словам декана, «и не было». Ручка, которой он вычёркивает, всегда при нём."); }
            yield return Leave(false);
        }

        IEnumerator Fox11()
        {
            if (!s.secret) { Sfx.Play("paper"); yield return Line("", "Под дверью записка с отпечатком лапы: «Мы хотели помочь. Вы выбрали тряпку. Без обид, но мы посидим дома»."); Nerves(-3); Note("Лис и его друзья на защиту не придут."); yield break; }
            yield return Enter("fox");
            yield return Line(Fox, s.fox >= 2 ? "Наши посовещались. Вы нас не гоняли, и мы вас не бросим. Это вам." : "Наши обижены: тряпка пахнет до сих пор. Но я всё-таки пришёл.");
            if (s.fox < 2) { yield return Line(Fox, "Завтра зайдёт один из наших. Выпустите его без тряпки, и мы поможем."); Note("Завтра придёт кто-то из друзей Лиса. Если выпустить его без тряпки, они помогут."); yield return Leave(false); yield break; }
            yield return Line("", "В мешке костюм старого степного волка. С очками. И с галстуком.");
            yield return Line(Fox, "Если на защите всё пойдёт плохо, надевайте. Степного волка в плане нет, его не вычеркнут.");
            yield return Pick("Взять костюм", "«Спасибо, но я останусь человеком»");
            if (picked == 0) { s.suit = true; s.fox++; yield return Line(Fox, "Молния на спине. Первое время будет жарко. Потом уже не захочется снимать."); Note("В шкафу висит костюм степного волка. В нём план вас не найдёт."); }
            else { yield return Line(Fox, "Смело. Глупо, но смело. Как моя диссертация."); Note("От костюма волка вы отказались."); }
            yield return Leave(false);
        }

        IEnumerator Zina12()
        {
            yield return Enter("zina");
            yield return Line(Zina, "Последний день зачётов. Кофе бесплатно. Я ведь каждый год это говорю, да? Сегодня вот заметила.");
            yield return Line(Zina, "В понедельник декан будет спорить за каждого. Чем вам помочь?");
            yield return Pick("«Соберите копии всего, что найдёте» (две улики)", "«Замочите тряпку в хлорке»", "«Идите домой, Зина. Берегите себя» (нервы +12)");
            if (picked == 0)
            {
                var add = new[] { "photos", "form", "paper", "krug" }.Where(x => !s.proofs.Contains(x)).Take(2).ToArray(); foreach (var x in add) Proof(x);
                yield return Line(Zina, add.Length > 0 ? "Уже. Я двадцать лет копирую всё подряд. Думала, привычка. А это я, наверное, готовилась." : "А у вас всё есть. Я только закладки разложу, чтобы вы не искали.");
                Note(add.Length > 0 ? "Зина отдала копии: " + string.Join(", ", add.Select(x => ProofLow(x)).ToArray()) + "." : "Зина разложила ваши улики по порядку.");
            }
            else if (picked == 1) { s.bleach = true; yield return Line(Zina, "В хлорке, в скипидаре и в том, что осталось от борща. Такая отмоет кого угодно."); Note("Тряпка вымочена в хлорке. Говорят, отмоет кого угодно."); }
            else { Nerves(12); yield return Line(Zina, "Впервые за двадцать лет кто-то сказал мне идти домой. Кофе я всё-таки оставлю."); Note("Вы отпустили Зину домой."); }
            yield return Leave(false);
        }

        // ================================================================ финал: сводная ведомость
        /// <summary>Сразу после защиты. Что можно выбрать, зависит от того, сколько курсовых вы отстояли.</summary>
        IEnumerator Finale()
        {
            clock = DayEnd; RefreshClock(); bool won = s.passed >= PassNeeded;
            yield return Enter("deanwide"); Sfx.Play("dread");
            yield return Line("", "Коридор опустел. На столе остаётся сводная ведомость. Дата напечатана заранее, внизу карандашом уже стоит ваша подпись.");
            yield return Line(Dean, won ? "Зачётов: " + s.passed + ". По плану должно быть ноль. Ведомость не сходится. Такого не было ни разу. Ни в одном году."
                : s.passed > 0 ? "Зачётов: " + s.passed + ". Это помарка. Помарки я исправляю. Подписывайте." : "Ни одного зачёта. Всё сошлось. Подписывайте, и начнём сначала.");
            if (won) yield return Line("", "Ручка лежит между вами. Сорок три фамилии в графе «вычеркнуть» ещё можно перенести обратно.");
            var ids = new List<string>(); var o = new List<string>(); System.Action<string, string> add = (id, text) => { ids.Add(id); o.Add(text); };
            if (won) add("break", "Вписать обратно всех вычеркнутых");
            if (won && s.suit && s.fox >= 3) add("all", "Вписать всех и позвать Лиса с друзьями");
            add("loop", "Подписать. Как в прошлом году");
            if (!won && s.evidence >= 3) add("vacancy", "Вычеркнуть себя вместо студентов");
            if (s.spare == 2) add("swap", "Уступить стул запасному, а самому выйти");
            if (s.dean >= 3) add("author", "Забрать у декана ручку и писать план самому");
            if (s.dean >= 4) add("face", "Согласиться на должность. Навсегда");
            if (s.suit) add("wolf", "Надеть костюм степного волка");
            add("rag", "Взять тряпку" + (s.bleach ? " с хлоркой" : ""));
            if (!won) add("", "Отложить ручку и уйти домой");
            yield return Pick(o.ToArray()); string e = ids[picked]; if (e != "rag") Sfx.Play("paper");
            if (e == "loop")
            {
                if (s.breaks == 0 && s.passed == 0) { e = "hundred"; yield return Line(Dean, "Ни одного расхождения за две недели. Сто процентов. Нам с вами больше никто не нужен."); }
                else { yield return Line("", "Грифель исчезает под чернилами. Рука ведёт сама. Она это уже делала."); yield return Line(Dean, "До встречи в сентябре. Вы, как обычно, очень удивитесь."); }
            }
            else if (e == "break" || e == "all")
            {
                yield return Line("", "Вы пишете фамилию за фамилией. На сорок третьей кончаются чернила, и вы дописываете карандашом."); StartCoroutine(Glitch(1.6f));
                yield return Line(Dean, "Так не было. Так не... Сидите, сидите. Деканат ценит... Дальше не написано.");
                Blank(); yield return Line("", "Лицо декана гаснет, как экран. Снег за окном замирает, а потом падает как попало.");
                if (e == "all") { HideStudent(); yield return Enter("foxmask"); yield return Line(Fox, "Нас тоже впишите. Можно прямо с хвостами? Мы привыкли."); }
            }
            else if (e == "vacancy") { yield return Line(Dean, "Себя нельзя. Вас в плане и быть не должно."); StartCoroutine(Glitch(.8f)); yield return Line("", "Тем более. Вы проводите одну ровную линию. Плану нужен один вычеркнутый ответственный, а не сорок три студента."); }
            else if (e == "swap") { yield return Enter("spare"); yield return Line(Spare, "Мне можно? Прямо за стол? А печать тёплая. Мне не говорили, что она тёплая."); yield return Line("", "Декан смотрит на вас двоих и впервые не знает, с кем здороваться."); }
            else if (e == "author") { yield return Line("", "Декан отдаёт ручку сразу. Кажется, он давно этого ждал."); yield return Line(Dean, "Спасибо. Я так устал придумывать погоду. Садитесь. С сентября пишете вы."); }
            else if (e == "face") yield return Line(Dean, "Мудро. Вот здесь фамилия, вот здесь должность. Срок не указан, потому что его нет.");
            else if (e == "wolf")
            {
                yield return Line("", "Вы застёгиваете молнию. Декан смотрит в список, потом на вас. Степного волка в списке нет.");
                HideStudent(); yield return Enter("prof", false); Sfx.Play("furry"); yield return Line("Вы", "Р-р-р. То есть... приём окончен."); s.fox++;
            }
            else if (e == "rag")
            {
                yield return Line(Dean, "Тряпка? Против декана? Этого нет в плане.");
                storyPanel.gameObject.SetActive(false); yield return DeanFight(); storyPanel.gameObject.SetActive(true);
                e = bossWon ? "clean" : "faceless"; if (over) yield break;
                yield return Line(Dean, bossWon ? "Что вы... наде... Где мой рот?" : "Вот и славно. Теперь постойте смирно. Я вас вычеркну.");
            }
            else { yield return Line(Dean, "Идите, идите. Подпишет запасной. Мы увидимся в сентябре. Мы все."); yield return Leave(false); if (s.passed > 0 && !Caught && !Outnumbered && !Adopted) e = "few"; }
            s.ending = e == "" ? "home" : e;
        }
        void Blank() { student.texture = faceIdle = faceBlink = faceTalk = Keep(Portrait.Bust(ActorLook("blank"), FaceMode.Idle, false)); }
        IEnumerator DeanFight()
        {
            var normal = student.texture; var blank = Keep(Portrait.Bust(ActorLook("blank"), FaceMode.Idle, false)); RagWithActor();
            yield return RagFight(student, Dean, 14, (s.upRag ? 1.35f : 1) * (s.bleach ? 1.5f : 1) * .85f, DeanHurt, hp => student.texture = hp < 45 ? blank : normal);
            bossWon = ragWon; RestoreActor(bossWon ? blank : normal); faceIdle = faceBlink = faceTalk = (Texture2D)student.texture;
        }
        static readonly string[] DeanHurt = { "Осторожно, это выходное лицо!", "Меня в плане не бьют!", "Прекратите стирать начальство!", "Я вас вычеркну! Где... где ручка?" };

        // ================================================================ ночи между сменами
        static readonly int[] QuietNights = { 3, 8, 10 };   // тихие ночи без сюжета; в остальные вы просто спите
        IEnumerator NightScene()
        {
            bool story = s.day == Content.WeekDays || s.day == Content.Days; if (!story && !QuietNights.Contains(s.day)) yield break;
            next = false; OpenPicture("bg_home"); MenuButton();
            if (!story) yield return NightQuiet(); else if (s.day == Content.Days) yield return NightEve(); else yield return NightSunday();
            CloseStory(); yield return CloseScreen(); HideStudent();
        }
        /// <summary>Воскресенье посередине: всё, что накопилось, складывается в одну догадку. Со следующего дня вы знаете, что ищете.</summary>
        IEnumerator NightSunday()
        {
            OpenStory(screenPanel, 210, 700, 1500, 350); yield return Fade(0);
            yield return Line("", "Воскресенье. Зачётов нет. Вы раскладываете на кухонном столе всё, что накопилось: " + string.Join(", ", new[] { "листки из архива" }.Concat(s.proofs.Select(x => ProofLow(x))).ToArray()) + ".");
            yield return Line("", "Выходит одно. Год повторяется: те же студенты, те же слова, те же оценки. Двадцать восьмого декабря он кончается, и снова сентябрь.");
            yield return Line("", "А кто перестаёт повторяться, того вычёркивают, и назавтра его никто не помнит. Так было с Кругловым.");
            if (s.coat == 1)
            {
                Proof("book"); yield return Line("", "Остаётся тетрадь из чужого пальто. На первой странице: «Я сидел на вашем месте. Когда меня вычеркнут, в приказ впишут вас: я так устроил».");
                yield return Line("", "Ниже: «План держится на сводной ведомости. Если на защите трое получат зачёт вопреки плану, она не сойдётся. И наступит двадцать девятое».");
                Note("Тетрадь оставил предыдущий ответственный. Нужны три зачёта на защите курсовых вопреки плану, тогда год не повторится. Улика.");
            }
            else { yield return Line("", "Не хватает одного: как это остановить. Кто-то ведь сидел на вашем месте раньше. Наверное, он знал."); Note("Год повторяется каждый декабрь. Кто-то до вас это понял. Надо узнать, как это остановить."); }
            var o = new List<string> { "Выписать всех, кто на этой неделе говорил не по тексту", "Выспаться, а думать потом (нервы +16)" }; if (s.vera >= 1) o.Add("Позвонить Вере и всё рассказать (нервы +8)");
            yield return Pick(o.ToArray());
            if (picked == 0) { var w = s.woken.ToArray(); yield return Line("", w.Length > 0 ? "В списке: " + string.Join(", ", w) + ". Всем вы поставили не то, что было записано. Это не может быть случайно." : "Список пустой: всем вы ставили то, что записано в листках. Может, поэтому никто ничего и не вспомнил?"); Note("Кто получил оценку вопреки листку, начинает что-то вспоминать. На этой неделе надо искать таких."); }
            else if (picked == 1) { Nerves(16); yield return Line("", "Вам снится вторник, двадцать девятое. Ничего особенного: вы идёте в магазин за хлебом. Лучший сон за много лет."); Note("Вам приснилось 29 декабря. Обычный день."); }
            else { s.vera++; Nerves(8); yield return Line("", "Вера долго молчит в трубку. Потом говорит: «Я не сумасшедшая. Спасибо». И ещё: «А ёлку вы хоть раз наряжали?»"); Note("Вы всё рассказали Вере. Никто из вас двоих не помнит ни одного Нового года."); }
        }
        /// <summary>Вечер перед защитой: кто придёт и чем отвечать декану.</summary>
        IEnumerator NightEve()
        {
            OpenStory(screenPanel, 210, 700, 1500, 350); yield return Fade(0);
            yield return Line("", "Воскресенье, двадцать седьмое. Завтра защита. Придут: " + string.Join(", ", Defenders().Select(Content.ThesisName).ToArray()) + ".");
            yield return Line("", "Декан будет возражать, а потом держать печать. На каждое возражение нужен один точный ответ: бумага со стола или улика из блокнота.");
            yield return Line("", "На углу продают ёлки. Вы покупаете маленькую и ставите у окна. Наряжать пока не решаетесь.");
            yield return Pick("Повторить возражения и ответы (завтра декану будет труднее)", "Лечь пораньше (нервы +16)");
            if (picked == 0) { s.ready = true; yield return Line("", "К полуночи вы спорите с деканом вслух и трижды выигрываете. Соседи стучат в стену, но, кажется, одобрительно."); Note("Вы готовы к возражениям декана. Нужны три зачёта."); }
            else { Nerves(16); yield return Line("", "Вы засыпаете сразу. Ёлка пахнет так, будто завтра и правда что-то будет."); Note("Перед защитой вы выспались. Нужны три зачёта."); }
        }

        // ================================================================ движок сцен
        void OpenStory(Transform parent, float x, float y, float w, float h)
        {
            var p = Ui.Img(parent, "ui_panel", x, y, w, h, Ui.Hex(0x3b413e), true); storyPanel = p.rectTransform;
            p.gameObject.AddComponent<Button>().onClick.AddListener(() => advance = true); p.GetComponent<Button>().transition = Selectable.Transition.None;
            storyWho = Ui.Txt(p.transform, "", 34, 20, w - 68, 34, 23, Ui.Lamp, TextAnchor.MiddleLeft, null, FontStyle.Bold);
            storyText = Ui.Fit(Ui.Txt(p.transform, "", 34, 58, w - 68, 92, 28, Ui.Paper), 19);
            storyOptions = Ui.Rect(p.transform, "Options", 34, 154, w - 68, h - 164);
        }
        void SizeStory(float h) { storyPanel.sizeDelta = new Vector2(storyPanel.sizeDelta.x, h); var o = (RectTransform)storyOptions; o.sizeDelta = new Vector2(o.sizeDelta.x, h - 164); }
        void CloseStory() { if (storyPanel) Destroy(storyPanel.gameObject); storyPanel = null; }
        void ClearOptions() { foreach (Transform t in storyOptions) { t.gameObject.SetActive(false); Destroy(t.gameObject); } }

        IEnumerator Line(string who, string text)
        {
            ClearOptions(); storyWho.text = who; advance = false; float mouth = Time.time + Mathf.Min(2.4f, .4f + text.Length * .025f); bool byRival = rival && who == Dean; talkUntil = who == "" || who == "Вы" || byRival ? 0 : mouth; if (byRival) rivalTalkUntil = mouth;
            for (float n = 0; n < text.Length && !advance; n += Time.deltaTime * 55)
            {
                storyText.text = text.Substring(0, (int)n); if (Input.GetKeyDown(KeyCode.Space)) advance = true;
                if (who != "" && Time.frameCount % 5 == 0) Sfx.Play("talk", .6f, who == Dean ? .6f : 1.1f);
                yield return null;
            }
            storyText.text = text; advance = false;
            var b = Ui.Btn(storyOptions, "Дальше", ((RectTransform)storyOptions).sizeDelta.x - 220, ((RectTransform)storyOptions).sizeDelta.y - 74, 220, 62, Ui.Steel, () => advance = true, 23);
            yield return null;
            while (!advance && !Input.GetKeyDown(KeyCode.Space)) yield return null;
            ClearOptions(); yield return null;
        }
        /// <summary>Выбор: последняя реплика остаётся на экране, под ней ответы. Результат в picked.</summary>
        IEnumerator Pick(params string[] options)
        {
            ClearOptions(); picked = -1; float h = Mathf.Min(62, (((RectTransform)storyOptions).sizeDelta.y - 4) / options.Length);
            for (int i = 0; i < options.Length; i++) { int n = i; Ui.Btn(storyOptions, (i + 1) + ". " + options[i], 0, i * h, ((RectTransform)storyOptions).sizeDelta.x, h - (h < 45 ? 4 : 6), Ui.Hex(0xc9bd98), () => picked = n, h < 45 ? 21 : 24); }
            while (picked < 0)
            {
                if (!paused) for (int i = 0; i < options.Length; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) picked = i;
                yield return null;
            }
            ClearOptions();
        }
        /// <summary>Запись в блокнот: он напоминает решения утром каждого дня.</summary>
        void Note(string text) { int d = Mathf.Clamp(s.day, 1, Content.Days + 1); s.notes.Add(Content.DayNames[d - 1] + " " + Content.Number(d) + ". " + text); }

        IEnumerator Enter(string who, bool slide = true)
        {
            BuildActor(who); student.texture = faceIdle; student.gameObject.SetActive(true); blinkAt = Time.time + 2;
            if (slide) { storyWho.text = ""; storyText.text = ""; Sfx.Play("steps"); yield return SlideStudent(-420, 0, .7f); }
        }
        IEnumerator Leave(bool right) { ClearOptions(); storyWho.text = ""; storyText.text = ""; Sfx.Play("steps", .7f); yield return SlideStudent(0, right ? 620 : -620, .6f); HideStudent(); }

        void BuildActor(string who)
        {
            HideStudent(); actor = who; actorStill = who.StartsWith("dean") || who == "spare";
            if (who == "foxmask" || who == "prof") { faceIdle = faceBlink = faceTalk = Resources.Load<Texture2D>("Art/furry_" + (who == "prof" ? "prof" : "fox")); return; }
            var l = ActorLook(who);
            int mask = MaskDay && shiftOn && !actorStill && !l.blank ? who.Length % 3 : -1;   // декан маску не носит: ему нечем болеть
            faceIdle = Keep(Portrait.Bust(l, FaceMode.Idle, false, false, mask)); faceBlink = Keep(Portrait.Bust(l, FaceMode.Blink, false, false, mask)); faceTalk = Keep(Portrait.Bust(l, FaceMode.Talk, false, false, mask));
        }
        static Look ActorLook(string who)
        {
            switch (who)
            {
                case "vera": return new Look { head = 3, eyes = 4, iris = 1, nose = 3, mouth = 3, brows = 0, hair = 8, hairColor = 3, skin = 0, body = 3, bodyColor = 2, extra = "acc_vera" };
                case "dean": return new Look { head = 1, eyes = 0, iris = 3, nose = 2, mouth = 1, brows = 1, hair = 1, hairColor = 4, skin = 0, body = 5, bodyColor = 4 };
                case "deanwide": return new Look { head = 1, eyes = 0, iris = 3, nose = 2, mouth = 1, brows = 1, hair = 1, hairColor = 4, skin = 0, body = 5, bodyColor = 4, mouthName = "mouth_wide" };
                case "blank": return new Look { head = 1, hair = 1, hairColor = 4, skin = 0, body = 5, bodyColor = 4, blank = true };
                case "fox": return new Look { head = 0, eyes = 2, iris = 2, nose = 4, mouth = 1, brows = 0, hair = 11, hairColor = 3, skin = 0, bodyName = "body_fursuit", extra = "acc_ears" };
                case "spare": return new Look { head = 0, eyes = 0, iris = 3, nose = 0, mouth = 0, brows = 1, hair = 3, hairColor = 1, skin = 0, body = 5, bodyColor = 3, glasses = 1 };
                case "krug": return new Look { head = 0, eyes = 0, iris = 1, nose = 4, mouth = 1, brows = 2, hair = 5, hairColor = 3, skin = 0, body = 1, bodyColor = 3, glasses = 0 };
                case "cloak": return new Look { head = 2, eyes = 2, iris = 2, nose = 3, mouth = 0, brows = 2, hair = 8, hairColor = 4, skin = 0, body = 2, bodyColor = 5, mark = 0 };
                case "oldprof": return new Look { head = 3, eyes = 2, iris = 0, nose = 2, mouth = 1, brows = 2, hair = 5, hairColor = 4, skin = 0, body = 5, bodyColor = 3, glasses = 0, beard = 2 };
                case "mitya": return new Look { head = 0, eyes = 0, iris = 2, nose = 1, mouth = 1, brows = 2, hair = 3, hairColor = 7, skin = 0, body = 4, bodyColor = 1, extra = "acc_ushanka" };
                case "tasya": return new Look { head = 3, eyes = 4, iris = 1, nose = 0, mouth = 1, brows = 2, hair = 10, hairColor = 2, skin = 0, body = 2, bodyColor = 7, mark = 4 };
                case "dejavin": return Content.ArchivedStudents[0].look.Clone();
                case "gosha": return new Look { head = 0, eyes = 0, iris = 2, nose = 1, mouth = 1, brows = 2, hair = 4, hairColor = 3, skin = 0, body = 2, bodyColor = 6, mark = 4 };
                case "egor": return new Look { head = 0, eyes = 5, iris = 2, nose = 1, brows = 3, hair = 12, hairColor = 0, skin = 0, beard = 3, bodyName = "body_egor", mouthName = "mouth_egor" };
                case "assist": return new Look { head = 3, eyes = 3, iris = 2, nose = 1, mouth = 2, brows = 2, hair = 2, hairColor = 2, skin = 1, body = 1, bodyColor = 7, glasses = 1 };
                case "cop": return new Look { head = 2, eyes = 1, iris = 0, nose = 2, mouth = 1, brows = 1, hair = 5, hairColor = 1, skin = 1, bodyName = "body_police", beard = 0, extra = "acc_cap" };
                default: return new Look { head = 0, eyes = 2, iris = 0, nose = 0, mouth = 4, brows = 0, hair = 9, hairColor = 7, skin = 1, bodyName = "body_coat", glasses = 0 };
            }
        }

        // ================================================================ концовки
        class Ending { public bool main; public string title, hint, text; public Color color; public string[] cast = new string[0]; }
        static readonly Dictionary<string, Ending> StoryEndings = new Dictionary<string, Ending> {
            // главный сюжет: что стало с повторяющимся годом
            { "break", new Ending { main = true, title = "ДВАДЦАТЬ ДЕВЯТОЕ ДЕКАБРЯ", hint = "Отстоять три курсовые и вписать обратно всех.", color = Ui.Green, cast = new[] { "krug", "oldprof", "vera" },
                text = "Утром был вторник. На календаре стояло число, которого вы никогда не видели. Доцент Круглов зашёл, открыл рот и надолго задумался. «А давайте чай», — сказал он.\n\nСорок три человека искали свои аудитории. Вера печатала номер с завтрашней датой. Вечером вы достали ёлочные игрушки. Как их вешают, пришлось спросить у Зины. Она тоже не знала." } },
            { "few", new Ending { main = true, title = "ПОМАРКА", hint = "Отстоять одну или две курсовые и не подписывать ведомость.", color = Ui.Paper, cast = new[] { "zina" },
                text = "Подписал запасной, и снова наступил сентябрь. Те же студенты, те же специальности. Только в списках не хватило тех, кого вы успели защитить: они ушли дальше, в январь, и прислали открытку.\n\nОткрытка лежит у вас в столе. Вы не помните, от кого она. Но в декабре, когда вас неожиданно повысят, вы её перечитаете." } },
            { "vacancy", new Ending { main = true, title = "ВАКАНСИЯ", hint = "Проиграть защиту, но с тремя уликами вычеркнуть себя.", color = Ui.Paper, cast = new[] { "zina" },
                text = "На кафедре стоял пустой стул, и никто не мог вспомнить, кто на нём сидел. Сорок три студента перешли на следующий курс.\n\nЗина по привычке наливает на одну чашку больше и сама не знает кому. А в деканате готовят приказ. Основание: освободившееся место. Кандидата предложил предыдущий ответственный." } },
            { "loop", new Ending { main = true, title = "НОВЫЙ УЧЕБНЫЙ ГОД", hint = "Подписать сводную ведомость.", color = Ui.Blue, cast = new[] { "krug" },
                text = "Двадцать девятое не наступило. В сентябре поступили те же студенты на те же специальности, а в столовой пересолили тот же суп. На месте доцента Круглова сидел кто-то очень похожий. Он позвал на кофе и улыбнулся чуть шире, чем нужно.\n\nВ декабре вас неожиданно повысили. Вы очень удивились. Как и в прошлый раз." } },
            { "hundred", new Ending { main = true, title = "СТО ПРОЦЕНТОВ", hint = "Ставить только то, что записано в листках, завалить защиту и всё подписать.", color = Ui.Red, cast = new[] { "deanwide" },
                text = "Ни одного расхождения. Университет получил кубок за точность. На вручении зал встал одновременно. Вы тоже встали, секунда в секунду.\n\nВ сентябре вы сказали первокурсникам ту же речь, что и в прошлом году, с той же паузой. Никто не заметил. Вы тоже." } },
            { "author", new Ending { main = true, title = "АВТОР СЦЕНАРИЯ", hint = "Стать для декана своим и забрать у него ручку.", color = Ui.Red, cast = new[] { "blank" },
                text = "Вы хотели исправить только мелочи. Вернули вычеркнутых, добавили в столовую сосиски, убрали метель. Получилось хорошо. Потом вы исправили ещё чуть-чуть.\n\nНа третий год вы заметили, что студенты здороваются с вами одинаково, слово в слово. Вам понравилось. Так удобнее. Прежний декан стоит у вас на входе и открывает дверь ровно тогда, когда написано." } },
            { "swap", new Ending { main = true, title = "ЗАМЕНА", hint = "Спросить у запасного, чего хочет он сам, и уступить ему стул.", color = Ui.Blue, cast = new[] { "spare" },
                text = "Запасной сел, расправил ведомость и сказал: «Следующий». Вы вышли на крыльцо без печати, без ипотеки и, кажется, без фамилии. Снег падал как попало.\n\nПо субботам вы лепите под окном аудитории снеговика. Запасной смотрит на него весь день и уже ставит зачёты тем, кто просто замёрз. В плане такого нет. Декан пока не заметил." } },
            // дополнительные развязки
            { "all", new Ending { title = "ОБЩИЙ СБОР", hint = "Выиграть защиту и подружиться с Лисом.", color = Ui.Lamp, cast = new[] { "fox", "prof", "vera" },
                text = "Вписали всех, даже тех, кто пришёл с хвостом. Утром было двадцать девятое декабря, и в коридоре никто не знал, что говорить: текст кончился.\n\nТеперь на кафедре два правила: не повторяться и по пятницам приходить в костюмах. Обязанности декана исполняет степной волк в галстуке. Посещаемость сорок процентов. Самая честная в стране." } },
            { "wolf", new Ending { title = "СТЕПНОЙ ВОЛК", hint = "Взять у Лиса костюм и надеть его после защиты.", color = Ui.Lamp, cast = new[] { "prof" },
                text = "План искал ваше лицо и не нашёл. Год начался заново, а вы остались. В понедельник вы пришли на лекцию в костюме и сняли только одну перчатку, чтобы писать мелом. Первый ряд аплодировал, последний выл.\n\nВ декабре вы заглянули на зачёт к коллеге, которого только что повысили. Коллега потянулся за мокрой тряпкой. «Р-р-мяу, — сказали вы. — Поставьте зачётик за хвостик»." } },
            { "face", new Ending { title = "НОВОЕ ЛИЦО КАФЕДРЫ", hint = "Во всём помогать декану и согласиться на должность.", color = Ui.Red, cast = new[] { "deanwide" },
                text = "Кабинет, кофемашина, ни одного студента. Каждое утро вы входите в девять ноль-ноль и говорите: «Сидите, сидите». Фразу вам выдали вместе с ключом.\n\nИногда к вам заходит кто-нибудь и спрашивает, что будет двадцать девятого. Вы улыбаетесь и молчите. Вы не понимаете вопроса." } },
            { "clean", new Ending { title = "ГРЯЗНАЯ ПОБЕДА", hint = "Победить декана тряпкой.", color = Ui.Green, cast = new[] { "blank" },
                text = "Под лицом декана не оказалось ничего: гладко, как чистый бланк. Должность была, а человека в ней не было. Утвердить ведомость стало некому, и наступило двадцать девятое.\n\nИсторики спорят, почему на гербе университета теперь мокрая тряпка. Вы не спорите. Вы её не стираете." } },
            { "faceless", new Ending { title = "БЕЗ ЛИЦА", hint = "Проиграть декану последний бой.", color = Ui.Red, cast = new[] { "blank", "deanwide" },
                text = "Вас вычеркнули одной ровной линией. На доске почёта рамка есть, имя есть, а посмотреть не на что. В сентябре на вашем стуле сидит запасной, и никто не видит разницы.\n\nТряпку нашли у двери. Она высохла и впервые выглядела чистой." } },
        };
        static readonly string[][] OtherEndings = {
            new[] { "ЗАСЛУЖЕННЫЙ ПРЕПОДАВАТЕЛЬ", "Две недели почти без ошибок и без взяток, но ни одной защищённой курсовой." }, new[] { "БЕЗ ХВОСТОВ", "Закрыть два хвоста, Гошин и профессорский, но проиграть защиту и уйти домой." }, new[] { "НЕДЕЛЯ ПОЗАДИ", "Проиграть защиту и просто уйти домой." },
            new[] { "ПОЧЁТНЫЙ ЧЛЕН СТАИ", "Трижды не увернуться от объятий, проиграть защиту и уйти домой." }, new[] { "КАФЕДРА ДВОЙНИКОВ", "Поставить зачёт троим, у кого лишние зубы, проиграть защиту и уйти домой." }, new[] { "ПРОВЕРКА", "Брать конверты чаще, чем следует, проиграть защиту и уйти домой." },
            new[] { "НОВАЯ КАРЬЕРА", "Остаться без денег." }, new[] { "УВОЛЕНЫ", "Собрать все выговоры до последнего." }, new[] { "АКАДЕМИЧЕСКИЙ ОТПУСК", "Потерять последние нервы." } };
        static IEnumerable<string[]> AllEndings { get { return StoryEndings.Values.Select(e => new[] { e.title, e.hint, e.main ? "main" : null }).Concat(OtherEndings); } }
        static string GalleryKey { get { return SaveKey + ".endings"; } }
        static bool Seen(string title) { return PlayerPrefs.GetString(GalleryKey, "").Contains("|" + title + "|"); }
        static void Unlock(string title) { if (!Seen(title)) PlayerPrefs.SetString(GalleryKey, PlayerPrefs.GetString(GalleryKey, "") + "|" + title + "|"); }

        void ShowGallery(Transform parent)
        {
            var bg = Ui.Page(parent, new Color(.03f, .04f, .04f, 1));
            Ui.Txt(bg, "КОНЦОВКИ", 100, 26, 900, 70, 50, Ui.Lamp, TextAnchor.MiddleLeft, null, FontStyle.Bold); int i = 0; float top = 0;
            int mains = StoryEndings.Values.Count(e => e.main);
            foreach (var e in AllEndings)
            {
                bool seen = Seen(e[0]), main = e.Length > 2 && e[2] != null;
                if (i == 0 || i == mains) { top = i == 0 ? 134 : 134 + (mains + 1) / 2 * 67 + 44; Ui.Txt(bg, i == 0 ? "ГЛАВНЫЙ СЮЖЕТ" : "ДОПОЛНИТЕЛЬНЫЕ", 100, top - 38, 900, 34, 24, Ui.Dim, TextAnchor.MiddleLeft, null, FontStyle.Bold); }
                int k = i < mains ? i : i - mains; float x = 100 + k % 2 * 870, y = top + k / 2 * 67; i++;
                var b = Ui.Img(bg, "ui_panel", x, y, 850, 62, seen ? Ui.Hex(0xcfc4a0) : main ? Ui.Hex(0x3f5a56) : Ui.Hex(0x4a504c)).transform;
                Ui.Txt(b, seen ? e[0] : "? ? ?", 24, 1, 800, 32, 24, seen ? Ui.Ink : Ui.Paper, TextAnchor.MiddleLeft, null, FontStyle.Bold); Ui.Fit(Ui.Txt(b, e[1], 24, 30, 800, 28, 20, seen ? Ui.Ink : Ui.Hex(0xc4c8bc)), 14);
            }
            Ui.Btn(bg, "Назад", 100, 976, 420, 76, Ui.Lamp, () => Destroy(bg.gameObject), 30);
        }
    }
}
