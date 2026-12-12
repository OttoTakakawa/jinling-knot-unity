"""Check exported two-pose levels without regenerating assets or starting Unity."""
import json
import re
import struct
import uuid

import numpy as np

from compose_levels import RES, distance_at, intersections


def require(ok, message):
    if not ok:
        raise ValueError(message)


def check_timing(d):
    t, s, v = (np.asarray(d[k], float) for k in ("times", "beatDistances", "velocities"))
    require(t.shape == s.shape == v.shape and len(t) >= 2 and t[0] == s[0] == 0
            and t[-1] == d["endTime"] and s[-1] == d["distances"][-1]
            and np.all(np.diff(t) > 0) and np.all(np.diff(s) > 0),
            "rebuild timing anchors from zero to the full route")
    # The derivative of each Hermite span is quadratic. Test its minimum as
    # well as both endpoints so the inverse search cannot skip a reversal.
    slope = np.diff(s) / np.diff(t)
    a = 3 * (v[:-1] + v[1:] - 2 * slope)
    b = 6 * slope - 4 * v[:-1] - 2 * v[1:]
    x = np.clip(np.divide(-b, 2 * a, out=np.zeros_like(a), where=a > 0), 0, 1)
    require(np.all(v >= 0) and np.all((a*x + b)*x + v[:-1] >= -1e-8),
            "correct velocities that reverse the route clock")

    expected = {("turn", i): p for i, p in enumerate(d["turns"])}
    expected.update({("cross", i): c["distance"] for i, c in enumerate(d["crossings"])
                     if not c["automatic"]})
    require(np.all(np.diff(d["turns"]) > 0) and np.all(np.diff([e["time"] for e in d["optionalEvents"]]) > 0),
            "sort turns and optional events into play order")
    for e in d["events"]:
        key = (e["action"], e["index"])
        require(expected.pop(key, None) == e["distance"], f"unexpected or misplaced required action {key}")
    require(not expected, f"restore missing required actions {list(expected)}")
    events = sorted(d["events"] + d["optionalEvents"], key=lambda e: e["time"])
    times = np.array([e["time"] for e in events], float)
    distances = np.array([e["distance"] for e in events], float)
    require(len(times) >= 2 and 0 < times[0] and times[-1] < t[-1], "put all inputs inside the run")
    i = np.diff(times).argmin()
    gap = times[i+1] - times[i]
    require(gap > .60 + 1e-9, f"separate inputs at {times[i]}s and {times[i+1]}s by more than 0.60s")
    require([n["time"] for n in d["notes"]] == times.tolist(), "align score notes to all input times")

    # Same 22 bisections as KnotRoute.TimeAt. Check against authored distances,
    # not the result of the forward pass, to catch errors in either direction.
    lo, hi = np.zeros_like(times), np.full_like(times, t[-1])
    for _ in range(22):
        mid = (lo + hi) * .5
        before = distance_at(mid, t, s, v) < distances
        lo, hi = np.where(before, mid, lo), np.where(before, hi, mid)
    bad = np.flatnonzero(~np.isclose(distance_at(times, t, s, v), distances, atol=1e-4, rtol=0)
                         | ~np.isclose((lo+hi)*.5, times, atol=1e-4, rtol=0))
    if len(bad):
        raise ValueError(f"repair time/distance mapping for {events[bad[0]]}")
    return gap


