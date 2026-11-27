# Erzeugt die Flipbook-Texturen (4x4 Bilder je Blatt) für die Partikel: Flamme, Rauch, Glut, Gischt.
# Aufruf: python Werkzeuge/flipbooks.py  -> schreibt nach Assets/_Project/Demos/Kampf/Fx/
import os
import numpy as np
from PIL import Image

N = 128          # Pixel je Bild
G = 4            # 4x4 Bilder
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Demos", "Kampf", "Fx")
rng = np.random.default_rng(7)


def value_noise(size, cells, seed):
    r = np.random.default_rng(seed).random((cells + 1, cells + 1))
    r[-1, :] = r[0, :]
    r[:, -1] = r[:, 0]
    t = np.linspace(0, cells, size, endpoint=False)
    i = t.astype(int)
    f = t - i
    f = f * f * (3 - 2 * f)
    a = r[i][:, i]; b = r[i][:, i + 1]; c = r[i + 1][:, i]; d = r[i + 1][:, i + 1]
    fx = f[None, :]; fy = f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(size, seed, octaves=5, base=4):
    v = np.zeros((size, size)); amp = 1; tot = 0
    for o in range(octaves):
        v += amp * value_noise(size, base * 2 ** o, seed + o * 31)
        tot += amp; amp *= 0.5
    return v / tot


def tile(frames):
    sheet = np.zeros((N * G, N * G, 4), dtype=np.float32)
    for k, fr in enumerate(frames):
        y, x = divmod(k, G)
        sheet[y * N:(y + 1) * N, x * N:(x + 1) * N] = fr
    return Image.fromarray((np.clip(sheet, 0, 1) * 255).astype(np.uint8), "RGBA")


yy, xx = np.mgrid[0:N, 0:N] / (N - 1)
cx, cy = xx - 0.5, yy - 0.5


def flame_frames():
    # Zungenform, die nach oben (Bild oben) züngelt, Rauschen wandert durch
    big = fbm(N * 2, 11, 5, 3)
    out = []
    for k in range(16):
        s = k / 16
        off = int(s * N)
        n = big[(np.arange(N)[:, None] + N - off) % (N * 2), np.arange(N)[None, :]]
        up = 1 - yy  # 1 oben
        # Tropfenform: unten rund (Mitte bei 0.72), oben spitz, weiche Ränder
        dx = cx + (n - 0.5) * 0.3 * up
        dy = (yy - 0.7)
        ry = np.where(dy > 0, 0.22, 0.62)
        rx = np.where(dy > 0, 0.26, 0.26 * np.clip(1 + dy / 0.62, 0, 1) ** 0.8 + 0.01)
        d = np.sqrt((dx / rx) ** 2 + (dy / ry) ** 2)
        body = np.clip(1 - d + (n - 0.5) * 0.7 * up, 0, 1)
        body = body ** 0.8
        heat = np.clip(body * 1.3, 0, 1)
        a = np.clip(body * 1.8, 0, 1)
        col = np.stack([np.ones_like(heat), 0.25 + 0.75 * heat ** 1.2, 0.05 + 0.75 * heat ** 3, a], -1)
        out.append(col)
    return out


def smoke_frames():
    out = []
    for k in range(16):
        s = k / 15
        n = fbm(N, 100 + k // 2, 5, 3) * 0.5 + fbm(N, 200, 5, 3) * 0.5
        r = np.sqrt(cx ** 2 + cy ** 2) / (0.28 + 0.2 * s)
        puff = np.clip(1 - r + (n - 0.5) * 1.2, 0, 1) ** 1.5
        a = np.clip(puff * 1.8, 0, 1) * (1 - s) ** 0.6
        g = 0.35 + 0.35 * n
        out.append(np.stack([g, g * 0.97, g * 0.95, a], -1))
    return out


def ember_frames():
    # kleiner Funke mit Schweif und Flackern
    out = []
    for k in range(16):
        s = k / 15
        flick = 0.7 + 0.3 * np.sin(k * 2.3)
        r = np.sqrt((cx * 1.0) ** 2 + (cy * 0.45) ** 2)
        core = np.exp(-(r / 0.05) ** 2) * flick
        halo = np.exp(-(r / 0.16) ** 2) * 0.5 * flick
        v = np.clip(core + halo, 0, 1) * (1 - s * 0.6)
        out.append(np.stack([np.ones_like(v), 0.45 + 0.55 * core, 0.1 + 0.6 * core, v], -1))
    return out


def spray_frames():
    # Gischt: Tröpfchen und Schaum, die auseinanderfliegen
    drops = rng.random((40, 4))
    out = []
    for k in range(16):
        s = k / 15
        img = np.zeros((N, N))
        for dx, dy, sz, sp in drops:
            ang = dx * np.pi * 2
            dist = (0.05 + 0.4 * sp) * (0.3 + s)
            px = 0.5 + np.cos(ang) * dist
            py = 0.5 + np.sin(ang) * dist
            rad = (0.015 + 0.05 * sz) * (1 - 0.5 * s)
            img += np.exp(-(((xx - px) ** 2 + (yy - py) ** 2) / rad ** 2))
        foam = fbm(N, 300 + k, 4, 4)
        r = np.sqrt(cx ** 2 + cy ** 2) / (0.2 + 0.25 * s)
        mist = np.clip(1 - r, 0, 1) * foam * 0.8
        a = np.clip(img + mist, 0, 1) * (1 - s) ** 0.7
        w = np.clip(0.7 + 0.3 * img, 0, 1)
        out.append(np.stack([0.75 * w, 0.9 * w, np.ones_like(w), a], -1))
    return out


os.makedirs(OUT, exist_ok=True)
for name, fn in [("Flamme", flame_frames), ("Rauch", smoke_frames), ("Glut", ember_frames), ("Gischt", spray_frames)]:
    tile(fn()).save(os.path.join(OUT, name + ".png"))
    print("geschrieben", name)
