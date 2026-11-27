# Stellt die Konzeptbilder frei (weißer Hintergrund weg) und schneidet sie zu. Ergebnis: Werkzeuge/Konzepte/frei/*.png
import os, numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage
SRC = os.path.join(os.path.dirname(__file__), "Konzepte")
DST = os.path.join(os.path.dirname(__file__), "Konzepte", "frei")
os.makedirs(DST, exist_ok=True)
for src, name in [("echse_42.png", "Echse"), ("schildkroete_11.png", "Schildkroete")]:
    im = np.asarray(Image.open(os.path.join(SRC, src)).convert("RGB")).astype(np.float32) / 255
    # Hintergrund: hell und kaum gesättigt; nur was mit dem Rand verbunden ist
    light = im.min(-1); sat = im.max(-1) - im.min(-1)
    # auch eingeschlossene Lücken und graue Bodenschatten (größere Flächen ohne Farbe)
    bgish = (light > 0.55) & (sat < 0.07)
    lab, n0 = ndimage.label(bgish)
    sz0 = ndimage.sum(bgish, lab, range(1, n0 + 1))
    bg = np.isin(lab, [i + 1 for i, v in enumerate(sz0) if v > 1500])
    fg = ~bg
    fg = ndimage.binary_opening(fg, iterations=2)
    lab2, n = ndimage.label(fg)
    sizes = ndimage.sum(fg, lab2, range(1, n + 1))
    keep = np.isin(lab2, [i + 1 for i, s in enumerate(sizes) if s > 2000])
    a = Image.fromarray((keep * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
    rgba = Image.fromarray((im * 255).astype(np.uint8)).convert("RGBA"); rgba.putalpha(a)
    bbox = a.point(lambda v: 255 if v > 20 else 0).getbbox()
    rgba = rgba.crop(bbox)
    w, h = rgba.size; s = max(w, h)
    out = Image.new("RGBA", (s, s), (0, 0, 0, 0)); out.paste(rgba, ((s - w) // 2, s - h))  # Füße unten
    out = out.resize((1024, 1024), Image.LANCZOS)
    out.save(os.path.join(DST, name + ".png")); print(name, bbox)
