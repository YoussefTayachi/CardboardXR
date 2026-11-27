# Erzeugt die Kampfmusik für den Monsterkampf: eigene Komposition im Stil dramatischer Anime-Kampfmusik.
# 150 BPM, d-Moll, 32 Takte (51,2 s), nahtlose Schleife. Alles synthetisch: Taiko, Schlagzeug, Bass,
# verzerrte Power-Chords, Streicherfläche, 16tel-Arpeggio und Leadmelodie, mit Hall.
# Aufruf: python Werkzeuge/kampfmusik.py Assets/_Project/Demos/Kampf/Musik/Kampfmusik.wav
import sys
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 32000
BPM = 150
BEAT = 60 / BPM
BAR = 4 * BEAT
TAKTE = 32
LAENGE = int(TAKTE * BAR * SR)
rng = np.random.default_rng(3)

# Spuren: (links, rechts) getrennt, damit Panorama und Hall pro Instrument gehen
spuren = {k: np.zeros((2, LAENGE + SR * 4)) for k in ["drums", "bass", "gitarre", "flaeche", "arp", "lead"]}


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def saege(f, t, obergrenze=9000, verstimmt=0.0):
    n = max(1, min(60, int(obergrenze / f)))
    y = np.zeros_like(t)
    for k in range(1, n + 1):
        y += np.sin(2 * np.pi * k * f * (1 + verstimmt) * t) / k
    return y * 0.6


def rechteck(f, t, obergrenze=7000):
    n = max(1, min(40, int(obergrenze / f)))
    y = np.zeros_like(t)
    for k in range(1, n + 1, 2):
        y += np.sin(2 * np.pi * k * f * t) / k
    return y * 0.8


def huelle(n, a, d, s, r, sustain_n):
    a_n, d_n, r_n = int(a * SR), int(d * SR), int(r * SR)
    e = np.zeros(n)
    i = 0
    seg = min(a_n, n); e[:seg] = np.linspace(0, 1, seg, endpoint=False); i = seg
    seg = min(d_n, n - i); e[i:i + seg] = np.linspace(1, s, seg, endpoint=False); i += seg
    halt = max(0, min(sustain_n, n) - i); e[i:i + halt] = s; i += halt
    seg = min(r_n, n - i)
    if seg > 0: e[i:i + seg] = np.linspace(s, 0, seg)
    return e


def setzen(spur, start_s, ton, pan=0.0, gain=1.0):
    i = int(start_s * SR)
    n = len(ton)
    links = np.cos((pan + 1) * np.pi / 4) * gain
    rechts = np.sin((pan + 1) * np.pi / 4) * gain
    spuren[spur][0, i:i + n] += ton * links
    spuren[spur][1, i:i + n] += ton * rechts


# ---------- Instrumente ----------

def taiko(laut=1.0):
    n = int(0.9 * SR); t = np.arange(n) / SR
    f = 48 + 70 * np.exp(-t * 18)
    ton = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 5)
    schlag = rng.normal(0, 1, n) * np.exp(-t * 40) * 0.5
    schlag = signal.lfilter(*signal.butter(2, 900 / (SR / 2)), schlag)
    return np.tanh((ton + schlag) * 1.6) * laut


def kick():
    n = int(0.35 * SR); t = np.arange(n) / SR
    f = 45 + 120 * np.exp(-t * 35)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 9) * 1.1


def snare():
    n = int(0.3 * SR); t = np.arange(n) / SR
    rauschen = signal.lfilter(*signal.butter(2, [1200 / (SR / 2), 7000 / (SR / 2)], "band"), rng.normal(0, 1, n))
    return (rauschen * np.exp(-t * 16) * 1.2 + np.sin(2 * np.pi * 190 * t) * np.exp(-t * 25) * 0.6)


def hihat(offen=False):
    n = int((0.25 if offen else 0.06) * SR); t = np.arange(n) / SR
    r = signal.lfilter(*signal.butter(2, 7000 / (SR / 2), "high"), rng.normal(0, 1, n))
    return r * np.exp(-t * (12 if offen else 60)) * 0.35


def becken():
    n = int(2.5 * SR); t = np.arange(n) / SR
    r = signal.lfilter(*signal.butter(2, 4500 / (SR / 2), "high"), rng.normal(0, 1, n))
    return r * np.exp(-t * 1.8) * 0.45


def bass_ton(midi, dauer):
    n = int((dauer + 0.05) * SR); t = np.arange(n) / SR
    y = saege(hz(midi), t, 1600) + 0.5 * np.sin(2 * np.pi * hz(midi) * t)
    return np.tanh(y * 1.5) * huelle(n, 0.005, 0.08, 0.7, 0.04, int(dauer * SR)) * 0.55


def gitarre(grundton, dauer, gedaempft):
    n = int((dauer + 0.08) * SR); t = np.arange(n) / SR
    y = np.zeros(n)
    for iv, v in ((0, 0.0), (7, 0.003), (12, -0.002), (0, 0.006)):
        y += saege(hz(grundton + iv), t, 5000, v)
    y = np.tanh(y * 3.5)
    y = signal.lfilter(*signal.butter(2, (1800 if gedaempft else 3800) / (SR / 2)), y)
    h = huelle(n, 0.003, 0.12 if gedaempft else 0.4, 0.15 if gedaempft else 0.6, 0.05, int(dauer * SR))
    return y * h * 0.32


