using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    // То, что тянется через несколько дней: Егор и его папка, ассистент, конверты и капитан полиции.
    public partial class Game
    {
        const string Egor = "Егор Креветкин, староста потока", Assist = "Ассистент Аркадий", Cop = "Капитан Откатов";

        /// <summary>День недели, а в бесконечной субботе номер круга.</summary>
        int Cycle { get { return s.endless ? s.wave : s.day; } }
        bool EgorDay { get { return s.egorState == 1 && s.egorDay == Cycle; } }
        bool FolderDay { get { return s.egorState == 1 && Cycle >= s.egorFound; } }
        bool AssistDay { get { return s.assistDay == Cycle; } }

        /// <summary>Решает, когда случатся Егор и ассистент. Вызывается каждое утро, старые сохранения получают свой план на оставшиеся дни.</summary>
        void PlanWeek()
        {
            int last = s.endless ? int.MaxValue : Content.Days, from = Mathf.Max(2, Cycle);
            if (s.egorDay == 0 || s.endless && s.egorState == 2)
            {
                s.egorState = 0; s.egorDebt = 0;
                s.egorDay = s.endless ? Cycle + Random.Range(1, 4) : from < last ? Random.Range(from, last) : -1;   // после потери нужен хотя бы один день
                s.egorFound = s.egorDay < 0 ? -1 : s.endless ? s.egorDay + Random.Range(1, 3) : Random.Range(s.egorDay + 1, last + 1);
            }
            if (s.assistDay == 0 || s.endless && s.assistDay < Cycle)
            {
                var days = Enumerable.Range(s.endless ? Cycle + 1 : from, s.endless ? 4 : last - from + 1).Where(d => d != s.egorDay).ToArray();
                s.assistDay = days.Length > 0 ? days[Random.Range(0, days.Length)] : -1;
            }
            // карантин бывает раз в неделю, студентка с комплиментами один раз; по возможности не в один день с другими событиями
            bool second = !s.endless && s.day > Content.WeekDays; if (second && s.maskDay > 0 && s.maskDay <= Content.WeekDays) { s.masksWere = true; s.maskDay = 0; }
            s.maskDay = PlanDay(s.maskDay, from, s.endless || second ? last : Content.WeekDays, s.egorDay, s.assistDay); s.flirtDay = PlanDay(s.flirtDay, from, last, s.maskDay, s.egorDay);
            if (s.egorState == 0 && s.egorDay == Cycle) s.egorState = 1; PlanGuests();
        }

        int PlanDay(int day, int from, int last, params int[] busy)
        {
            if (day != 0 && !(s.endless && day < Cycle)) return day;
            var all = Enumerable.Range(s.endless ? Cycle + 1 : from, s.endless ? 4 : last - from + 1).ToArray(); var free = all.Where(d => !busy.Contains(d)).ToArray(); if (free.Length == 0) free = all;
            return free.Length > 0 ? free[Random.Range(0, free.Length)] : -1;
        }

        /// <summary>Объявления дня: в вестнике и на странице правил.</summary>
        List<string> Bulletins()
        {
            var l = new List<string>();
            if (MaskDay) l.Add("<b>Карантин на один день.</b> Все приходят в масках, половины лица не видно. Маску можно попросить снять: кнопка на пульте, три минуты. Глаза и руки видны в лупу и так.");
            if (s.flirtDay == Cycle) l.Add("<b>Из курилки:</b> одна четверокурсница три вечера учила не билеты, а комплименты преподавателю. Говорят, выучила хорошо.");
            if (EgorDay) l.Add("<b>Староста Егор Креветкин потерял документы на стипендию всего потока.</b> Пока их нет, кафедра платит за каждого студента вдвое меньше: " + Pay / 2 + " ₽. Папка розовая. Нашедшему вернут всё удержанное.");
            else if (FolderDay) l.Add("<b>Розовую папку Креветкина видели в вашей аудитории.</b> Поглядывайте на стол: внутри стипендия и ваши " + s.egorDebt + " ₽.");
            if (AssistDay) l.Add("<b>На день к вам приставлен ассистент Аркадий.</b> Он обводит бумаги: фиолетовым — «нарушение», бирюзовым — «порядок». Обычно прав, но примерно один раз из пяти ошибается. Последнее слово за вами.");
            if (s.envelopes > 0) l.Add("<b>Полиция интересуется конвертами на кафедрах.</b> На вас их " + s.envelopes + ", всего " + s.dirty + " ₽. Ждите гостя.");
            if (!s.endless && (s.day == 10 || s.day == 11) && s.tail == 1) l.Add("<b>Профессор Незабудкин третий час требует в читальном зале методичку Незабудкина.</b> Методичка на руках. У Незабудкина.");
            if (s.flyerDay == Cycle && l.Count < 2) l.Add("<b>Вахта предупреждает:</b> по этажам ходит дедушка с буклетами. В аудитории завезли корзины побольше.");
            if (SmellDay && l.Count < 2) l.Add("<b>Из спортзала:</b> спортивную сумку, забытую в октябре, наконец забрал хозяин. Коридор проветривают.");
            return l;
        }

        // ---------------------------------------------------------------- оплата
        /// <summary>Плата за студента; в день потери папки половина, вторая половина ждёт вас в папке.</summary>
        int EarnPay(int k)
        {
            int sum = Pay * k; if (EgorDay) { s.egorDebt += sum - sum / 2; sum /= 2; }
            Earn(sum); return sum;
        }
        string HalfNote { get { return EgorDay ? " (половина: спасибо Егору)" : ""; } }

        // ---------------------------------------------------------------- между студентами
        int policeIn, egorHelpIn; bool egorComes; Image folder; int assistRight, assistTotal;
        void StartWeekEvents()
        {
            StartGuests(); egorHelpIn = s.egorHelp > 0 ? 2 : -1;   // долг за креветки мог остаться со вчера
            egorComes = false; folder = null; assistRight = assistTotal = 0;
            policeIn = s.envelopes > 0 ? Random.Range(2, 4) : -1;   // за вчерашние конверты придут обязательно
        }
        IEnumerator MorningVisits()
        {
            if (EgorDay) yield return StoryScene("egor1");
            if (AssistDay && !over) yield return StoryScene("assist1");
        }
        IEnumerator Between(bool afterStudent)
        {
            if (over) yield break;
            if (afterStudent && dayServed == 2) PairSlip();
            if (afterStudent && dayServed == 3) ProfSlip();
            if (afterStudent && policeIn > 0) policeIn--;
            if (afterStudent && egorHelpIn > 0) egorHelpIn--;
            if (egorHelpIn == 0 && s.egorHelp > 0) { egorHelpIn = -1; yield return StoryScene("egor3"); }
            if (egorComes) { egorComes = false; yield return StoryScene("egor2"); }
            if (policeIn == 0 && s.envelopes > 0 && !over) { policeIn = -1; yield return StoryScene("police"); }
            if (afterStudent && FolderDay && !folder && dayServed >= 2) LayFolder();
        }
        void LayFolder()
        {
            folder = Ui.Img(docs, "folder", 0, 0, 301, 224, null, true); folder.rectTransform.anchoredPosition = FolderPlace; folder.rectTransform.localRotation = Quaternion.Euler(0, 0, 7);
            var sh = folder.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .45f); sh.effectDistance = new Vector2(6, -6);
            folder.gameObject.AddComponent<Button>().onClick.AddListener(TakeFolder); Sfx.Play("paper");
        }
        Vector2 FolderPlace { get { return new Vector2(WorkW - 112, -872 - Layout.Tall); } }
        void TakeFolder()
        {
            if (!folder) return;
            Destroy(folder.gameObject); folder = null; egorComes = true; Sfx.Play("good"); React("shock");
            ShowSlip("Розовая папка «ВАЖНО. СТИПЕНДИЯ». Всё это время она лежала под вашей методичкой! Егор сейчас прибежит.", Ui.Lamp);
        }
        void AnimateFolder()
        {
            if (!folder) return;
            float t = Time.time % 5; folder.rectTransform.localRotation = Quaternion.Euler(0, 0, 7 + (t < .5f ? Mathf.Sin(t * 40) * 3 : 0));   // шуршит, чтобы её заметили
        }

        // ---------------------------------------------------------------- Егор
        IEnumerator EgorLost()
        {
            yield return Enter("egor");
            yield return Line(Egor, "Здравствуйте! Только вы не сердитесь. Помните папку со стипендиями? Розовую? На весь поток?");
            yield return Line(Egor, "Вот я её вчера ещё помнил, где положил. А сегодня уже только помню, что положил.");
            yield return Pick("«Креветкин. Как можно потерять двести стипендий?»", "«Ищите. Под каждым стулом»", "Молча снять очки и долго их протирать (нервы +3)");
            if (picked == 0) yield return Line(Egor, "По одной я бы не смог. А все сразу — очень легко!");
            else if (picked == 1) yield return Line(Egor, "Я искал под своим! Там было хорошо, я час просидел.");
            else { Nerves(3); yield return Line(Egor, "Я понял. Я уже ухожу. Я уже почти в коридоре."); }
            yield return Line(Egor, "А, и бухгалтерия просила передать: пока папки нет, за студента платят половину. Это временно! Наверное!");
            Note("Егор Креветкин потерял папку со стипендиями. День за полцены."); yield return Leave(false);
            ShowSlip("Сегодня за студента платят " + Pay / 2 + " ₽ вместо " + Pay + ".", Ui.Red);
        }
        IEnumerator EgorFoundScene()
        {
            yield return Enter("egor");
            yield return Line(Egor, "Папка! Моя папочка! Так вот же она! Я её у вас и оставил, чтобы не потерять!");
            yield return Line(Egor, "Я понимаю, что виноват. Двести человек который день едят одну гречку. Говорите, что делать, я на всё согласен.");
            yield return Pick("Отчитать по всей форме (нервы +12)", "Пусть перепишет ведомость от руки (премия больше, −10 минут)", "Простить за коробку креветок (нервы +4)");
            int back = s.egorDebt + 300; s.egorState = 2; s.egorDebt = 0;
            if (picked == 0)
            {
                Nerves(12); yield return Line(Egor, "Да. Согласен. Да. Это было безответственно. Можно я запишу? Вы очень складно говорите.");
                Note("Папка нашлась. Вы отчитали Егора, он всё законспектировал.");
            }
            else if (picked == 1)
            {
                Spend(10); s.principle++; back += 400; Sfx.Play("paper"); yield return Line(Egor, "От руки? Всю? Хорошо. Я выведу каждую букву. Так её хотя бы не жалко будет беречь.");
                yield return Line(Egor, "Готово! Бухгалтерия плакала от красоты. Сказали, вам за это полагается сверху.");
                Note("Папка нашлась. Егор переписал ведомость от руки, без единой ошибки.");
            }
            else
            {
                Nerves(4); s.egorHelp = 1; egorHelpIn = !s.endless && s.day >= Content.Days ? 1 : 2;
                yield return Line(Egor, "Креветок? Это мы можем, это у нас семейное. Вот. Тигровые. И я ваш должник, я такое помню. Честно, помню!");
                Note("Папка нашлась. Вы простили Егора за коробку креветок. Он обещал помочь.");
            }
            if (!s.endless)
            {
                yield return Line(Egor, "Там ещё списки потока за четыре года. Я как староста их сверил: одинаковые. Даже опечатки. Можно я про это курсовую напишу?");
                Note("Егор Креветкин сверил списки потока: четыре года совпадают до опечатки. 28 декабря он защищает об этом курсовую.");
            }
            Earn(back); Sfx.Play("coin");
            yield return Line(Egor, "Бухгалтерия вернула вам всё, что удержала. И премию за находку. Я теперь папку на верёвочке ношу."); yield return Leave(true);
            ShowSlip("Стипендии спасены. Вам вернули удержанное и премию: +" + back + " ₽.", Ui.Green);
        }
        /// <summary>Прощённый Егор возвращает долг: теряет ваш выговор, а если выговоров нет, приносит деньги.</summary>
        IEnumerator EgorHelps()
        {
            s.egorHelp = 0;
            yield return Enter("egor");
            yield return Line(Egor, "Это снова я. Без папки, не пугайтесь. То есть с папкой, но она на месте. Я долг отдать.");
            if (s.strikes > 0)
            {
                s.strikes--; Sfx.Play("good"); yield return Line(Egor, "Я относил в деканат бумаги, и там был ваш выговор. Так вот, я его потерял. У меня это очень хорошо получается.");
                Note("Егор вернул долг: потерял в деканате ваш выговор."); yield return Leave(true); ShowSlip("Одним выговором меньше: " + s.strikes + " из " + StrikeLimit + ".", Ui.Green);
            }
            else
            {
                Earn(600); Sfx.Play("coin"); yield return Line(Egor, "Хотел потерять ваш выговор, а у вас их нет! Тогда вот: поток скинулся вам на чай. Я всё донёс, пересчитайте.");
                Note("Егор вернул долг: поток скинулся вам на чай."); yield return Leave(true); ShowSlip("Поток скинулся вам на чай: +600 ₽.", Ui.Green);
            }
        }
        string keepActor;
        /// <summary>Готовит посетителя к бою: якорь в центр, моргание выключено.</summary>
        void RagWithActor() { keepActor = actor; actor = null; Ui.Centered(student); }
        void RestoreActor(Texture face)
        {
            student.rectTransform.pivot = new Vector2(0, 1); student.rectTransform.localScale = Vector3.one; student.rectTransform.localRotation = Quaternion.identity; student.color = Color.white;
            student.rectTransform.anchoredPosition = new Vector2(StudentX, -StudentY); student.texture = face; actor = keepActor;
        }

        // ---------------------------------------------------------------- ассистент
        GameObject assistNote; readonly List<GameObject> assistRings = new List<GameObject>();
        IEnumerator AssistHello()
        {
            yield return Enter("assist");
            yield return Line(Assist, "Аркадий, педпрактика, первый день! Мне сказали: садись и помогай. Я буду обводить всё подозрительное.");
            yield return Line(Assist, "Фиолетовым — где нарушение. Бирюзовым — где порядок. В четырёх случаях из пяти я прав, я считал. Пятый слушайте вполуха.");
            yield return Pick("«Хорошо. Но решаю я»", "«Обводите карандашом. Тупым»", "«Вы сами-то студенческий покажете?»");
            yield return Line(Assist, picked == 0 ? "Конечно! А если я прав, вы кивните. Если не прав, тоже кивните, мне приятно." : picked == 1 ? "У меня только два фломастера. Зато какие!" : "Я его обвёл и теперь фото не видно.");
            yield return Leave(true); Note("Весь день помогал ассистент Аркадий. Как мог.");
        }
        IEnumerator AssistBye()
        {
            yield return Enter("assist");
            yield return Line(Assist, "День кончился! Я посчитал: из " + assistTotal + " замечаний верных " + assistRight + ". Это же почти наука!");
            yield return Pick("Поставить зачёт за практику (нервы +6)", "Незачёт. Пусть придёт ещё раз, но не сюда (нервы +3)");
            if (picked == 0) { Nerves(6); yield return Line(Assist, "Спасибо! Я стану преподавателем! Можно я обведу этот день в календаре?"); }
            else { Nerves(3); s.principle++; yield return Line(Assist, "Справедливо. Обвести вам «незачёт»? Фиолетовым?"); }
            yield return Leave(false);
        }
        /// <summary>Одно или два замечания: о чём, что нарушение есть или что всё в порядке. Верно примерно каждое второе.</summary>
        void AssistMarks(Student st)
        {
            if (!AssistDay) return;
            var pool = Generator.FlawsForDay(s.day).ToList(); int n = Random.value < .6f ? 2 : 1; var text = new List<string>();
            for (int i = 0; i < n; i++)
            {
                var real = pool.Where(f => st.flaws.Contains(f)).ToList(); var from = real.Count > 0 && Random.value < .75f ? real : pool;
                var f0 = from[Random.Range(0, from.Count)]; pool.Remove(f0);
                bool has = st.flaws.Contains(f0), right = Random.value < .8f, claim = right ? has : !has; assistTotal++; if (right) assistRight++;
                text.Add("<color=" + (claim ? "#6a2fa0>" : "#1f6f7c>") + (claim ? "✗ " : "✓ ") + Content.AssistRemarks[f0][claim ? 0 : 1] + "</color>"); Ring(f0, claim);
            }
            var p = Ui.Img(front, "ui_panel", 790, 354, 292, 116, Ui.Hex(0xf2e27a)); assistNote = p.gameObject;
            Ui.Raw(p.transform, "Assistant", AssistFace(), 8, 20, 72, 84);
            Ui.Txt(p.transform, "Аркадий думает:", 88, 8, 196, 24, 16, Ui.Hex(0x6a5a30), TextAnchor.MiddleLeft);
            Ui.Fit(Ui.Txt(p.transform, string.Join("\n", text.ToArray()), 88, 32, 196, 78, 19, Ui.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold), 12);
        }
        Texture2D assistFace;
        Texture2D AssistFace() { return assistFace ? assistFace : assistFace = Portrait.Bust(ActorLook("assist"), FaceMode.Idle, false); }
        void Ring(Flaw f, bool claim)
        {
            RectTransform on = work; Rect r;
            switch (f)
            {
                case Flaw.Impostor: on = card; r = new Rect(4, 54, 190, 222); break;
                case Flaw.Group: on = card; r = new Rect(196, 172, 150, 46); break;
                case Flaw.Expired: on = card; r = new Rect(196, 234, 176, 46); break;
                case Flaw.ForeignWork: r = new Rect(WorkW - 262, 76, 250, 38); break;
                case Flaw.Variant: r = new Rect(WorkW / 2 - 142, 10, 284, 42); break;
                case Flaw.AiWork: r = new Rect(14, Random.Range(150, 420), WorkW - 28, 110); break;
                default: return;   // про знания и осмотр обводить нечего
            }
            var c = claim ? Ui.Hex(0x7a3fb0) : Ui.Hex(0x23818f); c.a = f == Flaw.AiWork ? .55f : .85f; assistRings.Add(Ui.Img(on, "mark_ring", r.x, r.y, r.width, r.height, c).gameObject);
        }
        void ClearAssist() { if (assistNote) Destroy(assistNote); assistNote = null; foreach (var r in assistRings) if (r) Destroy(r); assistRings.Clear(); }

        // ---------------------------------------------------------------- конверты и полиция
        void TakeEnvelope(int sum)
        {
            s.corruption++; s.envelopes++; s.dirty += sum;
            if (policeIn < 0 && Random.value < .5f) policeIn = Random.Range(2, 4);   // могут прийти сегодня, иначе завтра
        }
        int Kickback { get { return Round50(s.dirty * (.5f + .15f * Mathf.Min(3, s.kickbacks))); } }   // аппетит растёт
        int OfficialFine { get { return Round50(s.dirty + 300); } }
        int DenyChance { get { return Mathf.Max(20, 65 - 15 * (s.envelopes - 1) - 5 * s.kickbacks); } }
        static int Round50(float x) { return Mathf.RoundToInt(x / 50) * 50; }

        IEnumerator PoliceVisit()
        {
            Sfx.Play("dread"); yield return Enter("cop"); int n = s.envelopes, kick = Kickback, fine = OfficialFine;
            yield return Line(Cop, "Капитан Откатов, отдел по борьбе с этим самым. Поступил сигнал: конвертов " + n + ", в сумме " + s.dirty + " рублей. Что будем делать?");
            if (s.kickbacks > 0) yield return Line(Cop, "Мы с вами уже знакомы. Инфляция, сами понимаете. Детям на зимнюю резину.");
            var ids = new List<string>(); var o = new List<string>();
            if (s.money >= kick) { ids.Add("kick"); o.Add("Дать откат " + kick + " ₽ (дело закроют, но комиссия конверты помнит)"); }
            else if (s.money > 0) { ids.Add("all"); o.Add("Отдать всё, что есть: " + s.money + " ₽ (дело закроют, комиссия конверты помнит)"); }
            if (s.money >= fine) { ids.Add("fine"); o.Add("Заплатить штраф " + fine + " ₽ по протоколу (конверты спишут совсем)"); }
            ids.Add("deny"); o.Add("Всё отрицать (поверит с шансом " + DenyChance + "%, иначе штраф " + Round50(fine * 1.3f) + " ₽ и выговор)");
            yield return Pick(o.ToArray()); string e = ids[picked];
            if (e == "kick" || e == "all")
            {
                int sum = e == "all" ? s.money : kick; s.money -= sum; s.kickbacks++; ClearCase(); Sfx.Play("coin");
                yield return Line(Cop, "Какой конверт? Я видел только зачётку. Хорошая у вас кафедра, тихая. Я ещё зайду.");
                Note("Вы дали капитану откат " + sum + " ₽."); yield return Leave(true); ShowSlip("Откат " + sum + " ₽. Дело закрыто. В следующий раз капитан попросит больше.", Ui.Lamp);
            }
            else if (e == "fine")
            {
                s.money -= fine; dayFines += fine; s.corruption = Mathf.Max(0, s.corruption - n); ClearCase(); Sfx.Play("stamp");
                yield return Line(Cop, "По протоколу? С квитанцией? Первый раз такое вижу. Распишитесь. Мне никто не поверит.");
                Note("Вы заплатили официальный штраф " + fine + " ₽. Перед комиссией вы чисты."); yield return Leave(true); ShowSlip("Штраф " + fine + " ₽ оплачен. Эти конверты больше нигде не числятся.", Ui.Green);
            }
            else if (Random.Range(0, 100) < DenyChance)
            {
                ClearCase(); Nerves(-4); yield return Line(Cop, "Хм. Глаза честные, пиджак дешёвый. Верю. Но если что, я в коридоре.");
                Note("Капитан вам поверил."); yield return Leave(true); ShowSlip("Пронесло. Дело закрыто.", Ui.Green);
            }
            else
            {
                int due = Round50(fine * 1.3f), paid = Mathf.Min(due, Mathf.Max(0, s.money)); s.money -= paid; dayFines += paid; s.strikes++; s.corruption = Mathf.Max(0, s.corruption - n); ClearCase(); Nerves(-10); Sfx.Play("bad");
                yield return Line(Cop, "А это что торчит из ящика? С открыткой? Оформляем. Выговор вам уже несут.");
                Note("Капитан нашёл конверты. Штраф " + paid + " ₽ и выговор."); yield return Leave(true);
                ShowSlip("Штраф " + paid + " ₽" + (paid < due ? " (больше у вас не было)" : "") + " и выговор.", Ui.Red); if (s.strikes >= StrikeLimit) over = true;
            }
        }
        void ClearCase() { s.envelopes = 0; s.dirty = 0; policeIn = -1; RefreshStatus(); }
    }
}
