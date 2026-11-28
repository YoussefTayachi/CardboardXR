# Erzeugt Texturen und Klänge für den Arena-Modus und die Effekte des Monsterkampfs.
# Aufruf: python Werkzeuge/arena_assets.py   -> Assets/_Project/Demos/Kampf/Resources/KampfRes/{Arena,Klang}
# Alles aus Rauschen und Formeln gerechnet, keine fremden Dateien.
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage, signal
from scipy.io import wavfile

BASIS = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Demos", "Kampf", "Resources", "KampfRes")
ARENA = os.path.join(BASIS, "Arena")
KLANG = os.path.join(BASIS, "Klang")
os.makedirs(ARENA, exist_ok=True)
os.makedirs(KLANG, exist_ok=True)
rng = np.random.default_rng(11)


def rauschen(n, zellen, seed):
    r = np.random.default_rng(seed).random((zellen, zellen))
    t = np.arange(n) * zellen / n
    i = t.astype(int); f = t - i; f = f * f * (3 - 2 * f)
    j = (i + 1) % zellen
    a = r[i][:, i]; b = r[i][:, j]; c = r[j][:, i]; d = r[j][:, j]
    fx = f[None, :]; fy = f[:, None]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(n, seed, oktaven=5, basis=4):
    v = np.zeros((n, n)); amp = 1; tot = 0
    for o in range(oktaven):
        v += amp * rauschen(n, basis * 2 ** o, seed + o * 7); tot += amp; amp *= 0.5
    return v / tot


def speichern(arr, name):
    Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8)).save(os.path.join(ARENA, name))
    print("Bild", name)


# ---------- Feld: 18 x 18 Arena-Einheiten, Mitte = Arenamitte, Radius Kampffeld 6 ----------
N = 2048
HALB = 9.0
yy, xx = (np.mgrid[0:N, 0:N] + 0.5) / N * 2 * HALB - HALB
zz = -yy  # Bild oben = Arena -z (Gegnerseite)
r = np.sqrt(xx ** 2 + zz ** 2)
g1 = fbm(N, 1, 6, 8); g2 = fbm(N, 2, 3, 64)
# Rasen mit Mähstreifen
streifen = (np.floor((xx + 9) / 1.2) % 2)[..., None]
gras = np.array([0.16, 0.34, 0.10]) * (0.85 + 0.3 * g1[..., None]) * (0.92 + 0.08 * streifen) * (0.9 + 0.2 * g2[..., None])
# Kampffeld aus Lehm
e1 = fbm(N, 3, 6, 6); e2 = fbm(N, 4, 3, 96)
erde = np.array([0.55, 0.42, 0.30]) * (0.85 + 0.3 * e1[..., None]) * (0.9 + 0.2 * e2[..., None])
rand = 6.35 + (fbm(N, 5, 4, 8) - 0.5) * 0.25
maske = np.clip((rand - r) / 0.25, 0, 1)[..., None]
bild = gras * (1 - maske) + erde * maske
# Spielerseiten leicht getönt (vorn Feuer, hinten Wasser)
seite = np.clip(zz / 6, -1, 1)[..., None] * maske * 0.12
bild = bild + seite * np.array([0.9, 0.35, 0.0]) * (seite > 0) - seite * np.array([0.0, 0.35, 0.9]) * (seite < 0)
# Kreidelinien: Außenring, Mittellinie, Mittelkreis, Trainerfelder
kreide = np.zeros((N, N))
kreide = np.maximum(kreide, np.clip(1 - np.abs(r - 6.0) / 0.06, 0, 1))
kreide = np.maximum(kreide, np.clip(1 - np.abs(zz) / 0.05, 0, 1) * (r < 6.0))
kreide = np.maximum(kreide, np.clip(1 - np.abs(r - 1.6) / 0.05, 0, 1))
for zseite in (7.6, -7.6):
    box = (np.abs(xx) < 1.0) & (np.abs(zz - zseite) < 0.7)
    rahmen = box & ~((np.abs(xx) < 0.92) & (np.abs(zz - zseite) < 0.62))
    kreide = np.maximum(kreide, rahmen.astype(float))
