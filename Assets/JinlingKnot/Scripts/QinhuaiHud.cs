using UnityEngine;
using UnityEngine.UI;
using static JinlingKnot.QinhuaiLayout;
using Glyph = JinlingKnot.QinhuaiSymbol.Symbol;

namespace JinlingKnot
{
    // The world stays visible and receives input everywhere except the two buttons.
    internal sealed class QinhuaiHud
    {
        internal readonly GameObject Root;
        internal readonly Button Pause, Demo;
        readonly RectTransform canvas, cue, progress, tip;
        readonly Text number, title, score, key, action, feedback, mode;
        readonly QinhuaiSymbol mouse, toggle, ring;
        int lastLevel, lastScore = -1;

        internal QinhuaiHud()
        {
            Root = NewCanvas("Qinhuai play");
            canvas = (RectTransform)Root.transform;
            Edge(Wash(canvas, QinhuaiWash.Style.Sky, Color.white, 0,0,0,153).rectTransform, 1, 153);
            Edge(Wash(canvas, QinhuaiWash.Style.Water, Color.white, 0,0,0,198).rectTransform, 0, 198);

            number = Label(canvas, "Number", "", 25, Ink, 40, 18, 49, 56, true);
            number.fontStyle = FontStyle.Italic;
            Solid(canvas, "Chapter rule", new Color32(18,62,84,180), 96, 46, 27, 1);
            title = Label(canvas, "Knot", "", 26, Ink, 142, 18, 300, 56, true);
            title.alignment = TextAnchor.MiddleLeft;
            Pause = Action(canvas, "Pause", 0, 0, 68, 68);
            Anchor((RectTransform)Pause.transform, Vector2.one, -82, -46);
            Symbol(Pause.transform, Glyph.Pause, Ink, 15.5f, 15.5f, 37, 37);

            score = Label(canvas, "Score", "", 36, Paper, 0, 0, 188, 62, true);
            Anchor(score.rectTransform, Vector2.zero, 163, 65);
            score.alignment = TextAnchor.MiddleLeft;
            Demo = Action(canvas, "Auto play", 0, 0, 180, 64);
            Anchor((RectTransform)Demo.transform, Vector2.right, -145, 65);
            toggle = Symbol(Demo.transform, Glyph.SwitchOff, Paper, 18, 20.5f, 41, 23);
            mode = Label(Demo.transform, "Mode", "", 21, Paper, 65, 4, 100, 56);

            // A keyboard weave or tap must never also submit the last HUD control.
            Pause.navigation = Demo.navigation = new Navigation { mode = Navigation.Mode.None };
            cue = Place(canvas, "Next action", 0, 0, 368, 60);
            Anchor(cue, new Vector2(.5f, 0), 0, 72);
            Color rule = new Color32(248,229,171,195);
            Wash(cue, QinhuaiWash.Style.LeftRule, rule, 0, 30, 70, 1);
            Wash(cue, QinhuaiWash.Style.RightRule, rule, 298, 30, 70, 1);
            mouse = Symbol(cue, Glyph.MouseLeft, new Color32(255,240,178,255), 89, 12, 26, 37);
            key = Label(cue, "Button", "", 24, Paper, 128, 0, 62, 60);
            action = Label(cue, "Action", "", 33, Gold, 198, 0, 84, 60, true);

            var rail = Solid(canvas, "Progress track", new Color32(17,42,79,110), 0,0,0,5);
            Edge(rail.rectTransform, 0, 5);
            progress = Wash(rail.transform, QinhuaiWash.Style.Progress, Color.white, 0,0,0,5).rectTransform;
            progress.anchorMin = Vector2.zero;
            progress.anchorMax = Vector2.up;
            progress.sizeDelta = progress.anchoredPosition = Vector2.zero;
            tip = Symbol(progress, Glyph.Diamond, Gold, 0, 0, 15, 15).rectTransform;
            Anchor(tip, Vector2.one, 0, 4);

            ring = Symbol(canvas, Glyph.Ring, Paper, 0, 0, 66, 66);
            Anchor(ring.rectTransform, Middle, 0, 0);
            feedback = Label(canvas, "Live feedback", "", 24, Gold, 0, 0, 286, 46);
            Anchor(feedback.rectTransform, Middle, 0, 0);
            var shadow = feedback.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0, -1.5f);
            shadow.effectColor = new Color32(8,35,68,200);
        }

        static void Edge(RectTransform rect, float y, float height)
        {
            rect.anchorMin = new Vector2(0, y);
            rect.anchorMax = new Vector2(1, y);
            rect.pivot = new Vector2(.5f, y);
            rect.sizeDelta = new Vector2(0, height);
            rect.anchoredPosition = Vector2.zero;
        }

        internal void Refresh(KnotGame game)
        {
            if (lastLevel != game.Level)
            {
                lastLevel = game.Level;
                number.text = lastLevel.ToString("00");
                title.text = KnotLevels.Title(lastLevel);
            }
            if (lastScore != game.Score)
            {
                lastScore = game.Score;
                score.text = lastScore.ToString("00000");
            }
            toggle.Kind = game.Demo ? Glyph.SwitchOn : Glyph.SwitchOff;
            mode.text = game.Demo ? "接管织结" : "自动演示";
            mode.color = toggle.color = game.Demo ? Gold : Paper;
            float fraction = Mathf.Clamp01(game.Progress/game.Route.Total);
            progress.anchorMax = new Vector2(fraction, 1);
            float width = canvas.rect.width;
            float x = fraction * width;
            tip.anchoredPosition = new Vector2(Mathf.Clamp(x, 9, width - 9) - x, 4);

            bool pending = game.TryGetCue(out var next, out float seconds);
            cue.gameObject.SetActive(pending);
            if (pending)
            {
                bool right = next == "上穿" || next == "下穿";
                mouse.Kind = right ? Glyph.MouseRight : Glyph.MouseLeft;
                key.text = right ? "右键" : "左键";
                action.text = next;
                action.color = seconds <= .3f ? Gold : Paper;
            }

            var screen = game.ViewCamera.WorldToScreenPoint(game.ThreadHeadPosition);
            bool visible = screen.z > 0 && screen.x >= 0 && screen.y >= 0 &&
                           screen.x <= Screen.width && screen.y <= Screen.height;
            bool pulse = visible && pending && seconds < 1.25f;
            bool showHit = visible && game.FeedbackOpacity > 0 && game.Feedback.Length > 0;
            ring.gameObject.SetActive(pulse);
            feedback.gameObject.SetActive(showHit);
            if (!pulse && !showHit) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out var point);
            if (pulse)
            {
                ring.rectTransform.anchoredPosition = point;
                float remaining = Mathf.Clamp01(seconds / 1.25f);
                ring.rectTransform.localScale = Vector3.one * (1f + .55f * remaining);
                ring.color = new Color(1f, .965f, .77f, 1f - .85f * remaining);
            }
            if (showHit)
            {
                float a = game.FeedbackOpacity;
                feedback.text = game.Feedback;
                feedback.color = new Color(1, .88f, .59f, a);
                Rect bounds = canvas.rect;
                feedback.rectTransform.anchoredPosition = new Vector2(
                    Mathf.Clamp(point.x, bounds.xMin + 143, bounds.xMax - 143),
                    Mathf.Clamp(point.y + 97 - 28*a, bounds.yMin + 133, bounds.yMax - 96));
            }
        }
    }
}
