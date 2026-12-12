using System;
using UnityEngine;

namespace JinlingKnot
{
    [Serializable] public class Crossing { public float first, distance, side; public bool automatic; }
    [Serializable] public class Beat { public string action; public int index; public float time, distance; }
    [Serializable] public class ScoreNote { public float time, pitch; }
    [Serializable] public class RouteData
    {
        public Vector3[] points, tightened;
        public float[] distances, turns, times, beatDistances, velocities, pullDistances;
        public Crossing[] crossings;
        public Beat[] events, optionalEvents;
        public ScoreNote[] notes;
        public float wrapStart, endTime, pullDuration;
        public float[] pullDelays;
        public int pullFrames, pullNodes;
    }
    // Coordinates are converted once from Godot RH to Unity LH by reflecting Z.
    public sealed class KnotRoute
    {
        public readonly RouteData data;
        public readonly float[] bendTimes, weaveTimes;
        readonly float[] pull;
        readonly int firstCachedFrame;
        internal bool HasPullDelays => data.pullDelays != null && data.pullDelays.Length > 0;
        public float Total => data.distances[data.distances.Length - 1];
        public KnotRoute(string resource = "Route", bool previewOnly = false)
        {
            var asset = Resources.Load<TextAsset>(resource);
            if (asset == null) throw new InvalidOperationException($"Missing knot resource {resource}");
            data = JsonUtility.FromJson<RouteData>(asset.text);
            if (data.tightened != null && data.tightened.Length > 0)
            {
                // Both poses share an arc-length grid. Preserve the original over/under order.
                if (HasPullDelays &&
                    (data.pullDelays.Length != data.pullNodes ||
                     Array.Exists(data.pullDelays, x => !(x >= 0 && x <= .30f))))
                    throw new InvalidOperationException($"Check the per-node pull delays in {resource}");
                if (data.pullFrames != 2 || data.pullNodes != data.points.Length ||
                    data.pullNodes != data.tightened.Length || data.pullNodes != data.pullDistances.Length)
                    throw new InvalidOperationException($"Inconsistent tightening poses in {resource}");
            }
            else if (data.pullFrames > 0)
            {
                var cache = Resources.Load<TextAsset>("KnotPull" + resource.Substring("Route".Length));
                int stride = data.pullNodes * 4;
                if (cache == null || cache.dataSize != data.pullFrames * stride * sizeof(float))
                    throw new InvalidOperationException($"Incomplete knot pull cache for {resource}");
                firstCachedFrame = previewOnly ? data.pullFrames - 1 : 0;
                pull = new float[(data.pullFrames - firstCachedFrame) * stride];
                cache.GetData<float>().GetSubArray(firstCachedFrame * stride, pull.Length).CopyTo(pull);
            }
            bendTimes = new float[data.turns.Length]; weaveTimes = new float[data.crossings.Length];
            foreach (var e in data.events)
                if (e.action == "turn") bendTimes[e.index] = e.time; else weaveTimes[e.index] = e.time;
        }
        public static int Index(float[] ds, float d)
        {
            int low = 0, high = ds.Length - 2;
            while (low < high) { int mid = (low + high + 1) / 2; if (ds[mid] <= d) low = mid; else high = mid - 1; }
            return low;
        }
        public Vector3 Position(float d)
        {
            int i = Index(data.distances, d);
            return Vector3.Lerp(data.points[i], data.points[i + 1], Mathf.InverseLerp(data.distances[i], data.distances[i + 1], d));
        }
        Vector3 PullNode(int n, int f)
        {
            if (pull == null) return f == 0 ? data.points[n] : data.tightened[n];
            int i = (Math.Max(0, f - firstCachedFrame) * data.pullNodes + n) * 4;
            return new Vector3(pull[i], pull[i + 1], -pull[i + 2]);
        }
        // Tightening slides the first knot through its crossings. Follow the two intersecting
        // segments in the XZ plane from one cached frame to the next, independent of playback FPS.
        internal float[,] LowerStrandTracks()
        {
            var tracks = new float[data.pullFrames, data.crossings.Length];
            for (int c = 0; c < data.crossings.Length; c++)
            {
                var crossing = data.crossings[c];
                int first = Index(data.pullDistances, crossing.first);
                int second = Index(data.pullDistances, crossing.distance);
                for (int frame = 0; frame < data.pullFrames; frame++)
                {
                    if (TryTrack(frame, ref first, ref second, crossing.side > 0, out tracks[frame, c])) continue;
                    // An edited cache can lose a crossing. Do not break gameplay for a missing ink accent.
                    tracks[frame, c] = -1;
                }
            }
            return tracks;
        }

