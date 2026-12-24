using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Zachetku.EditorTools
{
    /// <summary>Пиксельная графика: без сжатия и сглаживания, читаемая из кода; рамки для растягиваемых спрайтов.</summary>
    class ArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/Art/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.spritePixelsPerUnit = 25;
            t.filterMode = FilterMode.Point; t.textureCompression = TextureImporterCompression.Uncompressed; t.mipmapEnabled = false;
            t.isReadable = true; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = 2048;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (n == "ui_button" || n == "ui_panel" || n == "ui_inset" || n == "ui_frame") t.spriteBorder = Vector4.one * 3;
        }
    }

    public static class ProjectTools
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Зачётку/Собрать игру для Windows")]
        public static void BuildWindows() { Build("Build/Zachetku.exe", null); }

        /// <summary>Папка Site целиком выкладывается на любой хостинг. Файлы сжаты и распаковываются самой страницей, настройки сервера не нужны.</summary>
        [MenuItem("Зачётку/Собрать игру для сайта")]
        public static void BuildWeb()
        {
            PlayerSettings.WebGL.template = "PROJECT:Zachetku"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;   // после обновления браузер не возьмёт старые файлы из памяти
            PlayerSettings.WebGL.wasm2023 = false;   // иначе касание на телефоне вызывает ошибку Unity, а старые браузеры не запускают игру
            FileUtil.DeleteFileOrDirectory("Site/Build"); Build("Site", null, BuildTarget.WebGL);
        }

        public static void Setup()
        {
            PlayerSettings.productName = "Зачётку, пожалуйста"; PlayerSettings.companyName = "Kafedra13";
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true;
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = ps.FindProperty("activeInputHandler"); if (input != null) { input.intValue = 0; ps.ApplyModifiedPropertiesWithoutUndo(); }
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon.png") }, IconKind.Any);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); cam.tag = "MainCamera";
            var c = cam.GetComponent<Camera>(); c.orthographic = true; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
            new GameObject("Game", typeof(Game));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }
        /// <summary>Unity -batchmode -executeMethod Zachetku.EditorTools.ProjectTools.SetupAndBuild</summary>
        public static void SetupAndBuild() { Setup(); CheckGenerator(); Build("Build/Zachetku.exe", null); Build("BuildTest/Zachetku.exe", new[] { "GAME_AUTOTEST" }); }

        static void Build(string path, string[] defines, BuildTarget target = BuildTarget.StandaloneWindows64)
        {
            var o = new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = target, options = BuildOptions.None, extraScriptingDefines = defines };
            var r = BuildPipeline.BuildPlayer(o).summary;
            Debug.Log("СБОРКА " + path + ": " + r.result + ", ошибок " + r.totalErrors);
            if (r.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(2);
        }

        /// <summary>Ошибки в самих текстах: дубли, забытые скобки, темы без фактов.</summary>
        static void CheckTexts(List<string> bad)
        {
            foreach (var x in Content.Subjects)
            {
                if (x.questions.Select(q => q.text).Distinct().Count() != x.questions.Length) bad.Add(x.name + ": вопрос записан дважды");
                foreach (var q in x.questions) { if (q.near == null || q.near.Length != 2) { bad.Add("нет похожих ответов: " + q.text); continue; } var all = q.near.Concat(q.wrong).Distinct().ToList(); if (q.wrong.Length < 2 || all.Contains(q.right) || all.Count < 3) bad.Add("ответы: " + q.text); }
                foreach (var t in x.topics) if (!Content.Essays.ContainsKey(t)) bad.Add("нет текста: " + t);
            }
            // крупный план собирается из тех же черт, что и лицо: все слои должны быть на месте
            var layers = new List<string> { "ce_lid_1", "ce_bags_2", "ce_lash_4", "ce_freckles", "ce_scar", "ct_skin", "ct_lips", "ct_teeth_ok", "ct_teeth_braces", "ct_teeth_odd", "close_hands_ok", "close_hands_ink", "close_hands_cheat", "close_hands_odd" };
            for (int i = 0; i < 5; i++) layers.AddRange(new[] { "ce_skin_" + i, "ce_white_" + i + "_ok", "ce_white_" + i + "_red", "ce_iris_" + i, "ce_pupil_" + i + "_0", "ce_pupil_" + i + "_1" });
            for (int i = 0; i < 3; i++) layers.AddRange(new[] { "ce_brow_" + i, "ce_glasses_" + i, "ct_beard_" + i });
            layers.AddRange(new[] { "lens", "lens_hole", "hands_rest", "hands_cuffs", "item_tea", "item_choco", "item_drops", "item_plugs", "blot", "mask_0", "mask_1", "mask_2", "mask_0_down", "mask_1_down", "mask_2_down", "me_mask", "q_portrait", "q_door", "coat", "eyes_drawing", "folder", "card_library", "hair_12", "hair_12_back", "eyes_5", "eyes_5_closed", "iris_5", "brows_3", "beard_3", "mouth_egor", "mouth_egor_talk", "body_egor", "mark_ring", "body_police", "acc_cap", "acc_belykh", "acc_ded", "bin", "body_belykh", "body_lubomir", "hair_13", "hair_13_back", "stink" });
            layers.AddRange(Content.Leaflets.Select(x => x.art)); if (Content.Leaflets.Select(x => x.title).Distinct().Count() < 15 || Content.Jokes.Any(j => j.Length != 2) || Content.Jokes.Select(j => j[0]).Distinct().Count() != Content.Jokes.Length || Content.SmellLines.Length != 6) bad.Add("тексты гостей");
            foreach (var l in layers) if (Resources.Load<Texture2D>("Art/" + l) == null) bad.Add("нет спрайта " + l);
            foreach (var e in Content.Essays) foreach (var l in e.Value.intro.Concat(e.Value.points).Concat(e.Value.end))
                foreach (bool w in new[] { false, true }) if (l.Contains("[[") || Generator.Speak(l, w).IndexOfAny(new[] { '{', '}', '|' }) >= 0) bad.Add(e.Key + ": скобки: " + l);
            // ломаный русский не должен путать ответы и трогать признаки ИИ
            foreach (var q in Content.Subjects.SelectMany(x => x.questions)) for (int st = 0; st < Accent.Styles; st++)
                if (q.wrong.Concat(q.near).Any(w => Accent.Letters(w, st) == Accent.Letters(q.right, st))) bad.Add("акцент сравнял ответы: " + q.text);
            var show = new StringBuilder("АКЦЕНТ:\n"); for (int st = 0; st < Accent.Styles; st++) show.Append(Accent.Write(Content.Essays.Values.ElementAt(st * 7).points[0], st)).Append("\n").Append(Accent.Talk(Content.PhotoSame[st], st)).Append("\n").Append(Accent.Letters(Content.Subjects[st].questions[3].right, st)).Append("\n"); Debug.Log(show);
            if (Content.Subjects.Length != Content.Days || Content.Headlines.Length != Content.Days || Content.News.Length != Content.Days || Content.NewRules.Length != Content.Days || Content.GoshaLines.Length != Content.Days || Content.GoshaFlaw.Length != Content.Days || Content.ArchivedStudents.Length != Content.Days - 1 || Content.Diary.Length != Content.Days || Content.DayNames.Length != Content.Days + 1 || Content.Theses.Select(x => x.id).Distinct().Count() != Content.Theses.Length || Content.Theses.Length < 3) bad.Add("текстов не на все дни"); foreach (var gl in Content.GoshaLines) if (gl.Length != 6) bad.Add("у Гоши не шесть реплик: " + gl[0]);
            foreach (Flaw f in Generator.FlawsForDay(6)) if (!Content.AssistRemarks.ContainsKey(f)) bad.Add("ассистент не знает про " + f);
            foreach (var f in typeof(Content).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                var a = f.GetValue(null) as string[]; if (a == null || a.Contains(null)) continue;
                if (a.Distinct().Count() != a.Length && f.Name != "DayNames" && f.Name != "Headlines" && f.Name != "News") bad.Add(f.Name + ": строка записана дважды");
                foreach (var l in a) foreach (bool w in new[] { false, true })
                    { string t = Generator.Speak(l, w).Replace("{T}", "").Replace("{G}", ""); if (t.IndexOfAny(new[] { '{', '}', '|' }) >= 0 || t.Replace("[[", "").Length != t.Replace("]]", "").Length) bad.Add(f.Name + ": скобки: " + l); }
            }
        }

        static readonly Verdict[] GoshaWants = { Verdict.Security, Verdict.Security, Verdict.Fail, Verdict.Security, Verdict.Fail, Verdict.Fail, Verdict.Security, Verdict.Security, Verdict.Fail, Verdict.Security, Verdict.Fail, Verdict.Pass };
        static string Plan(List<QueueItem> q) { return string.Join(" ", q.Select(i => i.kind == ItemKind.Student ? i.mid.ToString() : i.kind.ToString()).ToArray()); }
        /// <summary>Проверяет 300 прохождений: любое нарушение видно игроку, а у чистых студентов нарушений нет.</summary>
        [MenuItem("Зачётку/Проверить генератор студентов")]
        public static void CheckGenerator()
        {
            var bad = new List<string>(); int n = 0, bribes = 0; var expected = new int[4]; var log = new StringBuilder();
            CheckTexts(bad); int nears = 0, wrongs = 0, repeats = 0, samePlans = 0, furries = 0; var seenEvents = new HashSet<string>(); var lastPlan = new string[Content.Days + 1];
            for (int seed = 1; seed <= 300; seed++)
            {
                var decks = new Decks();
                for (int day = 1; day <= Content.Days; day++)
                {
                    var q = new Generator(seed * 100 + day, decks).BuildDay(day);
                    System.Action<bool, string> must = (ok, m) => { if (!ok) bad.Add("игра " + seed + " день " + day + ": " + m); };
                    int fur = q.Count(i => i.kind == ItemKind.Furry); furries += fur; must(fur <= 1 && (fur == 1 || !Generator.FurryDay(day)), "фурри: " + fur); must(!Generator.Commission(day) || q.Any(i => i.kind == ItemKind.Inspector), "нет комиссии");
                    must(Generator.DeanCalls(day) == (q.First(i => i.student != null).mid == MidEvent.PhoneDean), "звонок декана");
                    var mids = q.Where(i => i.mid != MidEvent.None && i.mid != MidEvent.PhoneDean).Select(i => i.mid).ToList(); int extraQuirk = day >= 5 ? 1 : 0; must(mids.Count >= 2 + extraQuirk && mids.Count <= 4 + extraQuirk && mids.Distinct().Count() == mids.Count - extraQuirk, "события при студентах: " + mids.Count);
                    foreach (var i in q) { if (i.mid != MidEvent.None) seenEvents.Add(day + " " + i.mid); if (i.kind != ItemKind.Student && i.kind != ItemKind.Story) seenEvents.Add(day + " " + i.kind); }
                    if (seed > 1) { var was = lastPlan[day]; if (was == Plan(q)) samePlans++; } lastPlan[day] = Plan(q); must(q.Count(i => i.kind == ItemKind.Story) == Generator.StoryCount(day), "сюжетные сцены");
                    must(q[0].kind == ItemKind.Student, "первым пришёл не студент");
                    var st = q.Where(i => i.kind == ItemKind.Student).Select(i => i.student).ToList();
                    var order = new System.Random(seed * 10 + day); System.Action<Student> quiz = x => { foreach (var a in x.book.OrderBy(b => order.Next()).Take(4).ToList()) x.Ask(a); };   // преподаватель спрашивает что попало, четвёртый вопрос лишний
                    foreach (var x in st) quiz(x);
                    must(st.All(x => x != null), "пустой студент"); must(st.Select(x => x.last).Distinct().Count() == st.Count, "повтор фамилии");
                    if (day == 1) must(st[0].Expected == Verdict.Pass, "первый студент не чистый");
                    if (Generator.DeanCalls(day)) must(st.Count(x => x.vip) == 1, "нет протеже декана");
                    var g = st.Where(x => x.gosha).ToList(); must(g.Count == 1 && g[0].Expected == GoshaWants[day - 1], "Гоша");
                    if (day == Content.Days) must(st.Last().gosha, "Гоша не последний");
                    var wave = new Generator(seed * 100 + day).BuildDay(Content.Days, seed + day); foreach (var i in wave) if (i.student != null) quiz(i.student); must(wave.All(i => i.story == null && (i.student == null || !i.student.gosha && !i.student.vip)), "бесконечная суббота");
                    var paragraphs = st.SelectMany(x => x.workText.Split(new[] { "\n\n" }, System.StringSplitOptions.None)).ToList(); must(paragraphs.Distinct().Count() == paragraphs.Count, "абзац повторился за день");
                    must(st.All(x => x.workText.IndexOfAny(new[] { '{', '|', '}' }) < 0), "разметка в реферате");
                    must(st.All(x => x.book.Distinct().Count() == Generator.BookSize && x.asked.All(a => x.book.Contains(a.question)) && x.asked.Select(a => a.question).Distinct().Count() == 3), "вопроса нет в методичке");
                    int abroad = st.Count(x => x.Foreign); must(day == 1 ? abroad == 0 : abroad >= 1 && abroad <= 2, "иностранцев " + abroad); must(st.All(x => !x.Foreign || !x.vip && !x.gosha && x.patronymic == ""), "иностранец не тот");
                    must(day == 1 ? q.All(i => i.mid != MidEvent.Quirk && i.mid != MidEvent.PhoneOdd) : q.Count(i => i.mid == MidEvent.Quirk) == 1 + extraQuirk, "странность дня");
                    var old = st.Where(x => x.archive != null).ToList(); must(old.Count == (day == 1 ? 0 : 1) && old.All(x => x.script != Verdict.None && x.script != x.Expected && x.lines.Length == 6 && st.IndexOf(x) >= 2 && !x.vip && !x.bribe), "студент из архива");
                    if (seed <= 100) { var fg = new Generator(seed * 100 + day); fg.BuildDay(day); var f = fg.MakeFlirt(day); quiz(f); must(f.female && f.flirt && f.Expected == Verdict.Fail && f.flaws.Count == 1 && f.cardGroup == f.listGroup && f.look.PermanentDifferences(f.photo) == 0 && f.asked.All(a => !a.correct && a.answer != a.question.right) && f.asked.Select(a => a.answer).Distinct().Count() == 3, "студентка с комплиментами"); Generator.Prepare(f); quiz(f); must(f.Expected == Verdict.Pass && f.asked.Count(a => a.correct) == 2 && f.asked.All(a => a.correct == (a.answer == a.question.right)), "студентка подготовилась"); }
                    if (seed <= 100) { var sg = new Generator(seed * 100 + day); sg.BuildDay(day); var y = sg.MakeSmelly(day); quiz(y); must(!y.female && y.smelly && y.ShortName == "Янов Су Ло" && y.FullName == "Янов Су Ло" && y.workAuthor == y.ShortName && y.flaws.Count <= 1 && !y.NeedsSecurity && y.cardGroup == y.listGroup && y.look.PermanentDifferences(y.photo) == 0 && y.lines.Length == 6 && (y.workVariant == y.listVariant) != y.flaws.Contains(Flaw.Variant), "Су Ло Янов"); }
                    must(st.All(x => !x.Foreign || x.flaws.Contains(Flaw.AiWork) == (x.slips < 5)), "ошибок в реферате иностранца: " + string.Join(",", st.Where(x => x.Foreign).Select(x => x.slips + (x.slips < 5 ? " «" + x.workText + "»" : "")).ToArray()));
                    repeats += st.Sum(x => 3) - st.SelectMany(x => x.asked).Select(a => a.question).Distinct().Count();
                    nears += st.SelectMany(x => x.asked).Count(a => !a.correct && a.question.near.Contains(a.answer)); wrongs += st.SelectMany(x => x.asked).Count(a => !a.correct); foreach (var x in st.Where(x => !x.gosha).Concat(day == Content.Days ? wave.Where(i => i.student != null).Select(i => i.student) : new Student[0]))
                    {
                        n++; expected[(int)x.Expected]++;
                        bool papers = x.flaws.Any(f => f != Flaw.Ignorant && f != Flaw.AiWork && f != Flaw.Variant && f != Flaw.NoWork);
                        must(x.Expected == (papers ? Verdict.Security : x.flaws.Count > 0 ? Verdict.Fail : Verdict.Pass), "вердикт"); if (x.bribe) bribes++;
                        must(x.flaws.All(f => Generator.FlawsForDay(day).Contains(f)), "нарушение раньше срока");
                        int diff = x.look.PermanentDifferences(x.photo);
                        must(x.flaws.Contains(Flaw.Impostor) ? diff >= 7 && Generator.IsStranger(x.photo, x.look) : diff == 0, "лицо/фото: " + diff);
                        bool cert = x.certificate != null && x.certificate.sealed_ && x.certificate.to == x.listGroup && x.certificate.from == x.cardGroup;
                        must(x.flaws.Contains(Flaw.Group) == (x.cardGroup != x.listGroup && !cert), "группа");
                        must(x.flaws.Contains(Flaw.Variant) == (x.workVariant != x.listVariant), "вариант");
                        must(x.flaws.Contains(Flaw.ForeignWork) == (x.workAuthor != x.ShortName), "автор работы");
                        must(x.flaws.Contains(Flaw.Expired) == (System.DateTime.ParseExact(x.cardExpiry, "dd.MM.yyyy", null) < System.DateTime.ParseExact(Content.Date(day), "dd.MM.yyyy", null)), "срок");
                        int right = x.asked.Count(a => a.correct); must(x.asked.All(a => a.correct == (a.answer == a.question.right)), "ответ не тот");
                        must(x.flaws.Contains(Flaw.Ignorant) == (right < 2), "знания");
                        int marks = (x.workText.Length - x.workText.Replace("[[", "").Length) / 2; marks = System.Text.RegularExpressions.Regex.Matches(x.workText, @"\[\[+").Count;
                        must(x.flaws.Contains(Flaw.AiWork) ? marks >= 2 && x.aiPercent >= 60 : marks <= 1 && x.aiPercent < 40, "ИИ: " + marks);
                        must(!x.workText.Contains("{T}"), "не подставлена тема");
                        must(x.flaws.Contains(Flaw.Cheat) == (x.earpiece || x.hands == HandsState.Cheat), "шпаргалка");
                        must(x.flaws.Contains(Flaw.Double) == (x.eyes == EyesState.Odd || x.teeth == TeethState.Odd || x.hands == HandsState.Odd), "двойник");
                    }
                }
            }
            for (int day = 1; day <= Content.Days; day++) foreach (var e in new[] { "Cat", "Blackout", "PhoneBank", "PhoneMom", "Roach", "Plane", "Coffee", "Fire", "Furry" }) if (!seenEvents.Contains(day + " " + e)) bad.Add("день " + day + ": никогда не бывает " + e);
            for (int day = 2; day <= Content.Days; day++) foreach (var e in new[] { "Quirk", "PhoneOdd" }) if (!seenEvents.Contains(day + " " + e)) bad.Add("день " + day + ": никогда не бывает " + e);
            if (samePlans > 36) bad.Add("расписания событий повторяются: " + samePlans);
            for (int i = 0; i < Content.Theses.Length; i++) { var x = new Generator(i).MakeDefender(i, new Look(), new Look()); if (x.Expected != Verdict.Pass || x.Foreign || x.cardGroup != x.listGroup || !Content.Groups.Contains(x.cardGroup) || x.lines.Length != 6 || Content.Theses[i].paper.proofs.Length != 1) bad.Add("защита: " + x.last); }
            foreach (var o in Content.YearObjections) if (o.proofs.Length == 0 || o.proofs.Any(x => !Content.ProofNames.ContainsKey(x) || !Content.ProofShow.ContainsKey(x))) bad.Add("нечем ответить: " + o.say);
            Debug.Log("ГЕНЕРАТОР: фурри за игру в среднем " + (furries / 300f).ToString("0.0") + ", одинаковых расписаний подряд " + samePlans + " из " + 299 * Content.Days + ", похожих на правду " + (100 * nears / Mathf.Max(1, wrongs)) + "% неверных ответов, вопросов на предмет " + string.Join("/", Content.Subjects.Select(x => x.questions.Length.ToString()).ToArray()) + ", повторов вопроса за день в среднем " + (repeats / (300f * Content.Days)).ToString("0.00") + ", студентов " + n + ", взяток " + bribes + ", зачёт " + expected[1] + ", незачёт " + expected[2] + ", охрана " + expected[3] + ", проблем " + bad.Count + "\n" + string.Join("\n", bad.Take(20).ToArray()));
            if (bad.Count > 0 && Application.isBatchMode) EditorApplication.Exit(3);
        }
    }
}
