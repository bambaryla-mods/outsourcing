"""Mockup: About/preview.png for the Workshop/mod-list page.

Built from the real tab background texture (docs/superpowers/mockups/draw_mockup.py
generates it), downscaled to a small 600x338 - matching Beyond Our Reach's preview,
deliberately smaller than the usual 1280x720 ones.

The RimWorld font lives in the author's Downloads (RimWordFont4.ttf).
Run after draw_mockup.py: python draw_preview.py
"""
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
FONT_CANDIDATES = [os.path.expanduser(r"~/Downloads/RimWordFont4.ttf")]

W, H = 600, 338

tex = Image.open(os.path.join(ROOT, "Textures", "Outsourcing", "TabBackground.png"))
scaled = tex.resize((W, round(W * tex.height / tex.width)), Image.LANCZOS)
top = (scaled.height - H) // 2
img = scaled.crop((0, top, W, top + H))
d = ImageDraw.Draw(img)

font_path = next((p for p in FONT_CANDIDATES if os.path.exists(p)), None)

# "Outsourcing" centered near the top, white with a dark RimWorld-ish drop shadow.
# The font is wide; shrink the title until it fits the canvas with side margins.
title = "Outsourcing"
size = 74
while size > 20:
    F_TITLE = ImageFont.truetype(font_path, size) if font_path else ImageFont.load_default(size=size)
    if d.textlength(title, font=F_TITLE) <= W - 36:
        break
    size -= 2
tx = (W - d.textlength(title, font=F_TITLE)) / 2
d.text((tx + 3, 21 + 3), title, font=F_TITLE, fill=(10, 12, 20))
d.text((tx, 21), title, font=F_TITLE, fill=(240, 240, 245))

# "by Bamba" in the bottom left corner.
F_SMALL = ImageFont.truetype(font_path, 24) if font_path else ImageFont.load_default(size=24)
byline = "by Bamba"
d.text((17, H - 34 + 2), byline, font=F_SMALL, fill=(10, 12, 20))
d.text((15, H - 34), byline, font=F_SMALL, fill=(205, 210, 220))

out = os.path.join(ROOT, "About", "preview.png")
os.makedirs(os.path.dirname(out), exist_ok=True)
img.save(out)
print("saved", out, img.size)
