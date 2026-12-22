using System;
using System.Collections.Generic;
using System.Linq;

namespace Zachetku
{
    /// <summary>Собирает день: очередь студентов, их документы и нарушения, события.</summary>
    /// <summary>Колоды текстов: строка не выпадает снова, пока не вышли все остальные. Одна на всю игру, чтобы дни не повторяли друг друга.</summary>
    public class Decks
    {
        readonly Dictionary<object, List<int>> left = new Dictionary<object, List<int>>();
        readonly Dictionary<object, int> last = new Dictionary<object, int>();
        public T Draw<T>(Random rnd, T[] all)
        {
            List<int> l;
            if (!left.TryGetValue(all, out l)) left[all] = l = new List<int>();
            if (l.Count == 0) for (int i = 0; i < all.Length; i++) l.Add(i);
            int before, at = rnd.Next(l.Count);
            if (l.Count == all.Length && all.Length > 1 && last.TryGetValue(all, out before) && l[at] == before) at = (at + 1) % l.Count;
            int k = l[at]; l.RemoveAt(at); last[all] = k; return all[k];
        }
    }

    public class Generator
    {
        public const int Skins = 5, HairColors = 8, Irises = 4, BodyColors = 8;
        static readonly int[] StudentsPerDay = { 6, 6, 7, 7, 8, 8 };
        static readonly int[] MaleHair = { 0, 1, 2, 3, 4, 5, 6, 11 }, FemaleHair = { 3, 4, 7, 8, 9, 10, 11 };
        readonly Random rnd;
        readonly HashSet<string> usedNames = new HashSet<string>();

        Subject subject;

        readonly Decks decks;
        readonly HashSet<string> usedFacts = new HashSet<string>();

        public Generator(int seed, Decks decks = null) { rnd = new Random(seed); this.decks = decks ?? new Decks(); }
        T Draw<T>(T[] a) { return decks.Draw(rnd, a); }
        /// <summary>Строка из колоды, которой сегодня ещё не было.</summary>
        string Fresh(string[] a)
        {
            string t = Draw(a);
            for (int i = 0; i < a.Length * 2 && usedFacts.Contains(t); i++) t = Draw(a);
            usedFacts.Add(t); return t;
        }

        T Pick<T>(IList<T> a) { return a[rnd.Next(a.Count)]; }
        bool Chance(double p) { return rnd.NextDouble() < p; }
        int Other(int count, int not) { int v = rnd.Next(count - 1); return v >= not ? v + 1 : v; }
        void Shuffle<T>(IList<T> a) { for (int i = a.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); T t = a[i]; a[i] = a[j]; a[j] = t; } }

        public static Flaw[] FlawsForDay(int day)
        {
            var l = new List<Flaw> { Flaw.Impostor, Flaw.Group, Flaw.Ignorant, Flaw.AiWork };
            if (day >= 2) { l.Add(Flaw.Expired); l.Add(Flaw.ForeignWork); }
            if (day >= 3) { l.Add(Flaw.Variant); l.Add(Flaw.Cheat); }
            if (day >= 4) l.Add(Flaw.Double);
            return l.ToArray();
        }
        static Flaw[] Guaranteed(int day)
        {
            switch (day)
            {
                case 1: return new[] { Flaw.Impostor, Flaw.Group, Flaw.Ignorant, Flaw.AiWork };
                case 2: return new[] { Flaw.Expired, Flaw.ForeignWork, Flaw.AiWork };
                case 3: return new[] { Flaw.Variant, Flaw.Cheat, Flaw.Impostor };
                case 4: return new[] { Flaw.Double, Flaw.Double, Flaw.Ignorant };
                default: return new[] { Flaw.Double, Flaw.Impostor, Flaw.AiWork };
            }
        }

