"""Mockup: the Outsourcing tab as a space scene - a planet with a small fleet nearby.

Throwaway design sketch, not mod code. Run: python draw_mockup.py
"""
import math
import random
from PIL import Image, ImageDraw, ImageFont

random.seed(7)
W, H = 1100, 640
img = Image.new("RGB", (W, H), (8, 10, 26))
d = ImageDraw.Draw(img)

# --- space gradient + stars -------------------------------------------------
top, bottom = (8, 10, 26), (24, 30, 56)
for y in range(H):
    t = y / H
    d.line([(0, y), (W, y)], fill=tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)))
for _ in range(170):
    x, y = random.randint(0, W - 1), random.randint(0, H - 1)
    b = random.randint(90, 220)
    d.point((x, y), fill=(b, b, min(255, b + 45)))
    if random.random() < 0.07:
        d.ellipse([x - 1, y - 1, x + 1, y + 1], fill=(205, 215, 255))

# --- planet, bottom right ----------------------------------------------------
PC, R = (880, 500), 250
for grow, alpha in [(70, 28), (45, 45), (22, 70)]:
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse([PC[0] - R - grow, PC[1] - R - grow, PC[0] + R + grow, PC[1] + R + grow],
                                 fill=(90, 170, 210, alpha))
    img.paste(Image.alpha_composite(img.convert("RGBA"), glow).convert("RGB"), (0, 0))

d.ellipse([PC[0] - R, PC[1] - R, PC[0] + R, PC[1] + R], fill=(28, 84, 108))

conts = Image.new("L", (W, H), 0)
cd = ImageDraw.Draw(conts)
for cx, cy, cw, ch in [(-140, -120, 150, 90), (20, -160, 110, 70), (-40, 40, 180, 110),
                       (110, 130, 90, 60), (-210, 80, 90, 130), (60, -30, 60, 40)]:
    cd.ellipse([PC[0] + cx, PC[1] + cy, PC[0] + cx + cw, PC[1] + cy + ch], fill=255)
disc = Image.new("L", (W, H), 0)
ImageDraw.Draw(disc).ellipse([PC[0] - R, PC[1] - R, PC[0] + R, PC[1] + R], fill=255)
conts = Image.composite(conts, Image.new("L", (W, H), 0), disc)
img.paste((74, 128, 92), (0, 0), conts)

cap = Image.new("L", (W, H), 0)
ImageDraw.Draw(cap).ellipse([PC[0] - 150, PC[1] - R - 30, PC[0] + 150, PC[1] - R + 90], fill=255)
cap = Image.composite(cap, Image.new("L", (W, H), 0), disc)
img.paste((150, 190, 200), (0, 0), cap)

shade = Image.new("L", (W, H), 0)
sd = ImageDraw.Draw(shade)
for x in range(PC[0] - 40, PC[0] + R):
    t = min(1.0, (x - (PC[0] - 40)) / (R + 40))
    sd.line([(x, PC[1] - R), (x, PC[1] + R)], fill=int(150 * t))
shade = Image.composite(shade, Image.new("L", (W, H), 0), disc)
img.paste((6, 8, 18), (0, 0), shade)

rim = Image.new("L", (W, H), 0)
ImageDraw.Draw(rim).ellipse([PC[0] - R, PC[1] - R, PC[0] + R, PC[1] + R], outline=140, width=4)
rim = Image.composite(rim, Image.new("L", (W, H), 0), disc)
img.paste((140, 220, 235), (0, 0), rim)

# --- orbit arc ----------------------------------------------------------------
for a in range(195, 320, 12):
    ax = PC[0] + (R + 85) * math.cos(math.radians(a))
    ay = PC[1] + (R + 85) * math.sin(math.radians(a))
    d.ellipse([ax - 1, ay - 1, ax + 1, ay + 1], fill=(120, 150, 185))


# --- the fleet: ships of various sizes ------------------------------------------
def ship(sx, sy, s, trail=True):
    """One ship, scale s, nose to the right, trail streaming back left."""
    p = lambda x, y: (sx + x * s, sy + y * s)
    if trail:
        for i in range(max(4, int(26 * s))):
            t = i / max(4, int(26 * s))
            x0, y0 = sx - 18 * s - i * 9 * s, sy + 5 * s + i * 2.4 * s
            d.line([(x0, y0), (x0 - 9 * s, y0 + 2.4 * s)],
                   fill=(30 + int(180 * (1 - t)), 120 + int(110 * (1 - t)), 255))
    d.polygon([p(26, 0), p(-16, -9), p(-16, 9)], fill=(58, 66, 84), outline=(120, 140, 165))
    d.polygon([p(-16, -9), p(-16, 9), p(-30, 0)], fill=(40, 48, 64))
    if s >= 0.5:
        d.ellipse([p(2, -5)[0], p(2, -5)[1], p(10, 5)[0], p(10, 5)[1]], fill=(140, 220, 235))
    d.rectangle([p(-16, -2)[0], p(-16, -2)[1], p(-8, 2)[0], p(-8, 2)[1]], fill=(150, 200, 255))


ship(760, 150, 1.0)      # the big one, near the top
ship(650, 300, 0.62)     # a corvette lower down
ship(950, 85, 0.34)      # a distant speck
ship(840, 190, 0.5, trail=False)  # parked alongside the big one

# --- scene-only render: the mod's tab background texture ------------------------
# No text, panels or pointers in the art (those are drawn by the mod's window code),
# so the 2x upscale has nothing to blur.
import os
scene = img.copy().resize((W * 2, H * 2), Image.LANCZOS)
tex_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Textures", "Outsourcing")
os.makedirs(tex_dir, exist_ok=True)
scene.save(os.path.join(tex_dir, "TabBackground.png"))
print("saved TabBackground.png", scene.size)

