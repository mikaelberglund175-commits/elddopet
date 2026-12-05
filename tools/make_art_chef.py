"""Pixel art for bana 7 (Chefens prov) and the app icon. Usage: python3 make_art_chef.py <art_dir> <icon_dir>
Same style as make_art.py: 16 px per unit, banded + dithered gradients."""
import sys, os, math, random
from PIL import Image, ImageDraw

ART = sys.argv[1]
ICON = sys.argv[2] if len(sys.argv) > 2 else ART
os.makedirs(ART, exist_ok=True); os.makedirs(ICON, exist_ok=True)
random.seed(7)
W, H = 180, 320
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def vgrad(img, y0, y1, stops, steps=6):
    px = img.load()
    for y in range(y0, y1):
        t = (y - y0) / max(1, (y1 - y0 - 1))
        seg = t * (len(stops) - 1)
        i = min(int(seg), len(stops) - 2)
        f = seg - i
        for x in range(img.width):
            q = f * steps
            band = int(q)
            if (q - band) * 16 > BAYER[y % 4][x % 4]:
                band += 1
            px[x, y] = lerp(stops[i], stops[i + 1], min(1, band / steps)) + (255,)


def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def save(img, name, d=ART):
    img.save(os.path.join(d, name + ".png"))
    print("wrote", name, img.size)


