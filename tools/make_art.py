"""Draws all pixel-art sprites for Elddopet. Usage: python3 make_art.py <out_dir>
World is 180x320 px (portrait). Sprites are loaded at runtime with point filtering, 16 px per unit."""
import sys, os, math, random
from PIL import Image, ImageDraw

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
random.seed(4)
W, H = 180, 320

BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def vgrad(img, y0, y1, stops, steps=6):
    """Banded + dithered vertical gradient (16-bit look)."""
    px = img.load()
    for y in range(y0, y1):
        t = (y - y0) / max(1, (y1 - y0 - 1))
        seg = t * (len(stops) - 1)
        i = min(int(seg), len(stops) - 2)
        f = seg - i
        for x in range(img.width):
            q = f * steps
            band = int(q)
            frac = q - band
            if frac * 16 > BAYER[y % 4][x % 4]:
                band += 1
            px[x, y] = lerp(stops[i], stops[i + 1], min(1, band / steps)) + (255,)


def save(img, name):
    img.save(os.path.join(OUT, name + ".png"))
    print("wrote", name, img.size)


def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def tree_spruce(d, x, base, h, col, dark, snow=None):
    for i in range(h):
        y = base - i
        half = int((h - i) * 0.32) + 1
        if i % 5 == 4:
            half = max(1, half - 2)
        d.line([(x - half, y), (x + half, y)], fill=col)
        d.point((x + half, y), fill=dark)
        if snow and i % 5 == 3:
            d.line([(x - half + 1, y), (x - 1, y)], fill=snow)
    d.line([(x, base), (x, base + 3)], fill=(70, 45, 30))


def birch(d, x, base, h, leaf, leaf2):
    d.rectangle([x, base - h, x + 2, base], fill=(235, 232, 220))
    for y in range(base - h, base, 4):
        d.point((x + random.randint(0, 2), y), fill=(40, 40, 40))
    for _ in range(60):
        cx = x + 1 + random.randint(-12, 12)
        cy = base - h + random.randint(-8, 14)
        d.ellipse([cx - 3, cy - 2, cx + 3, cy + 2], fill=random.choice([leaf, leaf2]))


def stars(img, y1, n, seed):
    r = random.Random(seed)
    px = img.load()
    for _ in range(n):
        x, y = r.randrange(img.width), r.randrange(y1)
        px[x, y] = (255, 255, 230, 255) if r.random() < 0.3 else (190, 200, 230, 255)


