using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Zachetku
{
    /// <summary>Маленький конструктор интерфейса. Координаты в пикселях макета 1920x1080 от левого верхнего угла родителя.</summary>
    public static class Ui
    {
        public static readonly Color Ink = Hex(0x2a2420), Paper = Hex(0xe8dfc4), Lamp = Hex(0xecc670), Green = Hex(0x5f9a5a), Red = Hex(0xb8483e), Blue = Hex(0x5a7ba6), Steel = Hex(0x8f9a90), Dim = Hex(0x9aa294);
        static Font mono, serif, hand;
#if UNITY_WEBGL || WEB_FONTS
        // в браузере нет шрифтов системы: свои лежат в Resources/Fonts и подогнаны под размеры Consolas и Times
        public static Font Mono { get { return mono ? mono : mono = Resources.Load<Font>("Fonts/JetBrainsMono-Regular"); } }
        public static Font Serif { get { return serif ? serif : serif = Resources.Load<Font>("Fonts/NotoSerif-Regular"); } }
        public static Font Hand { get { return hand ? hand : hand = Resources.Load<Font>("Fonts/NotoSerif-Italic"); } }
        static int Size(Font f, int size) { return Mathf.RoundToInt(size * (f == mono ? .917f : f == serif ? .835f : 1)); }
        const VerticalWrapMode Tall = VerticalWrapMode.Overflow;   // строка чуть выше, чем у Consolas: иначе надписи в тесных рамках пропадают
        static float Spacing(Font f) { return f == mono ? .97f : f == serif ? 1.17f : 1.1f; }
#else
        public static Font Mono { get { return mono ? mono : mono = Os("Consolas", "Menlo", "DejaVu Sans Mono", "Courier New", "Arial"); } }
        public static Font Serif { get { return serif ? serif : serif = Os("Times New Roman", "Times", "DejaVu Serif", "Arial"); } }
        public static Font Hand { get { return hand ? hand : hand = Os("Segoe Print", "Comic Sans MS", "Chalkboard", "Arial"); } }
        static Font Os(params string[] names) { return Font.CreateDynamicFontFromOSFont(names, 20); }
        static int Size(Font f, int size) { return size; }
        const VerticalWrapMode Tall = VerticalWrapMode.Truncate;
        static float Spacing(Font f) { return 1; }
#endif

        public static Color Hex(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }
        public static Sprite Sprite(string name)
        {
            var s = Resources.Load<Sprite>("Art/" + name);
            if (s == null) Debug.LogError("Нет спрайта Art/" + name);
            return s;
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
            return r;
        }
        /// <summary>Переносит точку вращения и масштаба в центр, не сдвигая объект.</summary>
        public static T Centered<T>(T c) where T : Component
        {
            var r = (RectTransform)c.transform;
            var d = r.sizeDelta; r.pivot = new Vector2(.5f, .5f); r.anchoredPosition += new Vector2(d.x / 2, -d.y / 2);
            return c;
        }

        public static Image Img(Transform parent, string sprite, float x, float y, float w, float h, Color? color = null, bool raycast = false)
        {
            var i = Rect(parent, sprite ?? "fill", x, y, w, h).gameObject.AddComponent<Image>();
            if (sprite != null)
            {
                i.sprite = Sprite(sprite);
                if (i.sprite != null && i.sprite.border != Vector4.zero) i.type = Image.Type.Sliced;
            }
            i.color = color ?? Color.white; i.raycastTarget = raycast;
            return i;
        }
        /// <summary>Страница 1920x1080 посередине экрана с фоном на весь экран. Фон ловит щелчки.</summary>
        public static RectTransform Page(Transform parent, Color back)
        {
            var p = Stretch.Add(Rect(parent, "Page", 0, 0, 1920, 1080), Stretch.Mode.Page); Fill(p, back, true); return p;
        }
        public static Image Fill(Transform parent, Color color, bool raycast = false, string sprite = null) { return Stretch.Add(Img(parent, sprite, 0, 0, 1920, 1080, color, raycast), Stretch.Mode.Fill); }
        public static RawImage Raw(Transform parent, string name, Texture tex, float x, float y, float w, float h)
        {
            var i = Rect(parent, name, x, y, w, h).gameObject.AddComponent<RawImage>();
            i.texture = tex; i.raycastTarget = false; return i;
        }
        public static Text Txt(Transform parent, string s, float x, float y, float w, float h, int size, Color color, TextAnchor a = TextAnchor.UpperLeft, Font font = null, FontStyle style = FontStyle.Normal)
        {
            var t = Rect(parent, "text", x, y, w, h).gameObject.AddComponent<Text>();
            t.font = font ? font : Mono; t.fontSize = Size(t.font, size); t.lineSpacing = Spacing(t.font); t.color = color; t.alignment = a; t.text = s; t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = Tall; t.raycastTarget = false; t.supportRichText = true;
            return t;
        }
        /// <summary>Текст, который ужимается, если не влез.</summary>
        public static Text Fit(Text t, int min) { t.resizeTextForBestFit = true; t.verticalOverflow = VerticalWrapMode.Truncate; t.resizeTextMinSize = Mathf.Min(min, t.fontSize); t.resizeTextMaxSize = t.fontSize; return t; }

        public static Button Btn(Transform parent, string label, float x, float y, float w, float h, Color color, Action click, int size = 22, Color? ink = null)
        {
            var i = Img(parent, "ui_button", x, y, w, h, color, true);
            var b = i.gameObject.AddComponent<Button>();
            var c = b.colors; c.normalColor = Hex(0xe6e6e6); c.highlightedColor = Color.white; c.selectedColor = c.normalColor; c.pressedColor = Hex(0xa0a0a0); c.disabledColor = new Color(.45f, .45f, .45f, 1); c.fadeDuration = .05f; b.colors = c;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            Fit(Txt(i.transform, label, 10, 5, w - 20, h - 12, size, ink ?? Ink, TextAnchor.MiddleCenter, null, FontStyle.Bold), 12);
            b.onClick.AddListener(() => { Sfx.Play("click"); click(); });
            return b;
        }
        public static Text Label(Button b) { return b.GetComponentInChildren<Text>(); }

        /// <summary>Текст постоянного размера: что не влезло, прокручивается колесом мыши над host или полосой справа.</summary>
        public static ScrollText Scroll(RectTransform host, float x, float y, float w, float h, int size, Color color, Font font)
        {
            var view = Rect(host, "View", x, y, w - 24, h); view.gameObject.AddComponent<RectMask2D>();
            var s = host.gameObject.AddComponent<ScrollText>();
            s.view = view; s.at = new Vector2(x, y);
            s.text = Txt(view, "", 0, 0, w - 24, h, size, color, TextAnchor.UpperLeft, font); s.height = h;
            var track = Img(host, null, x + w - 14, y, 14, h, new Color(.2f, .13f, .08f, .3f), true);
            var handle = Img(track.transform, null, 0, 0, 0, 0, Hex(0x6b4a34), true);
            s.bar = track.gameObject.AddComponent<Scrollbar>(); s.bar.direction = Scrollbar.Direction.TopToBottom; s.bar.targetGraphic = handle; s.bar.handleRect = handle.rectTransform;
            handle.rectTransform.sizeDelta = handle.rectTransform.anchoredPosition = Vector2.zero;
            var nav = s.bar.navigation; nav.mode = Navigation.Mode.None; s.bar.navigation = nav;
            s.bar.onValueChanged.AddListener(s.Dragged);
            return s;
        }
    }

    /// <summary>Прокручиваемый текст. Создаётся через Ui.Scroll.</summary>
    public class ScrollText : MonoBehaviour, IScrollHandler
    {
        public Text text; public Scrollbar bar; public float height; public bool keys;
        float pos, max; int size; internal RectTransform view; internal Vector2 at;
        public void Resize(float w, float h)
        {
            height = h; view.anchoredPosition = new Vector2(at.x, -at.y); view.sizeDelta = new Vector2(w - 24, h); text.rectTransform.sizeDelta = new Vector2(w - 24, h);
            var track = (RectTransform)bar.transform; track.anchoredPosition = new Vector2(at.x + w - 14, -at.y); track.sizeDelta = new Vector2(14, h);
            if (size > 0) Set(text.text, true);
        }
        public float Max { get { return max; } }
        public float Position { get { return pos; } }

        /// <summary>keep — остаться на том же месте, end — показать конец.</summary>
        public void Set(string t, bool keep = false, bool end = false)
        {
            text.text = t; if (size == 0) size = text.fontSize;
            // чуть мельче, если так влезет целиком; иначе обычный размер и прокрутка
            for (text.fontSize = size; text.fontSize > size * .9f && text.preferredHeight + 4 > height; ) text.fontSize--;
            if (text.preferredHeight + 4 > height) text.fontSize = size;
            float full = text.preferredHeight + 4; max = Mathf.Max(0, full - height); if (max < 6) max = 0;
            text.rectTransform.sizeDelta = new Vector2(text.rectTransform.sizeDelta.x, Mathf.Max(full, height));
            bar.gameObject.SetActive(max > 0); bar.size = height / Mathf.Max(full, height);
            Move(end ? max : keep ? pos : 0);
        }
        void Move(float to)
        {
            pos = Mathf.Clamp(to, 0, max); text.rectTransform.anchoredPosition = new Vector2(0, Mathf.Round(pos));
            bar.SetValueWithoutNotify(max > 0 ? pos / max : 0);
        }
        public void Dragged(float v) { Move(v * max); }
        public void OnScroll(PointerEventData e) { Move(pos - e.scrollDelta.y * 70); }
        void Update()
        {
            if (!keys || max <= 0 || Time.timeScale == 0) return;
            if (Input.GetKeyDown(KeyCode.PageDown)) Move(pos + height * .8f); if (Input.GetKeyDown(KeyCode.PageUp)) Move(pos - height * .8f);
        }
    }

    /// <summary>Документ на столе: можно таскать мышью, клик поднимает наверх.</summary>
    public class DragDoc : MonoBehaviour, IDragHandler, IPointerDownHandler, IBeginDragHandler
    {
        RectTransform r, area; Vector2 grab;
        void Awake() { r = (RectTransform)transform; area = (RectTransform)transform.parent; }
        bool Local(PointerEventData e, out Vector2 p) { return RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out p); }
        public void OnPointerDown(PointerEventData e) { transform.SetAsLastSibling(); }
        public void OnBeginDrag(PointerEventData e) { Vector2 p; if (Local(e, out p)) grab = r.anchoredPosition - p; Sfx.Play("paper"); }
        public void OnDrag(PointerEventData e)
        {
            Vector2 p; if (!Local(e, out p)) return;
            p += grab;
            p.x = Mathf.Clamp(p.x, -r.sizeDelta.x * .5f, area.rect.width - r.sizeDelta.x * .5f);
            p.y = Mathf.Clamp(p.y, -area.rect.height + 60, 0);
            r.anchoredPosition = p;
        }
    }
}
