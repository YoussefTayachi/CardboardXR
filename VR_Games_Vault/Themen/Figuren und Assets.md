---
kurz: Vom Konzeptbild zur animierten, handytauglichen 3D-Figur, kostenlos
stand: 2026-11-27
tags: [vrgames/thema]
---
# Figuren und Assets

Ziel-Look: Qualität wie Pokémon GO (glänzend, sauber, lebendig), aber **eigene Designs**. Keine bekannten Figuren als Vorlage oder Prompt.

## Weg, der funktioniert (kostenlos)
1. **Konzeptbild** mit FLUX.1-schnell auf Hugging Face (`gradio_client`, Space `black-forest-labs/FLUX.1-schnell`, `/infer`). Prompt: „3D game character render, full body, front view, neutral A-pose, plain white background … original design“ plus Beschreibung. Beispiele in `Werkzeuge/Konzepte/`.
2. **3D aus dem Bild**, zwei Wege:
   - **hy3d.tencent.ai** (Tencent HY 3D Global), Konto auf youtaybusiness@gmail.com, **5 Erzeugungen pro Tag gratis**. Image-to-3D, Modellgröße **50k** wählen, Download als GLB (mit 4k-PBR-Texturen, rund 40 MB). Am besten für Qualität. Bedienung per Chrome-Erweiterung, Anmeldung braucht ein Schiebe-Puzzle, das Youssef löst.
   - **Hunyuan3D-2.1 auf Hugging Face** (`Werkzeuge/bild_zu_3d.py`, Token in Umgebungsvariable `HF_TOKEN` des Benutzers). Gratis-Kontingent reicht für **ein Modell pro Tag** (rund 100 s GPU), danach 24 h Sperre. Ohne Token nach 3 Läufen Schluss.
   - Tripo über das Blender-MCP: kein Guthaben mehr.
3. **Blender** (Blender 5.3 mit MCP-Addon, Port 9876):
   - Transformation anwenden, Füße an den Ursprung, auf **1 m Höhe** skalieren, mit Decimate auf **rund 25.000 Dreiecke**, Texturen auf **2048** verkleinern (Farbe, bei Bedarf Normalen; Metall-Rauheit weglassen).
   - Blickrichtung: Figur schaut nach **-Y**. Mit FBX-Export `axis_forward='-Z', axis_up='Y'` schaut sie in Unity nach +Z.
   - **Skelett** von Hand aus Messpunkten setzen (Schnitte durch das Netz: Füße, Knie, Becken, Hände, Kopf, Schwanz). Knochen-Namen deutsch: Becken, Ruecken, Hals, Kopf, Schwanz1…n, Oberschenkel/Schienbein/Fuss/Oberarm/Unterarm/Hand mit `.L`/`.R`.
   - **Gewichte:** Automatische Gewichte scheitern am generierten Netz (nicht geschlossen). Lösung: Kopie mit Voxel-Remesh (0,012) und Decimate 0,3 als Hilfsform, dort automatisch gewichten, per Data-Transfer-Modifier (`POLYINTERP_NEAREST`) aufs Original, normalisieren, auf 4 Einflüsse begrenzen. Übrig gebliebene Punkte ohne Gewicht vom nächsten Nachbarn übernehmen (KD-Baum).
   - **Animationen** als Aktionen mit Keyframes auf `rotation_euler`: `Idle` (60 Bilder, Schleife), `Laufen` (24 bis 28), `Angriff` (32: ausholen bis Bild 12, zustoßen), `Treffer` (18), `Ausweichen` (18). Vorsicht bei Ausschlägen: der erste Angriff war zu heftig, Kopf tauchte ab.
   - Export FBX: `bake_anim_use_all_actions=True`, `add_leaf_bones=False`, `armature_nodetype='NULL'`, `apply_scale_options='FBX_SCALE_ALL'`.
   - Blender-Dateien: `Werkzeuge/Blender/echse_3d.blend`, `schildkroete_3d.blend`.
4. **Unity:** FBX und Texturen in `Demos/<Name>/Modelle/`. Ein `AssetPostprocessor` (in `KampfSetup.cs`) stellt `animationType = Legacy` und keine Materialien aus der Datei ein. Clips heißen `Rig|Idle` usw., `ModellAnim` sucht sie über den Teil nach `|`. Material URP Lit mit `_BaseMap` (und `_BumpMap` plus `_NORMALMAP`).

## Weg für Menschen (Elementduell)
Fertige Figur statt Generieren: Quaternius „Universal Base Characters“ plus „Universal Animation Library“ (CC0, Gratis-Fassungen von itch.io, liegen entpackt in `C:/q`). Skript `C:/q/skripte/bauen.py` setzt Körper, Haare und einen aus dem Körpernetz geschnittenen Anzug zusammen, hängt die gewünschten Clips als NLA-Spuren an und exportiert eine FBX mit Legacy-Clips. Anime-Look über `Demos/Duell/Shader/DuellToon.shader`.

## Kleine Werkzeuge
- `Werkzeuge/freistellen.py`: Konzeptbild freistellen (weißer Hintergrund weg), für Bildfiguren als schnellen Prototyp.
- Schnelle Bildfigur als Platzhalter: freigestelltes Bild auf einem Quad, immer zur Kamera gedreht, mit Stauchen und Strecken animiert (Windows-Prototyp `VR_Brille/Monsterkampf/Assets/Scripts/FigurAnim.cs`). Reicht zum Ausprobieren, in Mixed Reality aber flach.

## Maßstab
Figuren kommen als 1 m in Unity. Im Monsterkampf skaliert `KampfSpiel` sie auf 1,8 bis 1,9 Arena-Einheiten, mal 0,2 ergibt rund 38 cm auf dem Boden.
