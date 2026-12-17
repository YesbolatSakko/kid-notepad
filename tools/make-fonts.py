"""Makes the two fixed-weight fonts the app embeds, from the Nunito variable font.

Run:  python tools/make-fonts.py      (needs: pip install fonttools)

assets/fonts/Nunito.ttf  (variable, from github.com/google/fonts, SIL OFL 1.1)
  -> assets/fonts/NunitoKidText.ttf  weight 560, family "Nunito Kid Text"  (big typed text)
  -> assets/fonts/NunitoKidUI.ttf    weight 700, family "Nunito Kid UI"    (menu, buttons)
Fixed weights are used because the Windows text box (GDI) can't pick a weight from a
variable font. The distinct family names avoid clashing with an installed Nunito.
"""
import os
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(HERE, "..", "assets", "fonts")


def make(weight, family, filename):
    font = TTFont(os.path.join(FONTS, "Nunito.ttf"))
    static = instancer.instantiateVariableFont(font, {"wght": weight})
    name = static["name"]
    for rec in list(name.names):
        if rec.nameID in (1, 2, 3, 4, 6, 16, 17, 21, 22, 25):
            name.removeNames(nameID=rec.nameID)
    ps = family.replace(" ", "") + "-Regular"
    for nid, value in ((1, family), (2, "Regular"), (3, ps), (4, family), (6, ps)):
        name.setName(value, nid, 3, 1, 0x409)
        name.setName(value, nid, 1, 0, 0)
    static["OS/2"].usWeightClass = 400  # "Regular" of its own family
    static["OS/2"].fsSelection = (static["OS/2"].fsSelection & ~0b1100001) | 0b1000000
    static["head"].macStyle = 0
    static.save(os.path.join(FONTS, filename))
    print("saved", filename)


make(560, "Nunito Kid Text", "NunitoKidText.ttf")
make(700, "Nunito Kid UI", "NunitoKidUI.ttf")
