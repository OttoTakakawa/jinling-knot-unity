"""Author the six Qinhuai variations. Run from the repository with Python 3 + NumPy."""
import json
import uuid
from pathlib import Path

import numpy as np
from numpy import cos, exp, pi, sin

RES = Path(__file__).resolve().parents[1] / "Assets/JinlingKnot/Resources"
# BPM, beats of play, minimum separation in eighth notes, pitch motif (MIDI).
PIECES = {
    3: (84, 44, 4, [69, 74, 76, 78, 76, 74, 71, 69]),
    4: (90, 48, 4, [74, 78, 81, 83, 81, 78, 76, 78]),
    5: (96, 56, 3, [76, 78, 81, 76, 78, 74, 71, 76]),
    6: (104, 72, 3, [69, 71, 74, 78, 76, 81, 78, 74]),
    7: (112, 68, 3, [74, 76, 71, 74, 78, 81, 76, 78]),
    8: (120, 104, 3, [74, 78, 81, 86, 83, 81, 78, 76]),
}


def design(level):
    """Draw in the same horizontal Z, downward X plane as KnotSilhouette."""
    t = np.linspace(0, 2*pi, 8193)
    if level == 3:  # Overlapping moons, reflected across the narrow central eye.
        z = cos(t) + .575*cos(3*t) + 1j*(sin(2*t) + .21*sin(4*t))
    elif level == 4:  # Four intersecting arches around a diamond window.
        z = exp(3j*t) + .63*exp(-1j*t)
    elif level == 5:  # A narrow waist and two pairs of swept wings.
        z = 1.61*sin(2*t)*(1 - .07*cos(2*t)) + 1j*sin(5*t)*(1 - .18*cos(2*t))
    elif level == 6:  # Six overlapping light halos.
        z = (exp(5j*t) + .69*exp(-1j*t))*exp(1j*pi/6)
    elif level == 7:  # A single shuttle traverses the two diagonal thread families.
        z = 1.17*cos(3*t) + 1j*cos(4*t + pi/6)
    else:  # Eight lobes around an octagonal centre.
        z = exp(5j*t) + .60*exp(-3j*t)
    z = z[:-1]
    z = z - (max(z.real)+min(z.real) + 1j*(max(z.imag)+min(z.imag)))/2
    # Start near the bottom edge, leaving room between the two gold end caps.
    z = np.roll(z, -np.argmax(z.imag - .2*abs(z.real)))
    z = np.r_[z, z[0]]
    z *= 20.4 / max(np.ptp(z.real), np.ptp(z.imag))
    arc = np.r_[0., np.cumsum(abs(np.diff(z)))]
    z = np.interp(np.linspace(.60, arc[-1]-.60, int(arc[-1]/.16)), arc, z)
    # Open pose fans the outer loops out and shears the inner weave. The finish
    # tucks the waist back in and restores the drawing's original symmetry.
    radius = abs(z)/max(abs(z))
    lean = [.18, -.23, .20, -.18, .14, -.22][level-3]
    opened = z*(1.00 + .37*(1-radius)**2)*exp(1j*lean*(1.5-radius))
    opened = 1.06*opened.real + 1.12j*opened.imag
    closed = z*(.72 + .10*radius)
    return opened, closed


def intersections(z):
    """Return (first segment coordinate, later coordinate, angle sine)."""
    v = np.diff(z)
    hits = []
    for i, a in enumerate(v[:-2]):
        b = v[i+2:]
        delta = z[i+2:-1]-z[i]
        det = (a.conjugate()*b).imag
        with np.errstate(divide="ignore", invalid="ignore"):
            s = (delta.conjugate()*b).imag / det
            t = (delta.conjugate()*a).imag / det
        # Collinear runs can return spurious parameters from round-off in det.
        transverse = abs(det) > 1e-8 * abs(a) * abs(b)
        for k in np.flatnonzero(transverse & (s >= 0) & (s < 1) & (t >= 0) & (t < 1)):
            hits.append((i+s[k], i+2+k+t[k], abs(det[k])/(abs(a)*abs(b[k]))))
    return sorted(hits, key=lambda pair: pair[1])


