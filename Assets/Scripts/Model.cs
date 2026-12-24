using System;
using System.Collections.Generic;

namespace Zachetku
{
    public enum Verdict { None, Pass, Fail, Security }

    /// <summary>Нарушения, которые преподаватель должен заметить.</summary>
    public enum Flaw { Impostor, Group, Ignorant, AiWork, Expired, ForeignWork, Variant, Cheat, Double, Fake, NoWork }

    public enum EyesState { Ok, Red, Odd }
    public enum TeethState { Ok, Braces, Odd }
    public enum HandsState { Ok, Ink, Cheat, Odd }

    /// <summary>Внешность: номера слоёв и цветов. Из неё собирается и портрет, и фото в билете.</summary>
    [Serializable]
    public class Look
    {
        public int head, eyes, iris, nose, mouth, brows, hair, hairColor, skin, body, bodyColor;
        public int glasses = -1, beard = -1, mark = -1;
        // только у сюжетных персонажей
        [NonSerialized] public string extra, bodyName, mouthName; [NonSerialized] public bool blank;
        public Look Clone() { return (Look)MemberwiseClone(); }

        /// <summary>Сколько неизменных черт лица отличается.</summary>
        public int PermanentDifferences(Look o)
        {
            int n = 0;
            if (head != o.head) n++;
            if (eyes != o.eyes) n++;
            if (nose != o.nose) n++;
            if (mark != o.mark) n++;
            if (iris != o.iris) n++;
            if (brows != o.brows) n++;
            if (mouth != o.mouth) n++;
            if (skin != o.skin) n++;
            return n;
        }
    }

    public class Question
    {
        public string text, right;
        public string[] wrong;
        public string[] near;           // неверные, но похожие на правду: сосед по веку, перепутанные цифры
        public Question(string text, string right, params string[] wrong) { this.text = text; this.right = right; this.wrong = wrong; }
    }

    public class Subject
    {
        public string name;
        public string[] topics;
        public Question[] questions;
    }

    /// <summary>Один из трёх ответов студента. Знает ли он его, решено заранее, а вопрос выбирает преподаватель.</summary>
    public class Asked
    {
        public Question question;       // пусто, пока не спросили
        public string answer;
        public bool correct;
        public int slip;                // какой из неверных ответов он выдаст, если не знает
        public string said;             // готовая фраза вместо ответа: комплимент
        public bool done { get { return question != null; } }
        public void Put(Question q) { question = q; answer = said ?? (correct ? q.right : Wrong(q)); }
        /// <summary>Неверный ответ: чаще похожий на правду, реже нелепый.</summary>
        string Wrong(Question q) { var from = q.near != null && slip % 100 < 65 ? q.near : q.wrong; return from[slip / 100 % from.Length]; }
    }

    /// <summary>Справка о переводе в другую группу.</summary>
    public class Certificate
    {
        public string from, to;
        public bool sealed_;
    }

    public class Student
    {
        public bool female;
        public string last, first, patronymic;
        public Look look, photo;
        public string cardNumber, cardGroup, listGroup, cardExpiry;
        public int listVariant, workVariant;
        public string workTopic, workAuthor, workText;
        public int aiPercent;
        public Asked[] asked;
        public List<Question> book;     // вопросы в методичке: спросить можно любые три
        /// <summary>Задаёт вопрос. null, если три ответа уже получены или об этом уже спрашивали.</summary>
        public Asked Ask(Question q)
        {
            if (!CanAsk(q)) return null;
            foreach (var a in asked) if (!a.done) { a.Put(q); return a; }
            return null;
        }
        public bool CanAsk(Question q) { return AsksLeft > 0 && !Array.Exists(asked, a => a.question == q); }
        public int AsksLeft { get { int n = 0; foreach (var a in asked) if (!a.done) n++; return n; } }
        public EyesState eyes; public TeethState teeth; public HandsState hands;
        public bool earpiece, bribe, bought, vip;
        public int mask = -1; public bool maskDown;   // карантин: какая маска и спущена ли она
        public string[] archive; public string breakNote; public Verdict script;   // листок из архива: прошлые годы и что записано на этот
        public bool smelly;             // принёс сумку с физкультуры: пока стоит у стола, буквы плывут
        public bool flirt;              // не учила, зато подготовила комплименты
        public Certificate certificate;
        // Особый студент: свои реплики (привет, фото, группа, работа, сдал, не сдал), бумаги и причина отказа
        public bool gosha, library;
        // студент по обмену: без отчества, говорит и пишет с ошибками, это не нарушение
        public string country; public int accent, slips; public bool Foreign { get { return country != null; } }
        public string[] lines;
        public string photoSprite, cardTitle, workTitle, flawText;
        public readonly HashSet<Flaw> flaws = new HashSet<Flaw>();

