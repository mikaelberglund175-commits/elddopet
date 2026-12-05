"""Procedurally synthesizes every sound effect for Elddopet (no downloads needed).
Usage: python3 make_sounds.py <output_dir>"""
import sys, os
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def t_of(sec):
    return np.arange(int(sec * SR)) / SR


def bp(x, lo, hi, order=2):
    sos = signal.butter(order, [lo, hi], btype="band", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def lp(x, f, order=2):
    sos = signal.butter(order, f, btype="low", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def hp(x, f, order=2):
    sos = signal.butter(order, f, btype="high", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def smooth_noise(n, rate_hz, seed=None):
    """Slow random curve 0..1 used for gusts / modulation."""
    r = np.random.default_rng(seed)
    pts = max(4, int(n / SR * rate_hz) + 2)
    ctrl = r.random(pts)
    xs = np.linspace(0, pts - 1, n)
    return np.interp(xs, np.arange(pts), ctrl)


def env(n, a, r):
    e = np.ones(n)
    na, nr = int(a * SR), int(r * SR)
    if na > 0:
        e[:na] = np.linspace(0, 1, na)
    if nr > 0:
        e[-nr:] *= np.linspace(1, 0, nr)
    return e


def reverb(x, wet=0.3, decay=1.2):
    n = int(decay * SR)
    ir = rng.standard_normal(n) * np.exp(-np.linspace(0, 6, n))
    ir = lp(ir, 3000)
    ir /= np.sqrt(np.sum(ir ** 2))
    y = signal.fftconvolve(x, ir)[: len(x)]
    return (1 - wet) * x + wet * y


def make_loop(x, fade=0.5):
    """Crossfade tail into head so the clip loops seamlessly."""
    nf = int(fade * SR)
    head, tail = x[:nf].copy(), x[-nf:].copy()
    w = np.linspace(0, 1, nf)
    out = x[:-nf].copy()
    out[:nf] = head * w + tail * (1 - w)
    return out


def save(name, x, peak=0.85):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767).astype(np.int16))
    print("wrote", name, f"{len(x)/SR:.2f}s")


# ---------------------------------------------------------------- grill sounds
def sizzle(sec=6.0, density=900, seed=1):
    r = np.random.default_rng(seed)
    n = int(sec * SR)
    base = hp(r.standard_normal(n), 2500) * 0.25
    base *= 0.6 + 0.4 * smooth_noise(n, 3, seed)
    pops = np.zeros(n)
    for _ in range(int(density * sec)):
        i = r.integers(0, n - 400)
        L = r.integers(20, 300)
        pops[i:i + L] += r.standard_normal(L) * np.exp(-np.linspace(0, 8, L)) * r.uniform(0.2, 1.0)
    pops = hp(pops, 1800)
    return base + pops * 0.8


save("sizzle_loop", make_loop(sizzle()))
x = sizzle(1.2, 2500, 3) * env(int(1.2 * SR), 0.01, 0.9)
save("sizzle_burst", x)


def fire_crackle(sec=8.0, seed=2):
    r = np.random.default_rng(seed)
    n = int(sec * SR)
    roar = lp(r.standard_normal(n), 400) * (0.7 + 0.3 * smooth_noise(n, 2, seed))
    cr = np.zeros(n)
    for _ in range(int(14 * sec)):
        i = r.integers(0, n - 3000)
        L = r.integers(80, 1500)
        cr[i:i + L] += r.standard_normal(L) * np.exp(-np.linspace(0, 10, L)) * r.uniform(0.3, 1.0)
    for _ in range(int(3 * sec)):  # bigger pops
        i = r.integers(0, n - 3000)
        L = 2500
        cr[i:i + L] += lp(r.standard_normal(L), 3000) * np.exp(-np.linspace(0, 7, L)) * 1.5
    return roar * 0.9 + hp(cr, 600)


save("fire_loop", make_loop(fire_crackle()))

# blowing on coals -> whoosh/roar loop whose volume follows the mic
n = int(5 * SR)
w = lp(rng.standard_normal(n), 900) * (0.75 + 0.25 * smooth_noise(n, 4, 9))
w += bp(rng.standard_normal(n), 900, 2200) * 0.25
save("blow_roar_loop", make_loop(w))

# flare-up
n = int(1.4 * SR)
x = lp(rng.standard_normal(n), 1200) * np.exp(-np.linspace(0, 4, n)) * np.minimum(1, np.linspace(0, 12, n))
x += sizzle(1.4, 1500, 5) * 0.4 * np.exp(-np.linspace(0, 3, n))
save("flame_flare", x)

# extinguish "pff"
n = int(0.6 * SR)
x = bp(rng.standard_normal(n), 500, 4000) * np.exp(-np.linspace(0, 7, n)) * np.minimum(1, np.linspace(0, 30, n))
save("extinguish", x)

# flip: whoosh + meaty thump + sizzle
n = int(0.9 * SR)
t = t_of(0.9)
wh = bp(rng.standard_normal(n), 400, 2500) * np.exp(-((t - 0.15) / 0.07) ** 2)
th = np.sin(2 * np.pi * (90 - 40 * t) * t) * np.exp(-np.maximum(0, t - 0.32) * 25) * (t > 0.32)
sz = sizzle(0.9, 3000, 11) * (t > 0.33) * np.exp(-np.maximum(0, t - 0.33) * 4)
save("flip", wh * 0.6 + th * 1.0 + sz * 0.5)

# serve: plate clink
t = t_of(0.8)
x = sum(np.sin(2 * np.pi * f * t) * np.exp(-t * d) * a for f, d, a in [(2100, 9, 1), (3350, 12, 0.6), (5200, 16, 0.4), (1250, 7, 0.3)])
save("serve", x)

# perfect: two-note chime
t = t_of(0.9)
def bell(f, t):
    return sum(np.sin(2 * np.pi * f * k * t) * np.exp(-t * (3 + 2 * k)) / k for k in (1, 2, 3))
x = bell(880, t) + np.concatenate([np.zeros(int(0.12 * SR)), bell(1318.5, t)[: len(t) - int(0.12 * SR)]])
save("perfect", x)

# burnt / fail: low buzz down
t = t_of(0.6)
x = signal.sawtooth(2 * np.pi * (180 - 90 * t) * t) * np.exp(-t * 4)
save("fail", lp(x, 1500))

# eat / crunch (marshmallow & corn)
n = int(0.5 * SR)
x = np.zeros(n)
for k in range(5):
    i = int(k * 0.08 * SR)
    L = int(0.06 * SR)
    x[i:i + L] += bp(rng.standard_normal(L), 800, 5000) * np.exp(-np.linspace(0, 6, L))
save("crunch", x)

# fish breaks
n = int(0.7 * SR)
x = lp(rng.standard_normal(n), 2000) * np.exp(-np.linspace(0, 5, n))
t = t_of(0.7)
x += np.sin(2 * np.pi * 70 * t) * np.exp(-t * 12)
save("splat", x)

# UI tick + level-complete fanfare
t = t_of(0.08)
save("tick", np.sin(2 * np.pi * 1500 * t) * np.exp(-t * 60))
notes = [523.25, 659.25, 783.99, 1046.5]
x = np.zeros(int(1.6 * SR))
for i, f in enumerate(notes):
    s = int(i * 0.16 * SR)
    tt = t_of(1.6 - i * 0.16)
    x[s:s + len(tt)] += bell(f, tt)[: len(x) - s]
save("fanfare", x)

# ---------------------------------------------------------------- ambience
def wind(sec, strength, seed):
    r = np.random.default_rng(seed)
    n = int(sec * SR)
    gust = smooth_noise(n, 0.35, seed) ** 1.5
    gust2 = smooth_noise(n, 1.3, seed + 1)
    nz = r.standard_normal(n)
    low = lp(nz, 300 + 500 * strength) * (0.4 + 0.6 * gust)
    # whistling band whose centre follows gusts (approximate with two bands mixed)
    hi1 = bp(r.standard_normal(n), 500, 900) * gust * gust2
    hi2 = bp(r.standard_normal(n), 900, 1600) * gust ** 2
    return low + strength * (hi1 * 0.6 + hi2 * 0.5)


save("wind_light_loop", make_loop(wind(20, 0.3, 21), 1.5))
save("wind_strong_loop", make_loop(wind(20, 1.0, 22), 1.5))

# waves on a jetty
n = int(16 * SR)
t = t_of(16)
x = np.zeros(n)
pos = 0.0
while pos < 15:
    i = int(pos * SR)
    L = int(rng.uniform(1.8, 3.2) * SR)
    L = min(L, n - i)
    e = np.sin(np.linspace(0, np.pi, L)) ** 2
    x[i:i + L] += lp(rng.standard_normal(L), rng.uniform(600, 1400)) * e * rng.uniform(0.5, 1.0)
    pos += rng.uniform(1.2, 2.4)
x += lp(rng.standard_normal(n), 200) * 0.3
save("waves_loop", make_loop(x, 1.5))

# crickets
n = int(10 * SR)
t = t_of(10)
x = np.zeros(n)
for c, (f, rate) in enumerate([(4300, 2.1), (4700, 2.7), (5100, 1.6)]):
    carrier = np.sin(2 * np.pi * f * t)
    pulses = (np.sin(2 * np.pi * 30 * t) > 0.3).astype(float)
    chirp_env = (np.sin(2 * np.pi * rate * t + c) > 0.2).astype(float)
    x += carrier * lp(pulses * chirp_env, 400) * (0.6 + 0.4 * smooth_noise(n, 0.3, c))
save("crickets_loop", make_loop(reverb(x, 0.4), 1.0), 0.5)


# songbirds
def chirp(f0, f1, dur, fm=0.0):
    t = t_of(dur)
    f = np.linspace(f0, f1, len(t))
    if fm:
        f = f + np.sin(2 * np.pi * fm * t) * 300
    ph = 2 * np.pi * np.cumsum(f) / SR
    return np.sin(ph) * np.sin(np.linspace(0, np.pi, len(t))) ** 2


def bird_phrase(seed):
    r = np.random.default_rng(seed)
    parts = []
    for _ in range(r.integers(4, 9)):
        f0 = r.uniform(2500, 5000)
        parts.append(chirp(f0, f0 * r.uniform(0.6, 1.5), r.uniform(0.04, 0.15), r.choice([0, 0, 40, 70])))
        parts.append(np.zeros(int(r.uniform(0.02, 0.09) * SR)))
    return reverb(np.concatenate(parts), 0.25, 0.8)


for k in range(4):
    save(f"bird_{k}", np.concatenate([bird_phrase(100 + k), np.zeros(int(0.3 * SR))]), 0.6)

# blackbird (koltrast) - mellow fluting phrase
parts = []
for f0, f1, d in [(1800, 2200, 0.25), (2200, 1900, 0.18), (2600, 2400, 0.12), (2000, 1500, 0.3), (3200, 3600, 0.08), (3000, 2500, 0.1)]:
    tt = t_of(d)
    f = np.linspace(f0, f1, len(tt)) + np.sin(2 * np.pi * 9 * tt) * 40
    ph = 2 * np.pi * np.cumsum(f) / SR
    parts.append((np.sin(ph) + 0.25 * np.sin(2 * ph)) * np.sin(np.linspace(0, np.pi, len(tt))))
    parts.append(np.zeros(int(0.05 * SR)))
save("blackbird", reverb(np.concatenate(parts + [np.zeros(int(0.5 * SR))]), 0.35), 0.6)

# gull
def gull():
    parts = []
    for k in range(3):
        d = 0.32 if k == 0 else 0.22
        tt = t_of(d)
        f = np.interp(tt, [0, d * 0.2, d], [1300, 1700, 900])
        ph = 2 * np.pi * np.cumsum(f) / SR
        s = sum(np.sin(ph * h) / h ** 0.7 for h in range(1, 7))
        s = bp(s, 700, 5000) * np.sin(np.linspace(0, np.pi, len(tt))) ** 0.7
        parts += [s, np.zeros(int(0.08 * SR))]
    return reverb(np.concatenate(parts + [np.zeros(int(0.7 * SR))]), 0.4, 1.5)


save("gull", gull(), 0.6)

# owl hoo-hoo
parts = []
for d, gap in [(0.35, 0.25), (0.18, 0.1), (0.6, 0.0)]:
    tt = t_of(d)
    f = 380 + np.sin(2 * np.pi * 6 * tt) * 6 - 30 * tt
    ph = 2 * np.pi * np.cumsum(f) / SR
    s = (np.sin(ph) + 0.1 * np.sin(2 * ph)) * np.sin(np.linspace(0, np.pi, len(tt))) ** 1.5
    s += lp(rng.standard_normal(len(tt)), 600) * 0.05
    parts += [s, np.zeros(int(gap * SR))]
save("owl", reverb(np.concatenate(parts + [np.zeros(int(1.0 * SR))]), 0.5, 2.0), 0.5)

# raven caw (winter)
parts = []
for _ in range(3):
    d = 0.28
    tt = t_of(d)
    f = np.interp(tt, [0, 0.05, d], [420, 520, 380])
    ph = 2 * np.pi * np.cumsum(f) / SR
    s = signal.sawtooth(ph) + 0.4 * rng.standard_normal(len(tt))
    s = bp(s, 400, 2600) * np.sin(np.linspace(0, np.pi, len(tt))) ** 0.6
    parts += [s, np.zeros(int(0.22 * SR))]
save("raven", reverb(np.concatenate(parts + [np.zeros(int(0.8 * SR))]), 0.45, 1.8), 0.55)

# snow crunch footsteps far away (winter)
n = int(6 * SR)
x = np.zeros(n)
for k in range(9):
    i = int((0.4 + k * 0.6) * SR)
    L = int(0.18 * SR)
    x[i:i + L] += bp(rng.standard_normal(L), 1200, 6000) * np.exp(-np.linspace(0, 4, L)) * (rng.random(L) > 0.5)
save("snow_steps", reverb(x, 0.3), 0.4)

# mosquito: buzzing sawtooth with wing-beat jitter and doppler-ish swells
n = int(8 * SR)
t = t_of(8)
f = 560 + 35 * np.sin(2 * np.pi * 0.7 * t) + 20 * (smooth_noise(n, 6, 77) - 0.5) * 2
ph = 2 * np.pi * np.cumsum(f) / SR
buzz = signal.sawtooth(ph) * 0.6 + signal.sawtooth(2 * ph) * 0.25
buzz = bp(buzz, 450, 6000)
buzz *= 0.5 + 0.5 * smooth_noise(n, 1.0, 78)
save("mosquito_loop", make_loop(buzz, 0.6), 0.5)


# distant voices: formant-synthesised babble of several talkers + laughs
VOWELS = {"a": (800, 1200), "e": (450, 1900), "i": (300, 2300), "o": (480, 850), "u": (330, 800), "ä": (650, 1700)}


def talker(sec, pitch, seed):
    r = np.random.default_rng(seed)
    n = int(sec * SR)
    out = np.zeros(n)
    pos = int(r.uniform(0, 1) * SR)
    while pos < n - SR:
        # one phrase of syllables
        nsyl = r.integers(3, 12)
        for _ in range(nsyl):
            d = r.uniform(0.1, 0.24)
            L = int(d * SR)
            if pos + L >= n:
                break
            tt = np.arange(L) / SR
            f0 = pitch * r.uniform(0.85, 1.2) * (1 + 0.1 * np.sin(np.pi * tt / d))
            ph = 2 * np.pi * np.cumsum(f0) / SR
            src = signal.sawtooth(ph, 0.1)
            f1, f2 = VOWELS[r.choice(list(VOWELS))]
            s = bp(src, f1 * 0.8, f1 * 1.2) + 0.6 * bp(src, f2 * 0.85, f2 * 1.15)
            s += bp(r.standard_normal(L), 2000, 5000) * 0.05  # consonant hiss
            s *= np.sin(np.linspace(0, np.pi, L)) ** 0.8
            out[pos:pos + L] += s
            pos += L + int(r.uniform(0.0, 0.05) * SR)
        pos += int(r.uniform(0.6, 2.5) * SR)
    return out


def laugh(pitch, seed):
    r = np.random.default_rng(seed)
    parts = []
    for k in range(r.integers(4, 8)):
        d = 0.11
        L = int(d * SR)
        tt = np.arange(L) / SR
        f0 = pitch * (1.3 - k * 0.04)
        ph = 2 * np.pi * np.cumsum(np.full(L, f0)) / SR
        src = signal.sawtooth(ph, 0.1) + r.standard_normal(L) * 0.3
        s = bp(src, 650, 1100) + 0.5 * bp(src, 1300, 1900)
        parts += [s * np.sin(np.linspace(0, np.pi, L)), np.zeros(int(0.07 * SR))]
    return np.concatenate(parts)


sec = 24
crowd = np.zeros(int(sec * SR))
for k, p in enumerate([110, 125, 190, 210, 150, 240]):
    crowd += talker(sec, p, 300 + k) * rng.uniform(0.5, 1.0)
for k in range(6):
    l = laugh(rng.choice([140, 200, 230]), 400 + k)
    i = int(rng.uniform(1, sec - 2) * SR)
    crowd[i:i + len(l)] += l * 1.4
crowd = lp(crowd, 1600)  # distance: highs absorbed
crowd = reverb(crowd, 0.55, 1.8)
save("voices_loop", make_loop(crowd, 1.5), 0.6)