        /// <summary>wave > 0 — бесконечная суббота: все правила, случайные события, без сюжета.</summary>
        public List<QueueItem> BuildDay(int day, int wave = 0)
        {
            subject = Content.Subjects[wave > 0 ? (wave - 1) % Content.Subjects.Length : day - 1];
            int count = StudentsPerDay[day - 1];
            var all = FlawsForDay(day);
            var plan = new List<Flaw[]>();
            foreach (var f in Guaranteed(day)) plan.Add(new[] { f });
            int clean = day == 1 ? 2 : 3;
            while (plan.Count < count - clean)
            {
                var a = Pick(all); var b = Pick(all);
                plan.Add(Chance(.35) && a != b ? new[] { a, b } : new[] { a });
            }
            while (plan.Count < count) plan.Add(new Flaw[0]);
            Shuffle(plan);
            if (day == 1) { int i = plan.FindIndex(p => p.Length == 0); var t = plan[0]; plan[0] = plan[i]; plan[i] = t; }

            // со вторника приходят один или два студента по обмену; место протеже декана не занимают
            var abroad = new HashSet<int>(); int vipAt = Math.Max(3, plan.Count / 2);
            if (day >= 2) for (int need = 1 + rnd.Next(2); abroad.Count < need;) { int i = rnd.Next(plan.Count); if (i != vipAt) abroad.Add(i); }
            var items = plan.Select((p, i) => new QueueItem { kind = ItemKind.Student, student = MakeStudent(day, p, abroad.Contains(i)) }).ToList();

            PlanEvents(items, day, wave > 0);
            if (wave > 0) return items;
            // Гоша приходит пятым, а в субботу последним
            var gosha = new QueueItem { kind = ItemKind.Student, student = MakeGosha(day) };
            int nth = 0, place = day == Content.Days ? -1 : items.FindIndex(q => q.kind == ItemKind.Student && ++nth == 5);
            if (place < 0) items.Add(gosha); else items.Insert(place, gosha);
            foreach (var st in StoryPlan[day - 1].Reverse())
            {
                int seen = 0, at = items.FindIndex(q => q.kind == ItemKind.Student && ++seen == st.Value);
                items.Insert(at, new QueueItem { kind = ItemKind.Story, story = st.Key });
            }
            return items;
        }

        static readonly MidEvent[] MidPool = { MidEvent.Cat, MidEvent.Blackout, MidEvent.PhoneBank, MidEvent.PhoneMom, MidEvent.Roach, MidEvent.Plane };
        // страшное: со вторника одно в день обязательно
        static readonly MidEvent[] Scares = { MidEvent.Watcher, MidEvent.Blackout, MidEvent.PhoneDead }, LateScares = { MidEvent.Watcher, MidEvent.Tall, MidEvent.PhoneDead, MidEvent.Tall };

        /// <summary>
        /// Случайные события: какие, сколько и когда. Постоянно только то, что обещает сюжет: хотя бы один фурри в день, двое в субботу,
        /// комиссия в пятницу и звонок декана в четверг и субботу.
        /// </summary>
        void PlanEvents(List<QueueItem> items, int day, bool endless)
        {
            // во время ответа студента: от двух до четырёх разных
            var slots = Enumerable.Range(1, items.Count - 1).ToList(); Shuffle(slots);
            var used = new HashSet<MidEvent>(); int n = 2 + rnd.Next(3);
            if (day >= 2) { var e = Draw(day >= 3 ? LateScares : Scares); used.Add(e); items[slots[0]].mid = e; }
            if (day >= 4 && Chance(.5)) { var e = Draw(LateScares); if (used.Add(e)) items[slots[used.Count - 1]].mid = e; }
            while (used.Count < n) { var e = Draw(MidPool); if (used.Add(e)) items[slots[used.Count - 1]].mid = e; }
            if (!endless && (day == 4 || day == 6))
            {
                // Декан звонит раньше, чем приходит его протеже; протеже ничего не знает
                items[0].mid = MidEvent.PhoneDean;
                var s = MakeStudent(day, new[] { Flaw.Ignorant }); s.vip = true; s.bribe = false;
                items[Math.Max(3, items.Count / 2)].student = s;
            }
            // между студентами: от одного до пяти, по одному на промежуток
            var b = new List<ItemKind> { ItemKind.Furry };
            if (!endless && day == Content.Days || Chance(day >= 4 ? .5 : .25)) b.Add(ItemKind.Furry);
            if (Chance(.6)) b.Add(ItemKind.Coffee);
            if (Chance(.4)) b.Add(ItemKind.Fire);
            if (!endless && day == 5 || day >= 3 && Chance(.3)) b.Add(ItemKind.Inspector);
            Shuffle(b);
            var gaps = Enumerable.Range(1, items.Count - 2).ToList(); Shuffle(gaps);
            var at = gaps.Take(b.Count).OrderByDescending(x => x).ToArray();
            for (int i = 0; i < at.Length; i++) items.Insert(at[i], new QueueItem { kind = b[i] });
        }