def flaeche(akkord, dauer):
    n = int((dauer + 0.6) * SR); t = np.arange(n) / SR
    y = np.zeros(n)
    for m in akkord:
        for v in (-0.004, 0.0, 0.005):
            y += saege(hz(m), t, 3000, v)
    y = signal.lfilter(*signal.butter(2, 2500 / (SR / 2)), y)
    return y * huelle(n, 0.35, 0.3, 0.8, 0.6, int(dauer * SR)) * 0.07


def arp_ton(midi):
    n = int(0.16 * SR); t = np.arange(n) / SR
    return rechteck(hz(midi), t, 5000) * np.exp(-t * 22) * 0.16


def lead_ton(midi, dauer):
    n = int((dauer + 0.15) * SR); t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * 5.5 * t) * np.clip((t - 0.15) * 4, 0, 1)
    phase = np.cumsum(hz(midi) * vib) / SR
    y = np.zeros(n)
    for k in range(1, 18):
        y += np.sin(2 * np.pi * k * phase) / k
    y += 0.5 * np.sign(np.sin(2 * np.pi * phase * 1.003)) * 0.3
    y = np.tanh(y * 1.4)
    y = signal.lfilter(*signal.butter(2, 4200 / (SR / 2)), y)
    return y * huelle(n, 0.01, 0.15, 0.75, 0.12, int(dauer * SR)) * 0.22


# ---------- Harmonie und Melodie ----------
D, Bb, C, A, G, F, Eb = 50, 46, 48, 45, 43, 41, 51   # Grundtöne in der Basslage
AKKORDE = {
    "Dm": (D, [62, 65, 69]), "Bb": (Bb, [58, 62, 65]), "C": (C, [60, 64, 67]), "A": (A, [61, 64, 69]),
    "Gm": (G, [55, 62, 67]), "F": (F, [57, 60, 65]), "Eb": (Eb - 12, [58, 63, 67]),
}
FOLGE_A = ["Dm", "Bb", "C", "A"] * 2
FOLGE_C = ["Gm", "Dm", "Bb", "A", "Gm", "Dm", "Eb", "A"]
FORM = [("A", FOLGE_A), ("B", FOLGE_A), ("C", FOLGE_C), ("D", FOLGE_A)]

# Leadmelodie für 8 Takte: (Schlag im Takt, Dauer in Schlägen, MIDI)
MELODIE = [
    [(0, 1.5, 74), (1.5, 0.5, 77), (2, 1, 81), (3, 0.5, 79), (3.5, 0.5, 77)],
    [(0, 1, 77), (1, 1, 74), (2, 1.5, 77), (3.5, 0.5, 79)],
    [(0, 1.5, 76), (1.5, 0.5, 72), (2, 1, 79), (3, 1, 76)],
    [(0, 1.5, 73), (1.5, 0.5, 76), (2, 2, 81)],
    [(0, 1, 81), (1, 1.5, 86), (2.5, 0.5, 84), (3, 1, 81)],
    [(0, 1.5, 82), (1.5, 0.5, 81), (2, 1, 79), (3, 1, 77)],
    [(0, 1, 79), (1, 1, 76), (2, 1, 84), (3, 1, 79)],
    [(0, 3, 81), (3, 0.5, 85), (3.5, 0.5, 88)],
]
MELODIE_C = [
    [(0, 2, 86), (2, 1, 84), (3, 1, 82)],
    [(0, 3, 81), (3, 1, 77)],
    [(0, 1.5, 82), (1.5, 0.5, 84), (2, 2, 86)],
    [(0, 2, 85), (2, 2, 88)],
    [(0, 1, 86), (1, 1, 84), (2, 1, 82), (3, 1, 79)],
    [(0, 2, 81), (2, 2, 77)],
    [(0, 1.5, 79), (1.5, 0.5, 82), (2, 2, 87)],
    [(0, 2, 85), (2, 1, 88), (3, 1, 89)],
]

