"""Render original stereo accompaniments from the same onset list the game judges.

Run compose_levels.py first. Requires NumPy and ffmpeg with libvorbis.
"""
import json
import subprocess

import numpy as np
from numpy import exp, pi, sin

from compose_levels import PIECES, RES, write_meta

RATE = 44100
# Harmonic movement is per bar. Each cue can sound against these open intervals.
ROOTS = {
    3: [50, 45, 47, 42, 43, 50, 40, 45],
    4: [50, 47, 43, 45, 47, 42, 43, 45],
    5: [40, 47, 50, 45, 40, 43, 47, 45],
    6: [47, 42, 43, 50, 40, 47, 43, 45],
    7: [50, 45, 47, 43, 40, 42, 43, 45],
    8: [50, 43, 45, 47, 43, 50, 40, 45],
}


def render(level, route, *, piece=None, roots=None, brightness=None):
    bpm, beats, _, motif = PIECES[level] if piece is None else piece
    if roots is None:
        roots = ROOTS[level]
    beat = 60/bpm
    end = route["endTime"]
    rng = np.random.default_rng(level)
    mix = np.zeros((round((end+6.25)*RATE), 2))
    meter = 3 if level == 6 else 4
    if brightness is None:
        brightness = [.29, .40, .53, .35, .59, .48][level-3]

    def play(at, note, volume, pan, voice="string", length=1.65):
        start = round(at*RATE)
        n = min(len(mix)-start, round(length*RATE))
        t = np.arange(n)/RATE
        phase = 2*pi*440*2**((note-69)/12)*t
        fade = np.minimum(1, (length-t)*22)
        if voice == "air":
            p = phase + .042*sin(2*pi*4.6*t)
            wave = (.6*sin(p)+.4*sin(p*1.003)+.22*sin(2*p)+.10*sin(3*p))
            wave *= np.maximum(0, sin(pi*t/length))**1.5
        elif voice == "wood":
            wave = (sin(phase)+.46*sin(phase*1.54))*exp(-t*39)*np.minimum(1,t*950)
        elif voice == "bell":
            wave = (sin(phase)+.25*sin(phase*2.008)+.18*sin(phase*3.98)*exp(-t*6))
            wave *= exp(-t*1.8)*np.minimum(1,t*170)
        else:
            p = phase + .26*(1-exp(-36*t))
            wave = (sin(p) + brightness*sin(p*2.001)*exp(-t*2.5)
                    + .24*sin(p*3.005)*exp(-t*7) + .12*sin(p*4.01)*exp(-t*11))
            wave += .044*rng.normal(size=n)*exp(-t*47)
            wave *= exp(-t*3.15)*np.minimum(1,t*520)
        mix[start:start+n] += (wave*volume*fade)[:, None]*np.sqrt([1-pan, 1+pan])

    for bar in range(beats//meter):
        at = bar*meter*beat
        root = roots[bar % len(roots)] if bar < beats//meter-1 else 45
        play(at, root-12, .24, 0, length=2.1)
        play(at, root, .084, -.33, "air", (meter+1.2)*beat)
        play(at+.03, root+7, .07, .4, "air", (meter+.85)*beat)
        for j in range(meter):
            when = at+j*beat
            play(when, 62 if j == 0 else 69, .065 if j == 0 else .032, -.2, "wood", .22)
            if j or bar % 2 == 0:
                note = motif[(bar*3+j) % len(motif)]-12
                play(when+.009, note, .093 if j % 2 else .068, .44 if j % 2 else -.44)
            if (j+bar) % 3 == 1 and level >= 5:
                play(when+.5*beat, root+12, .051, -.38)
        if level in (4, 6, 8) and bar % 4 == 2:
            for n, pitch in enumerate([root+7, root+12, root+19]):
                play(at+.08*n, pitch, .054, .25*n-.25, "bell", 2.5)

    # A quiet pluck survives a missed note. Required beats have a second attack
    # below it, leaving the upper register clear for the live hit sound.
    strong = {e["time"] for e in route["events"]}
    for i, cue in enumerate(route["notes"]):
        time, pitch = cue["time"], cue["pitch"]
        accent = time in strong
        play(time, pitch, .185 if accent else .102, .16*(-1)**i)
        if accent:
            play(time, pitch-12, .097, 0, "wood", .25)

    # Resolve under the camera rise and leave a full decay before the result.
    for i, pitch in enumerate([38, 50, 57, 62, 66, 69, 74, 81, 86]):
        play(end+i*.19, pitch, .24-.014*i, -.5+.125*i, "bell", 3.5)
    for i, pitch in enumerate([50, 57, 66]):
        play(end, pitch, .067, -.3+.3*i, "air", 4.9)

    for delay, volume in [(.071, .091), (.119, .067), (.75*beat, .116), (1.5*beat, .071)]:
        offset = round(RATE*delay)
        mix[offset:] += volume*mix[:-offset, ::-1]
    mix *= .103/np.std(mix[:round(end*RATE)])
    return (.84*np.tanh(mix/.84)).astype("<f4")


if __name__ == "__main__":
    for number in PIECES:
        route = json.loads((RES/f"Route{number:02}.json").read_bytes())
        sound = render(number, route)
        path = RES/f"Weave{number:02}.ogg"
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE),
                        "-ac", "2", "-i", "-", "-c:a", "libvorbis", "-q:a", "5",
                        "-fflags", "+bitexact", str(path)], input=sound.tobytes(), check=True)
        write_meta(path, "AuthoredWeave.wav.meta")
        print(path.name, f"{len(sound)/RATE:.2f}s", f"peak {abs(sound).max():.3f}")