kreide *= 0.75 + 0.25 * g2
bild = bild * (1 - kreide[..., None] * 0.85) + np.array([0.93, 0.93, 0.88]) * kreide[..., None] * 0.85
speichern(bild, "Feld.png")

# ---------- Beton der Tribünen, kachelbar ----------
n = 512
b1 = fbm(n, 20, 6, 4); b2 = fbm(n, 21, 3, 64)
beton = np.array([0.55, 0.55, 0.57]) * (0.8 + 0.3 * b1[..., None]) * (0.9 + 0.15 * b2[..., None])
speichern(beton, "Beton.png")

# ---------- Himmel: Abenddämmerung, oben dunkelblau, Horizont orange, ein paar Sterne ----------
w, h = 1024, 256
t = np.linspace(0, 1, h)[:, None]  # 0 Horizont, 1 Zenit
oben = np.array([0.04, 0.06, 0.18]); mitte = np.array([0.25, 0.20, 0.42]); unten = np.array([1.0, 0.55, 0.28])
farbe = np.where(t[..., None] < 0.25, unten + (mitte - unten) * (t[..., None] / 0.25), mitte + (oben - mitte) * ((t[..., None] - 0.25) / 0.75))
farbe = np.repeat(farbe, w, axis=1)
wolken = rauschen(w, 16, 30)[:h] * 0.6 + rauschen(w, 48, 31)[:h] * 0.4
farbe = farbe + (np.clip(wolken - 0.55, 0, 1) * 0.5 * np.clip(1 - t * 2, 0, 1))[..., None] * np.array([1.0, 0.5, 0.4])
sterne = (np.random.default_rng(32).random((h, w)) > 0.9975) * np.clip((t - 0.45) * 2, 0, 1)
farbe = farbe + sterne[..., None] * 0.9
# Die Kugel legt v = 0,5 auf den Horizont: oben der Himmel (Zenit bis Horizont), unten Dunst zum Boden hin
unten_teil = np.repeat(np.linspace(1, 0, h)[:, None, None], w, axis=1) * farbe[0:1] + np.repeat(np.linspace(0, 1, h)[:, None, None], w, axis=1) * np.array([0.12, 0.1, 0.12])
speichern(np.concatenate([farbe[::-1], unten_teil], axis=0), "Himmel.png")

# ---------- Klänge ----------
SR = 44100


def wav(name, x):
    x = x / max(1e-6, np.max(np.abs(x))) * 0.9
    wavfile.write(os.path.join(KLANG, name), SR, (x * 32767).astype(np.int16))
    print("Klang", name, f"{len(x) / SR:.1f} s")


def rausch(sek):
    return rng.normal(0, 1, int(sek * SR))


def band(x, lo, hi):
    return signal.lfilter(*signal.butter(2, [lo / (SR / 2), hi / (SR / 2)], "band"), x)


def tief(x, f):
    return signal.lfilter(*signal.butter(2, f / (SR / 2)), x)


def huelle(n, an, ab):
    e = np.ones(n)
    a = int(an * SR); e[:a] = np.linspace(0, 1, a)
    b = int(ab * SR); e[-b:] = np.linspace(1, 0, b) ** 2
    return e


# Feuer: tiefes Fauchen mit Knistern
x = rausch(1.1)
fauch = tief(x, 900) * huelle(len(x), 0.05, 0.6) * 2
knister = (rng.random(len(x)) > 0.9985) * rng.normal(0, 4, len(x))
knister = band(knister, 1500, 8000) * huelle(len(x), 0.01, 0.4)
wav("Feuer.wav", fauch + knister * 0.6)

