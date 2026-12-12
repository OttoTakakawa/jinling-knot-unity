"""Build the three late-game knots, their standalone previews and optional Unity assets."""
import argparse
import base64
import shutil
import json
from pathlib import Path
import subprocess

import numpy as np

from score_levels import RATE, render
from compose_levels import RES, chart, rounded, write_meta
from check_levels import audio_duration, check_timing, check_weave

PIECE = (108, 112, 3, [74, 78, 81, 83, 86, 81, 78, 76])
ROOTS = [50, 47, 43, 45, 40, 47, 50, 45]


def curve(start, *spans):
    t = np.linspace(0, 1, 100)
    lines = [np.array([start])]
    for a, b, end in spans:
        seg = (1-t)**3*start + 3*(1-t)**2*t*a + 3*(1-t)*t*t*b + t**3*end
        lines.append(seg[1:])
        start = end
    return np.concatenate(lines)


def outline():
    # The four diagonals in each direction cross in a diamond. Pair their
    # exits as a crown, two wing loops on each side and two lower lobes.
    crown = curve(5-35j, (17-47j, 14-63j, -63j), (-14-63j, -17-47j, -5-35j))
    foot = curve(25+15j, (44+34j, 76+59j, 60+72j), (45+84j, 31+41j, 15+25j))
    outer = curve(15-25j, (54-64j, 112-99j, 138-58j),
                  (159-25j, 125+5j, 102-12j), (76-31j, 131-51j, 147-15j),
                  (160+14j, 121+31j, 99+5j), (79-18j, 51-21j, 35-5j))
    inner = curve(25-15j, (59-49j, 101-62j, 118-27j),
                  (138+14j, 73+31j, 69-1j), (64-41j, 113-30j, 101+2j),
                  (90+31j, 55+25j, 35+5j))

    return pair(crown, outer, foot, inner)


def pan_chang():
    crown = curve(5-35j, (40-70j, 25-115j, -115j), (-25-115j, -40-70j, -5-35j))
    upper = curve(15-25j, (46-56j, 66-63j, 69-47j), (72-31j, 44-34j, 25-15j))
    side = curve(35-5j, (76-46j, 116-24j, 116+0j), (116+24j, 76+46j, 35+5j))
    foot = curve(25+15j, (69+59j, 55+82j, 28+61j), (16+52j, 13+43j, 5+35j))
    tail = curve(15+25j, (45+55j, 10+91j, 42+127j))
    half = np.r_[tail[::-1], -upper[::-1].conjugate(), foot, -side.conjugate()]
    return np.r_[half, crown, -half[::-1].conjugate()]


def pair(crown, outer, foot, inner):
    # Eight diagonal runs join the mirrored excursions in one traversal.
    tail = curve(7+37j, (22+52j, 16+83j, 33+112j))
    half = np.r_[tail[::-1], -outer[::-1].conjugate(), foot, -inner.conjugate()]
    return np.r_[half, crown, -half[::-1].conjugate()]


def brocade():
    # Five petals and an open sixth sector for the two tails.
    tail = curve(32+113j, (19+95j, 21+53j, 6+19j))
    parts = [tail]
    for i in range(1, 6):
        height = 112 if i == 3 else 88
        petal = curve(6-19j, (28-56j, 31-height*1j, -height*1j),
                      (-31-height*1j, -28-56j, -6-19j))
        parts.append(petal * np.exp(1j*(i-3)*np.pi/3))
    return np.concatenate([*parts, -tail[::-1].conjugate()])


