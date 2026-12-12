using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JinlingKnot
{
    // Runs the actual runtime rules with injected timestamps; no alternate gameplay model.
    public static class MigrationChecks
    {
        static int checks;
        static void Check(bool condition,string label)
        {
            if(!condition)throw new Exception("Migration check failed: "+label);
            checks++;Debug.Log("CHECK PASS: "+label);
        }
        public static void Run(KnotGame game,string directory)
        {
            checks=0;var route=game.Route;var d=route.data;
            var trunks = game.city.willowTrunks;
            var leaves = game.city.willowLeaves;
            Check(trunks && leaves && trunks.enabled && !leaves.enabled &&
                trunks.sharedMaterial.GetFloat("_VertexInk") == 1 &&
                trunks.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0,
                "riverbank willows active (bind CityRig to trunk 183 and leaves 184 in the scene and ProjectSetup)");
            Check(d.turns.Length==13&&d.crossings.Length==13&&d.optionalEvents.Length==28,"original action counts");
            Check(d.pullFrames==241&&d.pullNodes==1251,"full contact simulation retained");
            for(int i=0;i<d.events.Length;i++)Check(Mathf.Abs(route.DistanceAt(d.events[i].time)-d.events[i].distance)<.001f,"beat distance "+i);
            game.StartGame(true);game.StepTo(d.endTime+.1f);
            Check(game.State==RunState.Revealing,"automatic full run");
            Check(game.Bends==13&&game.CrossingsPassed==13&&game.OptionalHits==28,"all automatic actions");
            game.Present(d.pullDuration+.1f);Check(game.State==RunState.Complete,"tightening and finale");
            game.StartGame(false);Check(game.Progress==0&&game.Score==0&&game.CrossingsPassed==0,"restart clears prior run");
            game.StepTo(2);Check(game.State==RunState.Failed,"missed bend fails");
            Manual(game,0,false);Check(game.State==RunState.Revealing&&game.OptionalHits==0,"manual required inputs; optional misses unpenalized");
            Manual(game,-.29f,false);Check(game.State==RunState.Revealing,"early edge inside timing window");
            Manual(game,.29f,false);Check(game.State==RunState.Revealing,"late edge inside timing window");
            Manual(game,0,true);Check(game.State==RunState.Failed,"wrong crossing direction fails");
            game.StartGame(false);game.Tap(route.bendTimes[0]-.31f);game.StepTo(2);Check(game.State==RunState.Failed,"input outside timing window rejected");
            game.StartGame(false);game.Pause();Check(game.State==RunState.Paused,"pause state");game.Pause();Check(game.State==RunState.Playing,"resume state");
            VerifyLevels(game);
            Directory.CreateDirectory(directory);File.WriteAllText(Path.Combine(directory,"checks.json"),"{\"passed\":"+checks+",\"failed\":0,\"engine\":\""+Application.unityVersion+"\"}");
        }

        static void VerifyLevels(KnotGame game)
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool sounds = game.Sounds;
            bool auto = game.AutoPlayEnabled;
            game.ResetGame();
            if (auto) game.ToggleAutoPlay();
            if (sounds) game.ToggleSound();
            try
            {
                VerifyPausedAutoPlay(game);
                game.SetTransitionLock(true);
                VerifyCues(game);
                for (int level = 1; level <= KnotLevels.Count; level++)
                {
                    string label = $"level {level} {KnotLevels.Title(level)}: ";
                    string resource = KnotLevels.RouteName(level);
                    Check(resource == (level == 1 ? "Route" : $"Route{level:00}"), label + "check route mapping");
                    var asset = Resources.Load<TextAsset>(resource);
                    Check(asset != null, label + "restore Resources/" + resource + ".json");
                    var source = JsonUtility.FromJson<RouteData>(asset.text);
                    game.SelectLevel(level);
                    var d = game.Route.data;
                    Check(game.Level == level && game.State == RunState.Ready && game.RunTime == 0 &&
                          game.Progress == 0 && game.Score == 0 && game.Bends == 0 &&
                          game.CrossingsPassed == 0 && game.OptionalHits == 0, label + "clear previous run on switch");
                    Check(d.points.Length == source.points.Length && game.Route.Total == source.distances[source.distances.Length - 1] &&
                          d.events.Length == source.events.Length, label + "load the selected route");
                    if (level >= 9)
                        Check(game.Route.HasPullDelays && d.pullDuration == 5f,
                            label + "rebuild the staged pull with preview_butterfly.py --install");
                    string key = game.SaveKey;
                    Check(!string.IsNullOrWhiteSpace(key) && key == KnotLevels.SaveKey(level) && keys.Add(key) &&
                          (level > 2 || key == $"Qinhuai{level:00}"), label + "use a unique key and preserve legacy saves");
                    if (level == 2)
                        Check(d.turns.Length == 17 && d.crossings.Length == 8 && d.optionalEvents.Length == 28,
                            label + "preserve second route actions");

                    game.StartGame(true);
                    game.StepTo(d.endTime + .1f);
                    Check(game.Demo && game.UsedAutoPlay && PerfectRun(game, d), label + "auto-play all notes");
                    Check(d.pullDuration > 0, label + "set a positive tightening duration");
                    game.Present(d.pullDuration * .5f);
                    Check(game.State == RunState.Revealing, label + "tighten before completion");
                    game.Present(d.pullDuration * .5f);
                    Check(game.State == RunState.Complete && game.UsedAutoPlay, label + "finish without recording a best");
                    game.Present(1.875f);
                    Check(!game.ResultsReady, label + "keep the finished knot visible before showing results");
                    game.Present(.125f);
                    Check(game.ResultsReady, label + "show results two seconds after tightening");

                    // Only demos reach Complete. Never expose a manual test result to the save path.
                    Manual(game, 0, false, true);
                    Check(!game.ResultsReady && !game.Demo && !game.UsedAutoPlay && PerfectRun(game, d), label + "manual inputs on every beat");
                }
            }
            finally
            {
                if (game.Level == 1) game.ResetGame();
                else game.SelectLevel(1);
                if (game.AutoPlayEnabled != auto) game.ToggleAutoPlay();
                if (sounds) game.ToggleSound();
                game.SetTransitionLock(false);
            }
            Check(game.Level == 1 && game.State == RunState.Ready && game.SaveKey == "Qinhuai01" &&
                  game.Score == 0 && game.Route.data.turns.Length == 13, "restore first level for UI capture");
        }

        static void VerifyPausedAutoPlay(KnotGame game)
        {
            // Use the same transition lock as the pause and resume buttons.
            void PauseOrResume()
            {
                game.SetTransitionLock(true);
                game.Pause();
                game.SetTransitionLock(false);
            }

            game.StartGame(false);
            PauseOrResume();
            game.ToggleAutoPlay();
            Check(game.State == RunState.Paused && game.Demo && !game.UsedAutoPlay, "defer demo takeover while paused");
            game.ToggleAutoPlay();
            PauseOrResume();
            game.StepTo(game.Route.data.optionalEvents[0].time);
            game.Tap(game.RunTime);
            Check(!game.Demo && !game.UsedAutoPlay && game.OptionalHits == 1 && game.Score == 100,
                "undo a paused toggle without losing manual score eligibility");

            PauseOrResume();
            game.ToggleAutoPlay();
            PauseOrResume();
            game.StepTo(game.Route.bendTimes[0] + .05f);
            Check(game.Demo && game.UsedAutoPlay && game.Bends == 1, "exclude a resumed demo from best scores");
            game.ToggleAutoPlay();
            Check(!game.Demo && game.UsedAutoPlay, "taking over again must not restore score eligibility");
            game.ResetGame();
        }

        static bool CueAt(KnotGame game, string expected, float beat)
        {
            return game.TryGetCue(out var action, out var seconds) &&
                   action == expected && Mathf.Abs(seconds - (beat - game.RunTime)) < .0001f;
        }

        // The first chart has overlapping tap and turn windows, then four automatic crossings.
        static void VerifyCues(KnotGame game)
        {
            game.StartGame(false);
            game.Pause();
            Check(!game.TryGetCue(out _, out _), "hide cues while paused");
            game.Pause();
            game.StepTo(1.1f);
            Check(CueAt(game, "轻点", 1), "keep a late tap in its window");
            game.StepTo(1.22f);
            Check(CueAt(game, "续弯", 1.5f), "prioritize the required bend over the previous optional tap");
            game.Tap(game.RunTime);
            Check(CueAt(game, "轻点", 2), "advance immediately after an early bend");
            game.StepTo(2.26f);
            Check(CueAt(game, "轻点", 2.5f), "match the nearest tap in overlapping windows");
            game.Tap(game.RunTime);
            game.StepTo(2.31f);
            Check(CueAt(game, "轻点", 3.25f), "skip expired and previously played taps");
            game.ToggleAutoPlay();
            game.StepTo(2.4f);
            Check(game.OptionalHits == 1, "auto-play must not award expired taps on takeover");
            game.StepTo(16.5f);
            game.ToggleAutoPlay();
            Check(CueAt(game, "上穿", 16.75f), "offer the first upper crossing");
            game.MouseWeave(game.RunTime);
            int score = game.Score;
            game.Weave(-1, game.RunTime);
            Check(game.Score == score && CueAt(game, "下穿", 17.5f), "ignore duplicate input on an armed crossing");
            game.StepTo(17.5f + .3f);
            Check(CueAt(game, "下穿", 17.5f), "keep a late required crossing through the last playable instant");
            game.StepTo(17.81f);
            Check(game.State == RunState.Failed && !game.TryGetCue(out _, out _), "expire the crossing and hide cues on failure");
            game.ResetGame();
        }

        static bool PerfectRun(KnotGame game, RouteData d)
        {
            return game.State == RunState.Revealing && game.Bends == d.turns.Length &&
                game.CrossingsPassed == d.crossings.Length && game.OptionalHits == d.optionalEvents.Length &&
                game.Score == 100 * (d.events.Length + d.optionalEvents.Length);
        }

        static void Manual(KnotGame game,float offset,bool wrongCrossing,bool includeOptional=false)
        {
            game.StartGame(false);
            var events = new List<(Beat note, bool tap)>();
            foreach (var e in game.Route.data.events) events.Add((e, e.action == "turn"));
            if (includeOptional)
                foreach (var e in game.Route.data.optionalEvents) events.Add((e, true));
            events.Sort((a,b)=>a.note.time.CompareTo(b.note.time));
            bool cuesMatch = true;
            foreach(var (e, tap) in events)
            {
                float t=e.time+offset;game.StepTo(t);
                if(game.State!=RunState.Playing)return;
                if (includeOptional)
                {
                    string expected = tap ? (e.action == "turn" ? "续弯" : "轻点")
                        : (game.Route.data.crossings[e.index].side > 0 ? "上穿" : "下穿");
                    cuesMatch &= CueAt(game, expected, e.time);
                }
                if(tap)game.Tap(t);
                else {float side=game.Route.data.crossings[e.index].side;game.Weave(wrongCrossing?-side:side,t);}
            }
            if (includeOptional)
                Check(cuesMatch && !game.TryGetCue(out _, out _),
                    $"level {game.Level}: match all playable beats and never prompt automatic crossings");
            game.StepTo(game.Route.data.endTime+.1f);
        }
    }
}
