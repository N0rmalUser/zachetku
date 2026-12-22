using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>
    /// Сюжет. Каждая сцена — корутина из реплик Line(...) и выборов Pick(...); номер ответа лежит в picked.
    /// Решения копятся в SaveState: fox, vera, dean — отношение, evidence — улики, остальное — факты.
    /// </summary>
    public partial class Game
    {
        const string Vera = "Вера Строкова, газета «Последняя парта»", Dean = "Декан Безликов", Fox = "Феликс Рыжов, он же Лис", Sem = "Семёныч, вахтёр", Zina = "Лаборантка Зина";
        const int EvidenceNeeded = 3;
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
                case "fox3": yield return Fox3(); break;
                case "vera4": yield return Vera4(); break;
                case "fox5": yield return Fox5(); break;
                case "dean5": yield return Dean5(); break;
                case "zina6": yield return Zina6(); break;
                case "finale": yield return Finale(); break;
                case "egor1": yield return EgorLost(); break;
                case "egor2": yield return EgorFoundScene(); break;
                case "assist1": yield return AssistHello(); break;
                case "assist2": yield return AssistBye(); break;
                case "police": yield return PoliceVisit(); break;
            }
            CloseStory(); pauses = Mathf.Max(0, pauses - 1); RefreshStatus();
        }

        IEnumerator Vera1()
        {
            yield return Enter("vera");
            yield return Line(Vera, "Я не на зачёт. Я из газеты. Мой сосед Лёша в пятницу ходил в медкорпус за справкой.");
            yield return Line(Vera, "Вернулся вежливый. Выспался. Сделал все домашние задания. Вы понимаете? Это был не Лёша.");
            yield return Pick("«Рассказывайте по порядку»", "«Сессия меняет людей. Следующий!»", "«Об этом надо сообщить декану»");
            if (picked == 0)
            {
                s.vera += 2; yield return Line(Vera, "Из медкорпуса возвращаются одинаковые. Моргают редко, улыбаются долго. Я соберу доказательства и вернусь.");
                Note("Вера ищет, что стало с Лёшей. Вы ей поверили.");
            }
            else if (picked == 1) { s.vera--; yield return Line(Vera, "Вот и Лёша теперь так говорит. Тем же голосом."); Note("Вы отмахнулись от Веры из газеты."); }
            else { s.dean++; s.vera -= 2; yield return Line(Vera, "Декану? Он вчера сам водил туда группу. Ладно. Я ничего не говорила."); Note("Вы рассказали декану о вопросах Веры."); }
            yield return Leave(false);
        }

        IEnumerator Dean2()
        {
            yield return Enter("dean");
            yield return Line(Dean, "Сидите, сидите. Университет запускает программу «Стопроцентная посещаемость».");
            yield return Line(Dean, "Студенты, которые не болеют, не спорят и не просят пересдач. Нужна ваша подпись. Вот здесь. Читать не обязательно.");
            yield return Pick("Подписать не глядя (+500 ₽)", "Прочитать мелкий шрифт", "Отказаться подписывать (нервы −4)");
            if (picked == 0) { s.dean += 2; Earn(500); Sfx.Play("coin"); yield return Line(Dean, "Прекрасно. С вами легко. У вас очень... удобное лицо."); Note("Вы подписали программу декана."); }
            else if (picked == 1)
            {
                s.evidence++; yield return Line("", "Пункт 14: «Оригиналы хранить в сухом помещении. Кормить по расписанию».");
                yield return Line(Dean, "Это про документы. Оригиналы документов. Кормить... архив. Дайте сюда.");
                Note("В бумагах декана: «Оригиналы хранить в сухом помещении. Кормить». Улика.");
            }
            else { s.dean--; Nerves(-4); yield return Line(Dean, "Жаль. Я умею ждать. Я вообще многое научился уметь."); Note("Вы отказались подписать программу декана."); }
            yield return Leave(false);
        }

        IEnumerator Fox3()
        {
            yield return Enter("foxmask"); Sfx.Play("furry", .5f);
            yield return Line("Фурри с поднятыми лапами", "Только не тряпкой! Я не обниматься. Я поговорить.");
            yield return Pick("Опустить тряпку и выслушать", "«Знаю я ваши разговоры!» Замахнуться тряпкой");
            if (picked == 1)
            {
                s.fox -= 2; Sfx.Play("splat"); yield return Line("Фурри с поднятыми лапами", "А я ведь ходил на все ваши лекции. Когда выключат свет, вспомните, кого вы прогнали.");
                Note("Лис хотел поговорить. Вы прогнали его тряпкой."); yield return Leave(false); yield break;
            }
            yield return Enter("fox", false); Sfx.Play("paper");
            yield return Line(Fox, "Феликс Рыжов, ваш бывший аспирант. Диссертация о мимикрии хищников. Вы сказали, что тема мёртвая.");
            yield return Line(Fox, "Тема ожила. Двойник копирует лицо, если увидит его целиком. А если вместо лица морда лисы, копировать нечего.");
            yield return Line(Fox, "Под костюмами прячутся ваши студенты. Настоящие. Ну и двое, которым просто нравится.");
            s.secret = true; s.fox++; s.evidence++;
            Note("Фурри — это студенты, которые прячутся от двойников. Двойник копирует только открытое лицо. Улика.");
            yield return Pick("«Чем помочь?»", "Взять у него ободок с ушками", "«Допустим. Но хвосты в аудитории запрещены»");
            if (picked == 0) { s.fox++; yield return Line(Fox, "Когда придут наши, не хватайте тряпку. Выпускайте их через запасной выход. Стая такое помнит."); }
            else if (picked == 1) { s.fox++; s.ears = true; yield return Line(Fox, "Вам идёт. Нет, правда. Носите дома, начните с малого."); Note("Ободок с ушками лежит в портфеле. На всякий случай."); }
            else yield return Line(Fox, "Узнаю научного руководителя. Просто подумайте об этом, когда снова возьмёте тряпку.");
            yield return Leave(false);
        }

        IEnumerator Vera4()
        {
            yield return Enter("vera");
            yield return Line(Vera, s.vera < 0 ? "В понедельник вы мне не поверили. Посмотрите на снимки, теперь поверите." : "Я обещала доказательства. Смотрите, только не при свидетелях.");
            yield return Line("", "На первом снимке декан входит в медкорпус. На втором выходит. Вдвоём. Оба — декан.");
            yield return Line(Vera, "За мной ходят трое, от самого общежития. Можно я у вас где-нибудь пережду?");
            var o = new List<string> { "Спрятать её в лаборантской (нервы −6)", "Позвонить декану: пусть разберётся" };
            if (s.secret) o.Insert(1, "Отвести её к Лису: у стаи безопасно");
            yield return Pick(o.ToArray());
            string ch = o[picked];
            if (ch.StartsWith("Спрятать"))
            {
                s.vera += 2; s.evidence++; Nerves(-6); yield return Line(Vera, "Тут банки с лягушками. Ничего, лягушки хотя бы моргают. Снимки оставлю вам.");
                yield return Line("", "Через час в дверь стучат трое. Вежливо, одновременно. Вы говорите, что никого не видели."); Note("Вера прячется в лаборантской. Её снимки у вас. Улика.");
            }
            else if (ch.StartsWith("Отвести"))
            {
                s.vera++; s.fox++; s.evidence++; yield return Line(Vera, "К фурри? Серьёзно? ...А хвост выдают или со своим приходить?"); Note("Вера у Лиса. Стая оценила доверие. Снимки у вас. Улика.");
            }
            else
            {
                s.dean += 2; s.veraGone = true; yield return Line(Vera, "Вы звоните ему? Подождите. Нет. Пожалуйста, положите трубку."); Sfx.Play("dread");
                yield return Line("", "За Верой приходит декан. Он держит ей дверь. Он очень долго держит ей дверь."); Note("Вы сдали Веру декану.");
            }
            yield return Leave(ch.StartsWith("Отвести"));
        }

        IEnumerator Fox5()
        {
            if (!s.secret)
            {
                Sfx.Play("paper");
                yield return Line("", "Под дверью записка с отпечатком лапы: «Мы хотели вам помочь. Вы выбрали тряпку. Берегите лицо».");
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
            yield return Line(Fox, "Завтра декан придёт за вашим лицом. Волка он скопировать не сможет.");
            var o = new List<string> { "Взять костюм", "«Спасибо, но я останусь человеком»" };
            if (!s.veraGone) o.Insert(1, "«Отдайте его Вере, ей нужнее»");
            yield return Pick(o.ToArray());
            if (picked == 0) { s.suit = true; s.fox++; yield return Line(Fox, "Молния на спине. Первое время будет жарко. Потом уже не захочется снимать."); Note("В шкафу висит костюм степного волка. С галстуком."); }
            else if (o[picked].Contains("Вере")) { s.vera += 2; s.fox++; yield return Line(Fox, "Вот теперь я понимаю, почему все пошли к вам в аспирантуру. Ну, я пошёл."); Note("Костюм достался Вере. Она в безопасности."); }
            else yield return Line(Fox, "Смело. Глупо, но смело. Как моя диссертация.");
            yield return Leave(false);
        }

        IEnumerator Dean5()
        {
            if (s.veraGone)
            {
                yield return Enter("veradouble"); Sfx.Play("dread");
                yield return Line("Вера?", "Здрав-ствуй-те. Я была не-пра-ва. В медкорпусе очень хо-ро-шо.");
                yield return Line("Вера?", "Газета закрыта. Но-во-стей больше нет. Ни-ка-ких."); Nerves(-8);
                yield return Leave(false);
            }
            yield return Enter("dean");
            yield return Line(Dean, "Освобождается место заведующего кафедрой. Кабинет. Кофемашина. Ни одного студента.");
            yield return Line(Dean, "Одна формальность: слепок лица. Для пропуска. Это не больно, если не дёргаться.");
            var o = new List<string> { "Согласиться на слепок (+1000 ₽)", "«Лицо мне ещё пригодится»" };
            if (s.evidence >= 2) o.Add("«А где вы храните оригиналы?»");
            yield return Pick(o.ToArray());
            if (picked == 0) { s.dean += 2; Earn(1000); Sfx.Play("coin"); yield return Line(Dean, "Гипс застывает десять минут. Вот так. Какое податливое лицо. Завтра приду за ответом."); Note("У декана есть слепок вашего лица."); }
            else if (picked == 1) { s.dean--; yield return Line(Dean, "Подумайте до завтра. Лица портятся. Я знаю, у меня их было несколько."); Note("Вы не дали снять слепок лица."); }
            else
            {
                s.dean -= 2; s.evidence++; Nerves(-5); yield return Line("", "Декан замирает. Улыбка остаётся, а глаза уходят в сторону подвала.");
                yield return Line(Dean, "Какой внимательный преподаватель. Завтра мы это исправим."); Note("Декан выдал себя взглядом: оригиналы в подвале. Улика.");
            }
            yield return Leave(false);
        }

        IEnumerator Zina6()
        {
            yield return Enter("zina");
            yield return Line(Zina, "Последний день. Кофе бесплатно. Я ведь тоже вижу, кто тут моргает, а кто нет.");
            yield return Line(Zina, "Он придёт вечером, после последнего студента. Чем вам помочь?");
            yield return Pick("«Замочите тряпку в хлорке»", "«Сделайте копии всех документов декана»", "«Идите домой, Зина. Берегите себя» (нервы +12)");
            if (picked == 0) { s.bleach = true; yield return Line(Zina, "В хлорке, в скипидаре и в том, что осталось от борща. Такая отмоет кого угодно."); Note("Тряпка вымочена в хлорке. Лица она тоже стирает."); }
            else if (picked == 1) { s.evidence++; yield return Line(Zina, "Уже. Я двадцать лет копирую всё подряд. Папка под аквариумом."); Note("У Зины нашлась папка с копиями. Улика."); }
            else { Nerves(12); yield return Line(Zina, "Впервые за двадцать лет кто-то сказал мне идти домой. Кофе я всё-таки оставлю."); Note("Вы отпустили Зину домой."); }
            yield return Leave(false);
        }

        // ================================================================ финал субботы
        IEnumerator Finale()
        {
            Sfx.Play("power"); clock = DayEnd; RefreshClock();
            yield return Line("", "17:00. Коридор пуст. Кот шипит на дверь и уходит под батарею.");
            yield return Enter("deanwide"); Sfx.Play("dread");
            yield return Line(Dean, "Вот и всё. Вы последний человек на этой кафедре, у кого лицо своё.");
            yield return Line(Dean, "Мы хорошие студенты и хорошие начальники. Мы не устаём. Отдайте лицо, и вы тоже перестанете.");
            bool proof = s.key && s.evidence >= EvidenceNeeded && s.vera >= 1 && !s.veraGone, pack = s.suit && s.fox >= 4;
            var ids = new List<string>(); var o = new List<string>();
            if (proof) { ids.Add(pack ? "all" : "rescue"); o.Add(pack ? "Достать ключ и снимки. И свистнуть стае" : "Достать ключ от подвала и снимки Веры"); }
            if (s.suit) { ids.Add("wolf"); o.Add("Надеть костюм степного волка"); }
            if (s.dean >= 3) { ids.Add("face"); o.Add("Пожать декану руку и отдать лицо"); }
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
                yield return Line(Dean, "И вас с наступающим. Мы увидимся на летней сессии. Мы все."); yield return Leave(false);
            }
            else yield return Line(Dean, "Ключ? У вас не может быть... Семёныч. Старый моргающий дурак.");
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
            bool story = s.day == 3 || s.day == 4 && s.key; if (!story && (s.day == 1 || s.day == Content.Days)) yield break;
            next = false; OpenPicture("bg_home"); MenuButton();
            if (!story) yield return NightDream(); else if (s.day == 3) yield return NightKey(); else yield return NightBasement();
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
            yield return Line(Sem, "Дочка моя вам звонила, кричала небось. Вы не сердитесь. Внук и правда хороший. Был.");
            yield return Line(Sem, "По ночам в подвале главного корпуса свет. И перья скрипят. Много. Вот ключ. Мне туда нельзя, меня хватятся.");
            yield return Pick("Взять ключ", "Взять ключ и отдать его декану", "«Я просто преподаватель. Идите домой»");
            if (picked == 0) { s.key = true; yield return Line(Sem, "Спасибо. Если увидите там парня с моими ушами, скажите: дед ждёт."); Note("Ключ от подвала у вас. Семёныч просил найти внука."); }
            else if (picked == 1) { s.dean += 2; yield return Line("", "Утром декан берёт ключ двумя пальцами и благодарит. На вахте теперь сидит кто-то очень прямой."); Note("Вы отдали декану ключ от подвала."); }
            else yield return Line(Sem, "Все мы просто кто-то. Спокойной ночи.");
        }
        IEnumerator NightBasement()
        {
            OpenStory(screenPanel, 210, 700, 1500, 350); yield return Fade(0);
            yield return Line("", "Половина второго. Ключ лежит на тумбочке и как будто тикает.");
            yield return Pick("Спуститься в подвал", "Лечь спать (нервы +6)");
            if (picked == 1) { Nerves(6); Note("Ключ есть, но в подвал вы так и не спустились."); yield break; }
            yield return Fade(1); backdrop.sprite = Ui.Sprite("bg_basement"); Sfx.Play("dread"); storyPanel.anchoredPosition = new Vector2(210, -24); yield return Fade(0);   // парта с табличкой внизу должна быть видна
            yield return Line("", "Ряды парт. За ними студенты: небритые, сонные, живые. Они пишут рефераты и не поднимают голов.");
            yield return Line("", "В первом ряду одна парта пустая. На табличке ваша фамилия.");
            yield return Pick("Сфотографировать всё (нервы −8)", "Разбудить парня с ушами Семёныча (нервы −12)", "Тихо уйти");
            if (picked == 0) { s.evidence += 2; Nerves(-8); yield return Line("", "Вспышка. Все перья замирают. Потом скрипят снова. Вы бежите по лестнице через ступеньку."); Note("Снимки подвала у вас: настоящие студенты там. Две улики."); }
            else if (picked == 1)
            {
                s.evidence++; s.vera++; s.fox++; Nerves(-12); yield return Line("Лёша", "М-м... Вера? А. Преподаватель. Я реферат... не дописал... Дед на вахте?");
                yield return Line("", "Вы выводите его через котельную. До рассвета он спит на вашем диване, с храпом. Настоящий."); Note("Вы вывели из подвала Лёшу, внука Семёныча. Живая улика.");
            }
            else { s.evidence++; yield return Line("", "Вы закрываете дверь так тихо, как никогда не закрывали аудиторию."); Note("Настоящие студенты сидят в подвале. Вы это видели. Улика."); }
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
            for (int i = 0; i < options.Length; i++) { int n = i; Ui.Btn(storyOptions, (i + 1) + ". " + options[i], 0, i * h, ((RectTransform)storyOptions).sizeDelta.x, h - 6, Ui.Hex(0xc9bd98), () => picked = n, 24); }
            while (picked < 0)
            {
                if (!paused) for (int i = 0; i < options.Length; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) picked = i;
                yield return null;
            }
            ClearOptions();
        }
        /// <summary>Запись в блокнот: он напоминает решения утром каждого дня.</summary>
        void Note(string text) { s.notes.Add(Content.DayNames[Mathf.Clamp(s.day, 1, Content.Days) - 1] + ". " + text); }

        IEnumerator Enter(string who, bool slide = true)
        {
            BuildActor(who); student.texture = faceIdle; student.gameObject.SetActive(true); blinkAt = Time.time + 2;
            if (slide) { storyWho.text = ""; storyText.text = ""; Sfx.Play("steps"); yield return SlideStudent(-420, 0, .7f); }
        }
        IEnumerator Leave(bool right) { ClearOptions(); storyWho.text = ""; storyText.text = ""; Sfx.Play("steps", .7f); yield return SlideStudent(0, right ? 620 : -620, .6f); HideStudent(); }

        void BuildActor(string who)
        {
            HideStudent(); actor = who; actorStill = who.StartsWith("dean") || who == "veradouble";
            if (who == "foxmask" || who == "prof") { faceIdle = faceBlink = faceTalk = Resources.Load<Texture2D>("Art/furry_" + (who == "prof" ? "prof" : "fox")); return; }
            var l = ActorLook(who);
            faceIdle = Keep(Portrait.Bust(l, FaceMode.Idle, false)); faceBlink = Keep(Portrait.Bust(l, FaceMode.Blink, false)); faceTalk = Keep(Portrait.Bust(l, FaceMode.Talk, false));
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
                case "egor": return new Look { head = 2, eyes = 0, iris = 1, nose = 3, mouth = 2, brows = 0, hair = 11, hairColor = 5, skin = 0, body = 2, bodyColor = 5, glasses = 0, mark = 4 };
                case "assist": return new Look { head = 3, eyes = 3, iris = 2, nose = 1, mouth = 2, brows = 2, hair = 2, hairColor = 2, skin = 1, body = 1, bodyColor = 7, glasses = 1 };
                case "cop": return new Look { head = 2, eyes = 1, iris = 0, nose = 2, mouth = 1, brows = 1, hair = 5, hairColor = 1, skin = 1, bodyName = "body_police", beard = 0, extra = "acc_cap" };
                case "lesha": return new Look { head = 0, eyes = 2, iris = 0, nose = 1, mouth = 1, brows = 2, hair = 4, hairColor = 7, skin = 1, body = 2, bodyColor = 6, beard = 1 };
                default: return new Look { head = 0, eyes = 2, iris = 0, nose = 0, mouth = 4, brows = 0, hair = 9, hairColor = 7, skin = 1, bodyName = "body_coat", glasses = 0 };
            }
        }

        // ================================================================ концовки
        class Ending { public string title, hint, text; public Color color; public string[] cast = new string[0]; }
        static readonly Dictionary<string, Ending> StoryEndings = new Dictionary<string, Ending> {
            { "wolf", new Ending { title = "СТЕПНОЙ ВОЛК", hint = "Принять подарок стаи и надеть его в последний вечер.", color = Ui.Lamp, cast = new[] { "prof" },
                text = "Декан долго искал под мехом лицо и ушёл ни с чем. В понедельник вы пришли на лекцию в костюме и сняли только одну перчатку, чтобы писать мелом. Первый ряд аплодировал, последний выл.\n\nВ феврале вы заглянули на зачёт к молодому коллеге. Коллега побледнел и потянулся за мокрой тряпкой. «Р-р-мяу, — сказали вы. — Поставьте зачётик за хвостик»." } },
            { "rescue", new Ending { title = "СВЕТ В ПОДВАЛЕ", hint = "Поверить Вере, взять ключ и собрать три улики.", color = Ui.Green, cast = new[] { "vera", "lesha", "sem" },
                text = "Ключ повернулся с первого раза. Сорок три студента вышли на снег и щурились на фонари. Вера снимала, пока не кончилась плёнка. Двойники стояли у окон и не знали, какое выражение положено принять.\n\nЛёша проспал двое суток и завалил зачёт. Семёныч плакал от счастья: внук настоящий." } },
            { "all", new Ending { title = "ОБЩИЙ СБОР", hint = "Прийти к финалу и с уликами, и со стаей.", color = Ui.Lamp, cast = new[] { "fox", "prof", "vera" },
                text = "На ваш свист из коридора вышла вся стая. Двойники смотрели на сорок звериных морд и не могли скопировать ни одной. Пока декан перебирал лица, вы открыли подвал.\n\nТеперь на кафедре два правила: моргать не реже раза в минуту, и по пятницам все приходят с хвостами. Исполняет обязанности декана степной волк в галстуке. Посещаемость сорок процентов. Самая честная в стране." } },
            { "face", new Ending { title = "НОВОЕ ЛИЦО КАФЕДРЫ", hint = "Во всём помогать декану и согласиться.", color = Ui.Red, cast = new[] { "deanwide", "veradouble" },
                text = "Это правда не больно. Утром в ваш кабинет вошёл заведующий с вашим лицом, вашей походкой и без единой вашей мысли. Студенты говорят, что вы стали добрее.\n\nА в подвале больше нет пустых парт. Вам выдали ручку, лампу и тему: «Роль личности в истории»." } },
            { "clean", new Ending { title = "ГРЯЗНАЯ ПОБЕДА", hint = "Победить декана тем, что было под рукой.", color = Ui.Green, cast = new[] { "blank" },
                text = "Под лицом декана оказался гладкий манекен с инвентарным номером медкорпуса. Без начальства двойники растерялись, построились парами и ушли на склад.\n\nИсторики спорят, почему на гербе университета теперь мокрая тряпка. Вы не спорите. Вы её не стираете." } },
            { "faceless", new Ending { title = "БЕЗ ЛИЦА", hint = "Проиграть декану последний бой.", color = Ui.Red, cast = new[] { "blank", "deanwide" },
                text = "Вы не успели. Утром вахтёр не нашёл вашу фотографию на доске почёта: рамка есть, имя есть, а посмотреть не на что. На парах вас отмечают по голосу.\n\nТряпку нашли у двери. Она высохла и впервые выглядела чистой." } },
        };
        static readonly string[][] OtherEndings = {
            new[] { "ЗАСЛУЖЕННЫЙ ПРЕПОДАВАТЕЛЬ", "Уйти домой после безупречной и честной недели." }, new[] { "НЕДЕЛЯ ПОЗАДИ", "Просто доработать и ничего не заметить." },
            new[] { "ПОЧЁТНЫЙ ЧЛЕН СТАИ", "Трижды не увернуться от объятий." }, new[] { "КАФЕДРА ДВОЙНИКОВ", "Поставить зачёт тем, кто не моргает." }, new[] { "ПРОВЕРКА", "Брать конверты чаще, чем следует." },
            new[] { "НОВАЯ КАРЬЕРА", "Остаться без денег." }, new[] { "УВОЛЕНЫ", "Собрать шесть выговоров." }, new[] { "АКАДЕМИЧЕСКИЙ ОТПУСК", "Потерять последние нервы." } };
        static IEnumerable<string[]> AllEndings { get { return StoryEndings.Values.Select(e => new[] { e.title, e.hint }).Concat(OtherEndings); } }
        static string GalleryKey { get { return SaveKey + ".endings"; } }
        static bool Seen(string title) { return PlayerPrefs.GetString(GalleryKey, "").Contains("|" + title + "|"); }
        static void Unlock(string title) { if (!Seen(title)) PlayerPrefs.SetString(GalleryKey, PlayerPrefs.GetString(GalleryKey, "") + "|" + title + "|"); }

        void ShowGallery(Transform parent)
        {
            var bg = Ui.Page(parent, new Color(.03f, .04f, .04f, 1));
            Ui.Txt(bg, "КОНЦОВКИ", 100, 50, 900, 80, 56, Ui.Lamp, TextAnchor.MiddleLeft, null, FontStyle.Bold); int i = 0;
            foreach (var e in AllEndings)
            {
                bool seen = Seen(e[0]); float x = 100 + i % 2 * 870, y = 150 + i / 2 * 108; i++;
                var b = Ui.Img(bg, "ui_panel", x, y, 850, 96, seen ? Ui.Hex(0xcfc4a0) : Ui.Hex(0x4a504c)).transform;
                Ui.Txt(b, seen ? e[0] : "? ? ?", 24, 10, 800, 38, 27, seen ? Ui.Ink : Ui.Paper, TextAnchor.MiddleLeft, null, FontStyle.Bold); Ui.Fit(Ui.Txt(b, e[1], 24, 48, 800, 36, 21, seen ? Ui.Ink : Ui.Hex(0xc4c8bc)), 15);
            }
            Ui.Btn(bg, "Назад", 100, 940, 420, 82, Ui.Lamp, () => Destroy(bg.gameObject), 30);
        }
    }
}
