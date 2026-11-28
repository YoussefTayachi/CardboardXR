---
kurz: Feuer-Echse gegen Wasser-Schildkröte auf dem Zimmerboden, erstes Spiel, läuft auf dem iPhone
stand: 2026-11-28
tags: [vrgames/spiel]
---
# Monsterkampf

Demo `Kampf` (Katalog-Id `kampf`, Index 5), Ordner `Assets/_Project/Demos/Kampf/`.

## Spielablauf
1. Auf den Boden etwa 2 m vor sich schauen und pinchen (oder tippen): dort steht die Arena, 2,4 m breit, ein Kreis aus Strichen am Boden.
2. Vorn beim Spieler die **Feuer-Echse** (Spieler), hinten die **Wasser-Schildkröte** (Computer). Je rund 38 cm groß, mit Lebensbalken über dem Kopf.
3. Laufen: auf eine Stelle in der Arena schauen und pinchen.
4. Befehle rufen („Feuer“, „Weg“, „Links“, „Dahin“ ...), Kopf kippen oder nicken, Handgesten, oder das Panel links. Siehe [[Gesten]].
5. Jeder Angriff hat eine Ansage: farbiger Ring und Streifen am Boden, Zeit zum Ausweichen.
6. Musik startet mit der Arena (Intro, dann Schleife). Einstellungspanel öffnen pausiert Kampf und Musik.
7. Knopf **Modus** im Panel: **Stadion** schaltet auf volle VR (Kamerabild aus), Arena im Maßstab 0,55 mit Tribünen, rund 400 jubelnden Zuschauern, Flutlicht und gegnerischem Trainer. **Zimmer** schaltet zurück auf Mixed Reality.

## Regeln (`KampfRegeln.cs`)
| Angriff | Element | Stärke | Reichweite | Ansage | Abklingen |
|---|---|---|---|---|---|
| Flammenwurf | Feuer | 22 | 6,5 | 0,55 s | 2,2 s |
| Kratzer | Normal | 12 | 2,4 | 0,3 s | 0,9 s |
| Wasserstrahl (Gegner) | Wasser | 8 | 7 | 0,9 s | 2,6 s |
| Panzerstoß (Gegner) | Normal | 10 | 2,6 | 0,5 s | 1,4 s |
| Panzerschutz (Gegner) | | 65 % weniger Schaden 2,5 s | | | 7 s |
| Ausweichen | | 0,45 s unverwundbar | | | 1,1 s |

Wasser gegen Feuer doppelt, Feuer gegen Wasser halb, gleiches Element halb. Eigenes Element 25 % mehr, Volltreffer (10 %) 50 % mehr, Streuung 0,9 bis 1,1. Längen in Arena-Einheiten, Arena-Radius 6, Maßstab 0,2.

Gegner-KI: hält mittleren Abstand (5,5 bis 3), weicht seitlich aus, nutzt Panzerstoß aus der Nähe, Wasserstrahl aus der Ferne, Panzerschutz unter 60 Leben.

## Dateien
| Datei | Inhalt |
|---|---|
| `Scripts/KampfDemo.cs` | Rahmen: Arena setzen (Placer), Panel, Gesten, Musik, Pausieren |
| `Scripts/KampfSpiel.cs` | Arena, Figuren bauen, Gegner-KI, Angriffe abrechnen, Lebensbalken, Schadenszahlen |
| `Scripts/Kreatur.cs` | Figur (`Kreatur`), Positions-Folger (`Folgen`), Animationen (`ModellAnim`) |
| `Scripts/KampfFx.cs` | Partikel, Lichthöfe, Aufladen, Einschlag, Krallen, Staub, Klänge (`KampfKlang`) |
| `Scripts/Stadion.cs` | Arena-Modus: Himmel, Rasen, Tribünen, Publikum in einem Netz, Banden, Flutlicht, `ZurKamera` |
| `Scripts/Trainer.cs` | Gegnerischer Trainer (Quaternius CC0), befiehlt, zuckt, jubelt |
| `Shader/` | `Kampf/Toon` (Rand, Umriss, Weißblitz), `Kampf/Publikum` (Wippen und Jubeln im Vertex-Shader) |
| `Resources/KampfRes/` | Laufzeit-Materialien, Arena-Texturen, Klänge, Musik, Trainer.fbx |
| `Scripts/KampfRegeln.cs`, `KampfGesten.cs` | reine Logik |
| `Tests/` | 11 EditMode-Tests |
| `Editor/KampfSetup.cs` | Katalog-Eintrag, Materialien, Szene, Import-Regeln für FBX, Texturen, Musik |
| `Modelle/` | Echse.fbx, Schildkroete.fbx, Texturen 2k |
| `Fx/`, `Musik/` | Flipbooks und Lichtpunkte (Kenney CC0), Quellen der Musik (HydroGene, CC0) |
| `Werkzeuge/arena_assets.py` (Repo-Wurzel) | rechnet Arena-Texturen und Klänge |

## Geschichte
- 27.11. vormittags: Windows-Prototyp (`Desktop/VR_Brille/Monsterkampf`, Built-in) mit Grundformen, dann Bildfiguren, realistische Arena, dann 3D-Echse (Hugging Face) und 3D-Schildkröte (hy3d.tencent.ai).
- 27.11. mittags: als Demo in CardboardXR (Commit af8a9a5), erster iOS-Bau.
- 27.11. nachmittags: auf dem iPhone, nach UnityRuntime-Fix (3ea8730). Youssef: „funktioniert eigentlich ziemlich gut“.
- 27.11. abends: Gesten und Musik (48c24a3), Gesten reagierten schlecht, robuster gemacht (ef35ce9), aufgespielt, Test offen.

- 28.11. mittags: Fassung 5: Sprachbefehle und Kopfgesten statt nur Hand (Messung: Hand nur in der Hälfte der Bilder, 3 Gesten in 9 min), fairerer Gegner, Echse stellt sich selbst, Ausholen, Vorstoß, Sprung beim Ausweichen, weiche Übergänge der Animationen, Stadion größer (Maßstab 0,75, du stehst bei 6,8), Zimmer-Arena 0,24. Siehe [[Gesten]].
- 28.11.: Fassung 4 (c801c06 bis 0f2dc13): flüssigere Bewegung (Beschleunigen, Neigen, Hit-Stop, Weißblitz), leuchtende Kräfte (Aufladen, Kern und Lichthof, Druckwellen, Funken), Anime-Kampfmusik (CC0), Stadion-Modus mit Publikum und Gegner-Trainer. Am PC gerendert und geprüft, auf dem iPhone offen (Bildrate unbekannt).

## Ideen
- Siegesfanfare, Kamera-Wackeln bei Volltreffern.
- Eigener Trainer sichtbar (Hände) im Stadion, Ansager-Stimme.
- Mehr Angriffe pro Figur, Figurenauswahl, weitere Monster (gleicher Weg über hy3d.tencent.ai).
- Zwei Spieler, siehe [[Fahrplan]].
