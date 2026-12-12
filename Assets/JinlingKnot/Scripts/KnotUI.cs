using System.Linq;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace JinlingKnot
{
    public sealed class KnotUI : MonoBehaviour
    {
        KnotGame game;
        CanvasGroup blackout,countdown;
        Text countdownNumber;
        public bool IsCountingDown { get; private set; }
        public string CountdownValue => countdownNumber?countdownNumber.text:"";
        IEnumerator CountIn()
        {
            IsCountingDown=true;
            hud.SetActive(false);
            countdownTitle.text = $"{game.Level:00}　{KnotLevels.Title(game.Level)}";
            countdown.gameObject.SetActive(true);
            for(int n=3;n>=1;n--){
                countdownNumber.text=n.ToString();float t=0;
                while(t<1){t+=Time.unscaledDeltaTime;countdownNumber.transform.localScale=Vector3.one*Mathf.Lerp(1.18f,1,Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.3f)));yield return null;}
            }
            countdownNumber.text="起";yield return new WaitForSecondsRealtime(.25f);
            countdown.gameObject.SetActive(false);IsCountingDown=false;
        }
        Text countdownTitle;
        void CreateCountdown()
        {
            var root = QinhuaiLayout.NewCanvas("Start countdown");
            root.GetComponent<Canvas>().sortingOrder = 32759;
            countdown = root.AddComponent<CanvasGroup>();
            countdown.blocksRaycasts = false;
            var shade = QinhuaiLayout.Solid(root.transform, "Blue veil", new Color32(13,53,82,183), 0,0,0,0);
            QinhuaiLayout.Fill(shade.rectTransform);
            var sheet = QinhuaiLayout.Place(root.transform, "Rhythm", 0,0,1600,900);
            QinhuaiLayout.Anchor(sheet, QinhuaiLayout.Middle, 0, 0);
            countdownTitle = QinhuaiLayout.Label(sheet,"Chapter","",28,QinhuaiLayout.Paper,400,221,800,70);
            countdownNumber = QinhuaiLayout.Label(sheet,"Count","",164,QinhuaiLayout.Gold,550,302,500,224,true);
            QinhuaiLayout.Symbol(sheet,QinhuaiSymbol.Symbol.MouseLeft,QinhuaiLayout.Gold,544,587,26,37);
            QinhuaiLayout.Label(sheet,"Tap","左键　续弯、轻点",24,QinhuaiLayout.Paper,582,576,222,56);
            QinhuaiLayout.Symbol(sheet,QinhuaiSymbol.Symbol.MouseRight,QinhuaiLayout.Gold,876,587,26,37);
            QinhuaiLayout.Label(sheet,"Weave","右键　穿织",24,QinhuaiLayout.Paper,914,576,132,56);
            root.SetActive(false);
        }

        LevelSelection levels;bool levelOpen,recorded,starting;
        public void ShowLevels(bool show)
        {
            levelOpen = show;
            if (show) levels.Open();
        }
        public void Escape()
        {
            if (IsTransitioning) return;
            if (game.State == RunState.Ready)
            {
                if (levelOpen) Transition(() => ShowLevels(false), false);
                else if (menuActions.settingsPanel.activeSelf) Transition(() => menuActions.ShowSettings(false), false);
            }
            else if (game.State == RunState.Playing || game.State == RunState.Paused)
                Transition(game.Pause, false);
        }
        public bool IsTransitioning { get; private set; }
        public void Transition(System.Action action,bool useBlack=true)
        {
            if(IsTransitioning)return;
            StartCoroutine(BlackTransition(action,useBlack));
        }
        IEnumerator BlackTransition(System.Action action,bool useBlack)
        {
            IsTransitioning=true;game.SetTransitionLock(true);blackout.blocksRaycasts=true;
            if(useBlack){
                yield return FadeBlack(0,1,.4f);
                action();
                starting = game.State == RunState.Playing && game.RunTime < .001f;
                Synchronize();
                yield return new WaitForSecondsRealtime(.06f);yield return FadeBlack(1,0,.5f);
                if (starting) yield return CountIn();
                starting = false;
            }else{
                action();Synchronize();
                if (panels.Root.activeSelf)
                    yield return opening;
                else
                {
                    GameObject visible = levels.gameObject.activeSelf ? levels.gameObject :
                        menu.activeSelf ? menuActions.ActivePage : hud;
                    var group = visible.GetComponent<CanvasGroup>();
                    if (!group) group = visible.AddComponent<CanvasGroup>();
                    yield return FadeIn(group, .18f);
                }
            }
            blackout.blocksRaycasts=false;game.SetTransitionLock(false);IsTransitioning=false;
        }
        IEnumerator FadeBlack(float from,float to,float duration)
        {
            float elapsed=0;
            while(elapsed<duration){elapsed+=Time.unscaledDeltaTime;blackout.alpha=Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration)));yield return null;}
            blackout.alpha=to;
        }
        void CreateBlackout()
        {
            var root=new GameObject("Black transition",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
            blackout=root.GetComponent<CanvasGroup>();blackout.alpha=0;blackout.blocksRaycasts=false;
            var panel=new GameObject("Black",typeof(RectTransform),typeof(Image));panel.transform.SetParent(root.transform,false);
            var rect=panel.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            panel.GetComponent<Image>().color=Color.black;
        }
        GameObject menu, hud;
        QinhuaiMenu menuActions;
        QinhuaiHud playView;
        QinhuaiPanels panels;
        CanvasGroup panelGroup;
        Coroutine opening;
        RunState visibleState;
        bool displayedDemo;

        static void Bind(Button button,UnityEngine.Events.UnityAction action)
        {button.onClick.RemoveAllListeners();button.onClick.AddListener(action);}

        void PrimaryAction()
        {
            switch (game.State)
            {
                case RunState.Paused:
                    Transition(game.Pause, false);
                    break;
                case RunState.Failed:
                    Transition(() => game.StartGame(false));
                    break;
                case RunState.Complete:
                    Transition(() =>
                    {
                        if (game.Level == KnotLevels.Count) { ReturnToMenu(false); return; }
                        game.SelectLevel(game.Level + 1);
                        game.StartGame(false);
                    });
                    break;
            }
        }

        void ReturnToMenu(bool select)
        {
            game.ResetGame();
            ShowLevels(select);
        }

        public void Initialize(KnotGame value)
        {
            game = value;
            CreateBlackout();
            if (!EventSystem.current)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            menuActions = new QinhuaiMenu();
            menu = menuActions.Root;
            playView = new QinhuaiHud();
            hud = playView.Root;
            panels = new QinhuaiPanels();
            panelGroup = panels.Root.AddComponent<CanvasGroup>();
            panels.Root.SetActive(false);

            Bind(menuActions.start, () => Transition(() => ShowLevels(true), false));
            Bind(menuActions.exit, () => Transition(() => Application.Quit()));
            Bind(menuActions.settings, () => Transition(() => menuActions.ShowSettings(true), false));
            Bind(menuActions.closeSettings, () => Transition(() => menuActions.ShowSettings(false), false));
            Bind(menuActions.demo, ToggleAuto);
            Bind(playView.Demo, ToggleAuto);
            Bind(playView.Pause, () => Transition(() => game.Pause(), false));
            Bind(panels.Primary, PrimaryAction);
            Bind(panels.Replay, () => Transition(() => game.StartGame(false)));
            Bind(panels.Secondary, () => Transition(() => ReturnToMenu(game.State == RunState.Complete)));
            Bind(panels.Demo, ToggleAuto);
            CreateCountdown();
            levels = QinhuaiLayout.NewCanvas("Level selection").AddComponent<LevelSelection>();
            levels.Initialize(this, game);
            foreach (var root in new[]{menu,hud,panels.Root,levels.gameObject})
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                    if (!button.GetComponent<ButtonMotion>()) button.gameObject.AddComponent<ButtonMotion>();
            Synchronize();
        }

        void ToggleAuto()
        {
            if (!IsTransitioning) game.ToggleAutoPlay();
        }

        // Project the head only after KnotGame has moved the camera for this frame.
        void LateUpdate()
        {
            if (game != null) Synchronize();
        }

        void Synchronize()
        {
            if (game.Route == null) return;
            bool ready = game.State == RunState.Ready;
            menu.SetActive(ready && !levelOpen);
            levels.gameObject.SetActive(ready && levelOpen);
            hud.SetActive(game.State == RunState.Playing && !starting);
            if (menu.activeSelf) menuActions.Refresh(game.AutoPlayEnabled);
            if (!ready && menuActions.settingsPanel.activeSelf) menuActions.ShowSettings(false);
            if (game.State == RunState.Playing) recorded = false;
            if (game.State == RunState.Complete && !game.UsedAutoPlay && !recorded)
            {
                recorded = true;
                PlayerPrefs.SetInt(game.SaveKey+"Complete",1);
                PlayerPrefs.SetInt(game.SaveKey+"Best",Mathf.Max(game.Score,PlayerPrefs.GetInt(game.SaveKey+"Best",0)));
                PlayerPrefs.Save();
            }
            if (hud.activeSelf) playView.Refresh(game);
            bool visible = game.State == RunState.Paused || game.State == RunState.Failed || game.ResultsReady;
            if (panels.Root.activeSelf && (!visible || visibleState != game.State))
                ClosePanel();
            if (!visible) return;
            if (!panels.Root.activeSelf)
            {
                visibleState = game.State;
                displayedDemo = game.Demo;
                panels.Refresh(game);
                panelGroup.alpha = 0;
                panelGroup.interactable = false;
                panels.Root.SetActive(true);
                opening = StartCoroutine(OpenPanel());
            }
            else if (displayedDemo != game.Demo)
            {
                displayedDemo = game.Demo;
                panels.RefreshMode(game);
            }
        }

        static IEnumerator FadeIn(CanvasGroup group, float duration)
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.SmoothStep(0, 1, t / duration);
                yield return null;
            }
            group.alpha = 1;
        }

        IEnumerator OpenPanel()
        {
            if (visibleState != RunState.Complete && !Application.isBatchMode)
            {
                // The HUD has already left. Capture just this game frame, before
                // the score, controls or veil become visible.
                yield return new WaitForEndOfFrame();
                CaptureWater();
            }
            yield return FadeIn(panelGroup, visibleState == RunState.Complete ? .34f : .16f);
            panelGroup.interactable = true;
            opening = null;
        }

        // A short downsample chain softens the frozen river. Only the small
        // final texture survives while paused. No gameplay pass or CPU readback.
        RenderTexture still;
        void CaptureWater()
        {
            int w = Screen.width, h = Screen.height;
            if (w <= 0 || h <= 0) return;
            var previous = RenderTexture.active;
            RenderTexture frame = null;
            try
            {
                frame = RenderTexture.GetTemporary(w, h, 0);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(frame);
                while (h > 110)
                {
                    w = Mathf.Max(1, w / 2);
                    h /= 2;
                    var small = RenderTexture.GetTemporary(w, h, 0);
                    var source = frame;
                    frame = small;
                    source.filterMode = FilterMode.Bilinear;
                    try { Graphics.Blit(source, small); }
                    finally { RenderTexture.ReleaseTemporary(source); }
                }
                frame.filterMode = FilterMode.Bilinear;
                frame.wrapMode = TextureWrapMode.Clamp;
                still = frame;
                frame = null;
                panels.Still.texture = still;
                panels.Still.enabled = true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Showing the river through the veil without softening. " + e.Message);
            }
            finally
            {
                RenderTexture.active = previous;
                if (frame) RenderTexture.ReleaseTemporary(frame);
            }
        }

        void ClosePanel()
        {
            if (opening != null) { StopCoroutine(opening); opening = null; }
            panels.Root.SetActive(false);
            panels.Still.enabled = false;
            panels.Still.texture = null;
            ReleaseWater();
        }

        void ReleaseWater()
        {
            if (still) RenderTexture.ReleaseTemporary(still);
            still = null;
        }

        void OnDestroy()
        {
            ReleaseWater();
            panels?.Dispose();
        }

        // Check imported assets and real raycast targets during --knot-capture.
        void VerifyPresentation()
        {
            var river = menu.GetComponentInChildren<RawImage>(true);
            if (!river || !river.texture || !menu.GetComponentInChildren<QinhuaiThread>(true))
                throw new System.InvalidOperationException("Restore QinhuaiRiver and the title thread.");
            string glyphs = "金陵绳结JINLINGKNOT0123456789%设置上穿下穿轻点续弯起暂停再试一次线成蝶影谱开始织观看演示";
            for (int i = 1; i <= KnotLevels.Count; i++) glyphs += KnotLevels.Title(i);
            if (!QinhuaiLayout.Body || !QinhuaiLayout.Display || !glyphs.All(QinhuaiLayout.Display.HasCharacter))
                throw new System.InvalidOperationException("Restore the UI fonts and rebuild QinhuaiSerif with Tools/subset_display_font.py.");
            var targets = hud.GetComponentsInChildren<Graphic>(true).Where(g => g.raycastTarget).ToArray();
            if (targets.Length != 2 || !targets.Contains(playView.Demo.targetGraphic) ||
                !targets.Contains(playView.Pause.targetGraphic))
                throw new System.InvalidOperationException("Only pause and auto play may intercept HUD taps.");
        }

        bool VerifySlots()
        {
            Canvas.ForceUpdateCanvases();
            var pointer = new PointerEventData(EventSystem.current);
            var hits = new System.Collections.Generic.List<RaycastResult>();
            int original = game.Level;
            bool Reachable(Button button)
            {
                var rect = (RectTransform)button.transform;
                pointer.position = RectTransformUtility.WorldToScreenPoint(null, rect.position);
                EventSystem.current.RaycastAll(pointer, hits);
                return button.IsInteractable() && hits.Count > 0 &&
                    hits[0].gameObject.GetComponentInParent<Button>() == button;
            }
            if (!Reachable(levels.Begin) || !Reachable(levels.back) || !Reachable(levels.demo))
                throw new System.InvalidOperationException("Check the book's start, back and demo hit areas.");
            for (int level = 1; level <= KnotLevels.Count; level++)
            {
                var button = levels.Slot(level);
                button.onClick.Invoke();
                Canvas.ForceUpdateCanvases();
                var preview = new KnotRoute(KnotLevels.RouteName(level), true);
                if (levels.Selected != level || game.Level != original || game.State != RunState.Ready ||
                    IsTransitioning || levels.ProjectedCrossings != preview.data.crossings.Length)
                    throw new System.InvalidOperationException($"Preview {level} should show the final crossings without starting a run.");
                foreach (var label in levels.GetComponentsInChildren<Text>())
                {
                    if (string.IsNullOrWhiteSpace(label.text) || label.cachedTextGenerator.vertexCount > 4) continue;
                    Debug.LogError($"Slot {level}: restore visible text for {label.name} using QinhuaiLayout.Label");
                    return false;
                }
                if (!Reachable(button))
                {
                    Debug.LogError($"Check layout and pointer target of slot {level}");
                    return false;
                }
            }
            levels.Open();
            return levels.Selected == original;
        }

        public IEnumerator VerifyFlow(string directory)
        {
            game.ResetGame();
            Synchronize();
            yield return new WaitForSeconds(2);
            VerifyPresentation();
            yield return Snap(directory,"MainMenu.png");
            var pointer=new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(menuActions.start.gameObject,pointer,ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(.2f);bool hoverOK=menuActions.start.transform.localScale.x>1.02f;
            yield return Snap(directory,"ButtonHover.png");
            ExecuteEvents.Execute(menuActions.start.gameObject,pointer,ExecuteEvents.pointerDownHandler);yield return new WaitForSecondsRealtime(.2f);
            hoverOK=hoverOK&&menuActions.start.transform.localScale.x<.99f;
            ExecuteEvents.Execute(menuActions.start.gameObject,pointer,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(menuActions.start.gameObject,pointer,ExecuteEvents.pointerExitHandler);
            menuActions.settings.onClick.Invoke();yield return new WaitUntil(()=>!IsTransitioning);yield return Snap(directory,"Settings.png");
            float previousVolume = menuActions.volume.value;
            menuActions.volume.value = .63f;
            bool settingsOK = menuActions.settingsPanel.activeSelf &&
                              Mathf.Abs(AudioListener.volume - .63f) < .001f;
            menuActions.volume.value = previousVolume;
            menuActions.closeSettings.onClick.Invoke();yield return new WaitUntil(()=>!IsTransitioning);
            menuActions.start.onClick.Invoke();menuActions.demo.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.06f);
            bool transitionOK=IsTransitioning&&blackout.alpha==0&&game.State==RunState.Ready;
            yield return Snap(directory,"Transition.png");
            yield return new WaitUntil(()=>!IsTransitioning);
            transitionOK=transitionOK&&blackout.alpha==0&&!blackout.blocksRaycasts&&game.RunTime<.1f;
            File.WriteAllText(Path.Combine(directory,"transition-checks.json"),"{\"passed\":"+transitionOK.ToString().ToLower()+"}");
            bool selectOK=levelOpen&&levels.gameObject.activeSelf&&game.State==RunState.Ready;
            yield return Snap(directory,"LevelSelection.png");
            selectOK &= VerifySlots();
            levels.back.onClick.Invoke();yield return new WaitUntil(()=>!IsTransitioning);selectOK=selectOK&&!levelOpen&&menu.activeSelf;
            menuActions.start.onClick.Invoke();yield return new WaitUntil(()=>!IsTransitioning);
            levels.Slot(1).onClick.Invoke();levels.Begin.onClick.Invoke();yield return new WaitForSecondsRealtime(.2f);
            transitionOK=transitionOK&&blackout.alpha>0&&blackout.alpha<1;
            yield return Snap(directory,"BlackTransition.png");yield return new WaitUntil(()=>IsCountingDown);
            bool countdownOK = !hud.activeSelf;
            for(int n=3;n>=1;n--){yield return new WaitUntil(()=>CountdownValue==n.ToString());countdownOK=countdownOK&&game.RunTime==0&&game.Progress==0;yield return Snap(directory,"Countdown"+n+".png");}
            yield return new WaitUntil(()=>!IsTransitioning);
            File.WriteAllText(Path.Combine(directory,"countdown-checks.json"),"{\"sequence321\":"+countdownOK.ToString().ToLower()+",\"timerFrozen\":"+(game.RunTime<.1f).ToString().ToLower()+"}");
            File.WriteAllText(Path.Combine(directory,"selection-hover-checks.json"),"{\"selection\":"+selectOK.ToString().ToLower()+",\"hoverAndPress\":"+hoverOK.ToString().ToLower()+"}");
            yield return null;
            bool startOK=countdownOK&&selectOK&&hoverOK&&hud.activeSelf&&game.State==RunState.Playing&&!game.Demo;
            playView.Pause.onClick.Invoke();yield return new WaitUntil(()=>!IsTransitioning);yield return Snap(directory,"Paused.png");
            bool pauseOK = game.State == RunState.Paused && panels.Root.activeSelf && panels.Demo.gameObject.activeInHierarchy;
            panels.Demo.onClick.Invoke();
            yield return null;
            pauseOK &= game.Demo && !game.UsedAutoPlay;
            panels.Demo.onClick.Invoke();
            yield return null;
            pauseOK &= !game.Demo && !game.UsedAutoPlay;
            float frozenTime=game.RunTime;
            panels.Primary.onClick.Invoke();yield return new WaitUntil(()=>!IsTransitioning);bool resumeOK=game.State==RunState.Playing&&game.RunTime-frozenTime<.1f;
            playView.Demo.onClick.Invoke();
            bool takeoverOK = game.Demo && game.UsedAutoPlay;
            playView.Demo.onClick.Invoke();
            takeoverOK = takeoverOK && !game.Demo && game.UsedAutoPlay;
            game.StepTo(game.Route.bendTimes[0]+.31f);
            Synchronize();
            yield return opening;
            yield return Snap(directory,"Retry.png");
            bool failOK=game.State == RunState.Failed && panels.Root.activeSelf && !panels.Demo.gameObject.activeInHierarchy;
            panels.Primary.onClick.Invoke();yield return new WaitUntil(()=>!IsTransitioning);bool retryOK=game.State==RunState.Playing;
            playView.Pause.onClick.Invoke();yield return new WaitUntil(()=>!IsTransitioning);
            panels.Secondary.onClick.Invoke();yield return new WaitUntil(()=>!IsTransitioning);bool menuOK=game.State==RunState.Ready;
            menuActions.demo.onClick.Invoke();bool demoOK=game.AutoPlayEnabled;
            Transition(()=>game.StartGame(false));yield return new WaitUntil(()=>!IsTransitioning);demoOK=demoOK&&game.State==RunState.Playing&&game.Demo;
            bool resultsOK = false;
            if (demoOK) yield return VerifyResults(directory, passed => resultsOK = passed);
            bool ok=resultsOK&&takeoverOK&&transitionOK&&settingsOK&&startOK&&pauseOK&&resumeOK&&failOK&&retryOK&&menuOK&&demoOK;
            File.WriteAllText(Path.Combine(directory,"ui-checks.json"),"{\"passed\":"+ok.ToString().ToLower()+",\"takeover\":"+takeoverOK.ToString().ToLower()+",\"settings\":"+settingsOK.ToString().ToLower()+",\"start\":"+startOK.ToString().ToLower()+",\"pause\":"+pauseOK.ToString().ToLower()+",\"resume\":"+resumeOK.ToString().ToLower()+",\"failure\":"+failOK.ToString().ToLower()+",\"retry\":"+retryOK.ToString().ToLower()+",\"menu\":"+menuOK.ToString().ToLower()+",\"results\":"+resultsOK.ToString().ToLower()+",\"demo\":"+demoOK.ToString().ToLower()+"}");
            if(!ok){Debug.LogError("UI FLOW CHECK FAILED");Application.Quit(1);}
        }
        // Exercise the real result actions without writing a test best score.
        IEnumerator VerifyResults(string directory, System.Action<bool> report)
        {
            bool ok = true;
            IEnumerator FinishDemo()
            {
                if (!game.Demo || game.State != RunState.Playing)
                {
                    ok = false;
                    yield break;
                }
                if (game.Route.HasPullDelays)
                {
                    game.StepTo(game.Route.data.endTime * .55f);
                    yield return Snap(directory, $"Play{game.Level:00}.png");
                }
                game.StepTo(game.Route.data.endTime + .1f);
                if (game.State != RunState.Revealing)
                {
                    ok = false;
                    yield break;
                }
                if (game.Route.HasPullDelays)
                {
                    yield return new WaitUntil(() => game.Presentation >= 1.6f);
                    yield return Snap(directory, $"Pull{game.Level:00}.png");
                    yield return new WaitUntil(() => game.State == RunState.Complete);
                    yield return Snap(directory, $"Tight{game.Level:00}.png");
                    yield return new WaitUntil(() => game.ResultsReady);
                }
                else game.Present(game.Route.data.pullDuration + 2);
                Synchronize();
                yield return opening;
                ok &= game.ResultsReady && panels.Root.activeSelf && panelGroup.interactable &&
                    panels.Replay.gameObject.activeInHierarchy && !panels.Demo.gameObject.activeInHierarchy &&
                    panels.ProjectedCrossings == game.Route.data.crossings.Length;
            }

            bool sounds = game.Sounds;
            if (sounds) game.ToggleSound();
            yield return FinishDemo();
            if (ok)
            {
                panels.Replay.onClick.Invoke();
                yield return new WaitUntil(() => !IsTransitioning);
                ok &= game.Level == 1 && !panels.Root.activeSelf && game.Score == 0;
                yield return FinishDemo();
            }
            if (ok)
            {
                panels.Primary.onClick.Invoke();
                yield return new WaitUntil(() => !IsTransitioning);
                ok &= game.Level == 2 && !panels.Root.activeSelf;
                yield return FinishDemo();
            }
            if (ok)
            {
                panels.Secondary.onClick.Invoke();
                yield return new WaitUntil(() => !IsTransitioning);
                ok &= game.State == RunState.Ready && levels.gameObject.activeSelf && !menu.activeSelf;
                // Follow the same menu and next-level buttons as a player, including
                // the transition from the previous final chapter to the new knots.
                levels.Slot(8).onClick.Invoke();
                levels.Begin.onClick.Invoke();
                yield return new WaitUntil(() => !IsTransitioning);
                for (int level = 8; ok && level <= KnotLevels.Count; level++)
                {
                    ok &= game.Level == level && !panels.Root.activeSelf;
                    yield return FinishDemo();
                    if (!ok || level == KnotLevels.Count) break;
                    panels.Primary.onClick.Invoke();
                    yield return new WaitUntil(() => !IsTransitioning);
                }
            }
            if (ok)
            {
                yield return Snap(directory, "FinalChapter.png");
                panels.Primary.onClick.Invoke();
                yield return new WaitUntil(() => !IsTransitioning);
                ok &= game.State == RunState.Ready && menu.activeSelf && !levels.gameObject.activeSelf;
            }
            game.SelectLevel(1);
            if (sounds) game.ToggleSound();
            report(ok);
        }

        IEnumerator Snap(string directory,string filename)
        {
            yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,filename));yield return new WaitForSeconds(.15f);
        }
    }
}
