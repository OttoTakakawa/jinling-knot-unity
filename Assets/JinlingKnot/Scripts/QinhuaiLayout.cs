using UnityEngine;
using UnityEngine.UI;

namespace JinlingKnot
{
    // Positions in the 1600 x 900 artboard are measured from the upper left.
    internal static class QinhuaiLayout
    {
        public static readonly Color Ink = new Color32(18, 62, 84, 255);
        public static readonly Color Paper = new Color32(255, 248, 225, 255);
        public static readonly Color Gold = new Color32(255, 220, 138, 255);
        public static readonly Vector2 TopLeft = new Vector2(0, 1);
        public static readonly Vector2 Middle = new Vector2(.5f, .5f);
        static Font body, display;
        internal static Font Body => body ? body : (body = Resources.Load<Font>("NotoSansCJKsc-Regular"));
        internal static Font Display => display ? display : (display = Resources.Load<Font>("QinhuaiSerif"));

        internal static GameObject NewCanvas(string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas),
                                      typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(1600, 900);
            return root;
        }

        internal static RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = TopLeft;
            rect.pivot = Middle;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + w/2, -y - h/2);
            return rect;
        }

        internal static void Anchor(RectTransform rect, Vector2 anchor, float x, float y)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = new Vector2(x, y);
        }

        internal static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal static Text Label(Transform parent, string name, string value, int size, Color color,
            float x, float y, float width, float height, bool serif = false)
        {
            var text = Place(parent, name, x, y, width, height).gameObject.AddComponent<Text>();
            text.font = serif ? Display : Body;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.color = color;
            text.text = value;
            return text;
        }

        internal static Button Action(Transform parent, string name, float x, float y, float w, float h)
        {
            var region = Place(parent, name, x, y, w, h).gameObject;
            var hit = region.AddComponent<Image>();
            hit.color = Color.clear;
            var button = region.AddComponent<Button>();
            button.targetGraphic = hit;
            return button;
        }

        internal static QinhuaiSymbol Symbol(Transform parent, QinhuaiSymbol.Symbol kind, Color color,
            float x, float y, float w, float h)
        {
            var graphic = Place(parent, kind.ToString(), x, y, w, h).gameObject.AddComponent<QinhuaiSymbol>();
            graphic.Kind = kind;
            graphic.color = color;
            graphic.raycastTarget = false;
            return graphic;
        }

        internal static QinhuaiWash Wash(Transform parent, QinhuaiWash.Style kind, Color color,
            float x, float y, float w, float h)
        {
            var wash = Place(parent, kind.ToString(), x, y, w, h).gameObject.AddComponent<QinhuaiWash>();
            wash.Kind = kind;
            wash.color = color;
            wash.raycastTarget = false;
            return wash;
        }

        internal static Image Solid(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            var image = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