def thread(level, poses=None):
    z, final = design(level) if poses is None else poses
    hits = intersections(z)
    visits = sorted(q for a, b, _ in hits for q in (a, b))
    ss = np.arange(len(z))
    arc = np.r_[0., np.cumsum(abs(np.diff(z)))]
    # Alternate height along the continuous thread, easing to neutral in the
    # long spans. Limit the ramp to half the distance to the next crossing.
    anchors = np.interp(visits, ss, arc)
    gaps = np.diff(np.r_[0., anchors, arc[-1]])
    y = np.full(len(z), .90)
    signs = np.where((np.arange(len(visits))+level) % 2, 1, -1)
    if level == 8:
        # The first ten returns would all be down. Answer in pairs instead.
        for j, (a, b, _) in enumerate(hits[:10]):
            if (j//2) % 2:
                signs[[visits.index(a), visits.index(b)]] *= -1
    for i, d in enumerate(anchors):
        sign = signs[i]
        width = np.minimum(2.35, np.where(arc < d, gaps[i], gaps[i+1])*.50)
        y += sign*.39*(1+cos(pi*np.minimum(1., abs(arc-d)/width)))*.5
    ds = np.r_[0., np.cumsum(np.hypot(abs(np.diff(z)), np.diff(y)))]
    crossings = []
    for a, b, _ in hits:
        first, second = np.interp([a, b], ss, ds)
        side = 1 if np.interp(b, ss, y) > .90 else -1
        crossings.append(dict(first=first, distance=second, side=side, automatic=False))
    return z, final, y, ds, crossings


def bend_distances(z, ds, crossings, duration):
    # A deliberate turn sits at a curvature maximum, with a small exclusion
    # zone around each obligatory crossing. Repeated curves keep the same beat.
    span = 6
    left = z[span:-span] - z[:-2*span]
    right = z[2*span:] - z[span:-span]
    angles = abs(np.angle(right*left.conjugate()))
    peaks = np.flatnonzero((angles >= np.roll(angles, 1)) & (angles > np.roll(angles, -1)))
    speed = ds[-1]/duration
    turns = []
    for i in sorted(peaks, key=lambda j: -angles[j]):
        d = ds[i+span]
        if (angles[i] >= .135 and 1.3*speed < d < ds[-1] - speed and
                all(abs(d-c["distance"]) > speed*.78 for c in crossings) and
                all(abs(d-t) > speed*1.40 for t in turns)):
            turns.append(d)
    return sorted(turns)


def timing(distances, bpm, beats, spacing):
    """Allocate integer subdivisions with a lower bound, then use a monotone cubic."""
    lengths = np.diff(distances)
    low, high = 0., beats*2 / sum(lengths)
    assert spacing * len(lengths) <= 2*beats
    for _ in range(40):
        scale = (low+high)/2
        if np.maximum(spacing, scale*lengths).sum() > 2*beats:
            high = scale
        else:
            low = scale
    ticks = np.rint(np.r_[0., np.cumsum(np.maximum(spacing, low*lengths))])
    times = ticks*30/bpm
    dt = np.diff(times)
    slopes = lengths/dt
    # Weighted harmonic means preserve forward motion when neighbouring spans
    # have different lengths. Endpoint tangents use their own secants.
    a, b = 2*dt[1:]+dt[:-1], dt[1:]+2*dt[:-1]
    velocity = np.r_[slopes[0], (a+b)/(a/slopes[:-1]+b/slopes[1:]), slopes[-1]]
    return times, velocity


def distance_at(time, times, ds, speeds):
    i = np.searchsorted(times, time, side="right")-1
    dt = times[i+1]-times[i]
    t = (time-times[i])/dt
    return ((1-t)**2*((1+2*t)*ds[i]+dt*t*speeds[i])
            + t*t*((3-2*t)*ds[i+1]-(1-t)*dt*speeds[i+1]))


def chart(level, *, poses=None, piece=None):
    bpm, beats, spacing, motif = PIECES[level] if piece is None else piece
    duration = beats*60/bpm
    z, final, y, ds, crossings = thread(level, poses)
    if level == 6:
        # Two threads can pass in less than half a second. Let the inner
        # thread weave itself so the player can lead on the next accent.
        for c, following in zip(crossings, crossings[1:]):
            if (following["distance"]-c["distance"])*duration/ds[-1] < .72:
                c["automatic"] = True
    turns = bend_distances(z, ds, crossings, duration)
    events = [dict(action="turn", index=i, distance=d) for i, d in enumerate(turns)]
    events += [dict(action="cross", index=i, distance=c["distance"])
               for i, c in enumerate(crossings) if not c["automatic"]]
    events.sort(key=lambda e: e["distance"])
    anchors = np.array([0., *(e["distance"] for e in events), ds[-1]])
    times, velocities = timing(anchors, bpm, beats, spacing)
    for e, time in zip(events, times[1:-1]):
        e["time"] = time

    taps = []
    # Add call-and-response taps only in the unoccupied parts of a phrase.
    for beat in range(2, beats-1):
        time = beat*60/bpm
        if min(abs(time-times)) < .73 or (taps and time-taps[-1]["time"] < .88):
            continue
        d = distance_at(time, times, anchors, velocities)
        taps.append(dict(action="tap", time=time, distance=d, index=len(taps)))
    notes = []
    for e in sorted(events+taps, key=lambda e: e["time"]):
        slot = int(round(e["time"]*bpm/30))
        pitch = motif[(slot//2 + (slot//16)*3) % len(motif)]
        notes.append(dict(time=e["time"], pitch=pitch))

    def points(xz):
        return [dict(x=p.imag, y=h, z=p.real) for p, h in zip(xz, y)]

    return dict(points=points(z), tightened=points(final), distances=ds.tolist(),
                turns=turns, crossings=crossings, events=events, optionalEvents=taps,
                notes=notes, times=times.tolist(), beatDistances=anchors.tolist(),
                velocities=velocities.tolist(), wrapStart=ds[-1], endTime=duration,
                pullDuration=5., pullFrames=2, pullNodes=len(ds), pullDistances=ds.tolist())


def rounded(value):
    if isinstance(value, list):
        return [rounded(x) for x in value]
    if isinstance(value, dict):
        return {k: rounded(v) for k, v in value.items()}
    if isinstance(value, (float, np.floating)):
        return round(float(value), 6)
    return value


def write_meta(path, source):
    meta = path.with_suffix(path.suffix + ".meta")
    if meta.exists():
        return
    template = (RES/source).read_text(encoding="utf-8").splitlines()
    template[1] = "guid: " + uuid.uuid5(uuid.NAMESPACE_URL, "jinling-knot/" + path.name).hex
    if path.suffix == ".ogg":
        template = [line.replace("loadType: 0", "loadType: 1")
                    .replace("preloadAudioData: 0", "preloadAudioData: 1") for line in template]
    meta.write_text("".join(line.rstrip()+"\n" for line in template), encoding="utf-8")


if __name__ == "__main__":
    for number in PIECES:
        data = rounded(chart(number))
        path = RES/f"Route{number:02}.json"
        path.write_text(json.dumps(data, separators=(",", ":"))+"\n", encoding="utf-8")
        write_meta(path, "Route02.json.meta")
        print(f"{number:02}  {data['endTime']:.2f}s  {len(data['turns'])} turns, "
              f"{len(data['crossings'])} crossings, {len(data['events'])} required, "
              f"{len(data['optionalEvents'])} optional")