def planks(d, y0, y1, c1, c2, line):
    for y in range(y0, y1, 9):
        d.rectangle([0, y, W, y + 8], fill=c1 if (y // 9) % 2 else c2)
        d.line([(0, y + 8), (W, y + 8)], fill=line)
        off = (y * 37) % 60
        for x in range(off, W, 60):
            d.line([(x, y), (x, y + 8)], fill=line)


# -------------------------------------------------------------- backgrounds
def bg1():  # Korvkiosken - Södra hamn, summer evening
    img = new(W, H); d = ImageDraw.Draw(img)
    vgrad(img, 0, 150, [(52, 60, 120), (210, 110, 120), (250, 180, 110)])
    d.ellipse([118, 112, 146, 140], fill=(255, 220, 140))
    vgrad(img, 150, 200, [(70, 90, 140), (40, 60, 105)])
    for y in range(152, 200, 3):  # sun glitter
        for x in range(120, 146, 2):
            if random.random() < 0.25:
                d.point((x + random.randint(-3, 3), y), fill=(255, 210, 150))
    # far shore + old harbour crane silhouette
    d.polygon([(0, 150), (40, 142), (90, 146), (180, 140), (180, 150)], fill=(40, 45, 70))
    c = (35, 35, 55)
    d.rectangle([28, 96, 31, 148], fill=c); d.rectangle([22, 96, 70, 99], fill=c)
    for x in range(32, 68, 4):
        d.line([(x, 99), (x + 3, 96)], fill=c)
    d.line([(66, 99), (66, 120)], fill=c); d.rectangle([63, 120, 69, 124], fill=c)
    d.rectangle([24, 124, 36, 148], fill=c)
    # kiosk on the left
    d.rectangle([0, 160, 46, 205], fill=(200, 60, 50)); d.rectangle([0, 156, 50, 162], fill=(240, 235, 220))
    for x in range(0, 50, 6):
        d.rectangle([x, 156, x + 2, 162], fill=(200, 60, 50))
    d.rectangle([6, 170, 40, 185], fill=(250, 210, 120)); d.text((8, 172), "KORV", fill=(120, 30, 20))
    planks(d, 200, H, (150, 105, 70), (138, 95, 62), (95, 62, 40))
    return img


def bg2():  # Burgarkvällen - garden with falu-red house
    img = new(W, H); d = ImageDraw.Draw(img)
    vgrad(img, 0, 160, [(90, 150, 220), (170, 210, 240)])
    for cx, cy in [(30, 30), (130, 50), (95, 20)]:
        for k in range(5):
            d.ellipse([cx + k * 7 - 8, cy - 5 + (k % 2) * 3, cx + k * 7 + 8, cy + 6], fill=(250, 250, 255))
    # house
    d.rectangle([20, 92, 120, 160], fill=(150, 40, 35))
    for x in range(22, 120, 5):
        d.line([(x, 94), (x, 160)], fill=(130, 32, 28))
    d.polygon([(14, 94), (70, 60), (126, 94)], fill=(50, 50, 55))
    d.rectangle([18, 92, 21, 160], fill=(240, 240, 235)); d.rectangle([119, 92, 122, 160], fill=(240, 240, 235))
    for wx in (35, 88):
        d.rectangle([wx, 108, wx + 16, 128], fill=(240, 240, 235)); d.rectangle([wx + 2, 110, wx + 14, 126], fill=(120, 170, 210))
        d.line([(wx + 8, 110), (wx + 8, 126)], fill=(240, 240, 235)); d.line([(wx + 2, 118), (wx + 14, 118)], fill=(240, 240, 235))
    d.rectangle([60, 130, 74, 160], fill=(60, 90, 60))
    birch(d, 150, 160, 70, (110, 170, 60), (80, 140, 50))
    vgrad(img, 160, H, [(110, 175, 70), (70, 135, 45)])
    for _ in range(400):
        x, y = random.randrange(W), random.randrange(162, H)
        d.point((x, y), fill=random.choice([(90, 155, 55), (130, 190, 80)]))
    # white fence
    for x in range(0, W, 8):
        d.rectangle([x, 150, x + 4, 172], fill=(245, 245, 240)); d.polygon([(x, 150), (x + 2, 147), (x + 4, 150)], fill=(245, 245, 240))
    d.rectangle([0, 156, W, 158], fill=(230, 230, 225)); d.rectangle([0, 166, W, 168], fill=(230, 230, 225))
    # flowers
    for _ in range(40):
        x, y = random.randrange(W), random.randrange(180, H)
        d.point((x, y), fill=random.choice([(250, 240, 90), (250, 250, 250), (230, 90, 150)]))
    return img


def bg3():  # Midsommar - meadow with maypole
    img = new(W, H); d = ImageDraw.Draw(img)
    vgrad(img, 0, 170, [(70, 140, 230), (190, 225, 250)])
    d.polygon([(0, 170), (50, 140), (100, 160), (150, 135), (180, 150), (180, 170)], fill=(60, 110, 70))
    for x in range(0, W, 9):
        tree_spruce(d, x + random.randint(-2, 2), 170, random.randint(18, 30), (40, 85, 55), (30, 65, 45))
    # maypole
    p = (230, 220, 180); g = (60, 140, 50)
    d.rectangle([88, 60, 92, 175], fill=g)
    d.rectangle([60, 80, 120, 84], fill=g)
    for cx in (62, 118):
        d.ellipse([cx - 9, 84, cx + 9, 104], outline=g, width=3)
    for y in range(62, 175, 6):
        d.point((random.choice([88, 92]), y), fill=random.choice([(250, 250, 250), (250, 230, 60), (200, 60, 160)]))
    d.polygon([(85, 58), (90, 48), (95, 58)], fill=(240, 220, 60))
    for s in range(0, 60, 6):
        d.point((60 + s, 85), fill=(240, 80, 80))
    birch(d, 20, 175, 60, (120, 180, 60), (95, 155, 50))
    birch(d, 160, 175, 55, (120, 180, 60), (95, 155, 50))
    vgrad(img, 170, H, [(120, 185, 70), (80, 145, 50)])
    for _ in range(260):
        x, y = random.randrange(W), random.randrange(175, H)
        c = random.choice([(250, 250, 250), (250, 230, 70), (160, 110, 210), (240, 120, 160), (100, 165, 60)])
        d.point((x, y), fill=c); d.point((x, y + 1), fill=(70, 130, 45))
    return img


def bg4():  # Lägerelden - August night by forest lake
    img = new(W, H); d = ImageDraw.Draw(img)
    vgrad(img, 0, 170, [(10, 12, 35), (30, 35, 80), (60, 55, 100)])
    stars(img, 150, 120, 4)
    d.ellipse([130, 25, 150, 45], fill=(245, 240, 210)); d.ellipse([136, 22, 156, 42], fill=(18, 20, 50))
    vgrad(img, 150, 185, [(25, 30, 70), (12, 16, 40)])
    for x in range(130, 150, 2):  # moon reflection
        for y in range(155, 182, 4):
            if random.random() < 0.4:
                d.point((x + random.randint(-2, 2), y), fill=(200, 200, 170))
    for x in range(-4, W, 7):
        tree_spruce(d, x + random.randint(-2, 2), 152, random.randint(22, 42), (12, 25, 22), (6, 15, 14))
    vgrad(img, 185, H, [(30, 32, 28), (18, 20, 16)])
    for _ in range(300):
        x, y = random.randrange(W), random.randrange(186, H)
        d.point((x, y), fill=random.choice([(40, 45, 35), (25, 28, 22), (55, 50, 40)]))
    # sitting log silhouettes
    d.rounded_rectangle([4, 290, 52, 300], 4, fill=(60, 40, 28)); d.rounded_rectangle([128, 292, 176, 302], 4, fill=(60, 40, 28))
    return img


def bg5():  # Laxen på bryggan - autumn archipelago
    img = new(W, H); d = ImageDraw.Draw(img)
    vgrad(img, 0, 150, [(110, 125, 150), (190, 195, 200)])
    for cx, cy in [(40, 40), (120, 70), (160, 25)]:
        for k in range(6):
            d.ellipse([cx + k * 8 - 12, cy - 6 + (k % 3) * 2, cx + k * 8 + 10, cy + 6], fill=(150, 155, 170))
    vgrad(img, 150, 215, [(70, 95, 120), (45, 65, 90)])
    for _ in range(140):
        x, y = random.randrange(W), random.randrange(152, 214)
        d.line([(x, y), (x + 3, y)], fill=(110, 135, 160))
    # islands with autumn birches
    d.polygon([(0, 152), (20, 138), (55, 144), (70, 152)], fill=(60, 70, 60))
    d.polygon([(100, 152), (125, 140), (160, 136), (180, 142), (180, 152)], fill=(60, 70, 60))
    for x in (12, 30, 48, 118, 140, 160):
        for _ in range(16):
            d.point((x + random.randint(-5, 5), 136 + random.randint(-6, 4)), fill=random.choice([(230, 170, 40), (210, 110, 30), (240, 200, 60)]))
    # red boathouse
    d.rectangle([128, 128, 150, 150], fill=(160, 45, 35)); d.polygon([(124, 129), (139, 118), (154, 129)], fill=(50, 50, 55))
    planks(d, 215, H, (140, 115, 90), (128, 105, 82), (80, 64, 50))
    for _ in range(30):  # fallen leaves on deck
        x, y = random.randrange(W), random.randrange(218, H)
        d.rectangle([x, y, x + 1, y + 1], fill=random.choice([(230, 160, 40), (200, 90, 30)]))
    return img


def bg6():  # Grillspetten - winter twilight, snow
    img = new(W, H); d = ImageDraw.Draw(img)
    vgrad(img, 0, 170, [(25, 35, 80), (110, 100, 160), (240, 160, 150)])
    stars(img, 70, 40, 9)
    # faint aurora
    for x in range(W):
        y = int(40 + 12 * math.sin(x / 17) + 6 * math.sin(x / 7))
        for k in range(14):
            if random.random() < 0.55 - k * 0.035:
                d.point((x, y + k), fill=(90, 220, 150))
    d.polygon([(0, 168), (60, 150), (120, 160), (180, 148), (180, 170), (0, 170)], fill=(200, 210, 235))
    for x in range(-3, W, 8):
        tree_spruce(d, x + random.randint(-2, 2), 168, random.randint(20, 40), (25, 55, 50), (15, 40, 38), snow=(235, 240, 250))
    vgrad(img, 168, H, [(225, 232, 248), (200, 210, 235)])
    for _ in range(300):
        x, y = random.randrange(W), random.randrange(170, H)
        d.point((x, y), fill=random.choice([(255, 255, 255), (185, 195, 225)]))
    # red cottage with lit window
    d.rectangle([14, 140, 50, 166], fill=(150, 40, 35)); d.polygon([(10, 141), (32, 126), (54, 141)], fill=(245, 248, 255))
    d.rectangle([22, 148, 32, 158], fill=(255, 210, 110))
    return img


for i, f in enumerate([bg1, bg2, bg3, bg4, bg5, bg6], 1):
    save(f(), f"bg_{i}")


# -------------------------------------------------------------- grills
def kettle():
    s = 152; img = new(s, s); d = ImageDraw.Draw(img)
    d.ellipse([0, 0, s - 1, s - 1], fill=(28, 28, 30))
    d.ellipse([2, 2, s - 3, s - 3], fill=(48, 48, 52))
    d.arc([4, 4, s - 5, s - 5], 200, 320, fill=(90, 90, 96), width=2)
    d.ellipse([10, 10, s - 11, s - 11], fill=(22, 20, 20))
    return img


def kettle_grate():
    s = 152; img = new(s, s); d = ImageDraw.Draw(img)
    r = 66; c = s // 2
    d.ellipse([c - r, c - r, c + r, c + r], outline=(170, 170, 175), width=2)
    for y in range(c - r + 8, c + r - 4, 9):
        dx = int(math.sqrt(max(0, r * r - (y - c) ** 2)))
        d.line([(c - dx + 1, y), (c + dx - 1, y)], fill=(160, 160, 165))
        d.line([(c - dx + 1, y + 1), (c + dx - 1, y + 1)], fill=(95, 95, 100))
    return img


def rect_grill():
    w, h = 170, 120; img = new(w, h); d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 1, h - 1], 8, fill=(30, 30, 32))
    d.rounded_rectangle([2, 2, w - 3, h - 3], 7, fill=(55, 55, 60))
    d.line([(8, 3), (w - 9, 3)], fill=(100, 100, 108))
    d.rectangle([8, 8, w - 9, h - 9], fill=(22, 20, 20))
    for x in (0, w - 6):  # side handles
        d.rectangle([x, h // 2 - 10, x + 5, h // 2 + 10], fill=(120, 80, 50))
    return img


def rect_grate():
    w, h = 170, 120; img = new(w, h); d = ImageDraw.Draw(img)
    d.rectangle([8, 8, w - 9, h - 9], outline=(170, 170, 175))
    for y in range(14, h - 10, 9):
        d.line([(9, y), (w - 10, y)], fill=(160, 160, 165)); d.line([(9, y + 1), (w - 10, y + 1)], fill=(95, 95, 100))
    return img


def campfire():
    w, h = 120, 60; img = new(w, h); d = ImageDraw.Draw(img)
    d.ellipse([4, 14, w - 5, h - 3], fill=(25, 22, 20))
    for i in range(12):
        a = i / 12 * 2 * math.pi
        x = w / 2 + math.cos(a) * 52; y = h / 2 + 6 + math.sin(a) * 20
        d.ellipse([x - 8, y - 6, x + 8, y + 6], fill=random.choice([(120, 120, 125), (100, 100, 108), (140, 138, 135)]))
        d.arc([x - 8, y - 6, x + 8, y + 6], 200, 300, fill=(170, 170, 172))
    for (x0, y0, x1, y1) in [(30, 40, 90, 26), (30, 26, 90, 40), (40, 44, 80, 22)]:
        d.line([(x0, y0), (x1, y1)], fill=(80, 50, 30), width=6); d.line([(x0, y0 - 2), (x1, y1 - 2)], fill=(120, 80, 50), width=2)
    return img


def plank():
    w, h = 96, 44; img = new(w, h); d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 1, h - 1], 3, fill=(150, 95, 55))
    for y in range(4, h, 6):
        d.line([(2, y), (w - 3, y + random.randint(-1, 1))], fill=(125, 78, 45))
    d.rectangle([0, 0, w - 1, h - 1], outline=(95, 58, 32))
    return img


