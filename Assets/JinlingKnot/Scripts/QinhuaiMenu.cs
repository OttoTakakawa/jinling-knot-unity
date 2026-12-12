using UnityEngine;
using UnityEngine.UI;
using static JinlingKnot.QinhuaiLayout;
using Glyph = JinlingKnot.QinhuaiSymbol.Symbol;

namespace JinlingKnot
{
    internal sealed class QinhuaiMenu
    {
        internal readonly GameObject Root, settingsPanel;
        internal readonly Button start, demo, exit, settings, closeSettings;
        internal readonly Slider volume;
        readonly GameObject home;
        internal GameObject ActivePage => settingsPanel.activeSelf ? settingsPanel : home;
        readonly QinhuaiSymbol toggle, speaker, expand, settingsSpeaker, settingsExpand;
        readonly Text percent, audioAction, displayAction, autoLabel;
        bool muted;

        internal QinhuaiMenu()
        {
            Root = NewCanvas("Qinhuai title");
            // The art and its vector thread share one crop at every aspect ratio.
            var backdrop = Place(Root.transform, "Riverbank", 0, 0, 1600, 900);
            Anchor(backdrop, Middle, 0, 0);
            var painting = backdrop.gameObject.AddComponent<RawImage>();
            painting.texture = Resources.Load<Texture2D>("QinhuaiRiver");
            painting.raycastTarget = false;
            var aspect = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = 16f/9f;
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var thread = Place(backdrop, "Skein", 0, 0, 1600, 900);
            Fill(thread);
            thread.gameObject.AddComponent<QinhuaiThread>().raycastTarget = false;

            var cover = Place(Root.transform, "Cover", 0, 0, 1600, 900);
            Fill(cover);
            home = cover.gameObject;
            var title = Place(cover, "Title block", 0, 0, 1600, 900);
            Anchor(title, Middle, 0, 0);
            Heading(title, "金陵绳结", 146, 242, 118, 129);
            Label(title, "Roman title", "J I N L I N G   K N O T", 22, Ink, 246, 389, 308, 44, true);
            Wash(title, QinhuaiWash.Style.LeftRule, Ink, 164, 413, 85, 1);
            Wash(title, QinhuaiWash.Style.RightRule, Ink, 550, 413, 85, 1);

            start = Action(title, "Begin", 181, 503, 221, 78);
            var begin = Label(start.transform, "Start label", "开始织结", 31, Ink, 1, 3, 151, 70);
            begin.fontStyle = FontStyle.Bold;
            Symbol(start.transform, Glyph.Next, Ink, 173, 19, 40, 40);
            Solid(start.transform, "Underline", new Color32(18,62,84,165), 11, 72, 200, 1.5f);
            demo = Action(title, "Auto play", 448, 508, 176, 72);
            toggle = Symbol(demo.transform, Glyph.SwitchOff, Ink, 14, 25, 41, 23);
            autoLabel = Label(demo.transform, "Auto label", "自动演示", 21, Ink, 65, 8, 99, 56);

            var tools = Place(cover, "Tools", 0, 0, 204, 56);
            Anchor(tools, new Vector2(.5f, 1), 637, -71);
            speaker = Tool(tools, "Sound", Glyph.Sound, 0, out var sound);
            expand = Tool(tools, "Fullscreen", Glyph.Fullscreen, 74, out var screen);
            Tool(tools, "Settings", Glyph.Settings, 148, out settings);
            exit = Action(cover, "Exit", 0, 0, 112, 62);
            Anchor((RectTransform)exit.transform, Vector2.right, -111, 58);
            Symbol(exit.transform, Glyph.Exit, Paper, 12, 18, 26, 26);
            Label(exit.transform, "Exit label", "退出", 21, Paper, 44, 5, 63, 52);

            var prefs = Place(Root.transform, "Settings view", 0, 0, 1600, 900);
            Anchor(prefs, Middle, 0, 0);
            settingsPanel = prefs.gameObject;
            closeSettings = Action(prefs, "Back", 54, 42, 133, 64);
            Symbol(closeSettings.transform, Glyph.Back, Ink, 15, 16, 32, 32);
            Label(closeSettings.transform, "Back label", "返回", 23, Ink, 54, 4, 70, 56);
            Heading(prefs, "设置", 157, 218, 76, 86);
            Label(prefs, "Master volume", "总音量", 23, Ink, 155, 359, 88, 56);
            percent = Label(prefs, "Percentage", "", 30, Ink, 519, 358, 132, 58, true);
            percent.alignment = TextAnchor.MiddleRight;
            volume = CreateVolume(prefs);
            var muteButton = Action(prefs, "Mute", 150, 482, 171, 64);
            settingsSpeaker = Symbol(muteButton.transform, Glyph.Sound, Ink, 14, 16, 32, 32);
            audioAction = Label(muteButton.transform, "Mute label", "", 23, Ink, 61, 3, 108, 58);
            audioAction.alignment = TextAnchor.MiddleLeft;
            var modeButton = Action(prefs, "Display mode", 520, 482, 177, 64);
            settingsExpand = Symbol(modeButton.transform, Glyph.Fullscreen, Ink, 23, 16, 32, 32);
            displayAction = Label(modeButton.transform, "Display label", "", 23, Ink, 70, 3, 107, 58);
            displayAction.alignment = TextAnchor.MiddleLeft;

            volume.value = AudioListener.volume;
            volume.onValueChanged.AddListener(SetVolume);
            SetVolume(volume.value);
            sound.onClick.AddListener(ToggleMute);
            muteButton.onClick.AddListener(ToggleMute);
            screen.onClick.AddListener(ToggleFullscreen);
            modeButton.onClick.AddListener(ToggleFullscreen);
            ShowSettings(false);
            Refresh(false);
        }