def check_weave(d):
    ds = np.asarray(d["distances"], float)
    start, end = (np.array([[p[k] for k in "xyz"] for p in d[name]], float)
                  for name in ("points", "tightened"))
    require(d["pullFrames"] == 2 and d["pullDuration"] > 0 and d["pullNodes"] == len(ds)
            and len(ds) >= 2 and ds[0] == 0
            and start.shape == end.shape == (len(ds), 3) and np.array_equal(ds, d["pullDistances"])
            and np.isfinite(end).all() and np.all(np.diff(ds) > 0)
            and np.allclose(np.linalg.norm(np.diff(start, axis=0), axis=1), np.diff(ds), atol=1e-5),
            "align both poses and pullDistances on the same arc-length grid")
    require(np.linalg.norm(np.diff(end, axis=0), axis=1).sum() < ds[-1],
            "tightened pose must shorten the strand")
    contacts = d["crossings"]
    pairs = np.array([[c["first"], c["distance"]] for c in contacts])
    side = np.array([c["side"] for c in contacts])
    require(len(side) and np.isin(side, [-1, 1]).all(), "supply a signed side for every crossing")
    samples = np.arange(len(ds))
    delay = np.asarray(d.get("pullDelays", []), float)
    if delay.size:
        require(delay.shape == ds.shape and np.all((delay >= 0) & (delay <= .30)),
                "supply a pull delay in [0, .30] for every node")
        require(np.ptp(end[:, 2]) <= .72*np.ptp(start[:, 2])
                and np.min((end-start)[[0, -1], 0]) >= 1,
                "tighten the body by at least 28% and draw both tails out")
    for t in (np.r_[np.linspace(0, 1, 25), .97] if delay.size else np.linspace(0, 1, 9)):
        # Same phased draw-in and final recoil as KnotRoute.Pull.
        u = np.clip((t-delay[:, None])/.64, 0, 1) if delay.size else t
        settle = .012*np.sin(np.pi*np.clip((t-.94)/.06, 0, 1))**2 if delay.size else 0
        pose = start + (end - start) * (u*u*(3 - 2*u) + settle)
        hits = intersections(pose[:, 2] + 1j*pose[:, 0])
        require(len(hits) == len(side), f"pull {t:.0%}: found {len(hits)} crossings, expected {len(side)}")
        nodes = np.array(hits)[:, :2]
        if t == 0:
            require(np.allclose(np.interp(nodes, samples, ds), pairs, atol=1e-4, rtol=0),
                    "recompute crossing first/second distances from the open pose")
            initial = nodes
        heights = np.interp(nodes, samples, pose[:, 1])
        # KnotRoute.TryTrack searches two neighbouring segments. The animated
        # rope radius reaches .163 in RopeMesh.UpdateRope.
        bad = np.flatnonzero((abs(nodes - initial) > 2).any(axis=1)
                             | ((heights[:, 1] - heights[:, 0]) * side <= 2 * .163))
        if len(bad):
            raise ValueError(f"pull {t:.0%}: restore tracking and over/under clearance at crossing {bad[0]}")


def audio_duration(path):
    # Single-stream Vorbis. The final Ogg granule counts PCM samples per channel.
    data = path.read_bytes()
    first = data.find(b"\x01vorbis")
    last = data.rfind(b"OggS")
    require(data.startswith(b"OggS") and last + 27 <= len(data) and last > first > 0 and first == 27 + data[26]
            and data[last+5] & 4 and data[14:18] == data[last+14:last+18],
            f"restore complete Vorbis stream in {path.name}")
    body = last + 27 + data[last+26]
    rate = struct.unpack_from("<I", data, first + 12)[0]
    require(rate and body + sum(data[last+27:body]) == len(data), f"repair truncated {path.name}")
    return struct.unpack_from("<q", data, last + 6)[0] / rate


def main():
    guids = {}
    for meta in RES.parents[1].rglob("*.meta"):
        match = re.search(rb"^guid: ([0-9a-fA-F]{32})\s*$", meta.read_bytes(), re.M)
        if match:
            guids.setdefault(match[1].decode().lower(), []).append(meta)
    catalog = (RES.parent / "Scripts/KnotLevels.cs").read_text(encoding="utf-8")
    count = int(re.search(r"const int Count = (\d+);", catalog)[1])
    require(count >= 11, "restore the three final knots in KnotLevels.cs")
    for number in range(3, count + 1):
        route, music = RES / f"Route{number:02}.json", RES / f"Weave{number:02}.ogg"
        try:
            d = json.loads(route.read_bytes())
            if 9 <= number <= 11:
                require(d.get("pullDelays") and d["pullDuration"] == 5 and
                        len(d["crossings"]) == {9: 34, 10: 6, 11: 18}[number],
                        "rebuild the staged knot with preview_butterfly.py --install")
            gap = check_timing(d)
            check_weave(d)
            seconds = audio_duration(music)
            required = d["endTime"] + d["pullDuration"]
            require(seconds >= required, f"extend {music.name} from {seconds:.3f}s to at least {required:.3f}s")
            for asset in (route, music):
                guid = uuid.uuid5(uuid.NAMESPACE_URL, "jinling-knot/" + asset.name).hex
                require(guids.get(guid) == [asset.with_suffix(asset.suffix + ".meta")],
                        f"restore unique {asset.name}.meta GUID {guid}, found {guids.get(guid)}")
            print(f"{route.stem} OK: min gap {gap:.3f}s, {len(d['crossings'])} crossings, audio {seconds:.2f}s")
        except KeyError as error:
            raise SystemExit(f"{route.name}: restore missing chart field {error}") from error
        except (OSError, ValueError, IndexError, TypeError, struct.error) as error:
            raise SystemExit(f"{route.name}: {error}") from error


if __name__ == "__main__":
    main()