save(kettle(), "grill_kettle"); save(kettle_grate(), "grate_kettle")
save(rect_grill(), "grill_rect"); save(rect_grate(), "grate_rect")
save(campfire(), "campfire"); save(plank(), "plank")


# -------------------------------------------------------------- coal / fx
def coal():
    img = new(10, 9); d = ImageDraw.Draw(img)
    d.ellipse([0, 0, 9, 8], fill=(200, 200, 200)); d.ellipse([2, 1, 6, 4], fill=(255, 255, 255))
    d.point((7, 6), fill=(140, 140, 140)); d.point((3, 6), fill=(160, 160, 160))
    return img


def flame(frame):
    img = new(16, 26); px = img.load()
    for y in range(26):
        for x in range(16):
            t = y / 25
            wob = math.sin(y * 0.6 + frame * 2.1) * 2 * (1 - t)
            half = 7 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8
            dx = abs(x - 7.5 - wob)
            if dx < half:
                inner = dx / max(half, 0.01)
                if inner < 0.35 and t > 0.45:
                    c = (255, 245, 180)
                elif inner < 0.7:
                    c = (255, 180, 50)
                else:
                    c = (230, 80, 30)
                px[x, y] = c + (255,)
    return img


def soft_circle(r, col):
    s = r * 2 + 1; img = new(s, s); px = img.load()
    for y in range(s):
        for x in range(s):
            dd = math.hypot(x - r, y - r) / r
            if dd <= 1:
                a = int(255 * (1 - dd) ** 1.2)
                if (a // 32) * 32 + BAYER[y % 4][x % 4] * 2 > 0:
                    px[x, y] = col + ((a // 40) * 40,)
    return img


save(coal(), "coal")
for f in range(3):
    save(flame(f), f"flame_{f}")
save(soft_circle(6, (220, 220, 225)), "smoke")
p = new(2, 2); ImageDraw.Draw(p).rectangle([0, 0, 1, 1], fill=(255, 255, 255)); save(p, "pixel")


# -------------------------------------------------------------- food
def sausage():
    w, h = 40, 11; img = new(w, h); d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 1, h - 1], 5, fill=(250, 200, 190))
    d.line([(4, 2), (w - 6, 2)], fill=(255, 235, 230)); d.line([(4, h - 2), (w - 5, h - 2)], fill=(215, 160, 150))
    return img


def sausage_marks():
    w, h = 40, 11; img = new(w, h); d = ImageDraw.Draw(img)
    for x in range(6, w - 4, 7):
        d.line([(x, 1), (x + 2, h - 2)], fill=(60, 25, 10), width=2)
    return img


def patty():
    s = 32; img = new(s, s); d = ImageDraw.Draw(img)
    d.ellipse([0, 0, s - 1, s - 1], fill=(230, 160, 150))
    for _ in range(40):
        x, y = random.randint(5, 26), random.randint(5, 26)
        d.point((x, y), fill=random.choice([(250, 205, 195), (205, 130, 120)]))
    d.arc([1, 1, s - 2, s - 2], 200, 300, fill=(250, 210, 200))
    return img


def patty_marks():
    s = 32; img = new(s, s); d = ImageDraw.Draw(img)
    for k in range(4):
        d.line([(4, 6 + k * 7), (28, 2 + k * 7)], fill=(55, 25, 10), width=2)
    mask = new(s, s); ImageDraw.Draw(mask).ellipse([1, 1, s - 2, s - 2], fill=(255, 255, 255, 255))
    out = new(s, s); out.paste(img, (0, 0), mask); return out


def cheese():
    s = 32; img = new(s, s); d = ImageDraw.Draw(img)
    d.polygon([(3, 5), (29, 3), (30, 26), (24, 30), (22, 25), (14, 29), (4, 27)], fill=(250, 200, 60))
    d.line([(4, 6), (28, 4)], fill=(255, 230, 120))
    return img


def corn():
    w, h = 50, 15; img = new(w, h); d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 1, h - 1], 6, fill=(250, 220, 110))
    for x in range(3, w - 3, 4):
        for y in range(2, h - 2, 3):
            d.rectangle([x, y, x + 2, y + 1], fill=(255, 235, 140))
            d.point((x + 2, y + 1), fill=(220, 180, 70))
    return img