        static void Heading(Transform parent, string title, int x, int y, int size, int step)
        {
            // Keep the tracking independent of the platform's whitespace metrics.
            for (int i = 0; i < title.Length; i++)
                Label(parent, title + i, title[i].ToString(), size, Ink, x + step*i, y, size, size*1.2f, true);
        }

        static QinhuaiSymbol Tool(Transform parent, string name, Glyph kind, float x, out Button button)
        {
            button = Action(parent, name, x, 0, 56, 56);
            return Symbol(button.transform, kind, Ink, 12, 12, 32, 32);
        }

        static Slider CreateVolume(Transform parent)
        {
            var region = Place(parent, "Volume", 162, 416, 490, 52);
            region.gameObject.AddComponent<Image>().color = Color.clear;
            var track = Solid(region, "Track", new Color32(21,73,96,56), 0, 24.5f, 490, 3);
            var fill = Solid(track.transform, "Volume fill", Ink, 0, 0, 490, 3);
            Fill(fill.rectTransform);
            var rail = Place(region, "Thumb travel", 0, 16.5f, 490, 19);
            var handle = Symbol(rail, Glyph.Dot, Paper, 0, 0, 19, 0);
            Anchor(handle.rectTransform, Middle, 0, 0);
            Symbol(handle.transform, Glyph.Dot, Ink, 2, 2, 15, 15);
            var slider = region.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            return slider;
        }

        void SetVolume(float value)
        {
            percent.text = Mathf.RoundToInt(value*100) + "%";
            if (!muted) AudioListener.volume = value;
        }

        void ToggleMute()
        {
            muted = !muted;
            AudioListener.volume = muted ? 0 : volume.value;
        }

        static void ToggleFullscreen() => Screen.fullScreen = !Screen.fullScreen;

        internal void ShowSettings(bool visible)
        {
            home.SetActive(!visible);
            settingsPanel.SetActive(visible);
        }

        internal void Refresh(bool auto)
        {
            toggle.Kind = auto ? Glyph.SwitchOn : Glyph.SwitchOff;
            autoLabel.color = toggle.color = auto ? new Color32(5,99,97,255) : Ink;
            speaker.Kind = settingsSpeaker.Kind = muted ? Glyph.Mute : Glyph.Sound;
            audioAction.text = muted ? "取消静音" : "静音";
            expand.Kind = settingsExpand.Kind = Screen.fullScreen ? Glyph.Windowed : Glyph.Fullscreen;
            displayAction.text = Screen.fullScreen ? "退出全屏" : "全屏";
        }
    }
}