# ---------- Arrangement ----------
for teil, (name, folge) in enumerate(FORM):
    for takt, akk in enumerate(folge):
        nr = teil * 8 + takt
        t0 = nr * BAR
        grund, stimmen = AKKORDE[akk]
        voll = name in ("B", "D")

        # Becken zu Beginn jedes Teils
        if takt == 0: setzen("drums", t0, becken(), 0.3, 0.9 if name != "A" else 0.6)

        # Trommeln
        if name == "A":
            for s in (0, 1.5, 2, 3) if takt % 2 else (0, 2):
                setzen("drums", t0 + s * BEAT, taiko(0.9), -0.2)
            if takt >= 6:
                for s in range(8): setzen("drums", t0 + s * 0.5 * BEAT, snare() * (0.3 + 0.08 * s), 0.1)
        elif name == "C":
            setzen("drums", t0, taiko(1.0), -0.2)
            setzen("drums", t0 + 2.5 * BEAT, taiko(0.8), 0.2)
            setzen("drums", t0 + 2 * BEAT, snare() * 0.9, 0.05)
            for s in range(4): setzen("drums", t0 + s * BEAT, hihat(True), 0.4)
        else:
            for s in (0, 1.5, 2.5):
                setzen("drums", t0 + s * BEAT, kick(), 0)
            for s in (1, 3): setzen("drums", t0 + s * BEAT, snare(), 0.05)
            for s in range(8): setzen("drums", t0 + s * 0.5 * BEAT, hihat(s % 2 == 1), 0.35)
            if takt == 7:
                for s in range(8): setzen("drums", t0 + (2 + s * 0.25) * BEAT, taiko(0.5 + 0.06 * s), -0.3 + 0.08 * s)

        # Bass: treibende Achtel (in C halbe Noten)
        if name == "C":
            setzen("bass", t0, bass_ton(grund - 12, 2 * BEAT))
            setzen("bass", t0 + 2 * BEAT, bass_ton(grund - 12, 2 * BEAT))
        elif name == "A" and takt < 4:
            setzen("bass", t0, bass_ton(grund - 12, 4 * BEAT))
        else:
            for s in range(8):
                oktave = 12 if s in (3, 7) else 0
                setzen("bass", t0 + s * 0.5 * BEAT, bass_ton(grund - 12 + oktave, 0.45 * BEAT))

        # Power-Chords
        if voll:
            for s in range(8):
                gross = s in (0, 3, 6)
                setzen("gitarre", t0 + s * 0.5 * BEAT, gitarre(grund, 0.45 * BEAT if not gross else 0.5 * BEAT, not gross), -0.45, 1.0)
                setzen("gitarre", t0 + s * 0.5 * BEAT + 0.012, gitarre(grund, 0.45 * BEAT, not gross), 0.45, 0.9)
        elif name == "C":
            setzen("gitarre", t0, gitarre(grund, 4 * BEAT, False), -0.4)
            setzen("gitarre", t0 + 0.015, gitarre(grund, 4 * BEAT, False), 0.4)

        # Streicherfläche
        setzen("flaeche", t0, flaeche(stimmen, BAR), 0.0, 1.2 if name == "C" else 1.0)

        # 16tel-Arpeggio (nicht in C)
        if name != "C" and not (name == "A" and takt < 2):
            muster = [stimmen[0], stimmen[1], stimmen[2], stimmen[1] + 12 if False else stimmen[0] + 12]
            for s in range(16):
                ton = muster[s % 4] + (12 if name == "D" and s >= 8 else 0)
                setzen("arp", t0 + s * 0.25 * BEAT, arp_ton(ton), 0.5 if s % 2 else -0.5)

        # Lead
        if name in ("B", "D", "C"):
            phrase = MELODIE_C[takt] if name == "C" else MELODIE[takt]
            hoch = 12 if name == "D" and takt >= 4 else 0
            for (schlag, dauer, midi) in phrase:
                setzen("lead", t0 + schlag * BEAT, lead_ton(midi - 12 + hoch, dauer * BEAT * 0.95), 0.1)

# ---------- Mischen ----------

def hall(x, menge):
    y = np.zeros_like(x)
    for kanal in range(2):
        z = np.zeros(x.shape[1])
        for d, g in ((1557, 0.82), (1617, 0.81), (1491, 0.83), (1422, 0.82)):
            d = int(d * SR / 44100) + kanal * 23
            a = np.zeros(d + 1); a[0] = 1; a[-1] = -g
            z += signal.lfilter([1], a, x[kanal])
        for d, g in ((225, 0.5), (556, 0.5)):
            d = int(d * SR / 44100)
            b = np.zeros(d + 1); b[0] = -g; b[-1] = 1
            a = np.zeros(d + 1); a[0] = 1; a[-1] = -g
            z = signal.lfilter(b, a, z)
        y[kanal] = z * 0.25 * menge
    return x + y


pegel = {"drums": 1.0, "bass": 0.9, "gitarre": 0.8, "flaeche": 1.0, "arp": 0.7, "lead": 1.0}
raum = {"drums": 0.25, "bass": 0.0, "gitarre": 0.15, "flaeche": 0.6, "arp": 0.35, "lead": 0.45}
mix = np.zeros((2, LAENGE + SR * 4))
for k, x in spuren.items():
    mix += hall(x, raum[k]) * pegel[k]

# Nahtlose Schleife: was über das Ende hinaus klingt, kommt an den Anfang
ende = mix[:, LAENGE:]
mix = mix[:, :LAENGE].copy()
mix[:, :ende.shape[1]] += ende[:, :min(ende.shape[1], LAENGE)]

# sanfter Kompressor und Normalisieren
mix = np.tanh(mix / np.max(np.abs(mix)) * 1.6) / np.tanh(1.6)
mix *= 0.89
ziel = sys.argv[1] if len(sys.argv) > 1 else "Kampfmusik.wav"
wavfile.write(ziel, SR, (mix.T * 32767).astype(np.int16))
print("geschrieben", ziel, f"{LAENGE / SR:.1f} s")