def corn_marks():
    w, h = 50, 15; img = new(w, h); d = ImageDraw.Draw(img)
    for x in range(5, w - 3, 8):
        d.line([(x, 1), (x + 3, h - 2)], fill=(70, 35, 10), width=2)
    return img


def husk():
    w, h = 18, 19; img = new(w, h); d = ImageDraw.Draw(img)
    d.polygon([(0, 4), (10, 0), (17, 2), (12, 9), (17, 16), (8, 18), (0, 14)], fill=(140, 180, 80))
    d.line([(1, 9), (16, 2)], fill=(110, 150, 60)); d.line([(1, 10), (16, 16)], fill=(170, 205, 110))
    return img


def marshmallow():
    w, h = 11, 13; img = new(w, h); d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 1, h - 1], 3, fill=(250, 250, 248))
    d.line([(2, 1), (8, 1)], fill=(255, 255, 255)); d.line([(1, h - 2), (w - 2, h - 2)], fill=(225, 225, 220))
    return img


def stick():
    w, h = 4, 120; img = new(w, h); d = ImageDraw.Draw(img)
    d.rectangle([1, 0, 2, h - 1], fill=(150, 105, 60)); d.line([(1, 0), (1, h - 1)], fill=(185, 140, 90))
    for y in range(10, h, 17):
        d.point((3, y), fill=(110, 75, 40))
    return img


