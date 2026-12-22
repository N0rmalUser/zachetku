using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zachetku
{
    /// <summary>Все звуки синтезируются при запуске, аудиофайлов в проекте нет.</summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 22050;
        static Sfx me;
        AudioSource one, music;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly System.Random rnd = new System.Random(7);
        public static float Volume = .8f;

        public static void Init(GameObject host)
        {
            me = host.AddComponent<Sfx>();
            me.one = host.AddComponent<AudioSource>(); me.music = host.AddComponent<AudioSource>();
            me.Build();
        }
        public static void Play(string name, float volume = 1, float pitch = 1)
        {
            AudioClip c;
            if (me == null || !me.clips.TryGetValue(name, out c)) return;
            me.one.pitch = pitch; me.one.PlayOneShot(c, volume * Volume);
        }
        public static void Music(bool on) { Loop(on ? "music" : null, .22f); }
        /// <summary>Фоновая дорожка: music на титуле, ambient (часы и метель) на смене. null — тишина.</summary>
        public static void Loop(string name, float volume)
        {
            if (me == null) return;
            var c = name != null ? me.clips[name] : null;
            if (c == null) { me.music.Stop(); me.music.clip = null; return; }
            if (me.music.clip == c && me.music.isPlaying) return;
            me.music.clip = c; me.music.loop = true; me.music.volume = volume * Volume; me.music.Play();
        }

        float N() { return (float)rnd.NextDouble() * 2 - 1; }
        static float Sin(float f, float t) { return Mathf.Sin(2 * Mathf.PI * f * t); }
        static float Sq(float f, float t) { return Sin(f, t) > 0 ? 1 : -1; }
        void Add(string name, float len, Func<float, float> f)
        {
            var d = new float[(int)(len * Rate)];
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)Rate) * Mathf.Min(1, (d.Length - i) / 200f), -1, 1);
            var c = AudioClip.Create(name, d.Length, 1, Rate, false); c.SetData(d, 0); clips[name] = c;
        }
        void Build()
        {
            float lp = 0;
            Func<float, float> soft = k => { lp += (N() - lp) * k; return lp; };
            Add("click", .05f, t => Sq(900 - t * 6000, t) * .18f * Mathf.Exp(-t * 60));
            Add("paper", .22f, t => soft(.55f) * .5f * Mathf.Exp(-t * 12) * (1 + .6f * Sin(31, t)));
            Add("stamp", .35f, t => (Sin(85 - t * 90, t) * .9f + soft(.3f) * .8f * Mathf.Exp(-t * 40)) * Mathf.Exp(-t * 14));
            Add("talk", .05f, t => Sq(210, t) * .12f * Mathf.Exp(-t * 30));
            Add("steps", .7f, t => soft(.12f) * 1.6f * Mathf.Exp(-(t % .23f) * 40));
            Add("bad", .5f, t => (Sq(150, t) + Sq(112, t)) * .13f * Mathf.Exp(-t * 3));
            Add("good", .4f, t => Sin(t < .12f ? 660 : 990, t) * .3f * Mathf.Exp(-(t % .12f) * 6));
            Add("coin", .3f, t => Sq(t < .07f ? 988 : 1319, t) * .12f * Mathf.Exp(-t * 9));
            Add("ring", .9f, t => Sin(t % .06f < .03f ? 1250 : 1560, t) * .3f * (t < .75f ? 1 : 0));
            Add("splat", .28f, t => soft(.18f) * 1.7f * Mathf.Exp(-t * 16) + Sin(170 - t * 400, t) * .3f * Mathf.Exp(-t * 20));
            Add("swing", .16f, t => soft(.12f + t * 2) * .6f * Mathf.Sin(Mathf.PI * t / .16f));
            Add("slap", .3f, t => soft(.8f) * 1.1f * Mathf.Exp(-t * 55) + soft(.15f) * 1.5f * Mathf.Exp(-t * 15) + Sin(140 - t * 260, t) * .4f * Mathf.Exp(-t * 22));
            Add("mew", .6f, t => Sin(520 + 260 * Mathf.Sin(t * 5.2f), t) * .28f * Mathf.Sin(Mathf.PI * t / .6f));
            Add("purr", .8f, t => soft(.06f) * 2.4f * (.5f + .5f * Sin(24, t)) * Mathf.Sin(Mathf.PI * t / .8f));
            Add("alarm", 1.4f, t => Sq(t % .5f < .25f ? 740 : 590, t) * .13f);
            Add("power", .8f, t => Sq(Mathf.Max(20, 120 - t * 130), t) * .16f * (1 - t / .8f));
            Add("scan", 1.4f, t => Sin(700 + 500 * Mathf.PingPong(t * 3, 1), t) * .1f);
            Add("furry", 1.1f, t => { float[] n = { 392, 494, 587, 494, 659, 587 }; return Sq(n[Mathf.Min(5, (int)(t / .18f))], t) * .12f * Mathf.Exp(-(t % .18f) * 7); });
            Add("dread", 1.6f, t => (Sin(55, t) + Sin(58.3f, t) + soft(.02f) * 2) * .3f * Mathf.Sin(Mathf.PI * t / 1.6f));
            Add("whisper", 1.5f, t => soft(.5f + .3f * Sin(3.1f, t)) * .5f * Mathf.Sin(Mathf.PI * t / 1.5f) * (.45f + .55f * Mathf.Abs(Sin(4.7f, t) * Sin(2.3f, t))));
            Add("breath", 1.8f, t => soft(.16f) * .9f * Mathf.Abs(Mathf.Sin(Mathf.PI * t / .9f)) * (t < .9f ? .7f : 1));
            Add("heart", .5f, t => (Sin(58 - t * 20, t) * Mathf.Exp(-t * 22) + (t > .2f ? .7f * Sin(50, t) * Mathf.Exp(-(t - .2f) * 24) : 0)) * .8f);
            Add("knock", .7f, t => (Sin(150, t) * .6f + soft(.4f) * .8f) * Mathf.Exp(-(t % .24f) * 38) * (t < .72f ? 1 : 0));
            Add("buzz", .7f, t => (Sq(100, t) * .05f + soft(.7f) * .12f) * (Sin(9, t) > 0 ? 1 : .15f) * (1 - t / .7f));
            Add("screech", .8f, t => (Sq(640 + 900 * t + 60 * Sin(31, t), t) + Sq(711 + 870 * t, t) + soft(.8f) * 2) * .12f * Mathf.Min(1, t * 40) * Mathf.Exp(-t * 2.6f));
            Add("gloom", 8, t => soft(.012f + .008f * Sin(.125f, t)) * 1.1f + (Sin(55, t) + Sin(55.5f, t)) * .07f + Sin(82.5f, t) * .04f * (.5f + .5f * Sin(.25f, t)) + Sin((int)t % 2 == 0 ? 2100 : 1750, t) * .05f * Mathf.Exp(-(t % 1f) * 90));
            Add("ambient", 8, t => soft(.012f + .008f * Sin(.125f, t)) * 1.1f + Sin((int)t % 2 == 0 ? 2100 : 1750, t) * .05f * Mathf.Exp(-(t % 1f) * 90));
            float[] bass = { 110, 110, 87.31f, 82.41f }; float[] mel = { 440, 523.25f, 659.25f, 523.25f, 440, 0, 415.3f, 0 };
            Add("music", 19.2f, t => {
                int bar = (int)(t / 4.8f) % 4; float b = t % 4.8f, m = t % .6f; float f = mel[(int)(b / .6f) % 8] * (bar == 2 ? .7937f : bar == 3 ? .75f : 1);
                return Sin(bass[bar], t) * .35f * Mathf.Exp(-(t % 1.2f) * 1.6f) + (f > 0 ? (Sin(f, t) + .4f * Sin(f * 2, t)) * .16f * Mathf.Exp(-m * 5) : 0) + soft(.03f) * .12f; });
        }
    }
}
