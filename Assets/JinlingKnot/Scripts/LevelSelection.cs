using UnityEngine;
using UnityEngine.UI;
using static JinlingKnot.QinhuaiLayout;
using Glyph = JinlingKnot.QinhuaiSymbol.Symbol;

namespace JinlingKnot
{
    public sealed class LevelSelection : MonoBehaviour
    {
        // Leave the boat clear of the widest silhouette at the waterline.
        const float CentreX = 835;
        static readonly Color Ochre = new Color32(158, 84, 25, 255);
        static readonly Color Muted = new Color32(73, 107, 115, 255);
        static readonly Color Rule = new Color32(18, 62, 84, 56);

        sealed class Entry
        {
            public Button button;
            public Text number, title;
            public KnotSilhouette knot;
            public string details;
        }

        readonly Entry[] entries = new Entry[KnotLevels.Count];
        internal Button Slot(int level) => entries[level - 1].button;
        internal Button Begin { get; private set; }
        internal int Selected { get; private set; }
        internal int ProjectedCrossings => entries[Selected - 1].knot.ProjectedCrossings;
        internal Button demo, back;
        KnotGame game;
        KnotUI ui;
        RectTransform layout, marker;
        Text chapter, details, record, beginLabel;
        QinhuaiSymbol toggle;
        bool auto;

        internal void Initialize(KnotUI owner, KnotGame current)
        {
            game = current;
            ui = owner;
            GetComponent<Canvas>().sortingOrder = 25;
            CreateBackground();
            layout = Place(transform, "Knot book", 0, 0, 1600, 900);
            Anchor(layout, Middle, 0, 0);

            back = Action(layout, "Back", 38, 23, 146, 68);
            Symbol(back.transform, Glyph.Back, Ink, 15, 15, 41, 38);
            Label(back.transform, "Back label", "返回", 22, Ink, 62, 5, 69, 56);
            back.onClick.AddListener(() => ui.Transition(() => ui.ShowLevels(false), false));
            Label(layout, "Index heading", "绳 结 谱", 44, Ink, 54, 102, 240, 76, true)
                .alignment = TextAnchor.MiddleLeft;
            Solid(layout, "Top rule", Rule, 56, 197, 257, 1.5f);

            float pitch = 572f / entries.Length;
            for (int i = 0; i < entries.Length; i++) AddEntry(i + 1, 210 + pitch * i, pitch - 2);
            marker = Place(layout, "Selected", 0, 0, 323, 40);
            Solid(marker, "Lead", Ochre, 0, 19, 38, 2);
            Symbol(marker, Glyph.Dot, Ochre, 34, 16, 8, 8);
            Symbol(marker, Glyph.Next, Ochre, 273, 1, 40, 38);

            Solid(layout, "Bottom rule", Rule, 56, 797, 257, 1.5f);
            demo = Action(layout, "Auto play", 43, 808, 285, 72);
            Label(demo.transform, "Mode", "自动演示", 22, Ink, 15, 7, 156, 56)
                .alignment = TextAnchor.MiddleLeft;
            toggle = Symbol(demo.transform, Glyph.SwitchOff, Ink, 213, 22, 54, 30);
            demo.onClick.AddListener(() =>
            {
                if (ui.IsTransitioning) return;
                game.ToggleAutoPlay();
                RefreshMode();
            });

            chapter = Label(layout, "Chapter", "", 68, Ink, CentreX - 320, 68, 640, 104, true);
            details = Label(layout, "Rhythm", "", 22, Ink, CentreX - 320, 175, 640, 52);
            record = Label(layout, "Record", "", 21, Paper, CentreX - 320, 697, 640, 50);
            Begin = Action(layout, "Begin", CentreX - 154, 754, 308, 104);
            beginLabel = Label(Begin.transform, "Begin label", "", 38, Paper, 22, 3, 180, 78, true);
            Symbol(Begin.transform, Glyph.Next, Gold, 222, 14, 68, 58);
            Solid(Begin.transform, "Underline", new Color32(255, 246, 212, 154), 28, 86, 253, 1.5f);
            Begin.onClick.AddListener(StartSelected);
        }

