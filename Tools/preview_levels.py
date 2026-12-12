"""Bundle a self-contained preview of the six scores and their actual paths."""
import base64
import json
from pathlib import Path
import re
import sys

from compose_levels import PIECES, RES

catalog = (RES.parent/"Scripts/KnotLevels.cs").read_text(encoding="utf-8")
names = re.findall(r'"([^"]+)"', catalog.split("string[Count]")[1].split("};")[0])
pieces = []
for level, (bpm, *_) in PIECES.items():
    route = json.loads((RES/f"Route{level:02}.json").read_bytes())
    ogg = (RES/f"Weave{level:02}.ogg").read_bytes()
    route.update(number=f"{level:02}", title=names[level-1], bpm=bpm,
                 audio=base64.b64encode(ogg).decode())
    pieces.append(route)

page = Path(__file__).with_suffix(".html").read_text(encoding="utf-8")
output = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("Builds/秦淮六曲.html")
output.parent.mkdir(parents=True, exist_ok=True)
output.write_text(page.replace("/*LEVELS*/[]", json.dumps(pieces, separators=(",", ":"))),
                  encoding="utf-8")
print(output.resolve())
