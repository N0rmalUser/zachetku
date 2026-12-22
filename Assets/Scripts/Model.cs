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
            return n;
        }
    }

    public class Question
    {
        public string text, right;
        public string[] wrong;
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
        public bool done { get { return question != null; } }
        public void Put(Question q) { question = q; answer = correct ? q.right : q.wrong[slip % q.wrong.Length]; }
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
        public Certificate certificate;
        // Особый студент: свои реплики (привет, фото, группа, работа, сдал, не сдал), бумаги и причина отказа
        public bool gosha;
        // студент по обмену: без отчества, говорит и пишет с ошибками, это не нарушение
        public string country; public int accent, slips; public bool Foreign { get { return country != null; } }
        public string[] lines;
        public string photoSprite, cardTitle, workTitle, flawText;
        public readonly HashSet<Flaw> flaws = new HashSet<Flaw>();

        public string ShortName { get { return last + " " + first[0] + "." + (Foreign ? "" : patronymic[0] + "."); } }
        public string FullName { get { return last + " " + first + (Foreign ? "" : " " + patronymic); } }
        /// <summary>Учёба: не знает, не писал сам или написал не то. За это незачёт, за всё остальное охрана.</summary>
        public static bool IsStudy(Flaw f) { return f == Flaw.Ignorant || f == Flaw.AiWork || f == Flaw.Variant || f == Flaw.NoWork; }
        public bool NeedsSecurity { get { foreach (var f in flaws) if (!IsStudy(f)) return true; return false; } }
        public Verdict Expected { get { return NeedsSecurity ? Verdict.Security : flaws.Count > 0 ? Verdict.Fail : Verdict.Pass; } }
    }

    public enum ItemKind { Student, Story, Furry, Coffee, Fire, Inspector }
    public enum MidEvent { None, Cat, Blackout, PhoneBank, PhoneMom, PhoneDean, Roach, Plane, Watcher, Tall, PhoneDead }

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
        public bool secret, key, suit, ears, bleach, veraGone;
        // Егор: день потери (0 — ещё не решено), 0 не терял / 1 потерял / 2 папка найдена, с какого дня папка на столе, сколько вам недоплатили
        public int egorDay, egorState, egorFound, egorDebt, assistDay;
        // конверты, о которых ещё не спросила полиция: сколько их и на какую сумму; сколько раз давали откат
        public int envelopes, dirty, kickbacks;
        public string ending = "";
        public List<string> notes = new List<string>();
        public bool upBattery, upCoffee, upRag, upLoupe;
    }
}
