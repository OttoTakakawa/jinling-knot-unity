using UnityEngine;
using UnityEngine.UI;
using static JinlingKnot.QinhuaiLayout;
using Glyph = JinlingKnot.QinhuaiSymbol.Symbol;

namespace JinlingKnot
{
    // One shared summary keeps the same visual landmarks when a run stops.
    internal sealed class QinhuaiPanels
    {
        internal readonly GameObject Root;
        internal readonly Button Primary, Replay, Secondary, Demo;
        internal readonly RawImage Still;
        internal int ProjectedCrossings => knot.ProjectedCrossings;
        readonly QinhuaiBackdrop backdrop;
        readonly RawImage grain;
        Texture2D paper;
        readonly RectTransform summary, keys;
        readonly KnotSilhouette knot;
        readonly QinhuaiSymbol toggle;
        readonly Text number, chapter, score, unit, bends, crossings, taps, note, reason;
        readonly Text primaryLabel, nextTitle, secondaryLabel;
        readonly RectTransform arrow, underline;
        readonly Text[] heading = new Text[4];
        static readonly Color Mist = new Color32(193, 232, 236, 255);
        static readonly Color Hairline = new Color32(213, 255, 240, 54);

        internal QinhuaiPanels()
        {
            Root = NewCanvas("Qinhuai summary");
            Still = Place(Root.transform, "Frozen water", 0, 0, 0, 0).gameObject.AddComponent<RawImage>();
            Fill(Still.rectTransform);
            Still.raycastTarget = false;
            Still.enabled = false;
            backdrop = Place(Root.transform, "Water", 0, 0, 0, 0).gameObject.AddComponent<QinhuaiBackdrop>();
            Fill(backdrop.rectTransform);
            backdrop.raycastTarget = false;
            grain = Place(Root.transform, "Print grain", 0, 0, 0, 0).gameObject.AddComponent<RawImage>();
            Fill(grain.rectTransform);
            grain.raycastTarget = false;
            grain.color = new Color32(184, 184, 184, 29);

            var sheet = Place(Root.transform, "Folio", 0, 0, 1600, 900);
            Anchor(sheet, Middle, 0, 0);
            summary = Place(sheet, "Score sheet", 170, 205, 670, 480);
            number = Left(summary, "Number", "", 26, Gold, 0, -6, 47, 43, true);
            number.fontStyle = FontStyle.Italic;
            Solid(summary, "Chapter rule", new Color32(223,246,240,173), 52, 16, 27, 1);
            chapter = Left(summary, "Chapter", "", 22, Gold, 98, -5, 264, 43);
            for (int i = 0; i < heading.Length; i++)
                heading[i] = Label(summary, "Heading " + i, "", 76, Paper, 85*i, 55, 76, 108, true);

            score = Left(summary, "Score", "", 59, Paper, 0, 192, 290, 84, true);
            unit = Left(summary, "Unit", "分", 21, Paper, 0, 217, 40, 44);
            bends = Metric(0, "续弯");
            crossings = Metric(160, "穿织");
            taps = Metric(320, "轻点");
            note = Left(summary, "Scoring note", "", 19, Mist, 0, 332, 630, 40);

            Primary = Action(summary, "Continue", -12, 385, 226, 78);
            primaryLabel = Left(Primary.transform, "Action", "", 30, Paper, 12, 0, 174, 74);
            primaryLabel.fontStyle = FontStyle.Bold;
            nextTitle = Left(Primary.transform, "Next chapter", "", 22, Paper, 121, 3, 132, 70);
            arrow = Symbol(Primary.transform, Glyph.Next, Paper, 174, 17, 40, 40).rectTransform;
            underline = Solid(Primary.transform, "Underline", new Color32(255,248,225,155),
                              12, 69, 202, 1.5f).rectTransform;
            Replay = Action(summary, "Replay", 0, 385, 132, 78);
            Label(Replay.transform, "Replay label", "再织一次", 22, Paper, 0, 0, 132, 74);
            Secondary = Action(summary, "Return", 0, 385, 160, 78);
            secondaryLabel = Label(Secondary.transform, "Return label", "", 22, Paper, 0, 0, 160, 74);

            reason = Left(sheet, "Reason", "", 22, Gold, 1028, 261, 528, 60);
            keys = Place(sheet, "Controls", 1028, 275, 370, 195);
            Binding(0, "续弯、轻点", "左键　或　Enter");
            Binding(65, "穿织", "右键");
            Binding(130, "上穿、下穿", "↑　或　↓");
            Demo = Action(sheet, "Auto play", 1016, 485, 184, 70);
            toggle = Symbol(Demo.transform, Glyph.SwitchOff, Paper, 12, 23, 41, 23);
            Left(Demo.transform, "Auto label", "自动演示", 21, Paper, 69, 5, 112, 60);
            knot = Place(sheet, "Finished knot", 829, 118, 636, 636).gameObject.AddComponent<KnotSilhouette>();
            knot.raycastTarget = false;
        }