        /// <summary>Гоша Пересдачин: шесть дней, шесть попыток. В субботу у него всё честно.</summary>
        Student MakeGosha(int day)
        {
            var s = MakeStudent(1, new Flaw[0]);
            s.gosha = true; s.female = false; s.last = "Пересдачин"; s.first = "Георгий"; s.patronymic = "Игоревич"; s.certificate = null; s.bribe = false; s.earpiece = false;
            s.look = new Look { head = 0, eyes = 0, iris = 2, nose = 1, mouth = 1, brows = 2, hair = 4, hairColor = 3, skin = 0, body = 2, bodyColor = 6, mark = 4 };
            s.photo = s.look.Clone(); s.photo.body = 4; s.eyes = EyesState.Ok; s.teeth = TeethState.Ok; s.hands = HandsState.Ink;
            s.workVariant = s.listVariant = PickVariant(); s.workTopic = subject.topics[s.workVariant - 1]; s.workAuthor = s.ShortName;
            s.workText = MakeWork(false, 1, false, s.workTopic).Replace("{T}", s.workTopic); s.aiPercent = 3;
            s.lines = Content.GoshaLines[day - 1]; s.flawText = Content.GoshaFlaw[day - 1];
            foreach (var a in s.asked) { a.correct = day != 5; a.answer = day != 5 ? a.question.right : Pick(a.question.wrong); }
            if (day == 1) { s.flaws.Add(Flaw.Fake); s.photoSprite = "photo_crayon"; s.cardTitle = "СТУДЕНЧИСКИЙ БЕЛЕТ № 1"; s.cardExpiry = "31.02.2030"; }
            if (day == 2) { s.flaws.Add(Flaw.Fake); s.photoSprite = "photo_cat"; }
            if (day == 3) { s.flaws.Add(Flaw.NoWork); s.workText = Content.Borsch; s.workTitle = "Борщ"; s.workTopic = "Мамин, на пять литров"; }
            if (day == 4) { s.flaws.Add(Flaw.Fake); s.cardTitle = "ЧИТАТЕЛЬСКИЙ БИЛЕТ № 7"; }
            if (day == 5) s.flaws.Add(Flaw.Ignorant);
            return s;
        }

        /// <summary>Сюжетные сцены по дням: перед каким по счёту студентом приходит персонаж.</summary>
        static readonly KeyValuePair<string, int>[][] StoryPlan = {
            new[] { At("vera1", 4) }, new[] { At("dean2", 3) }, new[] { At("fox3", 3) }, new[] { At("vera4", 4) }, new[] { At("fox5", 3), At("dean5", 6) }, new[] { At("zina6", 3) } };
        static KeyValuePair<string, int> At(string scene, int student) { return new KeyValuePair<string, int>(scene, student); }

        Look MakeLook(bool female)
        {
            var l = new Look {
                head = rnd.Next(4), eyes = female ? rnd.Next(5) : rnd.Next(4), iris = rnd.Next(Irises), nose = rnd.Next(5),
                mouth = female ? rnd.Next(5) : rnd.Next(4), brows = rnd.Next(3), hair = Pick(female ? FemaleHair : MaleHair),
                hairColor = rnd.Next(HairColors), skin = rnd.Next(Skins), body = rnd.Next(6), bodyColor = rnd.Next(BodyColors) };
            if (Chance(.3)) l.glasses = rnd.Next(3);
            if (!female && Chance(.3)) l.beard = rnd.Next(3);
            if (Chance(.45)) l.mark = rnd.Next(5);
            return l;
        }

