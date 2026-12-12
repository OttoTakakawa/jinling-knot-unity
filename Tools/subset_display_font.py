"""Build the small, static display face from the OFL Noto Serif SC variable TTF."""
from pathlib import Path
import re
import sys

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

assets = Path(__file__).resolve().parents[1]/"Assets/JinlingKnot"
catalog = (assets/"Scripts/KnotLevels.cs").read_text(encoding="utf-8")
characters = "".join(re.findall(r"[\u4e00-\u9fff]", catalog)) + "金陵绳结设置上穿下穿轻点续弯起暂停再试一次线成蝶影谱开始织观看演示"
font = TTFont(sys.argv[1], recalcTimestamp=False)
if font["name"].getDebugName(1) != "Noto Serif SC":
    raise ValueError("Use the Noto Serif SC variable TTF distributed under OFL 1.1")
options = subset.Options()
options.name_IDs = ["*"]
options.hinting = False
sub = subset.Subsetter(options=options)
sub.populate(text=characters, unicodes=range(32, 127))
sub.subset(font)
instantiateVariableFont(font, {"wght": 550}, inplace=True)
assert set(map(ord, characters)).issubset(font.getBestCmap())
# A static instance with a separate family name avoids OS font substitution.
family = "Qinhuai Serif"
names = {1:family, 2:"Regular", 3:"QinhuaiSerif-Regular", 4:family,
         6:"QinhuaiSerif-Regular", 16:family, 17:"Regular"}
for record in font["name"].names:
    if record.nameID in names:
        record.string = names[record.nameID].encode(record.getEncoding())
font.save(assets/"Resources/QinhuaiSerif.ttf")
