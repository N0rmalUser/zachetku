using System.Runtime.InteropServices;

namespace Zachetku
{
    /// <summary>Чем игра на сайте отличается от обычной: закрыть её нельзя, а на весь экран разворачивает сам браузер.</summary>
    public static class Web
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public static readonly bool On = true;
        [DllImport("__Internal")] static extern void ZachetkuFullscreen();
        public static void Fullscreen() { ZachetkuFullscreen(); }
#else
        public static readonly bool On = false;
        public static void Fullscreen() { }
#endif
    }
}