# ---------------------------------------------------------------- background: open sea, summer evening
def bg7():
    img = new(W, H); d = ImageDraw.Draw(img)
    vgrad(img, 0, 120, [(70, 90, 170), (230, 140, 120), (255, 200, 120)])
    # low sun
    d.ellipse([118, 92, 146, 120], fill=(255, 230, 150))
    d.ellipse([122, 96, 142, 116], fill=(255, 245, 200))
    # thin clouds
    for cx, cy in [(30, 40), (95, 60), (150, 30)]:
        for k in range(5):
            d.line([(cx + k * 6 - 14, cy + (k % 2)), (cx + k * 6 + 6, cy + (k % 2))], fill=(250, 170, 160))
    # islands on the horizon
    d.polygon([(0, 121), (14, 114), (40, 117), (58, 121)], fill=(45, 50, 70))
    d.polygon([(70, 121), (82, 117), (96, 118), (104, 121)], fill=(55, 60, 80))
    d.polygon([(150, 121), (165, 112), (180, 115), (180, 121)], fill=(45, 50, 70))
    d.rectangle([160, 108, 162, 116], fill=(240, 240, 235))   # little lighthouse
    d.point((161, 107), fill=(255, 80, 60))
    # sea
    vgrad(img, 121, H, [(60, 90, 140), (30, 60, 110), (20, 45, 90)])
    for _ in range(420):
        x, y = random.randrange(W), random.randrange(123, H)
        l = 2 + (y - 121) // 40
        d.line([(x, y), (x + l, y)], fill=random.choice([(90, 125, 175), (110, 145, 190)]))
    # sun glitter path
    for _ in range(90):
        y = random.randrange(122, 200)
        x = 132 + random.randint(-6 - (y - 122) // 6, 6 + (y - 122) // 6)
        d.line([(x, y), (x + 2, y)], fill=(255, 220, 150))
    return img


# ---------------------------------------------------------------- the sailboat's deck (rolls under the grill)
def boat_deck():
    w, h = 172, 150; img = new(w, h); d = ImageDraw.Draw(img)
    # hull: white gunwales on both sides, teak in between
    d.rectangle([0, 0, w - 1, h - 1], fill=(235, 238, 240))
    d.rectangle([0, 0, 3, h - 1], fill=(30, 50, 90)); d.rectangle([w - 4, 0, w - 1, h - 1], fill=(30, 50, 90))  # blue hull stripe
    d.rectangle([10, 0, w - 11, h - 1], fill=(170, 120, 70))
    for x in range(10, w - 10, 7):   # teak strips with dark caulking
        d.line([(x, 0), (x, h - 1)], fill=(110, 75, 45))
        for y in range(random.randint(0, 30), h, 34):
            d.line([(x + 1, y), (x + 6, y)], fill=(150, 104, 60))
    for _ in range(80):
        x, y = random.randrange(11, w - 11), random.randrange(h)
        d.point((x, y), fill=(190, 140, 85))
    # railing: stanchions and a steel wire along both sides
    for side in (6, w - 7):
        d.line([(side, 0), (side, h - 1)], fill=(200, 205, 215))
        for y in range(6, h, 22):
            d.rectangle([side - 1, y, side + 1, y + 2], fill=(150, 155, 165))
    # cleats and a coiled rope for detail
    d.rectangle([20, 130, 30, 133], fill=(160, 160, 165))
    d.ellipse([w - 40, 118, w - 20, 138], outline=(230, 220, 190), width=2)
    d.ellipse([w - 36, 122, w - 24, 134], outline=(210, 200, 170), width=1)
    # cabin edge at the top
    d.rectangle([10, 0, w - 11, 5], fill=(245, 245, 240)); d.line([(10, 6), (w - 11, 6)], fill=(120, 120, 125))
    return img


# ---------------------------------------------------------------- wave crest (rises at the side, then sweeps over)
def wave():
    w, h = 200, 56; img = new(w, h); d = ImageDraw.Draw(img)
    for x in range(w):
        top = int(18 + 12 * math.sin(x / 13) + 6 * math.sin(x / 5.3))
        for y in range(top, h):
            t = (y - top) / max(1, h - top)
            col = lerp((235, 248, 255), (40, 90, 150), min(1, t * 1.6))
            if t < 0.18 or (t < 0.32 and (x + y) % 3 == 0):
                col = (245, 252, 255)
            img.putpixel((x, y), col + (235,))
    for _ in range(120):   # spray dots above the crest
        x = random.randrange(w); y = random.randrange(0, 22)
        d.point((x, y), fill=(240, 250, 255, 200))
    return img


# ---------------------------------------------------------------- gull, two wing frames
def gull(frame):
    img = new(26, 14); d = ImageDraw.Draw(img)
    body = (245, 245, 245); grey = (150, 160, 170); dark = (40, 40, 45)
    d.ellipse([8, 6, 18, 10], fill=body)
    d.ellipse([16, 5, 21, 9], fill=body)          # head
    d.point((19, 6), fill=dark)                     # eye
    d.line([(21, 7), (23, 7)], fill=(255, 190, 40))  # beak
    d.point((23, 8), fill=(220, 60, 40))
    d.line([(6, 8), (8, 8)], fill=grey)             # tail
    if frame == 0:   # wings up
        d.polygon([(10, 7), (13, 0), (16, 7)], fill=grey); d.line([(12, 1), (13, 0)], fill=dark)
        d.polygon([(11, 8), (6, 2), (14, 8)], fill=(200, 205, 212))
    else:            # wings down
        d.polygon([(10, 8), (13, 13), (16, 8)], fill=grey); d.point((13, 13), fill=dark)
        d.polygon([(11, 8), (5, 11), (14, 9)], fill=(200, 205, 212))
    return img


# ---------------------------------------------------------------- the grill chef's hat
def chef_hat():
    s = 32; img = new(s, s); d = ImageDraw.Draw(img)
    white = (250, 250, 248); shade = (205, 210, 220); line = (120, 125, 140)
    for cx, cy, r in [(9, 12, 7), (16, 8, 8), (23, 12, 7), (16, 14, 8)]:
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=white, outline=line)
    d.ellipse([3, 7, 29, 21], fill=white)
    for cx, cy, r in [(9, 12, 7), (16, 8, 8), (23, 12, 7)]:
        d.arc([cx - r, cy - r, cx + r, cy + r], 160, 350, fill=line)
    d.rectangle([7, 18, 25, 28], fill=white, outline=line)
    for x in (11, 16, 21):
        d.line([(x, 20), (x, 27)], fill=shade)
    d.line([(8, 25), (24, 25)], fill=(230, 80, 60)); d.line([(8, 26), (24, 26)], fill=(200, 60, 45))   # red band
    d.point((12, 5), fill=(255, 255, 255)); d.point((13, 4), fill=(255, 255, 255))
    return img


