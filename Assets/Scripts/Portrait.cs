using System.Collections.Generic;
using UnityEngine;

namespace Zachetku
{
    public enum FaceMode { Idle, Blink, Talk }

    /// <summary>Склеивает лицо из слоёв (Resources/Art) в одну текстуру.</summary>
    public static class Portrait
    {
        public const int W = 120, H = 140;
        public const int PhotoX = 20, PhotoTop = 4, PhotoW = 80, PhotoH = 100;
        static readonly Dictionary<string, Color32[]> cache = new Dictionary<string, Color32[]>();

        static readonly Color32[] Skins = { C(246, 208, 176), C(230, 184, 148), C(206, 156, 118), C(164, 114, 84), C(122, 84, 64) };
        static readonly Color32[] Hairs = { C(74, 50, 38), C(38, 34, 42), C(200, 158, 92), C(160, 78, 44), C(132, 132, 138), C(78, 128, 148), C(150, 84, 130), C(110, 78, 50) };
        static readonly Color32[] Irises = { C(98, 136, 176), C(104, 148, 104), C(140, 96, 60), C(120, 124, 132) };
        static readonly Color32[] Bodies = { C(128, 66, 62), C(76, 96, 128), C(94, 114, 82), C(156, 136, 96), C(72, 72, 84), C(110, 82, 120), C(176, 120, 64), C(64, 116, 116) };
        static readonly Color32 White = C(255, 255, 255);
        static Color32 C(byte r, byte g, byte b) { return new Color32(r, g, b, 255); }

        public static Color32 SkinColor(int i) { return Skins[i]; }
        public static Color32 BodyColor(int i) { return Bodies[i]; }

        static Color32[] Layer(string name)
        {
            Color32[] px;
            if (!cache.TryGetValue(name, out px))
            {
                var t = Resources.Load<Texture2D>("Art/" + name);
                if (t == null) { Debug.LogError("Нет спрайта Art/" + name); px = new Color32[W * H]; }
                else px = t.GetPixels32();
                cache[name] = px;
            }
            return px;
        }

        /// <summary>lower — на сколько точек опустить слой.</summary>
        static void Draw(Color32[] dst, string name, Color32 tint, int lower = 0)
        {
            var src = Layer(name); int from = lower * W;
            for (int i = 0; i + from < src.Length; i++)
            {
                var s = src[i + from];
                if (s.a < 128) continue;
                dst[i] = new Color32((byte)(s.r * tint.r / 255), (byte)(s.g * tint.g / 255), (byte)(s.b * tint.b / 255), 255);
            }
        }

        static Color32[] Compose(Look l, FaceMode mode, bool earpiece, bool redEyes = false, int mask = -1, bool maskDown = false)
        {
            var p = new Color32[W * H];
            var skin = Skins[l.skin]; var hair = Hairs[l.hairColor];
            Draw(p, "hair_" + l.hair + "_back", hair);
            Draw(p, "head_" + l.head, skin);
            if (l.bodyName != null) Draw(p, l.bodyName, White); else Draw(p, "body_" + l.body, Bodies[l.bodyColor]);
            if (l.blank) { Draw(p, "hair_" + l.hair, hair); return p; }
            if (l.mark == 4) Draw(p, "mark_4", White);
            if (l.beard >= 0) Draw(p, "beard_" + l.beard, hair);
            Draw(p, (l.mouthName ?? "mouth_" + l.mouth) + (mode == FaceMode.Talk ? "_talk" : ""), White);
            Draw(p, "eyes_" + l.eyes + (mode == FaceMode.Blink ? "_closed" : ""), redEyes ? C(255, 190, 182) : White);
            if (mode != FaceMode.Blink) Draw(p, "iris_" + l.eyes, Irises[l.iris]);
            Draw(p, "nose_" + l.nose, skin);
            if (mask >= 0) Draw(p, "mask_" + mask + (maskDown ? "_down" : ""), White, mode == FaceMode.Talk && !maskDown ? 1 : 0);
            Draw(p, "brows_" + l.brows, hair);
            Draw(p, "hair_" + l.hair, hair);
            if (l.mark >= 0 && l.mark < 4) Draw(p, "mark_" + l.mark, White);
            if (l.glasses >= 0) Draw(p, "glasses_" + l.glasses, White);
            if (l.extra != null) Draw(p, l.extra, White);
            if (earpiece) Draw(p, "earpiece", White);
            return p;
        }

