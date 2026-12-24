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
        static readonly int[] StudentsPerDay = { 6, 6, 7, 7, 7, 8, 7, 8, 8, 8, 8, 8 };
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
                case 7: return new[] { Flaw.Group, Flaw.Double, Flaw.Ignorant };
                case 8: return new[] { Flaw.Variant, Flaw.Double, Flaw.Cheat };
                case 9: return new[] { Flaw.Impostor, Flaw.ForeignWork, Flaw.Ignorant };
                case 10: return new[] { Flaw.Expired, Flaw.Double, Flaw.Ignorant };
                case 11: return new[] { Flaw.Impostor, Flaw.Group, Flaw.Variant };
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
            // студент с листком из архива: лучше на место честного, не раньше третьего, не протеже и не по обмену
            int oldAt = -1;
            if (day >= 2 && wave == 0) { var free = Enumerable.Range(2, plan.Count - 2).Where(i => i != vipAt && !abroad.Contains(i)).ToList(); var clean0 = free.Where(i => plan[i].Length == 0).ToList(); oldAt = Pick(clean0.Count > 0 ? clean0 : free); }
            var items = plan.Select((p, i) => new QueueItem { kind = ItemKind.Student, student = i == oldAt ? MakeArchived(day) : MakeStudent(day, p, abroad.Contains(i)) }).ToList();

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

        /// <summary>
        /// Случайные события: какие, сколько и когда. Постоянно только то, что обещает сюжет: фурри четыре раза за игру, в остальные дни почти никогда,
        /// комиссия по пятницам и звонок декана по четвергам.
        /// </summary>
        public static bool DeanCalls(int day) { return day == 4 || day == 10; }
        public static bool FurryDay(int day) { return day == 2 || day == 6 || day == 10 || day == 12; }
        public static bool Commission(int day) { return day == 5 || day == 11; }
        void PlanEvents(List<QueueItem> items, int day, bool endless)
        {
            // во время ответа студента: от двух до четырёх разных
            var slots = Enumerable.Range(1, items.Count - 1).ToList(); Shuffle(slots);
            var used = new HashSet<MidEvent>(); int n = 2 + rnd.Next(3);
            // со вторника каждый день одна тихая странность, иногда ещё и звонок
            if (day >= 2) { used.Add(MidEvent.Quirk); items[slots[0]].mid = MidEvent.Quirk; }
            if (day >= 2 && Chance(.4)) { used.Add(MidEvent.PhoneOdd); items[slots[1]].mid = MidEvent.PhoneOdd; }
            while (used.Count < n) { var e = Draw(MidPool); if (used.Add(e)) items[slots[used.Count - 1]].mid = e; }
            if (!endless && day >= 5) items[slots[used.Count]].mid = MidEvent.Quirk;   // с первой пятницы странностей вдвое больше
            if (!endless && DeanCalls(day))
            {
                // Декан звонит раньше, чем приходит его протеже; протеже ничего не знает
                items[0].mid = MidEvent.PhoneDean;
                var s = MakeStudent(day, new[] { Flaw.Ignorant }); s.vip = true; s.bribe = false;
                items[Math.Max(3, items.Count / 2)].student = s;
            }
            // между студентами: от одного до пяти, по одному на промежуток
            var b = new List<ItemKind>();
            if (!endless && FurryDay(day) || Chance(endless ? .35 : .07)) b.Add(ItemKind.Furry);
            if (Chance(.6)) b.Add(ItemKind.Coffee);
            if (Chance(.4)) b.Add(ItemKind.Fire);
            if (!endless && Commission(day) || day >= 3 && Chance(.3)) b.Add(ItemKind.Inspector);
            Shuffle(b);
            var gaps = Enumerable.Range(1, items.Count - 2).ToList(); Shuffle(gaps);
            var at = gaps.Take(b.Count).OrderByDescending(x => x).ToArray();
            for (int i = 0; i < at.Length; i++) items.Insert(at[i], new QueueItem { kind = b[i] });
        }

        /// <summary>Гоша Пересдачин: двенадцать дней, двенадцать попыток. В последнюю субботу у него всё честно.</summary>
        Student MakeGosha(int day)
        {
            var s = MakeStudent(1, new Flaw[0]);
            s.gosha = true; s.female = false; s.last = "Пересдачин"; s.first = "Георгий"; s.patronymic = "Игоревич"; s.certificate = null; s.bribe = false; s.earpiece = false;
            s.look = new Look { head = 0, eyes = 0, iris = 2, nose = 1, mouth = 1, brows = 2, hair = 4, hairColor = 3, skin = 0, body = 2, bodyColor = 6, mark = 4 };
            s.photo = s.look.Clone(); s.photo.body = 4; s.eyes = EyesState.Ok; s.teeth = TeethState.Ok; s.hands = HandsState.Ink;
            s.workVariant = s.listVariant = PickVariant(); s.workTopic = subject.topics[s.workVariant - 1]; s.workAuthor = s.ShortName;
            s.workText = MakeWork(day == 6, 1, false, s.workTopic).Replace("{T}", s.workTopic); s.aiPercent = day == 6 ? 97 : 3;
            s.lines = Content.GoshaLines[day - 1]; s.flawText = Content.GoshaFlaw[day - 1];
            for (int i = 0; i < 3; i++) { var a = s.asked[i]; a.correct = day != 5 && (day != 11 || i == 0); }
            if (day == 1) { s.flaws.Add(Flaw.Fake); s.photoSprite = "photo_crayon"; s.cardTitle = "СТУДЕНЧИСКИЙ БЕЛЕТ № 1"; s.cardExpiry = "31.02.2030"; }
            if (day == 2) { s.flaws.Add(Flaw.Fake); s.photoSprite = "photo_cat"; }
            if (day == 3) { s.flaws.Add(Flaw.NoWork); s.workText = Content.Borsch; s.workTitle = "Борщ"; s.workTopic = "Мамин, на пять литров"; }
            if (day == 4) { s.flaws.Add(Flaw.Fake); s.cardTitle = "ЧИТАТЕЛЬСКИЙ БИЛЕТ № 7"; s.library = true; }
            if (day == 5 || day == 11) s.flaws.Add(Flaw.Ignorant);
            if (day == 6) s.flaws.Add(Flaw.AiWork);
            if (day == 7) { s.flaws.Add(Flaw.Fake); s.cardTitle = "ПРОЕЗДНОЙ, АВТОБУС № 46"; s.library = true; }
            if (day == 8) { s.flaws.Add(Flaw.Cheat); s.hands = HandsState.Cheat; }
            if (day == 9) { s.flaws.Add(Flaw.NoWork); s.workText = Content.MomLetter; s.workTitle = "Письмо"; s.workTopic = "Преподавателю, лично в руки"; }
            if (day == 10) { s.flaws.Add(Flaw.Expired); s.cardExpiry = "31.08.2023"; }
            return s;
        }

        /// <summary>Эти одиннадцать одинаковы в каждом круге: лицо, группа и слова те же.</summary>
        Student MakeArchived(int day)
        {
            var a = Content.ArchivedStudents[day - 2]; var s = MakeStudent(day, a.flaws, false, a.female);
            s.female = a.female; s.last = a.last; s.first = a.first; s.patronymic = a.patronymic; s.look = a.look.Clone(); s.photo = a.look.Clone(); s.photo.body = 4;
            s.cardGroup = s.listGroup = a.group; s.certificate = null; s.bribe = false; s.workAuthor = s.ShortName; s.cardExpiry = "30.06.2027";
            s.lines = a.lines; s.archive = a.archive; s.script = a.script; s.breakNote = a.breakNote;
            if (s.flaws.Contains(Flaw.Cheat)) { s.earpiece = false; s.hands = HandsState.Cheat; }   // этот пишет только на ладонях
            return s;
        }
        /// <summary>Тот, кто защищает курсовую в последний день: документы и работа в порядке, спорить будет только рецензент.</summary>
        public Student MakeDefender(int i, Look look, Look photo)
        {
            var t = Content.Theses[i]; var s = MakeStudent(1, new Flaw[0], false, t.female);
            s.female = t.female; s.last = t.last; s.first = t.first; s.patronymic = t.patronymic;
            s.look = look.Clone(); s.photo = photo.Clone(); s.cardGroup = s.listGroup = t.group; s.cardExpiry = "30.06.2027"; s.certificate = null; s.bribe = s.earpiece = false;
            s.eyes = EyesState.Ok; s.teeth = TeethState.Ok; s.hands = HandsState.Ink; s.workTitle = "Курсовая"; s.workTopic = t.topic; s.workAuthor = t.id == "pair" ? "Ушанкин Д.А., Голубева Т.И." : s.ShortName; s.aiPercent = 2;
            var p = t.text.Split('|'); s.workText = "<b>Введение.</b> " + p[0] + "\n\n" + p[1] + "\n\n<b>Вывод.</b> " + p[2] + "\n\n<b>Научный руководитель:</b> вы.";
            s.lines = new[] { t.say, "", "", "", t.win, t.lose }; return s;
        }
        public static int StoryCount(int day) { return StoryPlan[day - 1].Length; }

        /// <summary>Четверокурсница, которая готовила не билеты, а комплименты. Нарушение одно: не знает предмет.</summary>
        public Student MakeFlirt(int day)
        {
            var s = MakeStudent(day, new[] { Flaw.Ignorant }, false, true); s.flirt = true; s.bribe = false; s.certificate = null; s.listGroup = s.cardGroup;
            s.look.mouth = s.photo.mouth = 4; s.look.eyes = s.photo.eyes = 4; s.lines = Content.FlirtLines.Select(l => l.Replace("{G}", s.cardGroup)).ToArray();
            foreach (var a in s.asked) { a.correct = false; a.said = Draw(Content.FlirtAnswers); }
            return s;
        }
        /// <summary>Су Ло Янов: обычный студент с сумкой, которую не открывали с октября. Лицо всегда одно, работа каждый раз новая.</summary>
        public Student MakeSmelly(int day)
        {
            var may = new List<Flaw[]> { new Flaw[0], new Flaw[0], new[] { Flaw.Ignorant }, new[] { Flaw.AiWork } }; if (day >= 3) may.Add(new[] { Flaw.Variant });
            var f = Pick(may); Student s; do s = MakeStudent(day, f); while (s.female);
            s.smelly = true; s.last = "Янов"; s.first = "Су Ло"; s.patronymic = ""; s.workAuthor = s.ShortName; s.bribe = false; s.certificate = null; s.listGroup = s.cardGroup;
            s.look = new Look { head = 0, eyes = 0, iris = 1, nose = 4, mouth = 1, brows = 2, hair = 2, hairColor = 7, skin = 0, body = 0, bodyColor = 2 }; s.photo = s.look.Clone();
            s.lines = Content.SmellLines.Select(l => l.Replace("{G}", s.cardGroup)).ToArray(); return s;
        }
        /// <summary>Дали час на подготовку: теперь отвечает сама, две трети знает точно.</summary>
        public static void Prepare(Student s)
        {
            s.flirt = false; s.flaws.Remove(Flaw.Ignorant); s.lines = Content.FlirtHonest.Select(l => l.Replace("{G}", s.cardGroup)).ToArray();
            for (int i = 0; i < 3; i++) { var a = s.asked[i]; a.question = null; a.said = null; a.correct = i < 2; }
        }

        /// <summary>Сюжетные сцены по дням: перед каким по счёту студентом приходит персонаж.</summary>
        static readonly KeyValuePair<string, int>[][] StoryPlan = {
            new[] { At("dean1", 2), At("krug1", 4), At("coat1", 6) }, new[] { At("archive2", 2), At("pair2", 5) }, new[] { At("krug3", 2), At("vera3", 5) },
            new[] { At("vera4", 2) }, new[] { At("krug5", 3) }, new[] { At("krug6", 2), At("dean6", 6) },
            // вторая неделя
            new[] { At("dean7", 2), At("deja7", 5) }, new[] { At("fox8", 4) }, new[] { At("tail9", 2), At("spare9", 6) },
            new[] { At("vera10", 5) }, new[] { At("fox11", 2), At("dean11", 4), At("pair11", 7) }, new[] { At("zina12", 3), At("tail12", 6) } };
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

        public const int BookSize = 8;
        // Что на что менять, чтобы разница бросалась в глаза: почти одинаковые формы сюда не попали.
        static readonly int[][] FarHead = { new[] { 1, 3 }, new[] { 0, 2, 3 }, new[] { 1, 3 }, new[] { 0, 1, 2 } };
        static readonly int[][] FarEyes = { new[] { 1, 3 }, new[] { 0, 2 }, new[] { 1, 3 }, new[] { 0, 2 }, new[] { 1, 3 } };
        static readonly int[][] FarNose = { new[] { 1, 2, 4 }, new[] { 2, 3, 4 }, new[] { 1, 3, 4 }, new[] { 1, 2, 4 }, new[] { 1, 2, 3 } };
        static readonly int[][] FarIris = { new[] { 2 }, new[] { 2 }, new[] { 0, 1, 3 }, new[] { 2 } };
        static readonly int[][] NearHair = { new[] { 1, 2, 5 }, new[] { 0, 2, 5, 9, 11 }, new[] { 0, 1 }, new[] { 1, 11 }, new int[0], new[] { 0, 1 }, new int[0], new int[0], new int[0], new[] { 1 }, new int[0], new[] { 1, 3 } };

        /// <summary>Чужое фото: ни одной общей черты лица, другая причёска и другой цвет волос.</summary>
        void MakeStranger(Look photo, Look look, bool female)
        {
            photo.head = Pick(FarHead[look.head]); photo.eyes = Pick(FarEyes[look.eyes]); photo.nose = Pick(FarNose[look.nose]); photo.iris = Pick(FarIris[look.iris]);
            photo.brows = Other(3, look.brows); photo.mouth = Other(4, Math.Min(look.mouth, 3)); photo.skin = Other(Skins, look.skin);
            photo.mark = look.mark >= 0 ? -1 : Chance(.5) ? rnd.Next(5) : -1;
            photo.hair = Pick((female ? FemaleHair : MaleHair).Where(h => h != look.hair && !NearHair[look.hair].Contains(h)).ToArray()); photo.hairColor = Other(HairColors, look.hairColor);
            if (Chance(.4)) photo.glasses = photo.glasses >= 0 ? -1 : rnd.Next(3);
            if (!female && Chance(.4)) photo.beard = photo.beard >= 0 ? -1 : rnd.Next(3);
        }
        /// <summary>Для проверки: все ли черты чужого фото явно непохожи.</summary>
        public static bool IsStranger(Look photo, Look look)
        {
            return FarHead[look.head].Contains(photo.head) && FarEyes[look.eyes].Contains(photo.eyes) && FarNose[look.nose].Contains(photo.nose) && FarIris[look.iris].Contains(photo.iris)
                && photo.brows != look.brows && photo.mouth != look.mouth && photo.skin != look.skin && photo.hair != look.hair && photo.hairColor != look.hairColor;
        }

        public Student MakeStudent(int day, Flaw[] flaws, bool foreign = false, bool girl = false)
        {
            if (subject == null) subject = Content.Subjects[day - 1];
            var s = new Student { female = Chance(.5) || girl };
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
                MakeStranger(s.photo, s.look, s.female);
            }
            else if (Chance(day == 1 ? .15 : .35))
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
            if (foreign && !ai) { string clean = s.workText; s.workText = Accent.Write(clean, s.accent); s.slips = Accent.Slips(clean, s.workText); if (s.slips < 8) { s.workText = Accent.Thick(clean, s.accent); s.slips = Accent.Slips(clean, s.workText); } }   // машина пишет без ошибок, и это её выдаёт

            // --- ответы
            // В методичке восемь вопросов, преподаватель спрашивает любые три. Сколько ответов верных, решено заранее: вердикт от выбора не зависит
            s.book = new List<Question>();
            while (s.book.Count < Math.Min(BookSize, subject.questions.Length)) { var q = Draw(subject.questions); if (!s.book.Contains(q)) s.book.Add(q); }
            int wrong = s.flaws.Contains(Flaw.Ignorant) ? 2 + rnd.Next(2) : s.flaws.Contains(Flaw.Cheat) ? 0 : (Chance(.35) ? 1 : 0);
            var order = new List<int> { 0, 1, 2 }; Shuffle(order);
            s.asked = new Asked[3];
            for (int i = 0; i < 3; i++) s.asked[i] = new Asked { correct = order.IndexOf(i) >= wrong, slip = rnd.Next(10000) };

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
