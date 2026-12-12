using UnityEngine;
using UnityEngine.UI;

namespace JinlingKnot
{
    public sealed class LevelSelection : MonoBehaviour
    {
        public Button enter, demo, back;
        static readonly Color Paper = new Color32(255, 250, 225, 255);
        static readonly Color Gold = new Color32(255, 224, 159, 255);
        static readonly Color Mist = new Color32(195, 222, 235, 255);
        static readonly Color Hairline = new Color32(203, 239, 241, 46);
        readonly Text[] records = new Text[KnotLevels.Count];
        KnotGame game;
        KnotUI ui;
        RectTransform layout;
        Font font;
        Texture2D wash;
        Text mode, hint;
        bool auto;

        static RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        Text Label(Transform parent, string value, int size, float x, float y, float w, float h, Color colour)
        {
            var text = Place(parent, value, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = colour;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        void Rule(float x, float y, float w, float h)
        {
            var line = Place(layout, "Divider", x, y, w, h).gameObject.AddComponent<Image>();
            line.color = Hairline;
            line.raycastTarget = false;
        }

        static Button Action(RectTransform area, Graphic target, UnityEngine.Events.UnityAction callback)
        {
            var hit = area.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = area.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            button.onClick.AddListener(callback);
            area.gameObject.AddComponent<ButtonMotion>();
            return button;
        }

        void CreateBackground()
        {
            // A small, one-off wash fills the canvas even outside the 16:9 layout.
            var bg = Place(transform, "Qinhuai water", 0, 0, 0, 0);
            bg.anchorMin = Vector2.zero;
            bg.anchorMax = Vector2.one;
            bg.offsetMin = bg.offsetMax = Vector2.zero;
            var image = bg.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            const int w = 128, h = 72;
            wash = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Qinhuai wash", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[w * h];
            Color deep = new Color32(23, 55, 90, 255), lake = new Color32(30, 101, 129, 255);
            Color light = new Color32(72, 153, 157, 255);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float v = y / (h - 1f), u = x / (w - 1f) - .56f;
                pixels[y * w + x] = Color.Lerp(Color.Lerp(deep, lake, v), light, v * v * (1 - 3 * u * u));
            }
            wash.SetPixels32(pixels);
            wash.Apply(false, true);
            image.texture = wash;
        }

        public void Initialize(GameObject menu, GameObject hud, KnotUI owner, KnotGame current)
        {
            game = current;
            ui = owner;
            font = menu.GetComponentInChildren<Text>(true).font;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1672, 941);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            CreateBackground();
            layout = Place(transform, "Level layout", 0, 0, 1672, 941);
            layout.anchorMin = layout.anchorMax = new Vector2(.5f, .5f);
            layout.anchoredPosition = Vector2.zero;

            Label(layout, "选择绳结", 44, 536, 35, 600, 74, Paper);
            var previous = Place(layout, "Back", 54, 36, 162, 68);
            back = Action(previous, Label(previous, "←  返回", 25, 0, 0, 162, 68, Paper),
                () => ui.Transition(() => ui.ShowLevels(false), false));
            var toggle = Place(layout, "Toggle auto play", 1350, 36, 268, 68);
            mode = Label(toggle, "自动演示", 24, 0, 0, 268, 68, Gold);
            demo = Action(toggle, mode, () =>
            {
                if (ui.IsTransitioning) return;
                game.ToggleAutoPlay();
                RefreshMode();
            });

            Rule(98, 137, 1476, 1);
            Rule(98, 485, 1476, 1);
            Rule(98, 833, 1476, 1);
            for (int column = 1; column < 4; column++) Rule(98 + column * 369, 166, 1, 638);
            for (int level = 1; level <= KnotLevels.Count; level++) AddLevel(level);
            hint = Label(layout, "Mode hint", 21, 90, 854, 1492, 50, Mist);
            RefreshRecord();
        }

        void AddLevel(int level)
        {
            int index = level - 1;
            var tile = Place(layout, "Knot slot " + level, 109 + index % 4 * 369, 147 + index / 4 * 348, 347, 328);
            var route = new KnotRoute(KnotLevels.RouteName(level), true);
            var shape = Place(tile, "Actual knot silhouette", 65, 0, 217, 207).gameObject.AddComponent<KnotSilhouette>();
            shape.raycastTarget = false;
            shape.SetRoute(route);
            var title = Label(tile, $"{level:00}   {KnotLevels.Title(level)}", 29, 0, 207, 347, 48, Paper);
            var data = route.data;
            Label(tile, $"{Mathf.RoundToInt(data.endTime)} 秒   ·   {data.turns.Length} 弯   {data.crossings.Length} 穿",
                20, 0, 256, 347, 30, Mist);
            records[index] = Label(tile, "Best score", 19, 0, 288, 347, 30, Gold);
            var button = Action(tile, title, () => ui.Transition(() =>
            {
                game.SelectLevel(level);
                ui.ShowLevels(false);
                game.StartGame(false);
            }));
            if (level == 1) enter = button;
        }

        void RefreshMode()
        {
            auto = game.AutoPlayEnabled;
            mode.text = auto ? "自动演示   开" : "自动演示   关";
            hint.text = auto ? "选择绳结即可观看演示，演示不计入最佳成绩" : "选择绳结开始织结，手动完成后记录最佳成绩";
        }

        public void RefreshRecord()
        {
            for (int i = 0; i < records.Length; i++)
            {
                string key = KnotLevels.SaveKey(i + 1);
                records[i].text = PlayerPrefs.GetInt(key + "Complete", 0) == 1
                    ? $"最佳  {PlayerPrefs.GetInt(key + "Best", 0)} 分" : "";
            }
            RefreshMode();
        }

        void Update()
        {
            // D can toggle autoplay even when the pointer is outside the control.
            if (auto != game.AutoPlayEnabled) RefreshMode();
        }

        void OnDestroy()
        {
            if (wash) Destroy(wash);
        }
    }
}