def salmon():
    w, h = 74, 34; img = new(w, h); d = ImageDraw.Draw(img)
    d.polygon([(4, 10), (20, 3), (55, 2), (72, 10), (70, 24), (52, 32), (18, 31), (2, 24)], fill=(250, 140, 100))
    for x in range(12, 66, 8):
        d.arc([x - 6, 2, x + 6, 32], 280, 80, fill=(255, 220, 200))
    d.line([(6, 25), (68, 23)], fill=(220, 110, 80))
    return img


def lemon():
    s = 13; img = new(s, s); d = ImageDraw.Draw(img)
    d.ellipse([0, 0, s - 1, s - 1], fill=(250, 220, 60)); d.ellipse([2, 2, s - 3, s - 3], fill=(255, 245, 170))
    for a in range(0, 360, 60):
        d.line([(6, 6), (6 + 4 * math.cos(math.radians(a)), 6 + 4 * math.sin(math.radians(a)))], fill=(250, 220, 80))
    return img


def dill():
    img = new(9, 9); d = ImageDraw.Draw(img)
    d.line([(0, 8), (8, 0)], fill=(70, 140, 50))
    for k in range(1, 8, 2):
        d.point((k, 8 - k - 1), fill=(100, 170, 70)); d.point((k + 1, 8 - k), fill=(100, 170, 70))
    return img


