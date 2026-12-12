using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.EventSystems;

namespace JinlingKnot
{
    public enum RunState { Ready, Playing, Paused, Failed, Revealing, Complete }
    public sealed class KnotGame : MonoBehaviour
    {
        static readonly Color Horizon = new Color(.67f, .87f, .88f);
        static readonly Color Finale = new Color(.095f, .15f, .32f);
        const float MusicVolume = .7f, ResultsDelay = 2f;
        public CityRig city;
        public KnotRoute Route {get;private set;}
        public RunState State {get;private set;}
        public float Progress {get;private set;}
        public float RunTime {get;private set;}
        public int Bends {get;private set;}
        public int CrossingsPassed {get;private set;}
        public int OptionalHits {get;private set;}
        public int Score {get;private set;}
        public string Status {get;private set;} = "一线九穿 · 秦淮入画";
        public bool Demo {get;private set;}
        public bool AutoPlayEnabled {get;private set;}
        public bool UsedAutoPlay {get;private set;}
        public void ToggleAutoPlay()
        {
            if (State != RunState.Ready && State != RunState.Playing && State != RunState.Paused) return;
            AutoPlayEnabled = !(State == RunState.Ready ? AutoPlayEnabled : Demo); Demo = AutoPlayEnabled;
            if (State == RunState.Playing && Demo) UsedAutoPlay = true;
        }
        public void MouseWeave(float at)
        {
            int i=NextCrossing;if(i>=0)Weave(Route.data.crossings[i].side,at);
        }
        public bool Sounds {get;private set;}=true;
        public float Presentation {get;private set;}
        internal bool ResultsReady => State == RunState.Complete && Presentation >= Route.data.pullDuration + ResultsDelay;
        public string Feedback {get;private set;}="";
        public float FeedbackOpacity => Mathf.Clamp01(1-hitAge/.55f);
        public Vector3 ThreadHeadPosition => player.position;
        public Camera ViewCamera => cam;
        const float HitWindow = .3f;
        public int NextCrossing
        {
            get
            {
                for (int i = weaveArmed + 1; i < passed.Length; i++)
                    if (!passed[i] && !Route.data.crossings[i].automatic) return i;
                return -1;
            }
        }
        public int NextOptional => FindOptional(RunTime);

        static bool InWindow(float at, float beat) => at >= beat - HitWindow && at <= beat + HitWindow;

        // The first chart has taps half a second apart. In overlapping windows
        // both the hint and the input must target the closest unplayed tap.
        int FindOptional(float at)
        {
            int best = -1;
            var taps = Route.data.optionalEvents;
            for (int i = 0; i < taps.Length; i++)
            {
                float time = taps[i].time;
                if (optional[i] || at > time + HitWindow) continue;
                if (bendArmed && time < Route.bendTimes[Bends]) continue;
                if (best < 0 || Mathf.Abs(time - at) < Mathf.Abs(taps[best].time - at)) best = i;
                if (time >= at) break;
            }
            return best;
        }