        public string ShortName { get { return patronymic == "" && !Foreign ? last + " " + first : last + " " + first[0] + "." + (Foreign ? "" : patronymic[0] + "."); } }
        public string FullName { get { return last + " " + first + (Foreign || patronymic == "" ? "" : " " + patronymic); } }
        /// <summary>Учёба: не знает, не писал сам или написал не то. За это незачёт, за всё остальное охрана.</summary>
        public static bool IsStudy(Flaw f) { return f == Flaw.Ignorant || f == Flaw.AiWork || f == Flaw.Variant || f == Flaw.NoWork; }
        public bool NeedsSecurity { get { foreach (var f in flaws) if (!IsStudy(f)) return true; return false; } }
        public Verdict Expected { get { return NeedsSecurity ? Verdict.Security : flaws.Count > 0 ? Verdict.Fail : Verdict.Pass; } }
    }

    public enum ItemKind { Student, Story, Furry, Coffee, Fire, Inspector }
    public enum MidEvent { None, Cat, Blackout, PhoneBank, PhoneMom, PhoneDean, Roach, Plane, Quirk, PhoneOdd }

    public class QueueItem
    {
        public ItemKind kind;
        public Student student;
        public MidEvent mid;
        public string story;
    }

    /// <summary>То, что переживает ночь и попадает в сохранение.</summary>
    [Serializable]
    public class SaveState
    {
        public int day = 1, money = 1000, nerves = 80, strikes;
        public int corruption, doublesPassed, principle, furryBeaten, furryLost;
        public int checkedTotal, correctTotal;
        public float tired;             // недосып, копится за плохие ночи
        public int mode = 1;            // 0 спокойно, 1 как положено, 2 строго
        public bool endless; public int wave = 1;
        public bool goshaPassed, goshaDone;
        // сюжет
        public int fox, vera, dean, evidence;
        public bool secret, suit, ears, bleach;
        public int plot;                // под какой сюжет сделано сохранение, см. Game.PlotVersion
        public List<string> proofs = new List<string>(), woken = new List<string>();   // улики; фамилии тех, кого оценили вопреки листку
        public bool ready; public int passed;   // повторили возражения накануне; сколько курсовых отстояли
        // Егор: день потери (0 — ещё не решено), 0 не терял / 1 потерял / 2 папка найдена, с какого дня папка на столе, сколько вам недоплатили
        public int egorDay, egorState, egorFound, egorDebt, assistDay;
        public int egorHelp;            // 1 — Егор прощён и должен вам услугу
        // конверты, о которых ещё не спросила полиция: сколько их и на какую сумму; сколько раз давали откат
        public int envelopes, dirty, kickbacks;
        public int maskDay, flirtDay;   // карантин и студентка с комплиментами: 0 — день ещё не выбран
        public int jokeDay, flyerDay, smellDay, jokes; public bool jokeMet, flyerMet;   // когда придут Белых, Любомир Теодорович и Су Ло Янов (−1 никогда); какой анекдот следующий
        public int noticed, missed;     // странности в аудитории: замечено и пропущено
        // линии, 0 — ещё не было. Пальто с тетрадью: 1 у вас, 2 в гардеробе, 3 в бюро находок
        public int coat;
        public int tail;                // Незабудкин: 1 придёт сдавать хвост, 2 расписались не глядя, 4 сдал, 5 не сдал
        public int pair;                // Митя и Тася: 1 обещали помочь, 2 отказали, 3 нашлись, 4 объявление ушло в деканат, 5 нашлись сами
        public int cycle, breaks, obeyed;   // который раз идёт эта неделя; решений вопреки архиву и как в архиве
        public int krug; public bool hired; // Круглов: 1 говорит как всегда, 2 сбился; приказ подписан
        public string ending = "";
        public List<string> notes = new List<string>();
        public bool upBattery, upCoffee, upRag, upLoupe;
        // двойник героя: 1 учили, 2 хочет потрогать снег, 3 выгнали; о чём газета Веры: 1 фамилии, 2 зовёт на защиту, 3 погода
        public int spare, press;
        public bool masksWere;
        // сверка ведомости: с фамилией на реферате, с вариантом, с группой; проверка устных ответов
        public bool upWork, upVariant, upGroup, upAnswers;
        // расходники на столе
        public int tea = 1, choco = 1, drops, plugs;
    }
}