        void CreateBackground()
        {
            var view = Place(transform, "River frame", 0, 0, 0, 0);
            Fill(view);
            view.anchoredPosition = new Vector2(152, 0);
            var river = Place(view, "Riverbank", 0, 0, 1600, 900);
            Anchor(river, Middle, 0, 0);
            var image = river.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("QinhuaiRiver");
            image.raycastTarget = false;
            var fit = river.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 16f / 9f;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            // Anchor to the same 1600-wide composition on narrow and ultrawide screens.
            var water = Wash(transform, QinhuaiWash.Style.Water, new Color(1,1,1,.83f), 0,0,0,0).rectTransform;
            water.anchorMin = Vector2.zero;
            water.anchorMax = new Vector2(1,.38f);
            water.offsetMin = water.offsetMax = Vector2.zero;
            Color sheet = new Color32(249, 244, 222, 255);
            var margin = Solid(transform, "Paper margin", sheet, 0,0,0,0).rectTransform;
            margin.anchorMin = Vector2.zero;
            margin.anchorMax = new Vector2(.5f,1);
            margin.offsetMin = Vector2.zero;
            margin.offsetMax = new Vector2(-480,0);
            var veil = Wash(transform, QinhuaiWash.Style.RightRule, sheet, 0,0,0,0).rectTransform;
            veil.anchorMin = new Vector2(.5f,0);
            veil.anchorMax = new Vector2(.5f,1);
            veil.offsetMin = new Vector2(-480,0);
            veil.offsetMax = new Vector2(-142,0);
        }

        void AddEntry(int level, float y, float height)
        {
            var entry = entries[level - 1] = new Entry();
            entry.button = Action(layout, "Knot slot " + level, 40, y, 290, height);
            entry.number = Label(entry.button.transform, "Number", level.ToString("00"),
                21, Muted, 12, 0, 43, height, true);
            entry.title = Label(entry.button.transform, "Knot", SpacedTitle(level),
                26, Ink, 76, 0, 185, height, true);
            entry.title.alignment = TextAnchor.MiddleLeft;
            entry.button.onClick.AddListener(() => { if (!ui.IsTransitioning) Select(level); });
        }

        static string SpacedTitle(int level) => string.Join(" ", KnotLevels.Title(level).ToCharArray());

        void Select(int level)
        {
            if (Selected != level && Selected != 0)
            {
                var last = entries[Selected - 1];
                last.number.color = Muted;
                last.title.color = Ink;
                last.knot.gameObject.SetActive(false);
            }
            Selected = level;
            var entry = entries[level - 1];
            if (!entry.knot)
            {
                // Bake only visited shapes. Do not keep the route or the pull cache alive.
                var route = new KnotRoute(KnotLevels.RouteName(level), true);
                var data = route.data;
                entry.details = $"{Mathf.RoundToInt(data.endTime)} 秒   ·   {data.turns.Length} 次续弯   ·   {data.crossings.Length} 次穿织";
                entry.knot = Place(layout, "Preview " + level, CentreX - 250, 213, 500, 500)
                    .gameObject.AddComponent<KnotSilhouette>();
                entry.knot.raycastTarget = false;
                entry.knot.SetRoute(route, onPaper: true);
            }
            entry.knot.gameObject.SetActive(true);
            entry.number.color = entry.title.color = Ochre;
            marker.anchoredPosition = new Vector2(marker.sizeDelta.x / 2,
                ((RectTransform)entry.button.transform).anchoredPosition.y);
            chapter.text = entry.title.text;
            details.text = entry.details;
            string key = KnotLevels.SaveKey(level);
            record.text = PlayerPrefs.GetInt(key + "Complete", 0) == 1
                ? $"最佳  {PlayerPrefs.GetInt(key + "Best", 0)} 分" : "";
        }

        void StartSelected()
        {
            if (ui.IsTransitioning || Selected == 0) return;
            int level = Selected;
            ui.Transition(() =>
            {
                game.SelectLevel(level);
                ui.ShowLevels(false);
                game.StartGame(false);
            });
        }

        void RefreshMode()
        {
            auto = game.AutoPlayEnabled;
            toggle.Kind = auto ? Glyph.SwitchOn : Glyph.SwitchOff;
            toggle.color = auto ? Ochre : Ink;
            beginLabel.text = auto ? "观看演示" : "开始织结";
        }

        internal void Open()
        {
            Select(game.Level);
            RefreshMode();
        }

        void Update()
        {
            if (auto != game.AutoPlayEnabled) RefreshMode();
        }
    }
}
