# Macht aus einem Konzeptbild ein texturiertes 3D-Modell über den kostenlosen Hunyuan3D-2.1-Space.
# Aufruf: python Werkzeuge/bild_zu_3d.py <bild.png> <name>   -> Werkzeuge/Modelle/<name>.glb
# Der Hugging-Face-Token kommt aus der Umgebungsvariable HF_TOKEN (wird nie ausgegeben).
import os, sys, shutil, winreg
from gradio_client import Client, handle_file

def token():
    t = os.environ.get("HF_TOKEN")
    if t: return t
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment") as k:
        return winreg.QueryValueEx(k, "HF_TOKEN")[0]

bild, name = sys.argv[1], sys.argv[2]
out = os.path.join(os.path.dirname(__file__), "Modelle")
os.makedirs(out, exist_ok=True)
c = Client("tencent/Hunyuan3D-2.1", token=token(), verbose=False)
r = c.predict(image=handle_file(bild), steps=30, guidance_scale=5.0, seed=1234, octree_resolution=256,
              check_box_rembg=True, num_chunks=8000, randomize_seed=False, api_name="/generation_all")
print("Antwort:", [type(x).__name__ for x in r])
for i, f in enumerate(r[:2]):
    p = f if isinstance(f, str) else (f.get("value") or f.get("path")) if isinstance(f, dict) else None
    if p and os.path.exists(p):
        ext = os.path.splitext(p)[1]
        ziel = os.path.join(out, f"{name}_{i}{ext}")
        shutil.copy(p, ziel); print("gespeichert", ziel, os.path.getsize(ziel))
print("Statistik:", r[3] if len(r) > 3 else None)