def piece(kind):
    s = 12; img = new(s, s); d = ImageDraw.Draw(img)
    if kind == "pepper_red":
        d.rounded_rectangle([0, 1, 11, 10], 3, fill=(225, 50, 40)); d.line([(2, 2), (8, 2)], fill=(250, 120, 100))
    elif kind == "pepper_green":
        d.rounded_rectangle([0, 1, 11, 10], 3, fill=(80, 160, 50)); d.line([(2, 2), (8, 2)], fill=(150, 210, 110))
    elif kind == "onion":
        d.rounded_rectangle([0, 0, 11, 11], 2, fill=(245, 235, 240))
        for k in (3, 6, 9):
            d.line([(k, 1), (k, 10)], fill=(210, 190, 210))
    elif kind == "halloumi":
        d.rectangle([0, 1, 11, 10], fill=(250, 245, 225)); d.point((3, 4), fill=(235, 225, 200)); d.point((8, 7), fill=(235, 225, 200))
    elif kind == "meat":
        d.rounded_rectangle([0, 0, 11, 11], 3, fill=(215, 100, 100)); d.line([(2, 4), (9, 7)], fill=(245, 200, 190))
    elif kind == "mushroom":
        d.ellipse([0, 0, 11, 8], fill=(220, 200, 170)); d.rectangle([4, 6, 7, 11], fill=(240, 230, 210))
    return img


