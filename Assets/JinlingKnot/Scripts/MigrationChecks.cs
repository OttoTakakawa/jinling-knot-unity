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
            game.ResetGame();
            game.SetTransitionLock(true);
            if (sounds) game.ToggleSound();
            try
            {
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
                    game.Present(d.pullDuration * .5f + .1f);
                    Check(game.State == RunState.Complete && game.UsedAutoPlay, label + "finish without recording a best");

                    // Only demos reach Complete. Never expose a manual test result to the save path.
                    Manual(game, 0, false, true);
                    Check(!game.Demo && !game.UsedAutoPlay && PerfectRun(game, d), label + "manual inputs on every beat");
                }
            }
            finally
            {
                if (game.Level == 1) game.ResetGame();
                else game.SelectLevel(1);
                if (sounds) game.ToggleSound();
                game.SetTransitionLock(false);
            }
            Check(game.Level == 1 && game.State == RunState.Ready && game.SaveKey == "Qinhuai01" &&
                  game.Score == 0 && game.Route.data.turns.Length == 13, "restore first level for UI capture");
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
            foreach(var (e, tap) in events)
            {
                float t=e.time+offset;game.StepTo(t);
                if(game.State!=RunState.Playing)return;
                if(tap)game.Tap(t);
                else {float side=game.Route.data.crossings[e.index].side;game.Weave(wrongCrossing?-side:side,t);}
            }
            game.StepTo(game.Route.data.endTime+.1f);
        }
    }
}