# Wasser: rauschender Strahl mit Plätschern
x = rausch(1.0)
strahl = band(x, 600, 5000) * huelle(len(x), 0.04, 0.5)
blub = np.zeros(len(x))
for k in range(12):
    i = rng.integers(0, len(x) - 4000); f = rng.uniform(300, 900); tt = np.arange(3000) / SR
    blub[i:i + 3000] += np.sin(2 * np.pi * f * (1 + 2 * tt) * tt) * np.exp(-tt * 40)
wav("Wasser.wav", strahl + blub * 0.5)

# Treffer: dumpfer Schlag mit Knall
tt = np.arange(int(0.45 * SR)) / SR
schlag = np.sin(2 * np.pi * np.cumsum(55 + 140 * np.exp(-tt * 30)) / SR) * np.exp(-tt * 9)
knall = band(rng.normal(0, 1, len(tt)), 1000, 9000) * np.exp(-tt * 45)
wav("Treffer.wav", np.tanh((schlag + knall * 0.7) * 2.5))

# Kratzer: drei schnelle Zischer
x = np.zeros(int(0.5 * SR))
for k in range(3):
    i = int(k * 0.07 * SR); tt = np.arange(int(0.12 * SR)) / SR
    z = band(rng.normal(0, 1, len(tt)), 2500 + k * 800, 11000) * np.sin(np.pi * tt / tt[-1])
    x[i:i + len(tt)] += z
wav("Kratzer.wav", x)

# Ausweichen: Luftzug
x = band(rausch(0.4), 400, 3000) * np.sin(np.pi * np.linspace(0, 1, int(0.4 * SR))) ** 2
wav("Ausweichen.wav", x)

# Aufladen: steigender Ton mit Schimmer
tt = np.arange(int(0.7 * SR)) / SR
f = 180 + 600 * (tt / tt[-1]) ** 2
auf = np.sin(2 * np.pi * np.cumsum(f) / SR) * 0.6 + np.sin(2 * np.pi * np.cumsum(f * 2.01) / SR) * 0.3
auf *= (tt / tt[-1]) ** 1.5
auf += band(rng.normal(0, 1, len(tt)), 3000, 10000) * (tt / tt[-1]) ** 3 * 0.4
wav("Aufladen.wav", auf)

# Publikum: Gemurmel als Schleife, 12 s
x = rausch(12.0)
murmel = band(x, 250, 2500)
murmel *= 0.75 + 0.25 * np.repeat(rng.random(120), int(12 * SR / 120) + 1)[:len(x)]
murmel = tief(murmel, 2200)
# einzelne Rufe
for k in range(26):
    i = rng.integers(0, len(x) - SR); dauer = rng.uniform(0.2, 0.6); tt = np.arange(int(dauer * SR)) / SR
    f0 = rng.uniform(180, 420)
    ruf = signal.sawtooth(2 * np.pi * f0 * (1 + 0.1 * np.sin(2 * np.pi * 4 * tt)) * tt) * np.sin(np.pi * tt / tt[-1])
    murmel[i:i + len(tt)] += band(ruf, 300, 3000) * 0.08
n = len(murmel); ueber = int(0.5 * SR)
murmel[:ueber] = murmel[:ueber] * np.linspace(0, 1, ueber) + murmel[-ueber:] * np.linspace(1, 0, ueber)
wav("Publikum.wav", murmel[:-ueber])

# Jubel: anschwellendes Johlen, 3 s
x = rausch(3.0)
jubel = band(x, 300, 4000) * np.sin(np.pi * np.linspace(0, 1, len(x))) ** 0.7
for k in range(40):
    tt = np.arange(int(rng.uniform(0.3, 0.8) * SR)) / SR; i = rng.integers(0, len(x) - len(tt))
    f0 = rng.uniform(250, 600)
    ruf = signal.sawtooth(2 * np.pi * f0 * (1 + 0.15 * tt) * tt) * np.sin(np.pi * tt / tt[-1])
    jubel[i:i + len(tt)] += band(ruf, 400, 4000) * 0.15
wav("Jubel.wav", jubel)