        static Texture2D Make(Color32[] px, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply(false);
            return t;
        }

        public static Texture2D Bust(Look l, FaceMode mode, bool earpiece, bool redEyes = false, int mask = -1, bool maskDown = false) { return Make(Compose(l, mode, earpiece, redEyes, mask, maskDown), W, H); }

        const int CloseW = 100, CloseH = 56;

        /// <summary>Глаза крупно: та же форма, радужка, брови, шрам, веснушки и очки, что на лице.</summary>
        public static Texture2D CloseEyes(Look l, EyesState state)
        {
            var p = new Color32[CloseW * CloseH]; var skin = Skins[l.skin]; string k = l.eyes.ToString();
            Draw(p, "ce_skin_" + k, skin);
            Draw(p, "ce_white_" + k + (state == EyesState.Red ? "_red" : "_ok"), White);
            Draw(p, "ce_iris_" + k, Irises[l.iris]);
            Draw(p, "ce_pupil_" + k + (state == EyesState.Odd ? "_1" : "_0"), White);
            if (l.eyes == 1) Draw(p, "ce_lid_1", skin);
            if (l.eyes == 2) Draw(p, "ce_bags_2", White);
            if (l.eyes == 4) Draw(p, "ce_lash_4", White);
            Draw(p, "ce_brow_" + l.brows, Hairs[l.hairColor]);
            if (l.mark == 4) Draw(p, "ce_freckles", White);
            if (l.mark == 3) Draw(p, "ce_scar", White);
            if (l.glasses >= 0) Draw(p, "ce_glasses_" + l.glasses, White);
            return Make(p, CloseW, CloseH);
        }

        /// <summary>Зубы крупно: губы под цвет кожи или с помадой, усы и щетина как на лице.</summary>
        public static Texture2D CloseTeeth(Look l, TeethState state)
        {
            var p = new Color32[CloseW * CloseH]; var skin = Skins[l.skin];
            Draw(p, "ct_skin", skin);
            Draw(p, "ct_lips", l.mouth == 4 ? C(186, 78, 84) : new Color32((byte)(skin.r * .82f), (byte)(skin.g * .6f), (byte)(skin.b * .66f), 255));
            Draw(p, "ct_teeth_" + state.ToString().ToLowerInvariant(), White);
            if (l.beard >= 0) Draw(p, "ct_beard_" + l.beard, Hairs[l.hairColor]);
            return Make(p, CloseW, CloseH);
        }

        /// <summary>Рука крупно, в цвет кожи студента. Меняются только телесные пиксели.</summary>
        public static Texture2D Closeup(string name, int skin)
        {
            var t = Resources.Load<Texture2D>("Art/" + name); var px = t.GetPixels32(); var k = Skins[skin];
            for (int i = 0; i < px.Length; i++)
            {
                var p = px[i]; int rb = p.r - p.b, rg = p.r - p.g;
                if (p.r < 95 || rb < 38 || rb > 95 || rg < 18 || rg > 64) continue;
                px[i] = new Color32((byte)Mathf.Min(255, p.r * k.r / 232), (byte)Mathf.Min(255, p.g * k.g / 184), (byte)Mathf.Min(255, p.b * k.b / 150), 255);
            }
            return Make(px, t.width, t.height);
        }

        /// <summary>Фото на документ: кадрирование, выцветший фон и цвета.</summary>
        public static Texture2D Photo(Look l)
        {
            var src = Compose(l, FaceMode.Idle, false);
            var px = new Color32[PhotoW * PhotoH];
            int bottom = H - PhotoTop - PhotoH;
            for (int y = 0; y < PhotoH; y++)
                for (int x = 0; x < PhotoW; x++)
                {
                    var s = src[(y + bottom) * W + x + PhotoX];
                    if (s.a < 128) s = C(158, 176, 186);
                    float g = s.r * .3f + s.g * .59f + s.b * .11f;
                    px[y * PhotoW + x] = new Color32((byte)Mathf.Lerp(g + 10, s.r, .72f), (byte)Mathf.Lerp(g + 6, s.g, .72f), (byte)Mathf.Lerp(g, s.b, .72f), 255);
                }
            return Make(px, PhotoW, PhotoH);
        }
    }
}