        static Text Left(Transform parent, string name, string value, int size, Color ink,
                         float x, float y, float w, float h, bool serif = false)
        {
            var text = Label(parent, name, value, size, ink, x, y, w, h, serif);
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }

        Text Metric(float x, string action)
        {
            Left(summary, action, action, 21, new Color32(225,243,238,255), x, 279, 48, 52);
            return Left(summary, action + " count", "", 23, Paper, x + 51, 279, 107, 52, true);
        }

        void Binding(float y, string action, string input)
        {
            Left(keys, action, action, 22, Paper, 0, y, 154, 64);
            var text = Label(keys, input, input, 21, Mist, 159, y, 211, 64);
            text.alignment = TextAnchor.MiddleRight;
            Solid(keys, "Rule", Hairline, 0, y + 64, 370, 1);
        }

        // One small, repeatable alpha tile. Keep it under the type and silk.
        void SizePaper()
        {
            const int size = 128;
            if (!paper)
            {
                var alpha = new byte[size * size];
                uint seed = 57;
                for (int i = 0; i < alpha.Length; i++)
                {
                    seed = unchecked(seed * 1664525u + 1013904223u);
                    alpha[i] = (byte)(((seed >> 24) + ((seed >> 16) & 255)) / 2);
                }
                paper = new Texture2D(size, size, TextureFormat.Alpha8, false)
                {
                    name = "Qinhuai paper",
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat
                };
                paper.SetPixelData(alpha, 0);
                paper.Apply(false, true);
                grain.texture = paper;
            }
            grain.uvRect = new Rect(0, 0, (float)Screen.width / size, (float)Screen.height / size);
        }

        internal void Dispose()
        {
            if (paper) Object.Destroy(paper);
            if (Root) Object.Destroy(Root);
        }

        internal void Refresh(KnotGame game)
        {
            bool complete = game.State == RunState.Complete;
            bool paused = game.State == RunState.Paused;
            bool next = complete && game.Level < KnotLevels.Count;
            backdrop.Summary = complete;
            grain.enabled = complete;
            if (complete) SizePaper();
            Anchor(summary, TopLeft, 505, complete ? -431 : -445);
            number.text = game.Level.ToString("00");
            chapter.text = KnotLevels.Title(game.Level);
            string title = paused ? "暂停" : complete ? "一线成结" : "再试一次";
            for (int i = 0; i < heading.Length; i++)
                heading[i].text = i < title.Length ? title[i].ToString() : "";

            var data = game.Route.data;
            score.text = game.Score.ToString();
            Anchor(unit.rectTransform, TopLeft, 36 + score.text.Length * 34, -239);
            bends.text = $"{game.Bends} / {data.turns.Length}";
            crossings.text = $"{game.CrossingsPassed} / {data.crossings.Length}";
            taps.text = $"{game.OptionalHits} / {data.optionalEvents.Length}";
            RefreshMode(game);

            primaryLabel.text = paused ? "继续织结" : !complete ? "再织一次" : next ? "下一关" : "返回主菜单";
            nextTitle.text = next ? KnotLevels.Title(game.Level + 1) : "";
            float width = next ? 268 : complete ? 232 : 202;
            var primaryRect = (RectTransform)Primary.transform;
            primaryRect.sizeDelta = new Vector2(width + 24, 78);
            float row = complete ? -410 : -426;
            Anchor(primaryRect, TopLeft, width / 2, row);
            Anchor(arrow, TopLeft, width - 6, -37);
            underline.sizeDelta = new Vector2(width, 1.5f);
            Anchor(underline, TopLeft, width / 2 + 12, -69.75f);
            Replay.gameObject.SetActive(complete);
            Anchor((RectTransform)Replay.transform, TopLeft, width + 98, row);
            Anchor((RectTransform)Secondary.transform, TopLeft, width + (complete ? 252 : 116), row);
            secondaryLabel.text = complete ? "返回选关" : "返回主菜单";

            keys.gameObject.SetActive(!complete);
            Anchor(keys, TopLeft, 1213, paused ? -372.5f : -427.5f);
            reason.text = game.State == RunState.Failed ? game.Status : "";
            Demo.gameObject.SetActive(paused);
            knot.gameObject.SetActive(complete);
            if (complete) knot.SetRoute(game.Route);
        }

        internal void RefreshMode(KnotGame game)
        {
            toggle.Kind = game.Demo ? Glyph.SwitchOn : Glyph.SwitchOff;
            toggle.color = game.Demo ? Gold : Paper;
            note.text = game.State == RunState.Failed ? "" :
                        game.UsedAutoPlay ? "本局使用了自动演示，不计入最佳成绩。" :
                        game.Demo ? "继续后将开启自动演示，本局不计入最佳成绩。" : "";
        }
    }
}