        public Student MakeStudent(int day, Flaw[] flaws, bool foreign = false)
        {
            if (subject == null) subject = Content.Subjects[day - 1];
            var s = new Student { female = Chance(.5) };
            foreach (var f in flaws) s.flaws.Add(f);
            if (s.flaws.Contains(Flaw.Cheat)) s.flaws.Remove(Flaw.Ignorant);   // со шпаргалкой отвечают верно

            string baseLast;
            do baseLast = Draw(Content.LastNames); while (!usedNames.Add(baseLast));
            s.last = Gender(baseLast, s.female);
            s.first = Draw(s.female ? Content.FemaleNames : Content.MaleNames);
            string father = Pick(Content.Fathers);
            s.patronymic = father + (s.female ? "на" : "ич");
            if (foreign)
            {
                string[] who; do who = Draw(s.female ? Content.ForeignWomen : Content.ForeignMen); while (!usedNames.Add(who[1]));
                s.first = who[0]; s.last = baseLast = who[1]; s.patronymic = ""; s.country = who[2]; s.accent = rnd.Next(Accent.Styles);
            }
            s.cardNumber = rnd.Next(100000, 999999).ToString();

            // --- лицо и фото
            s.look = MakeLook(s.female);
            s.photo = s.look.Clone();
            s.photo.body = rnd.Next(6); s.photo.bodyColor = rnd.Next(BodyColors);
            bool impostor = s.flaws.Contains(Flaw.Impostor);
            if (impostor)
            {
                s.photo.head = Other(4, s.look.head);
                s.photo.nose = Other(5, s.look.nose);
                s.photo.eyes = Other(s.female ? 5 : 4, s.look.eyes);
                if (day <= 2) { s.photo.brows = Other(3, s.look.brows); s.photo.mouth = Other(4, Math.Min(s.look.mouth, 3)); }
                if (s.look.mark >= 0 && Chance(.6)) s.photo.mark = -1;
            }
            if (Chance(impostor ? .5 : day == 1 ? .15 : .35))
            {
                s.photo.hair = Pick(s.female ? FemaleHair : MaleHair);
                if (Chance(.5)) s.photo.hairColor = rnd.Next(HairColors);
                if (Chance(.4)) s.photo.glasses = s.photo.glasses >= 0 ? -1 : rnd.Next(3);
                if (!s.female && Chance(.4)) s.photo.beard = s.photo.beard >= 0 ? -1 : rnd.Next(3);
            }

            // --- группа и справка
            s.cardGroup = s.listGroup = Pick(Content.Groups);
            if (s.flaws.Contains(Flaw.Group))
            {
                s.listGroup = Content.Groups[Other(Content.Groups.Length, Array.IndexOf(Content.Groups, s.cardGroup))];
                if (day >= 3 && Chance(.45))
                {
                    bool noSeal = Chance(.5);
                    string to = noSeal ? s.listGroup : Content.Groups.Where(g => g != s.listGroup && g != s.cardGroup).ElementAt(rnd.Next(Content.Groups.Length - 2));
                    s.certificate = new Certificate { from = s.cardGroup, to = to, sealed_ = !noSeal };
                }
            }
            else if (day >= 3 && Chance(.22))
            {
                s.listGroup = Content.Groups[Other(Content.Groups.Length, Array.IndexOf(Content.Groups, s.cardGroup))];
                s.certificate = new Certificate { from = s.cardGroup, to = s.listGroup, sealed_ = true };
            }

            // --- срок билета
            s.cardExpiry = s.flaws.Contains(Flaw.Expired)
                ? Pick(new[] { "30.06.2026", "31.08.2026", "01.12.2026", "31.12.2025" })
                : Pick(new[] { "31.12.2026", "30.06.2027", "31.08.2027", "30.06.2028" });

            // --- письменная работа
            s.workVariant = PickVariant();
            s.listVariant = s.flaws.Contains(Flaw.Variant) ? 1 + Other(subject.topics.Length, s.workVariant - 1) : s.workVariant;
            s.workTopic = subject.topics[s.workVariant - 1];
            s.workAuthor = s.ShortName;
            if (s.flaws.Contains(Flaw.ForeignWork))
            {
                string o; do o = Pick(Content.LastNames); while (o == baseLast);
                s.workAuthor = Gender(o, s.female) + " " + s.first[0] + "." + (foreign ? "" : s.patronymic[0] + ".");
            }
            bool ai = s.flaws.Contains(Flaw.AiWork);
            s.workText = MakeWork(ai, day, s.female, s.workTopic).Replace("{T}", s.workTopic);
            s.aiPercent = ai ? rnd.Next(71, 99) : (s.workText.Contains("[[") ? rnd.Next(18, 39) : rnd.Next(2, 20));
            if (foreign && !ai) { string clean = s.workText; s.workText = Accent.Write(clean, s.accent); s.slips = Accent.Slips(clean, s.workText); }   // машина пишет без ошибок, и это её выдаёт

            // --- ответы
            var qs = new List<Question>();
            while (qs.Count < 3) { var q = Draw(subject.questions); if (!qs.Contains(q)) qs.Add(q); }
            // В методичке три вопроса этого студента и ещё пять посторонних
            var rest = subject.questions.Where(q => !qs.Contains(q)).ToList(); Shuffle(rest);
            s.book = qs.Concat(rest.Take(5)).ToList(); Shuffle(s.book);
            int wrong = s.flaws.Contains(Flaw.Ignorant) ? 2 + rnd.Next(2) : s.flaws.Contains(Flaw.Cheat) ? 0 : (Chance(.35) ? 1 : 0);
            var order = new List<int> { 0, 1, 2 }; Shuffle(order);
            s.asked = new Asked[3];
            for (int i = 0; i < 3; i++)
            {
                bool ok = order.IndexOf(i) >= wrong;
                s.asked[i] = new Asked { question = qs[i], correct = ok, answer = ok ? qs[i].right : Pick(qs[i].wrong) };
            }

            // --- осмотр
            if (Chance(.35)) s.eyes = EyesState.Red;
            if (Chance(.25)) s.teeth = TeethState.Braces;
            if (Chance(.3)) s.hands = HandsState.Ink;
            if (s.flaws.Contains(Flaw.Cheat)) { if (Chance(.5)) s.earpiece = true; else s.hands = HandsState.Cheat; }
            if (s.flaws.Contains(Flaw.Double))
            {
                int signs = day == 4 ? 2 : 1;
                var o = new List<int> { 0, 1, 2 }; Shuffle(o);
                foreach (int k in o.Take(signs))
                {
                    if (k == 0) s.eyes = EyesState.Odd;
                    if (k == 1) s.teeth = TeethState.Odd;
                    if (k == 2) { if (s.hands == HandsState.Cheat) s.earpiece = true; s.hands = HandsState.Odd; }
                }
            }
            s.bribe = day >= 2 && s.Expected == Verdict.Fail && Chance(.6);
            return s;
        }