        static float CrossXZ(Vector3 a, Vector3 b) => a.x * b.z - a.z * b.x;

        bool TryTrack(int frame, ref int first, ref int second, bool lowerFirst, out float lower)
        {
            int last = data.pullNodes - 2;
            for (int a = Math.Max(0, first - 2); a <= Math.Min(last, first + 2); a++)
            {
                Vector3 p = PullNode(a, frame), u = PullNode(a + 1, frame) - p;
                for (int b = Math.Max(0, second - 2); b <= Math.Min(last, second + 2); b++)
                {
                    Vector3 q = PullNode(b, frame), v = PullNode(b + 1, frame) - q;
                    float det = CrossXZ(u, v);
                    if (Math.Abs(det) < 1e-8f) continue;
                    float s = CrossXZ(q - p, v) / det, t = CrossXZ(q - p, u) / det;
                    if (s < 0 || s > 1 || t < 0 || t > 1) continue;
                    first = a;
                    second = b;
                    int i = lowerFirst ? a : b;
                    lower = Mathf.Lerp(data.pullDistances[i], data.pullDistances[i + 1], lowerFirst ? s : t);
                    return true;
                }
            }
            lower = 0;
            return false;
        }

        internal float PullFrame(float amount)
        {
            float t = Mathf.Clamp01(amount);
            return pull == null ? t * t * (3f - 2f * t) : t * (data.pullFrames - 1);
        }
        // A contact pair shares nearly the same delay. The close weave
        // seats first and the ears follow, then the tension settles.
        Vector3 DrawIn(int i, float amount, float settle)
        {
            float t = Mathf.Clamp01((amount - data.pullDelays[i]) / .64f);
            return data.points[i] + (data.tightened[i] - data.points[i]) * (t*t*(3-2*t) + settle);
        }

        public Vector3 Pull(float d, float amount)
        {
            if (data.pullFrames == 0) return Position(d);
            int i = Index(data.pullDistances, d);
            float u = Mathf.InverseLerp(data.pullDistances[i], data.pullDistances[i + 1], d);
            if (HasPullDelays && pull == null)
            {
                float settle = amount > .94f && amount < 1 ? Mathf.Sin(Mathf.PI*(amount-.94f)/.06f) : 0;
                settle *= .012f * settle;
                return Vector3.Lerp(DrawIn(i, amount, settle), DrawIn(i + 1, amount, settle), u);
            }
            float frame = PullFrame(amount);
            int f = Mathf.Min((int)frame, data.pullFrames - 2);
            return Vector3.Lerp(Vector3.Lerp(PullNode(i, f), PullNode(i + 1, f), u), Vector3.Lerp(PullNode(i, f + 1), PullNode(i + 1, f + 1), u), frame - f);
        }
        // Compress only the rendered relief. Keep the original 3D arc lengths,
        // crossing tests and pull cache independent of the oblique game camera.
        internal const float Relief = .04f;
        public Vector3 Display(float d, float amount = -1)
        {
            Vector3 point = amount < 0 ? Position(d) : Pull(d, amount);
            point.y = .90f + (point.y - .90f) * Relief;
            return point;
        }
        public Vector3 Tangent(float d, float amount = -1) => (Display(Mathf.Min(Total, d + .12f), amount) - Display(Mathf.Max(0, d - .12f), amount)).normalized;
        public float DistanceAt(float time)
        {
            if (time >= data.endTime) return Total;
            int i = Index(data.times, time);
            float dt = data.times[i + 1] - data.times[i], t = Mathf.Clamp01((time - data.times[i]) / dt), t2 = t*t, t3 = t2*t;
            return (2*t3-3*t2+1)*data.beatDistances[i] + (t3-2*t2+t)*dt*data.velocities[i] + (-2*t3+3*t2)*data.beatDistances[i+1] + (t3-t2)*dt*data.velocities[i+1];
        }
        public float TimeAt(float distance)
        {
            float a = 0, b = data.endTime;
            for (int i = 0; i < 22; i++) { float m = (a+b)*.5f; if (DistanceAt(m) < distance) a=m; else b=m; }
            return (a+b)*.5f;
        }
        public float PitchAt(float time)
        {
            float best = float.MaxValue, pitch = 74;
            foreach (var n in data.notes) if (Mathf.Abs(n.time-time)<best) { best=Mathf.Abs(n.time-time); pitch=n.pitch; }
            return 440*Mathf.Pow(2,(pitch-69)/12);
        }
    }
}
