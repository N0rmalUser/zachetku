using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>
    /// Сюжет. Каждая сцена — корутина из реплик Line(...) и выборов Pick(...); номер ответа лежит в picked.
    /// Решения копятся в SaveState: fox, vera, dean — отношение, evidence — улики, breaks — решения вопреки архиву, остальное — факты.
    /// </summary>
    public partial class Game
    {
        const string Vera = "Вера Строкова, газета «Последняя парта»", Dean = "Декан Безликов", Fox = "Феликс Рыжов, он же Лис", Sem = "Семёныч, вахтёр", Zina = "Лаборантка Зина";
        const int EvidenceNeeded = 5;
        string actor; bool actorStill;
        RectTransform storyPanel; Text storyWho, storyText; Transform storyOptions;
        int picked; bool advance, bossWon;

        // ================================================================ сцены в аудитории
        IEnumerator StoryScene(string id)
        {
            pauses++; canAct = false; RefreshActions(); slip.gameObject.SetActive(false);
            OpenStory(root, 0, SceneH, SceneW, ConsoleH);
            switch (id)
            {
                case "vera1": yield return Vera1(); break;
                case "dean2": yield return Dean2(); break;
                case "krug1": yield return Krug1(); break;
                case "archive2": yield return Archive2(); break;
                case "krug3": yield return Krug3(); break;
                case "krug10": yield return Krug10(); break;
                case "fox3": yield return Fox3(); break;
                case "vera4": yield return Vera4(); break;
                case "fox11": yield return Fox11(); break;
                case "dean11": yield return Dean11(); break;
                case "zina12": yield return Zina12(); break;
                case "coat1": yield return Coat1(); break;
                case "coat3": yield return Coat3(); break;
                case "tail9": yield return Tail9(); break;
                case "tail12": yield return Tail12(); break;
                case "pair2": yield return Pair2(); break;
                case "pair11": yield return Pair11(); break;
                case "att4": yield return Att4(); break;
                case "att6": yield return Att6(); break;
                case "att8": yield return Att8(); break;
                case "sem5": yield return Sem5(); break;
                case "order7": yield return Order7(); break;
                case "krug7": yield return Krug7(); break;
                case "fox8": yield return Fox8(); break;
                case "spare9": yield return Spare9(); break;
                case "vera10": yield return Vera10(); break;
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

        IEnumerator Vera1()
        {
            yield return Enter("vera");
            yield return Line(Vera, "Я не на зачёт. Я из газеты. Разбирала шкаф и нашла наш декабрьский номер. Прошлогодний.");
            yield return Line(Vera, "А в нём сегодняшний день. Снег, котлеты, кто на чём срезался. Всё сошлось. Кроме вас.");
            yield return Line("", "На последней полосе: «Зачёты принимает доцент...» Фамилия замазана чернилами. Под заметкой подпись: В. Строкова.");
            yield return Line(Vera, "Подпись моя. А я этого не писала. Я в прошлом году была на... Подождите. На каком я была курсе?");
            var o = new List<string> { "«Рассказывайте по порядку»", "«Совпадение. Следующий!»", "«Об этом надо сообщить декану»" };
            if (s.cycle > 0) o.Insert(0, "«Вы Вера, у вас прошлогодний номер. Я это помню»");
            yield return Pick(o.ToArray()); int c = picked - (s.cycle > 0 ? 1 : 0);
            if (c < 0)
            {
                s.vera += 3; s.evidence++; StartCoroutine(Glitch(.5f)); yield return Line(Vera, "Помните? Как это — помните? В номере такого нет. Тут написано, что вы удивились.");
                Note("Вы помните прошлый круг. Вера поверила вам сразу. Улика.");
            }
            else if (c == 0)
            {
                s.vera += 2; yield return Line(Vera, "Значит, не одной мне кажется. Я подниму подшивку за все годы и вернусь с доказательствами.");
                Note("Вера нашла прошлогоднюю газету. В ней описан сегодняшний день. Вы ей поверили.");
            }
            else if (c == 1) { s.vera--; yield return Line(Vera, "Вот. Тут так и напечатано: «Ответственный сказал, что это совпадение»."); Note("Вы сказали Вере, что прошлогодняя газета — совпадение."); }
            else { s.dean++; s.vera -= 2; yield return Line(Vera, "Декану? Он эту газету и подписывает в печать. Ладно. Я ничего не приносила."); Note("Вы рассказали декану про газету Веры."); }
            yield return Leave(false);
        }

        IEnumerator Dean2()
        {
            yield return Enter("dean");
            yield return Line(Dean, "Сидите, сидите. Деканат ценит стабильность. Вот итоги зачётов, нужна ваша подпись.");
            yield return Line("", "Неделя началась вчера. В списке уже стоят все оценки. До двадцать шестого включительно.");
            yield return Pick("Подписать не глядя (+500 ₽)", "Прочитать мелкий шрифт", "Отказаться подписывать (нервы −4)");
            if (picked == 0) { s.dean += 2; Earn(500); Sfx.Play("coin"); yield return Line(Dean, "Прекрасно. С вами легко. Предыдущий читал."); Note("Вы подписали итоги зачётов заранее."); }
            else if (picked == 1)
            {
                s.evidence++; yield return Line("", "Год внизу исправлен ручкой: был 2025-й. Под ним ещё одна правка. И ещё. Бумага там протёрта до дыры.");
                yield return Line(Dean, "Это экономия бланков. Год меняется, а итоги нет. Дайте сюда.");
                Note("Итоги этих зачётов напечатаны давно, в них только правят год. Улика.");
            }
            else { s.dean--; Nerves(-4); yield return Line(Dean, "Жаль. По плану вы согласились. Ничего, я подожду. Я вообще многое научился уметь."); Note("Вы отказались заранее подписать итоги зачётов."); }
            yield return Leave(false);
        }

        IEnumerator Fox3()
        {
            yield return Enter("foxmask"); Sfx.Play("furry", .5f);
            yield return Line("Фурри с поднятыми лапами", "Только не тряпкой! Я не обниматься. Я поговорить.");
            yield return Pick("Опустить тряпку и выслушать", "«Знаю я ваши разговоры!» Замахнуться тряпкой");
            if (picked == 1)
            {
                s.fox -= 2; Sfx.Play("splat"); yield return Line("Фурри с поднятыми лапами", "В прошлом году вы тоже замахнулись. Вы этого не помните. А у меня плечо помнит.");
                Note("Лис хотел поговорить. Вы прогнали его тряпкой."); yield return Leave(false); yield break;
            }
            yield return Enter("fox", false); Sfx.Play("paper");
            yield return Line(Fox, "Феликс Рыжов, ваш бывший аспирант. Отчислен в июне. И в прошлом июне. И в позапрошлом.");
            yield return Line(Fox, "Тут каждый год один и тот же: сентябрь, зачёты, приказ. Кого вычеркнули, того наутро никто не помнит.");
            yield return Line(Fox, "Сценарий узнаёт людей по лицу, как вы по билету. А лисьей морды в списке нет. Вот меня и не убрали.");
            yield return Line(Fox, "Под костюмами прячутся вычеркнутые. Ну и двое, которым просто нравится.");
            s.secret = true; s.fox++; s.evidence++;
            Note("Год повторяется по сценарию. Фурри — это вычеркнутые студенты: без лица сценарий их не находит. Улика.");
            yield return Pick("«Чем помочь?»", "Взять у него ободок с ушками", "«Допустим. Но хвосты в аудитории запрещены»");
            if (picked == 0) { s.fox++; yield return Line(Fox, "Когда придут наши, не хватайте тряпку. Выпускайте их через запасной выход. Стая помнит дольше, чем деканат."); }
            else if (picked == 1) { s.fox++; s.ears = true; yield return Line(Fox, "Вам идёт. Нет, правда. Носите дома, начните с малого."); Note("Ободок с ушками лежит в портфеле. На всякий случай."); }
            else yield return Line(Fox, "Узнаю научного руководителя. Просто подумайте об этом, когда снова возьмёте тряпку.");
            yield return Leave(false);
        }

        IEnumerator Vera4()
        {
            yield return Enter("vera");
            yield return Line(Vera, s.vera < 0 ? "В понедельник вы мне не поверили. Вот вам ещё восемь совпадений." : "Я обещала подшивку. Смотрите, только не при свидетелях.");
            yield return Line("", "Восемь снимков первокурсников за восемь лет. Одни и те же лица на тех же местах. Даже лужа у крыльца та же.");
            yield return Line("", "К июню людей на снимках меньше. В сентябре ряд опять полный, только на месте пропавших кто-то стоит слишком ровно.");
            yield return Line(Vera, "Завтрашний номер уже отпечатан. Меня в нём нет: ни подписи, ни фамилии. Можно я у вас где-нибудь пережду?");
            var o = new List<string> { "Спрятать её в лаборантской (нервы −6)", "Позвонить декану: пусть разберётся" };
            if (s.secret) o.Insert(1, "Отвести её к Лису: у стаи безопасно");
            yield return Pick(o.ToArray());
            string ch = o[picked];
            if (ch.StartsWith("Спрятать"))
            {
                s.vera += 2; s.evidence++; Nerves(-6); yield return Line(Vera, "Тут банки с лягушками. Ничего, лягушки хотя бы каждый раз смотрят по-разному. Снимки оставлю вам.");
                yield return Line("", "Через час в дверь стучат трое. Вежливо, одновременно. Вы говорите, что никого не видели."); Note("Вера прячется в лаборантской. Её снимки у вас: каждый год одни и те же лица. Улика.");
            }
            else if (ch.StartsWith("Отвести"))
            {
                s.vera++; s.fox++; s.evidence++; yield return Line(Vera, "К фурри? Серьёзно? ...А хвост выдают или со своим приходить?"); Note("Вера у Лиса. Стая оценила доверие. Снимки за восемь лет у вас. Улика.");
            }
            else
            {
                s.dean += 2; s.veraGone = true; yield return Line(Vera, "Вы звоните ему? Подождите. В газете именно так и было. Пожалуйста, положите трубку."); Sfx.Play("dread");
                yield return Line("", "За Верой приходит декан. Он держит ей дверь. Он очень долго держит ей дверь."); Note("Вы сдали Веру декану. Её вычеркнули.");
            }
            yield return Leave(ch.StartsWith("Отвести"));
        }

        IEnumerator Fox11()
        {
            if (!s.secret)
            {
                Sfx.Play("paper");
                yield return Line("", "Под дверью записка с отпечатком лапы: «Мы хотели вам помочь. Вы выбрали тряпку. Как в прошлом году».");
                Nerves(-3); Note("Стая вам не доверяет."); yield break;
            }
            yield return Enter("fox");
            if (s.fox < 3)
            {
                yield return Line(Fox, "Стая голосовала. Половина за вас, а у другой половины шерсть ещё пахнет вашей тряпкой.");
                yield return Line(Fox, "Завтра придут двое наших. Пропустите их, и стая поверит."); Note("Стая сомневается. В субботу пропускайте фурри через запасной выход.");
                yield return Leave(false); yield break;
            }
            yield return Line(Fox, "Стая голосовала. За вас поднято больше лап, чем против. Это вам.");
            yield return Line("", "В мешке костюм старого степного волка. С очками. И с галстуком.");
            yield return Line(Fox, "Завтра в пять закроют год, и сценарий сверит всех по лицам. Степного волка он в списке не найдёт.");
            var o = new List<string> { "Взять костюм", "«Спасибо, но я останусь человеком»" };
            if (!s.veraGone) o.Insert(1, "«Отдайте его Вере, ей нужнее»");
            yield return Pick(o.ToArray());
            if (picked == 0) { s.suit = true; s.fox++; yield return Line(Fox, "Молния на спине. Первое время будет жарко. Потом уже не захочется снимать."); Note("В шкафу висит костюм степного волка. С галстуком."); }
            else if (o[picked].Contains("Вере")) { s.vera += 2; s.fox++; yield return Line(Fox, "Вот теперь я понимаю, почему все пошли к вам в аспирантуру. Ну, я пошёл."); Note("Костюм достался Вере. Она в безопасности."); }
            else yield return Line(Fox, "Смело. Глупо, но смело. Как моя диссертация.");
            yield return Leave(false);
        }

        IEnumerator Dean11()
        {
            if (s.veraGone)
            {
                yield return Enter("veradouble"); Sfx.Play("dread");
                yield return Line("Вера?", "Здрав-ствуй-те. Я Вера Стро-ко-ва. Я всегда была та-ка-я.");
                yield return Line("Вера?", "Газета вы-хо-дит. Но-во-сти прежние. Но-во-сти всегда прежние."); Nerves(-8);
                yield return Leave(false);
            }
            yield return Enter("dean");
            yield return Line(Dean, s.breaks >= 4 ? "В деканате расхождения. Кто-то ставит не то, что записано. Нужен человек, который наведёт порядок." : "Вы прекрасно вписались. Для таких есть постоянная роль.");
            yield return Line(Dean, "Заведующий кафедрой. Кабинет. Кофемашина. Ни одного студента. Каждый год одно и то же, и никаких сюрпризов.");
            yield return Line(Dean, "Одна формальность: слепок лица. Чтобы в следующем году вас не пришлось искать.");
            var o = new List<string> { "Согласиться на слепок (+1000 ₽)", "«Лицо мне ещё пригодится»" };
            if (s.evidence >= 2) o.Add("«А где те, кого вычеркнули?»");
            yield return Pick(o.ToArray());
            if (picked == 0) { s.dean += 2; Earn(1000); Sfx.Play("coin"); yield return Line(Dean, "Гипс застывает десять минут. Вот так. Какое податливое лицо. Завтра приду за ответом."); Note("У декана есть слепок вашего лица."); }
            else if (picked == 1) { s.dean--; yield return Line(Dean, "Подумайте до завтра. Лица портятся. Я знаю, у меня их было несколько."); Note("Вы не дали снять слепок лица."); }
            else
            {
                s.dean -= 2; s.evidence++; Nerves(-5); yield return Line("", "Декан замирает. Улыбка остаётся, а глаза уходят в сторону подвала.");
                yield return Line(Dean, "Такой реплики у вас нет. Завтра мы это исправим."); Note("Декан выдал себя взглядом: вычеркнутые в подвале. Улика.");
            }
            yield return Leave(false);
        }

        IEnumerator Zina12()
        {
            yield return Enter("zina");
            yield return Line(Zina, "Последний день. Кофе бесплатно. Я ведь каждый год это говорю, да? Сегодня вот заметила.");
            yield return Line(Zina, "В пять он придёт со сводной ведомостью. Подпишете, и всё начнётся сначала. Чем вам помочь?");
            yield return Pick("«Замочите тряпку в хлорке»", "«Сделайте копии ведомостей за все годы»", "«Идите домой, Зина. Берегите себя» (нервы +12)");
            if (picked == 0) { s.bleach = true; yield return Line(Zina, "В хлорке, в скипидаре и в том, что осталось от борща. Такая отмоет кого угодно."); Note("Тряпка вымочена в хлорке. Лица она тоже стирает."); }
            else if (picked == 1) { s.evidence++; yield return Line(Zina, "Уже. Я двадцать лет копирую всё подряд. Думала, привычка. А это я, наверное, готовилась. Папка под аквариумом."); Note("У Зины нашлись ведомости за двадцать лет. Они одинаковые. Улика."); }
            else { Nerves(12); yield return Line(Zina, "Впервые за двадцать лет кто-то сказал мне идти домой. Кофе я всё-таки оставлю."); Note("Вы отпустили Зину домой."); }
            yield return Leave(false);
        }

        // ================================================================ финал субботы
        /// <summary>Сначала сводная ведомость и концовки главного сюжета. Кто ничего не подписал, попадает к прежним развязкам.</summary>
        IEnumerator Finale()
        {
            Sfx.Play("power"); clock = DayEnd; RefreshClock();
            yield return Line("", "17:00. Коридор пуст. Кот шипит на дверь и уходит под батарею.");
            if (s.tail >= 4) { Nerves(5); yield return Line("", s.tail == 4 ? "На доске осталось мелом: «Незабудкин. Сдал». Почему-то становится спокойнее." : "На доске осталось мелом: «Незабудкин. Готовится». Почему-то становится спокойнее."); }
            yield return Enter("deanwide"); Sfx.Play("dread");
            yield return Line(Dean, "Вот и закончился год. Осталась сводная ведомость. Сорок три фамилии вычеркнуть, остальных перевести.");
            yield return Line(Dean, s.breaks >= BreaksNeeded ? "У вас тут расхождения. В плане одно, в ведомости другое. Такого не было ни разу. Ни в одном году."
                : s.breaks > 0 ? "Есть пара помарок. Мы их затрём. В остальном вы очень хорошо повторяете." : "Ни одного расхождения. Вы очень хорошо повторяете.");
            yield return Line("", s.cycle > 0 ? "Дата напечатана заранее. Внизу стоит ваша подпись, карандашом. Вы помните этот карандаш. Осталось обвести." : "Дата напечатана заранее. Внизу уже стоит ваша подпись, карандашом. Осталось обвести.");
            var ids = new List<string> { "loop" }; var o = new List<string> { "Обвести подпись. Как в прошлом году" };
            if (s.breaks >= BreaksNeeded && s.evidence >= EvidenceNeeded) { ids.Add("break"); o.Add("Вписать обратно всех вычеркнутых"); }
            if (s.evidence >= 3) { ids.Add("vacancy"); o.Add("Вычеркнуть себя. И больше никого"); }
            if (s.spare == 2) { ids.Add("swap"); o.Add("Уступить стул запасному, а самому выйти"); }
            if (s.att >= JournalNeeded) { ids.Add("hundred"); o.Add("Сдать журнал: посещаемость сто процентов"); }
            if (s.dean >= 3) { ids.Add("author"); o.Add("Забрать у декана ручку и писать дальше самому"); }
            ids.Add(""); o.Add("Отложить ручку и ничего не подписывать");
            yield return Pick(o.ToArray()); string e = ids[picked];
            if (e == "") { yield return OldFinale(); yield break; }
            Sfx.Play("paper");
            if (e == "loop") { yield return Line("", "Грифель исчезает под чернилами. Рука ведёт сама. Она это уже делала."); yield return Line(Dean, "До встречи в сентябре. Вы, как обычно, очень удивитесь."); }
            else if (e == "break")
            {
                yield return Line("", "Вы пишете фамилию за фамилией. На сорок третьей кончаются чернила. Вы дописываете карандашом."); StartCoroutine(Glitch(1.6f));
                yield return Line(Dean, "Так не было. Так не... Сидите, сидите. Деканат ценит... Так не было. Дальше не написано.");
                student.texture = faceIdle = faceBlink = faceTalk = Keep(Portrait.Bust(ActorLook("blank"), FaceMode.Idle, false));
                yield return Line("", "Лицо декана гаснет, как экран. За окном снег на секунду останавливается, а потом падает как попало.");
            }
            else if (e == "vacancy")
            {
                yield return Line(Dean, "Себя нельзя. Вас там и быть не должно. Вы описка.");
                StartCoroutine(Glitch(.8f)); yield return Line("", "Тем более. Описки исправляют. Вы проводите одну ровную линию.");
            }
            else if (e == "swap")
            {
                yield return Enter("spare"); yield return Line(Spare, "Мне можно? Прямо за стол? А печать тёплая. Мне не говорили, что она тёплая.");
                yield return Line("", "Вы кладёте ему в карман пакетик чая и ключ от аудитории. Декан смотрит на вас двоих и впервые не знает, с кем здороваться.");
            }
            else if (e == "hundred")
            {
                yield return Line(Dean, "Сто процентов. Без единого пропуска. Вы понимаете, что вы сделали? Нам больше никто не нужен.");
                StartCoroutine(Glitch(1f)); yield return Line("", "За дверью одновременно отодвигают стулья. Весь поток встаёт, чтобы поздороваться.");
            }
            else { yield return Line("", "Декан отдаёт ручку сразу. Кажется, он давно этого ждал."); yield return Line(Dean, "Спасибо. Я так устал придумывать погоду. Садитесь. С понедельника пишете вы."); }
            s.ending = e;
        }
        IEnumerator OldFinale()
        {
            yield return Line(Dean, "Не подпишете? Тогда отдайте лицо, оно последнее настоящее на кафедре. С ним подпись получится сама.");
            bool proof = s.key && s.evidence >= EvidenceNeeded && s.vera >= 1 && !s.veraGone, pack = s.suit && s.fox >= 4;
            var ids = new List<string>(); var o = new List<string>();
            if (proof) { ids.Add(pack ? "all" : "rescue"); o.Add(pack ? "Достать ключ и снимки. И свистнуть стае" : "Достать ключ от подвала и снимки Веры"); }
            if (s.suit) { ids.Add("wolf"); o.Add("Надеть костюм степного волка"); }
            if (s.dean >= 4) { ids.Add("face"); o.Add("Пожать декану руку и отдать лицо"); }
            ids.Add("rag"); o.Add("Взять тряпку" + (s.bleach ? " с хлоркой" : ""));
            ids.Add(""); o.Add("«Я ничего не вижу. С наступающим». Уйти домой");
            yield return Pick(o.ToArray());
            string e = ids[picked];
            if (e == "rag")
            {
                yield return Line(Dean, "Тряпка? Против декана? Это даже не по уставу.");
                storyPanel.gameObject.SetActive(false); yield return DeanFight(); storyPanel.gameObject.SetActive(true);
                e = bossWon ? "clean" : "faceless"; if (over) yield break;
                yield return Line(Dean, bossWon ? "Что вы... наде... Где мой рот?" : "Вот и славно. Постойте смирно, я только примерю.");
            }
            else if (e == "wolf")
            {
                yield return Line("", "Вы застёгиваете молнию. Декан наклоняется к самой морде, ищет лицо и не находит.");
                HideStudent(); yield return Enter("prof", false); Sfx.Play("furry"); yield return Line("Вы", "Р-р-р. То есть... приём окончен."); s.fox++;
            }
            else if (e == "face") yield return Line(Dean, "Мудро. Закройте глаза. Когда откроете, они будут уже казённые.");
            else if (e == "")
            {
                yield return Line(Dean, "И вас с наступающим. Подпись подождёт. Мы увидимся в сентябре. Мы все."); yield return Leave(false); yield return CoatFinale(); if (coatSigned) e = "coat";
            }
            else yield return Line(Dean, "Ключ? У вас не может быть... Семёныч. По плану он теряет его каждый год.");
            s.ending = e;
        }
        IEnumerator DeanFight()
        {
            var normal = student.texture; var blank = Keep(Portrait.Bust(ActorLook("blank"), FaceMode.Idle, false)); RagWithActor();
            yield return RagFight(student, Dean, 14, (s.upRag ? 1.35f : 1) * (s.bleach ? 1.5f : 1) * .85f, DeanHurt, hp => student.texture = hp < 45 ? blank : normal);
            bossWon = ragWon; RestoreActor(bossWon ? blank : normal); faceIdle = faceBlink = faceTalk = (Texture2D)student.texture;
        }
        static readonly string[] DeanHurt = { "Осторожно, это выходное лицо!", "Оно не застрахова... буль.", "Прекратите стирать начальство!", "Я подам на вас рапорт! Чем... чем подписать?" };

        // ================================================================ ночи между сменами
        IEnumerator NightScene()
        {
            bool story = s.day == 3 || s.day == 4 && s.key || s.day == Content.WeekDays || s.day == 10 && s.basement; if (!story && (s.day == 1 || s.day == Content.Days)) yield break;
            next = false; OpenPicture("bg_home"); MenuButton();
            if (!story) yield return NightQuiet(); else if (s.day == 3) yield return NightKey(); else if (s.day == 4) yield return NightBasement(); else if (s.day == 10) yield return NightMachine(); else yield return NightSunday();
            CloseStory(); yield return CloseScreen(); HideStudent();
        }
        IEnumerator NightKey()
        {
            OpenStory(screenPanel, 210, 700, 1500, 350); yield return Fade(0); Sfx.Play("stamp", .6f, .7f);
            yield return Line("", "Среда, без двадцати двенадцать. Кто-то стучит в вашу дверь. В глазке шапка.");
            yield return Line("Голос за дверью", "Это Семёныч, вахта. Я моргаю. Вот, смотрите: раз. Два. Откройте.");
            yield return Pick("Открыть", "Не открывать никому до утра (нервы +4)");
            if (picked == 1) { Nerves(4); yield return Line("", "Шаги стихают. Утром на коврике мокрый след и больше ничего."); Note("Ночью приходил Семёныч. Вы не открыли."); yield break; }
            var hole = Ui.Img(backdrop.transform, null, 688, 120, 544, 580, Ui.Hex(0x0d0f12)); hole.gameObject.AddComponent<RectMask2D>();
            BuildActor("sem"); var g = Ui.Raw(hole.transform, "Guest", faceIdle, 32, 30, 480, 560); storyPanel.SetAsLastSibling(); Sfx.Play("paper");
            yield return Line(Sem, "У меня журнал: кто вошёл, кто вышел. За год вошло на сорок три больше, чем вышло. И внук мой вошёл. Лёша.");
            yield return Line(Sem, "Спрашиваю, где Лёша. Говорят, такого не было. А по ночам в подвале свет, и перья скрипят. Вот ключ. Меня там хватятся.");
            yield return Pick("Взять ключ", "Взять ключ и отдать его декану", "«Я просто преподаватель. Идите домой»");
            if (picked == 0) { s.key = true; s.sem = 1; yield return Line(Sem, "Спасибо. Увидите парня с моими ушами, скажите: дед помнит. Я каждое утро записываю, чтобы помнить."); Note("Ключ от подвала у вас. Семёныч ищет внука, которого никто не помнит."); }
            else if (picked == 1) { s.dean += 2; s.sem = 2; yield return Line("", "Утром декан берёт ключ двумя пальцами и благодарит. На вахте теперь сидит кто-то очень прямой."); Note("Вы отдали декану ключ от подвала."); }
            else yield return Line(Sem, "Все мы просто кто-то. А в сентябре опять просто кто-то. Спокойной ночи.");
        }
        IEnumerator NightBasement()
        {
            OpenStory(screenPanel, 210, 700, 1500, 350); yield return Fade(0);
            yield return Line("", "Половина второго. Ключ лежит на тумбочке и как будто тикает.");
            yield return Pick("Спуститься в подвал", "Лечь спать (нервы +6)");
            if (picked == 1) { Nerves(6); Note("Ключ есть, но в подвал вы так и не спустились."); yield break; }
            s.basement = true; yield return Fade(1); backdrop.sprite = Ui.Sprite("bg_basement"); Sfx.Play("dread"); storyPanel.anchoredPosition = new Vector2(210, -24); yield return Fade(0);   // парта с табличкой внизу должна быть видна
            yield return Line("", "Ряды парт. За ними студенты, которых наверху никто не помнит. Они пишут и не поднимают голов.");
            yield return Line("", "На стене железная табличка: «Автоматизированная система „Учебный год“. Пущена в 1968-м. Не выключать».");
            yield return Line("", "Вы читаете через плечо: «Понедельник. Входит доцент Круглов: ну что, по кофейку и в бой?» Чернила мокрые. Год следующий.");
            yield return Line("", "Одна парта пустая. На табличке ваша фамилия и «рядовой, без изменений». Зачёркнуто. Другим почерком: «повысить».");
            yield return Pick("Сфотографировать всё (нервы −8)", "Разбудить парня с ушами Семёныча (нервы −12)", "Тихо уйти");
            if (picked == 0) { s.evidence += 2; Nerves(-8); yield return Line("", "Вспышка. Все перья замирают. Потом скрипят снова. Вы бежите по лестнице через ступеньку."); Note("Снимки подвала у вас: вычеркнутые студенты пишут там следующий год. Две улики."); }
            else if (picked == 1)
            {
                s.evidence++; s.vera++; s.fox++; s.lesha = true; Nerves(-12); yield return Line("Лёша", "М-м... Преподаватель? Получилось, значит. Это я вас повысил. Описка. Нарочно. Дед на вахте?");
                yield return Line("", "Вы выводите его через котельную. До рассвета он спит на вашем диване, с храпом. Его лист остался недописанным."); Note("Вы вывели Лёшу, внука Семёныча. Это он вписал в сценарий ваше повышение. Живая улика.");
            }
            else { s.evidence++; yield return Line("", "Вы закрываете дверь так тихо, как никогда не закрывали аудиторию."); Note("В подвале вычеркнутые пишут следующий год. Вы это видели. Улика."); }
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
            ClearOptions(); storyWho.text = who; advance = false; talkUntil = who == "" || who == "Вы" ? 0 : Time.time + Mathf.Min(2.4f, .4f + text.Length * .025f);
            for (float n = 0; n < text.Length && !advance; n += Time.deltaTime * 55)
            {
                storyText.text = text.Substring(0, (int)n); if (Input.GetKeyDown(KeyCode.Space)) advance = true;
                if (who != "" && Time.frameCount % 5 == 0) Sfx.Play("talk", .6f, actor != null && actor.StartsWith("dean") ? .6f : 1.1f);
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
        void Note(string text) { int d = Mathf.Clamp(s.day, 1, Content.Days); s.notes.Add(Content.DayNames[d - 1] + " " + Content.Number(d) + ". " + text); }

        IEnumerator Enter(string who, bool slide = true)
        {
            BuildActor(who); student.texture = faceIdle; student.gameObject.SetActive(true); blinkAt = Time.time + 2;
            if (slide) { storyWho.text = ""; storyText.text = ""; Sfx.Play("steps"); yield return SlideStudent(-420, 0, .7f); }
        }
        IEnumerator Leave(bool right) { ClearOptions(); storyWho.text = ""; storyText.text = ""; Sfx.Play("steps", .7f); yield return SlideStudent(0, right ? 620 : -620, .6f); HideStudent(); }

        void BuildActor(string who)
        {
            HideStudent(); actor = who; actorStill = who.StartsWith("dean") || who == "veradouble" || who == "semdouble" || who == "spare";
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
                case "veradouble": return new Look { head = 3, eyes = 4, iris = 3, nose = 3, mouth = 3, brows = 0, hair = 8, hairColor = 3, skin = 0, body = 5, bodyColor = 4, mouthName = "mouth_wide" };
                case "dean": return new Look { head = 1, eyes = 0, iris = 3, nose = 2, mouth = 1, brows = 1, hair = 1, hairColor = 4, skin = 0, body = 5, bodyColor = 4 };
                case "deanwide": return new Look { head = 1, eyes = 0, iris = 3, nose = 2, mouth = 1, brows = 1, hair = 1, hairColor = 4, skin = 0, body = 5, bodyColor = 4, mouthName = "mouth_wide" };
                case "blank": return new Look { head = 1, hair = 1, hairColor = 4, skin = 0, body = 5, bodyColor = 4, blank = true };
                case "fox": return new Look { head = 0, eyes = 2, iris = 2, nose = 4, mouth = 1, brows = 0, hair = 11, hairColor = 3, skin = 0, bodyName = "body_fursuit", extra = "acc_ears" };
                case "sem": return new Look { head = 2, eyes = 2, iris = 0, nose = 1, mouth = 0, brows = 2, hair = 5, hairColor = 4, skin = 1, body = 0, bodyColor = 4, beard = 0, extra = "acc_ushanka" };
                case "semdouble": return new Look { head = 2, eyes = 2, iris = 3, nose = 1, mouth = 0, brows = 1, hair = 5, hairColor = 4, skin = 1, body = 5, bodyColor = 4, beard = 0, extra = "acc_ushanka", mouthName = "mouth_wide" };
                case "kashin": return new Look { head = 1, eyes = 2, iris = 1, nose = 3, mouth = 2, brows = 2, hair = 2, hairColor = 1, skin = 0, body = 4, bodyColor = 2, mark = 3 };
                case "spare": return new Look { head = 0, eyes = 0, iris = 3, nose = 0, mouth = 0, brows = 1, hair = 3, hairColor = 1, skin = 0, body = 5, bodyColor = 3, glasses = 1 };
                case "krug": return new Look { head = 0, eyes = 0, iris = 1, nose = 4, mouth = 1, brows = 2, hair = 5, hairColor = 3, skin = 0, body = 1, bodyColor = 3, glasses = 0 };
                case "cloak": return new Look { head = 2, eyes = 2, iris = 2, nose = 3, mouth = 0, brows = 2, hair = 8, hairColor = 4, skin = 0, body = 2, bodyColor = 5, mark = 0 };
                case "cloak2": return new Look { head = 2, eyes = 2, iris = 0, nose = 3, mouth = 0, brows = 2, hair = 8, hairColor = 4, skin = 0, body = 2, bodyColor = 5 };   // не та: другие глаза и нет родинки
                case "oldprof": return new Look { head = 3, eyes = 2, iris = 0, nose = 2, mouth = 1, brows = 2, hair = 5, hairColor = 4, skin = 0, body = 5, bodyColor = 3, glasses = 0, beard = 2 };
                case "mitya": return new Look { head = 0, eyes = 0, iris = 2, nose = 1, mouth = 1, brows = 2, hair = 3, hairColor = 7, skin = 0, body = 4, bodyColor = 1, extra = "acc_ushanka" };
                case "tasya": return new Look { head = 3, eyes = 4, iris = 1, nose = 0, mouth = 1, brows = 2, hair = 10, hairColor = 2, skin = 0, body = 2, bodyColor = 7, mark = 4 };
                case "gosha": return new Look { head = 0, eyes = 0, iris = 2, nose = 1, mouth = 1, brows = 2, hair = 4, hairColor = 3, skin = 0, body = 2, bodyColor = 6, mark = 4 };
                case "egor": return new Look { head = 0, eyes = 5, iris = 2, nose = 1, brows = 3, hair = 12, hairColor = 0, skin = 0, beard = 3, bodyName = "body_egor", mouthName = "mouth_egor" };
                case "assist": return new Look { head = 3, eyes = 3, iris = 2, nose = 1, mouth = 2, brows = 2, hair = 2, hairColor = 2, skin = 1, body = 1, bodyColor = 7, glasses = 1 };
                case "cop": return new Look { head = 2, eyes = 1, iris = 0, nose = 2, mouth = 1, brows = 1, hair = 5, hairColor = 1, skin = 1, bodyName = "body_police", beard = 0, extra = "acc_cap" };
                case "lesha": return new Look { head = 0, eyes = 2, iris = 0, nose = 1, mouth = 1, brows = 2, hair = 4, hairColor = 7, skin = 1, body = 2, bodyColor = 6, beard = 1 };
                default: return new Look { head = 0, eyes = 2, iris = 0, nose = 0, mouth = 4, brows = 0, hair = 9, hairColor = 7, skin = 1, bodyName = "body_coat", glasses = 0 };
            }
        }

        // ================================================================ концовки
        class Ending { public bool main; public string title, hint, text; public Color color; public string[] cast = new string[0]; }
        static readonly Dictionary<string, Ending> StoryEndings = new Dictionary<string, Ending> {
            // главный сюжет: что стало с повторяющимся годом
            { "loop", new Ending { main = true, title = "НОВЫЙ УЧЕБНЫЙ ГОД", hint = "Обвести подпись под сводной ведомостью.", color = Ui.Blue, cast = new[] { "krug" },
                text = "Утром не досчитались сорока трёх человек. Точнее, никто и не считал. В сентябре поступили те же студенты на те же специальности, доцент Круглов позвал на кофе, а в столовой пересолили тот же суп.\n\nВ декабре вас неожиданно повысили. Вы очень удивились. Как и в прошлый раз." } },
            { "break", new Ending { main = true, title = "ПЕРВОЕ СЕНТЯБРЯ", hint = "Семь раз решить не так, как в архиве, найти пять улик и вписать всех.", color = Ui.Green, cast = new[] { "krug", "lesha", "vera" },
                text = "Сценарий искал прошлый год и не нашёл: в этом оказалось на сорок три человека больше. Машина в подвале щёлкнула и остановилась. Доцент Круглов зашёл с утра, открыл рот и надолго задумался. «Что-то я устал от кофе, — сказал он. — Давайте чай».\n\nВ сентябре в списках групп не было ни одной знакомой фамилии. Вы перечитали их трижды, открыли чистую ведомость и вывели дату, которой ещё никогда не было." } },
            { "vacancy", new Ending { main = true, title = "ВАКАНСИЯ", hint = "Найти три улики и вычеркнуть в ведомости себя.", color = Ui.Paper, cast = new[] { "zina" },
                text = "В понедельник на кафедре стоял пустой стул, и никто не мог вспомнить, кто на нём сидел. Сорок три студента сдали хвосты и перешли на следующий курс. Настоящий, с новым расписанием.\n\nЗина по привычке наливает на одну чашку больше и сама не знает кому. А в деканате готовят приказ. Основание: освободившееся место." } },
            { "author", new Ending { main = true, title = "АВТОР СЦЕНАРИЯ", hint = "Стать для декана своим и забрать у него ручку.", color = Ui.Red, cast = new[] { "blank" },
                text = "Вы хотели исправить только мелочи. Вернули вычеркнутых, добавили в столовую сосиски, убрали метель. Получилось хорошо. Потом вы исправили ещё чуть-чуть.\n\nНа третий год вы заметили, что студенты здороваются с вами одинаково, слово в слово. Вам понравилось. Так удобнее. Прежний декан сидит у вас на входе и открывает дверь ровно тогда, когда написано." } },
            { "swap", new Ending { main = true, title = "ЗАМЕНА", hint = "Спросить у запасного, чего хочет он сам, и уступить ему стул.", color = Ui.Blue, cast = new[] { "spare" },
                text = "Запасной сел, расправил ведомость и сказал: «Следующий». Вы вышли на крыльцо без печати, без ипотеки и, кажется, без фамилии. Снег падал как попало.\n\nПо субботам вы приходите под окно аудитории и лепите снеговика. Запасной смотрит на него весь день и уже ставит зачёты тем, кто просто замёрз. Деканат доволен: ответственный наконец-то идеально совпадает с планом. Моргать он учится. Получается всё лучше." } },
            { "hundred", new Ending { main = true, title = "СТО ПРОЦЕНТОВ", hint = "Трижды подписать журнал посещаемости и сдать его.", color = Ui.Red, cast = new[] { "deanwide" },
                text = "Никто не болеет, не опаздывает и не спит на задней парте. Все отвечают верно, хором и чуть громче, чем нужно. Университет получил кубок за явку.\n\nНа вручении зал встал одновременно. Вы тоже встали, на долю секунды позже остальных. Это заметили. С понедельника место преподавателя занято всегда. Даже когда вас на нём нет." } },
            // дополнительные развязки
            { "wolf", new Ending { title = "СТЕПНОЙ ВОЛК", hint = "Принять подарок стаи и надеть его в последний вечер.", color = Ui.Lamp, cast = new[] { "prof" },
                text = "Декан долго искал под мехом лицо и ушёл ни с чем. В понедельник вы пришли на лекцию в костюме и сняли только одну перчатку, чтобы писать мелом. Первый ряд аплодировал, последний выл.\n\nВ феврале вы заглянули на зачёт к молодому коллеге. Коллега побледнел и потянулся за мокрой тряпкой. «Р-р-мяу, — сказали вы. — Поставьте зачётик за хвостик»." } },
            { "rescue", new Ending { title = "СВЕТ В ПОДВАЛЕ", hint = "Поверить Вере, взять ключ и собрать пять улик.", color = Ui.Green, cast = new[] { "vera", "lesha", "sem" },
                text = "Ключ повернулся с первого раза. Сорок три студента бросили ручки на полуслове, вышли на снег и щурились на фонари. Вера снимала, пока не кончилась плёнка. Двойники стояли у окон и не знали, что делать: дальше не было написано.\n\nЛёша проспал двое суток и завалил зачёт. Семёныч плакал от счастья: внук настоящий." } },
            { "all", new Ending { title = "ОБЩИЙ СБОР", hint = "Прийти к финалу и с уликами, и со стаей.", color = Ui.Lamp, cast = new[] { "fox", "prof", "vera" },
                text = "На ваш свист из коридора вышла вся стая. Двойники смотрели на сорок звериных морд и не могли скопировать ни одной. Пока декан перебирал лица, вы открыли подвал.\n\nТеперь на кафедре два правила: моргать не реже раза в минуту, и по пятницам все приходят с хвостами. Исполняет обязанности декана степной волк в галстуке. Посещаемость сорок процентов. Самая честная в стране." } },
            { "face", new Ending { title = "НОВОЕ ЛИЦО КАФЕДРЫ", hint = "Во всём помогать декану и согласиться.", color = Ui.Red, cast = new[] { "deanwide", "veradouble" },
                text = "Это правда не больно. Утром в ваш кабинет вошёл заведующий с вашим лицом, вашей походкой и без единой вашей мысли. Студенты говорят, что вы стали добрее.\n\nА в подвале больше нет пустых парт. Вам выдали ручку, лампу и первый лист следующего года." } },
            { "clean", new Ending { title = "ГРЯЗНАЯ ПОБЕДА", hint = "Победить декана тем, что было под рукой.", color = Ui.Green, cast = new[] { "blank" },
                text = "Под лицом декана оказался гладкий манекен с биркой: «Декан. Роль постоянная». Без начальства двойники растерялись, построились парами и ушли на склад.\n\nИсторики спорят, почему на гербе университета теперь мокрая тряпка. Вы не спорите. Вы её не стираете." } },
            { "faceless", new Ending { title = "БЕЗ ЛИЦА", hint = "Проиграть декану последний бой.", color = Ui.Red, cast = new[] { "blank", "deanwide" },
                text = "Вы не успели. Утром вахтёр не нашёл вашу фотографию на доске почёта: рамка есть, имя есть, а посмотреть не на что. На парах вас отмечают по голосу.\n\nТряпку нашли у двери. Она высохла и впервые выглядела чистой." } },
            { "coat", new Ending { title = "НОМЕР ШЕСТЬДЕСЯТ ДВА", hint = "Сохранить номерок и расписаться в последний вечер.", color = Ui.Blue, cast = new[] { "cloak" },
                text = "Вы расписались. Номерок звякнул, пальто сняли со спинки стула, и дверь за вами придержали. На лестнице было слышно две пары шагов. На улице одну.\n\nВ понедельник Клавдия Ильинична пересчитала крючки: шестьдесят один. А в кармане вашего пальто нашёлся трамвайный билет, один на двоих. Вы помните, что ехали не в одиночку и что молчать было легко." } },
        };
        static readonly string[][] OtherEndings = {
            new[] { "ЗАСЛУЖЕННЫЙ ПРЕПОДАВАТЕЛЬ", "Уйти домой после двух безупречных и честных недель." }, new[] { "БЕЗ ХВОСТОВ", "Закрыть в субботу два хвоста: свежий и старый." }, new[] { "НЕДЕЛЯ ПОЗАДИ", "Просто доработать и ничего не заметить." },
            new[] { "ПОЧЁТНЫЙ ЧЛЕН СТАИ", "Четырежды не увернуться от объятий." }, new[] { "КАФЕДРА ДВОЙНИКОВ", "Поставить зачёт тем, кто не моргает." }, new[] { "ПРОВЕРКА", "Брать конверты чаще, чем следует." },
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