def skewer():
    w, h = 120, 3; img = new(w, h); d = ImageDraw.Draw(img)
    d.line([(0, 1), (w - 1, 1)], fill=(205, 205, 210)); d.line([(0, 0), (w - 1, 0)], fill=(240, 240, 245))
    d.ellipse([w - 6, -1, w - 1, 3], fill=(170, 170, 175))
    return img


for name, f in [("sausage", sausage), ("sausage_marks", sausage_marks), ("patty", patty), ("patty_marks", patty_marks),
                ("cheese", cheese), ("corn", corn), ("corn_marks", corn_marks), ("husk", husk), ("marshmallow", marshmallow),
                ("stick", stick), ("salmon", salmon), ("lemon", lemon), ("dill", dill), ("skewer", skewer)]:
    save(f(), name)
for k in ["pepper_red", "pepper_green", "onion", "halloumi", "meat", "mushroom"]:
    save(piece(k), "piece_" + k)


# generic grill-mark overlay for small skewer pieces
def piece_marks():
    img = new(12, 12); d = ImageDraw.Draw(img)
    d.line([(2, 0), (5, 11)], fill=(50, 25, 10), width=2); d.line([(7, 0), (10, 11)], fill=(50, 25, 10), width=2)
    return img


save(piece_marks(), "piece_marks")


# -------------------------------------------------------------- mosquito sprite (2 frames) & menu icon
def mosquito(frame):
    img = new(9, 7); d = ImageDraw.Draw(img)
    d.line([(1, 4), (5, 4)], fill=(40, 30, 30)); d.point((6, 3), fill=(40, 30, 30)); d.line([(7, 3), (8, 4)], fill=(60, 40, 40))
    wing = (210, 220, 235, 180)
    if frame == 0:
        d.line([(3, 3), (1, 0)], fill=wing); d.line([(4, 3), (5, 0)], fill=wing)
    else:
        d.line([(3, 3), (0, 2)], fill=wing); d.line([(4, 3), (6, 1)], fill=wing)
    d.line([(2, 5), (1, 6)], fill=(40, 30, 30)); d.line([(4, 5), (5, 6)], fill=(40, 30, 30))
    return img


save(mosquito(0), "mosquito_0"); save(mosquito(1), "mosquito_1")


def star(on):
    s = 24; img = new(s, s); d = ImageDraw.Draw(img)
    pts = []
    for k in range(10):
        r = 11 if k % 2 == 0 else 4.6
        a = -math.pi / 2 + k * math.pi / 5
        pts.append((11.5 + r * math.cos(a), 12.5 + r * math.sin(a)))
    d.polygon(pts, fill=(255, 205, 60) if on else (70, 60, 50), outline=(120, 70, 20) if on else (140, 125, 105))
    if on:
        d.line([(9, 7), (11, 4)], fill=(255, 245, 180))
    return img


save(star(True), "star_on"); save(star(False), "star_off")