# --- fonts ---------------------------------------------------------------------
try:
    F_TITLE = ImageFont.load_default(size=30)
    F_HEAD = ImageFont.load_default(size=18)
    F_ROW = ImageFont.load_default(size=14)
    F_SMALL = ImageFont.load_default(size=12)
except TypeError:
    F_TITLE = F_HEAD = F_ROW = F_SMALL = ImageFont.load_default()

PANEL = (10, 14, 22, 218)
BORDER = (88, 108, 130, 255)
TEXT = (200, 205, 215)
TEXT_DIM = (130, 138, 150)


def panel(x, y, w, h, title):
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(ov).rounded_rectangle([x, y, x + w, y + h], 8, fill=PANEL, outline=BORDER, width=2)
    img.paste(Image.alpha_composite(img.convert("RGBA"), ov).convert("RGB"), (0, 0))
    dr = ImageDraw.Draw(img)
    dr.text((x + 14, y + 10), title, fill=TEXT, font=F_HEAD)
    return dr


def card(dr, x, y, w, title, dim, badge, badge_col):
    dr.rounded_rectangle([x, y, x + w, y + 46], 5, fill=(18, 24, 34, 255), outline=(60, 74, 92, 255))
    dr.text((x + 10, y + 5), title, fill=TEXT, font=F_ROW)
    dr.text((x + 10, y + 24), dim, fill=TEXT_DIM, font=F_SMALL)
    bw = 52
    dr.rounded_rectangle([x + w - bw - 8, y + 15, x + w - 8, y + 32], 4, fill=badge_col + (170,))
    dr.text((x + w - bw - 8 + (bw - dr.textlength(badge, font=F_SMALL)) / 2, y + 18), badge,
            fill=(15, 18, 24), font=F_SMALL)


def pointer(fr, to, label=None):
    """Dashed curve from fr to to with an arrowhead."""
    steps = 60
    pts = []
    for i in range(steps + 1):
        t = i / steps
        mx, my = (fr[0] + to[0]) / 2, min(fr[1], to[1]) - 40
        a, b, c = (1 - t) ** 2, 2 * (1 - t) * t, t ** 2
        pts.append((a * fr[0] + b * mx + c * to[0], a * fr[1] + b * my + c * to[1]))
    for i in range(0, steps - 1, 4):
        d.line([pts[i], pts[i + 2]], fill=(140, 170, 200), width=2)
    # arrowhead at 'to'
    ang = math.atan2(pts[-1][1] - pts[-4][1], pts[-1][0] - pts[-4][0])
    for da in (2.6, -2.6, 0.5):
        pass
    tipx, tipy = pts[-1]
    d.polygon([(tipx, tipy),
               (tipx - 12 * math.cos(ang - 0.4), tipy - 12 * math.sin(ang - 0.4)),
               (tipx - 12 * math.cos(ang + 0.4), tipy - 12 * math.sin(ang + 0.4))],
              fill=(140, 170, 200))
    if label:
        mid = pts[steps // 2]
        d.text((mid[0] + 8, mid[1] - 8), label, fill=TEXT_DIM, font=F_SMALL)


d.text((18, 14), "Outsourcing", fill=TEXT, font=F_TITLE)

# --- top table: the offers (offworld wants) --------------------------------------
dr = panel(18, 62, 560, 330, "Offers")
card(dr, 32, 100, 532, "war fleet crew  -  distant employer", "Deadly · 0/4 workers · 900 Silver every 3 days · Expires in 8 days", "DEADLY", (230, 90, 80))
card(dr, 32, 154, 532, "town doctor  -  Greenbeak Marollites", "Safe · 0/1 workers · 8 Medicine every 4 days · Expires in 6 days", "SAFE", (110, 200, 120))
card(dr, 32, 208, 532, "farm work  -  Twin Rivers Federation", "Safe · 0/5 workers · 50 RawBerries every 3 days · Expires in 4 days", "SAFE", (110, 200, 120))
card(dr, 32, 262, 532, "bounty hunting  -  BlueJay Confederacy", "Deadly · 1/2 workers · 250 Silver every 3 days · Expires in 9 days", "DEADLY", (230, 90, 80))
dr.text((32, 330), "The ship departs from - and returns to - the world it serves.", fill=TEXT_DIM, font=F_SMALL)

# --- bottom table: the fleet (workers abroad) ------------------------------------
dr = panel(18, 404, 560, 200, "Working abroad")
rows = [
    ("Sara  -  salvage crew (orbital station)", "Paid 1400 Silver so far · away 11 days · Risky"),
    ("Bolt  -  war fleet crew (distant employer)", "Paid 5400 Silver so far · away 23 days · Deadly"),
]
ry = 438
for r, dim in rows:
    dr.rounded_rectangle([32, ry, 564, ry + 44], 5, fill=(18, 24, 34, 255), outline=(60, 74, 92, 255))
    dr.text((42, ry + 4), r, fill=TEXT, font=F_ROW)
    dr.text((42, ry + 22), dim, fill=TEXT_DIM, font=F_SMALL)
    dr.rounded_rectangle([478, ry + 8, 552, ry + 34], 4, fill=(52, 74, 96), outline=(120, 150, 175))
    dr.text((492, ry + 13), "Recall", fill=(210, 225, 235), font=F_SMALL)
    ry += 52

# --- pointers: the fleet's ships point at the offers, the planet at the fleet ----
pointer((748, 168), (586, 220), "offers from the ships")
pointer((664, 468), (586, 505), "locals from the planet")

d.text((18, 616), "mockup - Outsourcing tab with orbital scene", fill=(90, 98, 112), font=F_SMALL)

img.save("outsourcing-tab-planet.png")
print("saved", img.size)