        internal bool TryGetCue(out string action, out float seconds)
        {
            action = "";
            seconds = 0;
            if (State != RunState.Playing) return false;
            int bend = Bends + (bendArmed ? 1 : 0);
            int cross = NextCrossing;
            int tap = NextOptional;
            float turnTime = bend < Route.bendTimes.Length ? Route.bendTimes[bend] : float.PositiveInfinity;
            float weaveTime = cross >= 0 ? Route.weaveTimes[cross] : float.PositiveInfinity;
            float tapTime = tap >= 0 ? Route.data.optionalEvents[tap].time : float.PositiveInfinity;
            float next = Mathf.Min(turnTime, weaveTime);
            // Never let a late bonus mask a required action that can already be played.
            if (tapTime < next && !InWindow(RunTime, next)) next = tapTime;
            if (next > RunTime + 2.5f || RunTime > next + HitWindow) return false;
            seconds = next - RunTime;
            if (next == turnTime) action = "续弯";
            else if (next == tapTime) action = "轻点";
            else action = Route.data.crossings[cross].side > 0 ? "上穿" : "下穿";
            return true;
        }
        bool[] passed, optional;
        bool bendArmed;
        int weaveArmed=-1;
        double dspOrigin;
        double? pausedDspTime;
        AudioSource music, effects;
        Camera cam;
        Transform player, tail, hitRing, bendRing;
        Transform[] optionalRings;
        const float GuideStep = .72f, GuideAhead = 23f;
        LineRenderer[] guides;
        int firstGuide, endGuide;
        Material ropeMaterial, optionalMarkerMaterial, guideMaterial;
        RopeMesh rope;
        ThreadHeadVFX headVfx;
        Vector3 heading, focus, revealOrigin, revealFocus;
        float hitAge=1,hitSide,headAge;
        string captureDirectory;
        bool capture, capturedMid,capturedEnd,checkingUI,capturedVfx,capturedWeave;
        readonly Dictionary<float, AudioClip> tones = new Dictionary<float, AudioClip>();
        readonly Color jade=new Color(.58f,.89f,.87f), gold=new Color(1f,.79f,.22f);
        public bool IsPanorama => State==RunState.Revealing||State==RunState.Complete;
        void Awake()
        {
            Route=new KnotRoute();
            passed=new bool[Route.data.crossings.Length]; optional=new bool[Route.data.optionalEvents.Length];
            BuildWorld();
            gameObject.AddComponent<KnotUI>().Initialize(this);
            PrepareTones();
            ResetGame();
            string[] args=Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length;i++)if(args[i]=="--knot-capture"&&i+1<args.Length){capture=true;captureDirectory=args[i+1];Directory.CreateDirectory(captureDirectory);}
            if(capture)
            {
                try { MigrationChecks.Run(this,captureDirectory); }
                catch(Exception ex){Debug.LogException(ex);File.WriteAllText(Path.Combine(captureDirectory,"check-failure.txt"),ex.ToString());Application.Quit(1);return;}
                checkingUI=true;StartCoroutine(CaptureUIThenPlay());
            }
        }
        Material Flat(Color c, float glow=0)
        {
            var m=new Material(Shader.Find("Jinling/City"));m.SetColor("_Color",c);m.SetFloat("_Glow",glow);return m;
        }
        GameObject Ball(string name,Vector3 scale,Material mat,Transform parent=null)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name=name;o.layer=30;o.transform.SetParent(parent,false);o.transform.localScale=scale;
            Destroy(o.GetComponent<Collider>());o.GetComponent<Renderer>().sharedMaterial=mat;return o;
        }
        Transform Ring(string name,float radius,Material material)
        {
            var o=new GameObject(name);o.layer=30;var lr=o.AddComponent<LineRenderer>();lr.sharedMaterial=material;lr.useWorldSpace=false;lr.loop=true;lr.positionCount=48;lr.widthMultiplier=.045f;lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;lr.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}
            o.transform.SetParent(transform,false);return o.transform;
        }
        void OnDestroy()
        {
            foreach (var clip in tones.Values) Destroy(clip);
            if (ropeMaterial) Destroy(ropeMaterial);
            if (guideMaterial) Destroy(guideMaterial);
            if (optionalMarkerMaterial) Destroy(optionalMarkerMaterial);
        }
        void BuildWorld()
        {
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.85f,.88f,.72f);RenderSettings.ambientIntensity=1;
            RenderSettings.fog=false;RenderSettings.skybox=null;
            var sun=new GameObject("Lantern sunset").AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(.98f,.77f,.53f);sun.intensity=.65f;sun.transform.rotation=Quaternion.Euler(60,25,0);sun.shadows=LightShadows.None;
            cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Horizon;cam.fieldOfView=48;cam.nearClipPlane=.1f;cam.farClipPlane=250;cam.gameObject.AddComponent<AudioListener>();
            var cameraData = cam.GetUniversalAdditionalCameraData();
            cameraData.requiresDepthTexture = false;
            cameraData.requiresColorTexture = false;
            foreach(var renderer in city.GetComponentsInChildren<Renderer>(true))if(renderer.sharedMaterial&&renderer.sharedMaterial.shader.name=="Jinling/Water")renderer.gameObject.AddComponent<RiverReflection>();
            player=Ball("Golden thread head",Vector3.one*.46f,Flat(gold,.45f)).transform;player.SetParent(transform,false);
            var bead=Ball("Direction bead",Vector3.one*.11f,Flat(new Color(1,.94f,.77f)),player);bead.transform.localPosition=Vector3.forward*.5f;bead.transform.localScale=Vector3.one*(.11f/.46f);
            var band=Ring("Head equatorial band",.52f,Flat(new Color(.55f,.19f,.16f)));band.SetParent(player,false);band.localRotation=Quaternion.Euler(90,0,0);band.GetComponent<LineRenderer>().widthMultiplier=.035f;
            tail=Ball("Stationary tail cap",Vector3.one*.33f,Flat(gold)).transform;tail.SetParent(transform,false);
            ropeMaterial = Instantiate(Resources.Load<Material>("JinlingSilk"));
            rope=new GameObject("Permanent rope").AddComponent<RopeMesh>();rope.transform.SetParent(transform,false);rope.Initialize(Route,ropeMaterial);
            hitRing=Ring("Touch pulse",.4f,Flat(gold,.7f));hitRing.gameObject.SetActive(false);
            bendRing=Ring("Next bend",.48f,Flat(gold,.4f));
            BuildRouteMarkers();
            city.gameObject.AddComponent<RiverContactEffects>();
            headVfx=new GameObject("Thread head effects").AddComponent<ThreadHeadVFX>();headVfx.Initialize(this,player,cam);
            music=gameObject.AddComponent<AudioSource>();music.clip=Resources.Load<AudioClip>(KnotLevels.MusicName(1));music.playOnAwake=false;
            effects=gameObject.AddComponent<AudioSource>();effects.playOnAwake=false;effects.volume=.22f;
        }
        public int Level { get; private set; } = 1;
        public string SaveKey => KnotLevels.SaveKey(Level);
        void BuildRouteMarkers()
        {
            optionalRings=new Transform[optional.Length];
            if (!optionalMarkerMaterial) optionalMarkerMaterial=Flat(jade,.5f);
            var optionalMat=optionalMarkerMaterial;
            for(int i=0;i<optional.Length;i++){optionalRings[i]=Ring("Optional touch "+i,.3f,optionalMat);optionalRings[i].position=Route.Display(Route.data.optionalEvents[i].distance)+Vector3.up*.21f;}
            if (guides == null)
            {
                guideMaterial = Flat(new Color(1f,.90f,.61f),.3f);
                guides = new LineRenderer[Mathf.CeilToInt(GuideAhead / GuideStep)];
                for (int i = 0; i < guides.Length; i++)
                {
                    var o = new GameObject("Dashed guide " + i);
                    o.layer = 30;
                    o.transform.SetParent(transform, false);
                    var line = guides[i] = o.AddComponent<LineRenderer>();
                    line.sharedMaterial = guideMaterial;
                    line.positionCount = 2;
                    line.widthMultiplier = .045f;
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            foreach (var line in guides) line.gameObject.SetActive(false);
            firstGuide = endGuide = 0;
        }

        void UpdateGuides(bool visible)
        {
            // A segment retains its slot as long as it is in the look-ahead window.
            // On a normal frame only the two ends can enter or leave the window.
            int start = visible ? Mathf.FloorToInt((Progress + .35f) / GuideStep) + 1 : 0;
            int end = visible ? Mathf.CeilToInt(Mathf.Min(Progress + GuideAhead, Route.data.wrapStart) / GuideStep) : 0;
            if (start == firstGuide && end == endGuide) return;
            for (int i = firstGuide; i < endGuide; i++)
                if (i < start || i >= end) guides[i % guides.Length].gameObject.SetActive(false);
            for (int i = start; i < end; i++)
            {
                if (i >= firstGuide && i < endGuide) continue;
                float d = i * GuideStep;
                var line = guides[i % guides.Length];
                line.SetPosition(0, Route.Display(d) + Vector3.up * .15f);
                line.SetPosition(1, Route.Display(Mathf.Min(d + GuideStep/2, Route.data.wrapStart)) + Vector3.up * .15f);
                line.gameObject.SetActive(true);
            }
            firstGuide = start;
            endGuide = end;
        }
        public void SelectLevel(int level)
        {
            if (level == Level) return;
            var next = new KnotRoute(KnotLevels.RouteName(level));
            var song = Resources.Load<AudioClip>(KnotLevels.MusicName(level));
            if (!song || (level != 2 && song.length < next.data.endTime))
                throw new InvalidOperationException($"Check the length of Resources/{KnotLevels.MusicName(level)}");
            music.Stop();
            Route = next;
            Level = level;
            foreach (var marker in optionalRings) { marker.gameObject.SetActive(false); Destroy(marker.gameObject); }
            rope.gameObject.SetActive(false); Destroy(rope.gameObject);
            passed = new bool[Route.data.crossings.Length]; optional = new bool[Route.data.optionalEvents.Length];
            rope = new GameObject("Permanent rope").AddComponent<RopeMesh>(); rope.transform.SetParent(transform,false); rope.Initialize(Route,ropeMaterial);
            BuildRouteMarkers();
            PrepareTones();
            music.clip = song;
            ResetGame();
        }
        public void ResetGame()
        {
            if(headVfx)headVfx.Clear();
            music.Stop();effects.Stop();Array.Clear(passed,0,passed.Length);Array.Clear(optional,0,optional.Length);
            pausedDspTime = null;
            music.volume = MusicVolume;
            music.loop = Level == 2;
            Progress=RunTime=Presentation=0;Bends=CrossingsPassed=OptionalHits=Score=0;weaveArmed=-1;bendArmed=false;headAge=0;hitAge=1;
            State=RunState.Ready;Status="一线九穿 · 秦淮入画";Feedback="";
            city.Darkness(0);city.Reveal(0);rope.UpdateRope(0,-1);ropeMaterial.SetFloat("_Clock",0);
            player.position=Route.Display(0)+Vector3.up*.14f;player.rotation=Quaternion.LookRotation(Route.Tangent(0));player.localScale=Vector3.one*.001f;
            tail.position=player.position;tail.gameObject.SetActive(false);heading=Route.Tangent(0);focus=player.position+heading*3.3f;
            cam.fieldOfView=48;cam.backgroundColor=Horizon;Follow(0,true);UpdateMarkers();
        }
        bool transitionLocked;
        public void SetTransitionLock(bool locked)
        {
            if (locked == transitionLocked) return;
            transitionLocked = locked;
            if (State != RunState.Playing) return;
            if (locked) PauseAudio();
            else ResumeAudio();
        }
        void PauseAudio()
        {
            double now = AudioSettings.dspTime;
            // A scheduled direct start can still be in its silent lead-in.
            if (now < dspOrigin) { music.Stop(); return; }
            pausedDspTime = now;
            music.Pause();
            effects.Pause();
        }
        void ResumeAudio()
        {
            if (Demo) UsedAutoPlay = true;
            if (pausedDspTime.HasValue)
            {
                // Shift the beat clock by exactly the paused DSP interval. Seeking
                // to the previous rendered frame loses time on repeated pauses.
                dspOrigin += AudioSettings.dspTime - pausedDspTime.Value;
                pausedDspTime = null;
                music.UnPause();
                effects.UnPause();
                return;
            }
            // A countdown holds a new run at zero and has no paused voice yet.
            dspOrigin = AudioSettings.dspTime;
            music.Play();
        }
        public void StartGame(bool demo)
        {
            ResetGame();Demo=demo||AutoPlayEnabled;UsedAutoPlay=Demo;State=RunState.Playing;Status=Demo?"循音观织 · 自动演示":"跟随拨弦 · 到拍续弯";
            dspOrigin=AudioSettings.dspTime+.15;music.time=0;if(!transitionLocked)music.PlayScheduled(dspOrigin);
        }
        public void ToggleSound(){Sounds=!Sounds;music.mute=effects.mute=!Sounds;}
        public void Pause()
        {
            if (State == RunState.Playing)
            {
                if (!transitionLocked) PauseAudio();
                State = RunState.Paused;
            }
            else if (State == RunState.Paused)
            {
                State = RunState.Playing;
                if (!transitionLocked) ResumeAudio();
            }
        }
        public void Tap(float at)
        {
            if(State!=RunState.Playing)return;
            if(Bends<Route.bendTimes.Length && InWindow(at,Route.bendTimes[Bends]))
            {
                if(!bendArmed){bendArmed=true;Hit(Route.data.turns[Bends],Mathf.Abs(at-Route.bendTimes[Bends]),0,false,Route.bendTimes[Bends]);}return;
            }
            int best = FindOptional(at);
            if (best < 0) return;
            var e = Route.data.optionalEvents[best];
            if (!InWindow(at, e.time)) return;
            optional[best] = true;
            OptionalHits++;
            Hit(e.distance, Mathf.Abs(at - e.time), 0, true, e.time);
        }
        public void Weave(float side,float at)
        {
            if(State!=RunState.Playing)return;
            int i=NextCrossing;if(i<0 || weaveArmed>=0 || !InWindow(at,Route.weaveTimes[i]))return;
            if(side!=Route.data.crossings[i].side){Fail(side>0?"此处需要下穿 ↓":"此处需要上穿 ↑");return;}
            weaveArmed=i;Hit(Route.data.crossings[i].distance,Mathf.Abs(at-Route.weaveTimes[i]),side,false,Route.weaveTimes[i]);
        }
        public void StepTo(float time)
        {
            if(State!=RunState.Playing)return;
            // Substeps preserve action order even during a slow rendered frame.
            while(RunTime<time&&State==RunState.Playing)
            {
                RunTime=Mathf.Min(time,RunTime+1f/120);Progress=Route.DistanceAt(RunTime);
                if(Demo)
                {
                    if(Bends<Route.bendTimes.Length&&RunTime>=Route.bendTimes[Bends])Tap(Route.bendTimes[Bends]);
                    int w=NextCrossing;if(w>=0&&RunTime>=Route.weaveTimes[w])Weave(Route.data.crossings[w].side,Route.weaveTimes[w]);
                    for(int j=0;j<optional.Length;j++)
                    {
                        var e=Route.data.optionalEvents[j];
                        if(optional[j] || RunTime < e.time || RunTime > e.time + HitWindow) continue;
                        optional[j]=true;OptionalHits++;Hit(e.distance,0,0,true,e.time);
                    }
                }
                if(Bends<Route.data.turns.Length&&Progress>=Route.data.turns[Bends])
                {
                    if(bendArmed){Bends++;bendArmed=false;}
                    else if(RunTime>Route.bendTimes[Bends]+HitWindow)Fail("错过节拍 · 拨弦重音时点击续弯");
                }
                for(int i=0;i<passed.Length;i++)if(!passed[i]&&Progress>=Route.data.crossings[i].distance)
                {
                    if(Route.data.crossings[i].automatic||weaveArmed==i){passed[i]=true;CrossingsPassed++;if(weaveArmed==i)weaveArmed=-1;}
                    else if(RunTime>Route.weaveTimes[i]+HitWindow)Fail(Route.data.crossings[i].side>0?"错过上穿 ↑":"错过下穿 ↓");
                }
                if(State==RunState.Playing&&Progress>=Route.Total-.0001f)Finish();
            }
        }
        void Fail(string reason){State=RunState.Failed;Status=reason;music.Stop();}
        float revealHeight;
        void Finish()
        {
            State = RunState.Revealing;
            Presentation = 0;
            revealOrigin = cam.transform.position;
            revealFocus = focus;
            Status = "一线成结 · 回环收拢";
            revealHeight = 30;
            if (!Route.HasPullDelays) return;
            // Hold one frame for both poses, including the two extending tails.
            // At 43 degrees vertical FOV reserve a margin for the head and the oblique view.
            float halfSpan = 0;
            foreach (var pose in new[] { Route.data.points, Route.data.tightened })
            foreach (var p in pose)
                halfSpan = Mathf.Max(halfSpan, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z) / cam.aspect));
            revealHeight = halfSpan * 2.95f;
        }
        public void Present(float dt)
        {
            Presentation+=dt;
            // Level 2 reuses a shorter looping score. Let the other tracks play
            // their authored endings without changing their volume.
            if (music.loop && Presentation >= Route.data.pullDuration)
            {
                float elapsed = Presentation - Route.data.pullDuration;
                music.volume = Mathf.SmoothStep(MusicVolume, 0, Mathf.Clamp01(elapsed / ResultsDelay));
                if (elapsed >= ResultsDelay)
                {
                    music.loop = false;
                    music.Stop();
                }
            }
            if (State == RunState.Complete) return;
            float amount=Mathf.Clamp01(Presentation/Route.data.pullDuration);
            rope.UpdateRope(Route.Total,amount);
            player.position=Route.Display(Route.Total,amount)+Vector3.up*.14f;player.rotation=Quaternion.LookRotation(Route.Tangent(Route.Total,amount));player.localScale=Vector3.one*.46f;
            tail.gameObject.SetActive(true);tail.position=Route.Display(0,amount)+Vector3.up*.14f;tail.localScale=Vector3.one*.33f;
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(Presentation / (Route.HasPullDelays ? 1.6f : 4.8f)));
            if (Level <= 2)
            {
                cam.transform.position=Vector3.Lerp(revealOrigin,new Vector3(0,62,-8),t);
                cam.transform.LookAt(Vector3.Lerp(revealFocus,new Vector3(0,0,-2),t));
            }
            else
            {
                // Orbit into the selection card's Z-right / X-down view. Keep a
                // horizontal offset throughout so the camera never rolls over.
                Vector3 offset = revealOrigin - revealFocus;
                float yaw = (float)Math.Atan2(offset.z, offset.x) * (1 - t);
                float radius = Mathf.Lerp(Mathf.Sqrt(offset.x*offset.x + offset.z*offset.z), 3, t);
                Vector3 centre = Vector3.Lerp(revealFocus, Vector3.up, t);
                cam.transform.position = centre + new Vector3(radius*Mathf.Cos(yaw),
                    Mathf.Lerp(offset.y, revealHeight, t), radius*Mathf.Sin(yaw));
                cam.transform.LookAt(centre);
            }
            cam.fieldOfView=Mathf.Lerp(48,43,t);
            float dark=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,4.5f,Presentation));city.Darkness(dark);cam.backgroundColor=Color.Lerp(Horizon,Finale,dark);
            if(amount>=1){State=RunState.Complete;Status="绳结收紧 · 一线成结";}
        }
        float InputTime => Mathf.Max(RunTime,(float)(AudioSettings.dspTime-dspOrigin));
        void Update()
        {
            // A script reload can invalidate the route before the editor exits Play.
            if (Route == null) return;
            if(transitionLocked)return;
            float dt=Time.deltaTime;
            if(!capture)
            {
                if(State!=RunState.Ready && Input.GetKeyDown(KeyCode.R)){GetComponent<KnotUI>().Transition(()=>StartGame(false));return;}
                if(Input.GetKeyDown(KeyCode.D)){ToggleAutoPlay();return;}
                if(Input.GetKeyDown(KeyCode.Escape)){GetComponent<KnotUI>().Escape();return;}
                if(State==RunState.Playing&&!Demo)
                {
                    bool ui=EventSystem.current&&EventSystem.current.IsPointerOverGameObject();
                    if((Input.GetMouseButtonDown(0)&&!ui)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow))Tap(InputTime);
                    if(Input.GetMouseButtonDown(1)&&!ui)MouseWeave(InputTime);
                    if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.UpArrow))Weave(1,InputTime);
                    if(Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.DownArrow))Weave(-1,InputTime);
                }
            }
            if(State==RunState.Playing)
            {
                StepTo(Mathf.Max(0,(float)(AudioSettings.dspTime-dspOrigin)));
                rope.UpdateRope(Progress,-1);ropeMaterial.SetFloat("_Clock",RunTime);
                player.position=Route.Display(Progress)+Vector3.up*.14f;player.rotation=Quaternion.LookRotation(Route.Tangent(Progress));
                float cap=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,.9f,Progress));tail.gameObject.SetActive(cap>0);tail.localScale=Vector3.one*.33f*cap;
                if(Progress<Route.data.wrapStart)Follow(dt);
            }
            else if(IsPanorama)Present(dt);
            else if(State==RunState.Failed){var p=player.position;p.y=Mathf.Max(-.6f,p.y-dt*2);player.position=p;}
            if(State!=RunState.Paused)
            {
                headAge+=dt;hitAge+=dt;
                float entry=Mathf.SmoothStep(0,1,headAge/.28f);float pulse=Mathf.Exp(-hitAge*9)*Mathf.Sin(Mathf.Clamp01(hitAge/.55f)*Mathf.PI);
                player.localScale=new Vector3(.46f*(1-pulse*.12f),.46f*(1+pulse*hitSide*.42f),.46f*(1+pulse*.16f))*entry;
                hitRing.gameObject.SetActive(false);hitRing.localScale=Vector3.one*(1+hitAge*3);
            }
            city.Reveal(Progress);UpdateMarkers();
            if(capture&&!checkingUI&&!capturedVfx&&RunTime>10&&hitAge<.08f){capturedVfx=true;StartCoroutine(Capture("HeadVFX.png"));}
            if(capture&&!checkingUI&&!capturedWeave&&RunTime>15&&Mathf.Abs(hitSide)>.5f&&hitAge>.12f&&hitAge<.3f){capturedWeave=true;StartCoroutine(Capture("WeaveVFX.png"));}
            if(capture&&!checkingUI&&!capturedMid&&RunTime>=19){capturedMid=true;StartCoroutine(Capture("Gameplay.png"));}
            if(capture&&!checkingUI&&!capturedEnd&&State==RunState.Complete){capturedEnd=true;StartCoroutine(CaptureFinal());}
            if(capture&&!checkingUI&&State==RunState.Failed){File.WriteAllText(Path.Combine(captureDirectory,"runtime-failure.txt"),Status);Application.Quit(1);}
        }
        void Follow(float dt,bool instant=false)
        {
            float blend=instant?1:1-Mathf.Exp(-dt*2.5f);Vector3 flat=Route.Tangent(Progress);flat.y=0;
            heading=Vector3.Slerp(heading,flat.normalized,blend).normalized;
            focus=Vector3.Lerp(focus,player.position+heading*3.3f,instant?1:1-Mathf.Exp(-dt*6));
            cam.transform.position=focus-heading*16-Vector3.Cross(heading,Vector3.up)*9+Vector3.up*11;cam.transform.LookAt(focus);
        }
        void UpdateMarkers()
        {
            bool play=State==RunState.Playing||State==RunState.Ready;
            UpdateGuides(play && (Bends < Route.data.turns.Length || NextCrossing >= 0));
            for(int i=0;i<optional.Length;i++){float until=Route.data.optionalEvents[i].time-RunTime;optionalRings[i].gameObject.SetActive(play&&!optional[i]&&until>=-.3f&&until<2);optionalRings[i].localScale=Vector3.one*Mathf.Lerp(1.25f,.75f,Mathf.Clamp01(1-until/.8f));}
            bool bend=play&&!bendArmed&&Bends<Route.data.turns.Length&&Route.data.turns[Bends]-Progress<14;
            bendRing.gameObject.SetActive(bend);
            if(bend){bendRing.position=Route.Display(Route.data.turns[Bends])+Vector3.up*.2f;bendRing.localScale=Vector3.one*Mathf.Lerp(1.45f,.85f,Mathf.Clamp01(1-(Route.bendTimes[Bends]-RunTime)/.75f));}
        }
        void Hit(float distance,float error,float side,bool optionalHit,float noteTime)
        {
            hitAge=0;hitSide=side;hitRing.position=Route.Display(distance)+Vector3.up*.2f;
            if(headVfx)headVfx.Pulse(hitRing.position,side,optionalHit);
            Feedback=optionalHit?"轻点 · 合鸣":side>0?"上穿 · 合拍":side<0?"下穿 · 合拍":"续弯 · 合拍";
            Score+=error<.12f?100:60;
            if(Application.isPlaying&&Sounds)effects.PlayOneShot(MakeTone(noteTime,side));
        }
        void PrepareTones()
        {
            // The synthesizer depends only on frequency. Share pitches between
            // charts and allocate the small set of clips outside the hit window.
            foreach (var e in Route.data.events)
                MakeTone(e.time, e.action == "turn" ? 0 : Route.data.crossings[e.index].side);
            foreach (var e in Route.data.optionalEvents) MakeTone(e.time, 0);
        }
        AudioClip MakeTone(float time,float side)
        {
            float f=Route.PitchAt(time)*(side<0?.5f:1);
            if(tones.TryGetValue(f,out var clip))return clip;
            const int rate=44100;int n=(int)(rate*.32f);var data=new float[n];
            for(int i=0;i<n;i++){float t=(float)i/rate;data[i]=(Mathf.Sin(2*Mathf.PI*f*t)+.25f*Mathf.Sin(4*Mathf.PI*f*t))*Mathf.Exp(-t*17)*Mathf.Min(1,t*400)*.3f;}
            clip=AudioClip.Create("Touch "+f,n,1,rate,false);clip.SetData(data,0);tones[f]=clip;return clip;
        }
        IEnumerator Capture(string file){if(file=="HeadVFX.png")yield return new WaitForSeconds(.14f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,file));}
        IEnumerator CaptureUIThenPlay()
        {
            yield return GetComponent<KnotUI>().VerifyFlow(captureDirectory);
            checkingUI=false;
            StartGame(true);
        }
        IEnumerator CaptureFinal()
        {
            yield return new WaitForSeconds(.6f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,"Finale.png"));
            File.WriteAllText(Path.Combine(captureDirectory,"runtime.json"),"{\"state\":\""+State+"\",\"bends\":"+Bends+",\"crossings\":"+CrossingsPassed+",\"optional\":"+OptionalHits+",\"score\":"+Score+",\"graphics\":\""+SystemInfo.graphicsDeviceName+"\"}");
            while (!ResultsReady) yield return null;
            yield return new WaitForSeconds(.4f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,"Completed.png"));
            yield return new WaitForSeconds(1);Application.Quit();
        }
    }
}