save(bg7(), "bg_7")
save(boat_deck(), "boat_deck")
save(wave(), "wave")
save(gull(0), "gull_0"); save(gull(1), "gull_1")
save(chef_hat(), "chef_hat")


# ---------------------------------------------------------------- app icon: kettle grill with flames, burger, chef's hat
def app_icon():
    S = 128; img = new(S, S); d = ImageDraw.Draw(img)
    vgrad(img, 0, S, [(40, 25, 60), (150, 60, 50), (240, 130, 60)], steps=8)
    # glow behind grill (drawn on its own layer so it blends)
    glow = new(S, S); gd = ImageDraw.Draw(glow)
    for r in range(56, 16, -4):
        gd.ellipse([64 - r, 70 - r * 0.8, 64 + r, 70 + r * 0.8], fill=(255, 190, 90, 26))
    img.alpha_composite(glow)
    d = ImageDraw.Draw(img)
    # kettle grill bowl and legs
    d.line([(40, 96), (30, 122)], fill=(30, 30, 32), width=3)
    d.line([(88, 96), (98, 122)], fill=(30, 30, 32), width=3)
    d.line([(64, 100), (64, 122)], fill=(30, 30, 32), width=3)
    d.ellipse([28, 72, 100, 108], fill=(28, 28, 30))
    d.chord([28, 60, 100, 110], 0, 180, fill=(40, 40, 44))
    d.arc([30, 62, 98, 108], 20, 160, fill=(90, 90, 96), width=2)
    d.ellipse([30, 64, 98, 84], fill=(22, 20, 20))
    # flames licking up
    for i, (fx_, fh) in enumerate([(42, 22), (52, 30), (64, 36), (76, 28), (86, 20)]):
        for k in range(fh):
            t = k / fh
            wdt = int((1 - t) * 6) + 1
            col = lerp((255, 245, 170), (255, 90, 30), t)
            sway = int(math.sin(k * 0.4 + i) * 2 * t)
            d.line([(fx_ - wdt + sway, 74 - k), (fx_ + wdt + sway, 74 - k)], fill=col)
    # grate
    d.ellipse([32, 66, 96, 82], outline=(175, 175, 180), width=1)
    for y in range(68, 82, 4):
        dx = int(31 * math.sqrt(max(0, 1 - ((y - 74) / 8.5) ** 2)))
        d.line([(64 - dx, y), (64 + dx, y)], fill=(165, 165, 170))
    # burger patty with cheese on the grate
    d.ellipse([50, 64, 78, 76], fill=(120, 65, 35)); d.ellipse([52, 64, 76, 72], fill=(150, 85, 45))
    d.polygon([(54, 66), (74, 66), (76, 70), (64, 74), (52, 70)], fill=(255, 200, 60))
    for x in range(54, 76, 5):
        d.line([(x, 65), (x + 2, 69)], fill=(90, 45, 25))
    # chef's hat on top, slightly tilted
    hat = chef_hat().resize((48, 48), Image.NEAREST).rotate(-12, resample=Image.NEAREST)
    img.alpha_composite(hat, (40, 6))
    # sparks
    for (x, y) in [(22, 40), (104, 34), (98, 54), (28, 58), (110, 70)]:
        d.point((x, y), fill=(255, 230, 150)); d.point((x + 1, y), fill=(255, 200, 100))
    return img


ic = app_icon()
ic.resize((1024, 1024), Image.NEAREST).save(os.path.join(ICON, "elddopet_icon.png"))
ic.resize((512, 512), Image.NEAREST).save(os.path.join(ICON, "icon_512.png"))
print("wrote icons")
