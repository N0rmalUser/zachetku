using UnityEngine;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>
    /// Форма экрана. Макет нарисован для 1920x1080, а всё, что у монитора больше, раздаётся: сверху потолок аудитории, снизу пульт повыше,
    /// справа стол шире. Координаты внутри макета от этого не меняются. Шире 2600 и выше 1536 экран не растягивается, остаются поля.
    /// </summary>
    public static class Layout
    {
        public const float BaseW = 1920, BaseH = 1080, MaxW = 2600, MaxH = 1536;
        public static float W = BaseW, H = BaseH, Top, Bottom;
        public static int Version = 1;
        public static float Wide { get { return W - BaseW; } }
        public static float Tall { get { return H - BaseH; } }

        /// <summary>true, если форма экрана изменилась.</summary>
        public static bool Measure(Vector2 canvas)
        {
            float w = Mathf.Clamp(Mathf.Round(canvas.x), BaseW, MaxW), h = Mathf.Clamp(Mathf.Round(canvas.y), BaseH, MaxH);
            if (w == W && h == H) return false;
            W = w; H = h; Top = Tall <= 160 ? Tall : Mathf.Min(240, 160 + (Tall - 160) * .3f); Bottom = Tall - Top; Version++; return true;
        }
    }

    /// <summary>Держит элемент по форме экрана, в том числе когда окно меняют на ходу.</summary>
    public class Stretch : MonoBehaviour
    {
        /// <summary>Page — страница 1920x1080 посередине; Fill — на весь экран; Cover — картинка на весь экран без искажений; Bottom — прижат к низу экрана.</summary>
        public enum Mode { Page, Fill, Cover, Bottom }
        Mode mode; bool inPage; Vector2 home; int version;

        public static T Add<T>(T c, Mode mode) where T : Component
        {
            var s = c.gameObject.AddComponent<Stretch>(); s.mode = mode; s.home = ((RectTransform)c.transform).anchoredPosition;
            for (var p = c.transform.parent; p && !s.inPage; p = p.parent) { var up = p.GetComponent<Stretch>(); s.inPage = up && up.mode == Mode.Page; }
            s.Apply(); return c;
        }
        void LateUpdate() { if (version != Layout.Version) Apply(); }
        void Apply()
        {
            version = Layout.Version; var r = (RectTransform)transform; float x = Layout.Wide / 2, y = Layout.Tall / 2;
            switch (mode)
            {
                case Mode.Page: if (!inPage) r.anchoredPosition = new Vector2(x, Layout.Top - y); break;
                case Mode.Fill: r.sizeDelta = new Vector2(Layout.W, Layout.H); r.anchoredPosition = inPage ? new Vector2(-x, y) : new Vector2(0, Layout.Top); break;
                case Mode.Cover: r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = new Vector2(Layout.BaseW / 2, -Layout.BaseH / 2); float k = Mathf.Max(Layout.W / Layout.BaseW, Layout.H / Layout.BaseH); r.localScale = new Vector3(k, k, 1); break;
                case Mode.Bottom: r.anchoredPosition = home + new Vector2(0, -y); break;
            }
        }
    }
}
