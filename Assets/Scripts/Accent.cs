using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Zachetku
{
    /// <summary>
    /// Ломаный русский студентов по обмену. Одна и та же строка всегда ломается одинаково.
    /// Теги, признаки ИИ в [[...]], числа и слова латиницей не меняются: по ним игрок принимает решение.
    /// </summary>
    public static class Accent
    {
        public const int Styles = 3;
        static readonly Regex Token = new Regex(@"<[^>]+>|\[\[+.*?\]\]+|\{[^}]*\}|[А-Яа-яЁё]+|[^<\[{А-Яа-яЁё]+|.", RegexOptions.Singleline);
        static readonly Regex Past = new Regex("(а|я|и|е)л(а|о|и)?$"), Now = new Regex("(а|я)(ет|ют)$"), Adjective = new Regex("(ого|ому|ыми|ых|ую)$");
        // похожи на глаголы, но не глаголы
        static readonly HashSet<string> Nouns = new HashSet<string> { "материал", "материала", "капитал", "капитала", "журнал", "журнала", "канал", "канала", "сигнал", "сигнала", "интеграл", "интеграла", "идеал", "потенциал", "правила", "начала", "начало", "сила", "силы", "дела", "дело", "стрела", "оригинал", "филиал", "персонал", "зеркало", "металл", "штиль", "отдел", "предел", "предела", "раздел", "раздела", "модели", "неделя", "недели", "тела", "тело", "феодал", "феодала", "терминал", "квартал", "вокзал", "адмирал", "генерал", "интервал", "минерал", "неопределённо" };
        static readonly HashSet<string> Small = new HashSet<string> { "в", "во", "на", "с", "со", "к", "ко", "из", "от", "по", "у", "за" };
        static readonly string[] Fillers = { "Э-э... ", "Как это по-русски... ", "Извините мой русский. ", "Момент... ", "Я говорить медленно. " };

        static int Hash(string t) { int h = 17; foreach (char c in t) h = unchecked(h * 31 + c); return h & 0x7fffffff; }

        /// <summary>Только произношение: смысл ответа остаётся понятен.</summary>
        public static string Letters(string text, int style) { return Break(text, style, 1, 0); }
        /// <summary>Разговор: произношение и грамматика, иногда со вступлением.</summary>
        public static string Talk(string text, int style) { int h = Hash(text); return (h % 3 == 0 ? Fillers[h / 3 % Fillers.Length] : "") + Break(text, style, .8, .7); }
        /// <summary>Письмо: ошибка в большинстве слов, где её можно сделать.</summary>
        public static string Write(string text, int style) { return Break(text, style, .7, .7); }

        /// <summary>Короткий текст, где ошибок вышло мало: ошибка в каждом слове, где её можно сделать.</summary>
        public static string Thick(string text, int style) { return Break(text, style, 1, 1); }

        /// <summary>Сколько слов исходного текста не дошло до читателя целыми.</summary>
        public static int Slips(string clean, string broken) { var words = new HashSet<string>(broken.Split(' ', '\n')); return clean.Split(' ', '\n').Count(w => !words.Contains(w)); }

        static string Break(string text, int style, double letters, double grammar)
        {
            var rnd = new System.Random(Hash(text) + style); var b = new StringBuilder(); bool skipSpace = false;
            foreach (Match m in Token.Matches(text))
            {
                string w = m.Value; char c = w[0];
                if (!(c >= 'А' && c <= 'я' || c == 'ё' || c == 'Ё')) { b.Append(skipSpace && w[0] == ' ' ? w.Substring(1) : w); skipSpace = false; continue; }
                skipSpace = false;
                if (w.Length > 1 && w.All(char.IsUpper)) { b.Append(w); continue; }   // сокращения: ЭВМ, ВВП
                if (rnd.NextDouble() < grammar)
                {
                    if (Small.Contains(w)) { skipSpace = true; continue; }
                    w = Grammar(w);
                }
                if (rnd.NextDouble() < letters) w = Sound(w, style);
                b.Append(w);
            }
            return b.ToString();
        }
        static string Grammar(string w)
        {
            if (w.Length < 5 || Nouns.Contains(w.ToLowerInvariant())) return w;
            if (Past.IsMatch(w)) return Past.Replace(w, "$1ть");
            if (Now.IsMatch(w)) return Now.Replace(w, "$1ть");
            return Adjective.Replace(w, "ый");
        }
        static string Sound(string w, int style)
        {
            bool big = char.IsUpper(w[0]); string t = w.ToLowerInvariant();
            if (style == 0) t = t.Replace("ы", "и").Replace("щ", "ш").Replace("ь", "").Replace("ъ", "");
            else if (style == 1) { t = t.Replace("ж", "ш").Replace("ы", "и").Replace("щ", "ш"); if (t.Length > 2 && t[0] == 'в') t = "ф" + t.Substring(1); }
            else
            {
                t = Regex.Replace(t.Replace("щ", "сч").Replace("ё", "йо").Replace("ь", ""), "^х", "к").Replace("ы", "ии");
                int o = t.LastIndexOf('о'); if (o > 0 && t.Length > 4) t = t.Substring(0, o) + "а" + t.Substring(o + 1);
            }
            return big ? char.ToUpperInvariant(t[0]) + t.Substring(1) : t;
        }
    }
}