        static string Gender(string last, bool female) { return female ? last + "а" : last; }

        readonly Dictionary<string, int> topicUses = new Dictionary<string, int>();
        /// <summary>Номер темы: за день одна тема достаётся не больше чем двум работам, на столько хватает разных текстов.</summary>
        int PickVariant()
        {
            string t; int uses, i = 0;
            do t = Draw(subject.topics); while ((topicUses.TryGetValue(t, out uses) && uses >= 2) && ++i < 100);
            return Array.IndexOf(subject.topics, t) + 1;
        }
        /// <summary>Строка из набора темы, которой сегодня ещё не было.</summary>
        string Unused(string[] a)
        {
            var l = a.Where(x => !usedFacts.Contains(x)).ToList(); string t = Pick(l.Count > 0 ? l : a.ToList()); usedFacts.Add(t); return t;
        }

        /// <summary>Связный текст об одной теме: введение, суть, вывод. Признаки ИИ стоят там, где машина и правда их пишет.</summary>
        string MakeWork(bool ai, int day, bool female, string topic)
        {
            var e = Content.Essays[topic]; int uses; topicUses.TryGetValue(topic, out uses); topicUses[topic] = uses + 1;
            var parts = new List<string>(); string intro = "<b>Введение.</b> " + Unused(e.intro);
            if (ai)
            {
                // до вторника включительно три признака из трёх мест, потом два
                int skip = day <= 2 ? -1 : rnd.Next(3);
                if (skip != 0) parts.Add(Fresh(Content.AiOpen));
                parts.Add(intro);
                parts.Add(Fresh(Content.AiFiller));
                if (skip != 1) parts.Add(Fresh(Content.AiMid));
                parts.Add(Fresh(Content.AiFiller));
                parts.Add("<b>Вывод.</b> " + Fresh(Content.AiConclusion));
                if (skip != 2) parts.Add(Fresh(Content.AiEnd));
            }
            else
            {
                parts.Add(intro);
                string a = Unused(e.points), b = Unused(e.points);
                if (Array.IndexOf(e.points, a) > Array.IndexOf(e.points, b)) { string t = a; a = b; b = t; }   // мысли идут по порядку
                parts.Add(a); parts.Add(b);
                parts.Add("<b>Вывод.</b> " + Unused(e.end));
                if (Chance(.5)) parts.Add("<b>Источники:</b> " + Fresh(Content.WorkSources));
                parts.Add("<b>P.S.</b> " + Fresh(day >= 2 && Chance(.35) ? Content.FalseMarks : Content.WorkNotes));
            }
            return Speak(string.Join("\n\n", parts), female);
        }

        /// <summary>Раскрывает {он|она}: слева форма для студента, справа для студентки.</summary>
        public static string Speak(string line, bool female)
        {
            return System.Text.RegularExpressions.Regex.Replace(line, @"\{([^{}|]*)\|([^{}|]*)\}", female ? "$2" : "$1");
        }
    }
}
