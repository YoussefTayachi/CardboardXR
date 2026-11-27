---
kurz: Partikel mit Flipbooks, Feuer und Wasser, Kampfmusik aus dem Code
stand: 2026-11-27
tags: [vrgames/thema]
---
# Effekte und Musik

## Flipbooks
`Werkzeuge/flipbooks.py` erzeugt vier Blätter mit 4×4 Bildern (je 128 px): **Flamme, Rauch, Glut, Gischt**, nach `Demos/Kampf/Fx/`. Alles aus Rauschen gerechnet, keine fremden Texturen. Der Importer stellt sie auf Clamp und Alpha-Transparenz.

## Partikel (`KampfFx.cs`)
- Materialien: URP `Particles/Unlit`, je Textur eine Variante. **Additiv** für Leuchtendes (heller Flammenkern, Glut), **Alpha** für Flamme, Rauch, Gischt. Auf hellem Boden wirkt rein additives Feuer blass, darum ist die Hauptflamme Alpha und nur der Kern additiv.
- Flammenwurf: Flamme (rotierend, wachsend) plus heller Kern plus Rauchfahne plus gestreckte Glutfunken, dazu ein kurzes Licht.
- Wasserstrahl: gestreckte Tropfen aus dem Gischt-Blatt, am Ende eine aufspritzende Gischt.
- Schwanzflamme: kleine Flamme plus aufsteigende Funken plus flackerndes Licht.
- **Maßstab:** Die Arena ist auf 0,2 verkleinert, Partikel fliegen aber in der Welt. Alle Größen, Tempi, Schwerkraft und Formradien werden mit `S = KampfRegeln.k_Massstab` multipliziert, `scalingMode = Local`.
- **Richtung:** Maul und Schwanzspitze hängen nicht direkt am Knochen (dessen Achsen zeigen irgendwohin, der Flammenwurf ging sonst nach oben), sondern folgen ihm nur mit der Position (`Folgen`), die Drehung kommt von der Figur.

## Kampfmusik
`Werkzeuge/kampfmusik.py`: eigene Komposition, komplett synthetisch (numpy, scipy). 150 BPM, d-Moll, 32 Takte = 51,2 s, nahtlose Schleife, 32 kHz Stereo.
- Form: A Intro (Taiko, Streicher, Arpeggio, Snare-Wirbel), B voll (Schlagzeug, treibender Bass, verzerrte Power-Chords, Leadmelodie), C Brücke (halbes Tempo, Taiko, lange Akkorde, hohe Melodie), D wie B eine Oktave höher.
- Akkorde: d, B, C, A (A und B), in C g, d, B, A, g, d, Es, A.
- Instrumente als Funktionen (`taiko`, `kick`, `snare`, `hihat`, `bass_ton`, `gitarre`, `flaeche`, `arp_ton`, `lead_ton`), Hall aus Kammfiltern. Rechnet rund 1,5 Minuten.
- Unity: `Demos/Kampf/Musik/Kampfmusik.wav`, importiert als Vorbis, gestreamt. Startet, sobald die Arena steht, pausiert mit dem Einstellungspanel.
- Gehört hat Claude sie nie, nur Pegel (Spitze 0,89, kein Clipping) und Spektrogramm geprüft. Youssefs Urteil steht aus.

Für ein neues Spiel: Skript kopieren, Tonart, Tempo, Akkorde, Melodie und Instrumentierung ändern.