def design(level):
    p = {9: outline, 10: brocade, 11: pan_chang}[level]()
    arc = np.r_[0., np.cumsum(abs(np.diff(p)))]
    z = np.interp(np.linspace(0, arc[-1], int(arc[-1]/1.35)), arc, p)
    # Spread the lattice and loosen each excursion. The free ends start
    # tucked inward so that pulling the core in pays rope out to both ends.
    if level == 10:
        # Round off the joins at each petal's neck.
        z = np.convolve(np.pad(z, 4, mode="edge"), np.ones(9)/9, mode="valid")
    radius = abs(z)
    spread = 1.57 + .96*np.exp(-(radius/58)**2)
    open_z = z * spread * np.exp(.13j*np.sin(z.real/54)*np.sin(z.imag/49))
    s = np.linspace(0, arc[-1],len(z))
    shift = {9: 45, 10: 45, 11: 31}[level]
    delta = shift * np.maximum(0, 1 - np.minimum(s, arc[-1]-s)/(shift+18))
    open_z = np.interp(s+np.sign(arc[-1]/2-s)*delta,s,open_z)
    scale = 23 / max(np.ptp(open_z.real),np.ptp(open_z.imag))
    tight = z * (1 - .31*np.exp(-(radius/26)**2)) if level == 10 else z
    # The last free spans extend past the lower lobes as the slack exits.
    end = np.clip(1 - np.minimum(s, arc[-1]-s)/45, 0, 1)
    tight += (62j + 9*np.sign(z.real))*end**2
    return open_z*scale, tight*scale


# Keep level IDs stable across preview exports and saved game records.
STUDIES = {
    9: ("Butterfly", "金陵蝶影", PIECE, ROOTS, 34, .56),
    10: ("Brocade", "团锦结", (96, 64, 3, [71, 74, 78, 81, 78, 76, 74, 69]),
         [47, 50, 45, 43, 47, 43, 50, 45], 6, .88),
    11: ("PanChang", "盘长结", (112, 96, 3, [74, 81, 78, 76, 83, 81, 78, 74]),
         [50, 43, 47, 45, 50, 47, 40, 45], 18, .74),
}


def trial(level=9):
    _, _, piece, _, expected, _ = STUDIES[level]
    data = rounded(chart(level, poses=design(level), piece=piece))
    if len(data["crossings"]) != expected:
        raise ValueError(f"Restore the {expected} crossings of study {level}")
    # Phased draw-in. Match the delays at both sides of each contact.
    b = np.array([p["z"] + 1j*p["x"] for p in data["tightened"]])
    data["pullDelays"] = np.round((.26*abs(b) + .04*b.real)/max(abs(b)), 5).tolist()
    check_timing(data)
    check_weave(data)
    return data


def export(folder, level):
    name, title, piece, roots, _, width = STUDIES[level]
    data = trial(level)
    (folder/f"{name}.json").write_text(json.dumps(data, separators=(",", ":")), encoding="utf-8")
    track = render(level, data, piece=piece, roots=roots, brightness=.43)
    audio = folder/f"{name}.ogg"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE),
                    "-ac", "2", "-i", "-", "-c:a", "libvorbis", "-q:a", "5",
                    "-fflags", "+bitexact", str(audio)], input=track.tobytes(), check=True)
    if abs(audio_duration(audio) - data["endTime"] - 6.25) > .01:
        raise ValueError(f"Restore the complete score of {name}")
    data.update(number=f"{level:02}", title=title, bpm=piece[0], width=width,
                audio=base64.b64encode(audio.read_bytes()).decode())
    print(f"{title} {len(data['turns'])} turns, {len(data['crossings'])} crossings, "
          f"{len(data['optionalEvents'])} optional")
    return data


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--install", action="store_true", help="also publish charts and scores to Unity Resources")
    args = parser.parse_args()
    folder = Path(__file__).resolve().parents[1] / "Builds/蝶影试样"
    folder.mkdir(parents=True, exist_ok=True)
    template = Path(__file__).with_name("preview_levels.html").read_text(encoding="utf-8")

    def bundle(title, scores):
        page = template.replace("秦淮六曲", title).replace(
            "/*LEVELS*/[]", json.dumps(scores, separators=(",", ":")))
        (folder/f"{title}.html").write_text(page, encoding="utf-8")

    scores = [export(folder, level) for level in STUDIES]
    for score in scores:
        bundle(score["title"], [score])
    bundle("金陵三结", scores)
    if args.install:
        for level, (name, *_) in STUDIES.items():
            route = RES / f"Route{level:02}.json"
            music = RES / f"Weave{level:02}.ogg"
            shutil.copyfile(folder / f"{name}.json", route)
            shutil.copyfile(folder / f"{name}.ogg", music)
            write_meta(route, "Route02.json.meta")
            write_meta(music, "AuthoredWeave.wav.meta")


if __name__ == "__main__":
    main()
