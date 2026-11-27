# Erzeugt die Texturen der Arena: Gras, Erde, Fels (je Farbe und Normalenkarte, nahtlos kachelbar),
# Grashalme für die Halmkarten und die Maske, wo in der Arena Erde statt Gras liegt.
# Aufruf: python Blender/umgebung.py  -> Assets/Resources/Umgebung/
import os
import numpy as np
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Umgebung")
os.makedirs(OUT, exist_ok=True)
S = 1024


def value_noise(size, cells, seed):
    r = np.random.default_rng(seed).random((cells, cells))
    t = np.arange(size) * cells / size
    i = t.astype(int); f = t - i; f = f * f * (3 - 2 * f)
    j = (i + 1) % cells
    a = r[i][:, i]; b = r[i][:, j]; c = r[j][:, i]; d = r[j][:, j]
    fx = f[None, :]; fy = f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(size, seed, octaves=6, base=4, gain=0.5):
    v = np.zeros((size, size)); amp = 1; tot = 0
    for o in range(octaves):
        v += amp * value_noise(size, base * 2 ** o, seed + o * 17)
        tot += amp; amp *= gain
    return v / tot


def normal_map(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.stack([-dx, dy, np.ones_like(h)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * 0.5 + 0.5


def save(arr, name, alpha=None):
    arr = np.clip(arr, 0, 1)
    if alpha is not None:
        arr = np.concatenate([arr, np.clip(alpha, 0, 1)[..., None]], -1)
    Image.fromarray((arr * 255).astype(np.uint8)).save(os.path.join(OUT, name + ".png"))
    print("geschrieben", name)


def lerp(a, b, t):
    return a + (b - a) * t[..., None]


# ---------- Gras ----------
big = fbm(S, 1, 4, 2)
mid = fbm(S, 2, 5, 8)
fine = fbm(S, 3, 3, 64)
# Halmstruktur: viele kurze helle und dunkle Striche
rng = np.random.default_rng(4)
streak = Image.new("L", (S, S), 128)
dr = ImageDraw.Draw(streak)
for _ in range(26000):
    x, y = rng.random(2) * S
    ang = rng.normal(-np.pi / 2, 0.6)
    ln = rng.uniform(6, 18)
    val = int(rng.uniform(60, 200))
    for ox in (-S, 0, S):
        for oy in (-S, 0, S):
            dr.line([(x + ox, y + oy), (x + ox + np.cos(ang) * ln, y + oy + np.sin(ang) * ln)], fill=val, width=2)
streak = np.asarray(streak).astype(np.float32) / 255
dark = np.array([0.10, 0.16, 0.05]); light = np.array([0.27, 0.36, 0.12]); dry = np.array([0.42, 0.40, 0.22])
g = lerp(dark, light, np.clip(mid * 0.6 + streak * 0.7 - 0.15, 0, 1))
g = lerp(g, dry, np.clip((big - 0.55) * 2.2, 0, 1) * 0.45)
g *= (0.85 + 0.3 * fine)[..., None]
save(g, "Gras")
save(normal_map(streak * 0.7 + mid * 0.3, 6), "Gras_n")

# ---------- Erde ----------
e_big = fbm(S, 10, 5, 4); e_fine = fbm(S, 11, 4, 48)
base = lerp(np.array([0.36, 0.27, 0.18]), np.array([0.58, 0.47, 0.34]), np.clip(e_big * 1.3 - 0.1, 0, 1))
base *= (0.88 + 0.24 * e_fine)[..., None]
height = e_big * 0.4 + e_fine * 0.3
# Kiesel
peb = Image.new("RGBA", (S, S), (0, 0, 0, 0)); hp = Image.new("L", (S, S), 0)
dp = ImageDraw.Draw(peb); dh = ImageDraw.Draw(hp)
for _ in range(650):
    x, y = rng.random(2) * S
    r = rng.uniform(2, 9) * (1 if rng.random() > 0.08 else 2.2)
    tone = rng.uniform(0.32, 0.55)
    col = tuple(int(c * 255) for c in (tone * 1.05, tone * 0.9, tone * 0.72)) + (255,)
    for ox in (-S, 0, S):
        for oy in (-S, 0, S):
            bb = [x + ox - r, y + oy - r * 0.75, x + ox + r, y + oy + r * 0.75]
            dp.ellipse(bb, fill=col); dh.ellipse(bb, fill=255)
peb = np.asarray(peb).astype(np.float32) / 255; hp = np.asarray(hp).astype(np.float32) / 255
from scipy import ndimage
hp_s = ndimage.gaussian_filter(hp, 1.5, mode="wrap")
e = base * (1 - peb[..., 3:]) + peb[..., :3] * peb[..., 3:] * (0.75 + 0.35 * hp_s[..., None])
# Fußspuren und Rillen: dunklere, plattgetretene Flecken
worn = np.clip((fbm(S, 12, 4, 6) - 0.5) * 3, 0, 1)
e *= (1 - 0.15 * worn)[..., None]
save(e, "Erde")
save(normal_map(height + hp_s * 0.8, 5), "Erde_n")

# ---------- Fels ----------
f1 = fbm(S, 20, 6, 3); f2 = fbm(S, 21, 5, 12)
ridge = 1 - np.abs(fbm(S, 22, 5, 5) - 0.5) * 2
cracks = np.clip((ridge - 0.93) * 12, 0, 1)
rock = lerp(np.array([0.30, 0.29, 0.27]), np.array([0.60, 0.57, 0.52]), np.clip(f1 * 1.4 - 0.2, 0, 1))
rock *= (0.8 + 0.4 * f2)[..., None]
rock *= (1 - 0.3 * cracks)[..., None]
lichen = np.clip((fbm(S, 23, 5, 6) - 0.62) * 5, 0, 1)
rock = lerp(rock, np.array([0.55, 0.55, 0.38]), lichen * 0.5)
save(rock, "Fels")
save(normal_map(f1 * 0.5 + f2 * 0.3 - cracks * 0.4, 7), "Fels_n")

# ---------- Grashalme (Karte mit Alpha) ----------
H = 512; SS = 2
im = Image.new("RGBA", (H * SS, H * SS), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for k in range(70):
    x0 = rng.uniform(0.08, 0.92) * H * SS
    hgt = rng.uniform(0.45, 0.97) * H * SS
    bend = rng.normal(0, 0.18) * hgt
    w = rng.uniform(5, 11) * SS
    tone = rng.uniform(0.75, 1.15)
    pts_l, pts_r = [], []
    for s in np.linspace(0, 1, 12):
        x = x0 + bend * s * s
        y = H * SS - s * hgt
        ww = w * (1 - s) ** 0.9
        pts_l.append((x - ww / 2, y)); pts_r.append((x + ww / 2, y))
    poly = pts_l + pts_r[::-1]
    top = np.array([0.36, 0.48, 0.16]) * tone; bottom = np.array([0.12, 0.2, 0.05])
    col = tuple(int(np.clip(c, 0, 1) * 255) for c in (top * 0.7 + bottom * 0.3)) + (255,)
    d.polygon(poly, fill=col)
im = im.resize((H, H), Image.LANCZOS)
a = np.asarray(im).astype(np.float32) / 255
# Verlauf: unten dunkel, oben hell
grad = np.linspace(1.15, 0.45, H)[:, None, None]
rgb = a[..., :3] * grad
save(rgb, "Halme", a[..., 3])

# ---------- Maske: wo Erde liegt (deckt 32 x 32 m um die Mitte) ----------
M = 1024; half = 16.0
yy, xx = (np.mgrid[0:M, 0:M] + 0.5) / M * 2 * half - half
r = np.sqrt(xx ** 2 + yy ** 2)
ang = np.arctan2(yy, xx)
edge_noise = fbm(M, 30, 5, 4)
edge = 9.9 + (edge_noise - 0.5) * 1.4 + 0.25 * np.sin(ang * 7)
m = np.clip((edge - r) / 0.6 + 0.5, 0, 1)
# Grasinseln innen, Erdflecken außen
spots = fbm(M, 31, 5, 10)
m = np.where(r < edge, m * np.clip(1.5 - np.clip((spots - 0.68) * 6, 0, 1), 0, 1), m)
m = np.maximum(m, np.clip((spots - 0.78) * 5, 0, 1) * np.clip((13 - r) / 3, 0, 1))
save(np.stack([m, m, m], -1), "Maske")
