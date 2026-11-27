---
kurz: Feuer-Echse gegen Wasser-Schildkröte auf dem Zimmerboden, erstes Spiel, läuft auf dem iPhone
stand: 2026-11-27
tags: [vrgames/spiel]
---
# Monsterkampf

Demo `Kampf` (Katalog-Id `kampf`, Index 5), Ordner `Assets/_Project/Demos/Kampf/`.

## Spielablauf
1. Auf den Boden etwa 2 m vor sich schauen und pinchen (oder tippen): dort steht die Arena, 2,4 m breit, ein Kreis aus Strichen am Boden.
2. Vorn beim Spieler die **Feuer-Echse** (Spieler), hinten die **Wasser-Schildkröte** (Computer). Je rund 38 cm groß, mit Lebensbalken über dem Kopf.
3. Laufen: auf eine Stelle in der Arena schauen und pinchen.
4. Angreifen mit Gesten (siehe [[Gesten]]) oder über das Panel links: Flammenwurf, Kratzer, Ausweichen, Neue Runde, Arena versetzen.
5. Jeder Angriff hat eine Ansage: farbiger Ring und Streifen am Boden, Zeit zum Ausweichen.
6. Musik startet mit der Arena. Einstellungspanel öffnen pausiert Kampf und Musik.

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
| `Scripts/KampfFx.cs` | Partikel, Ansage-Ring |
| `Scripts/KampfRegeln.cs`, `KampfGesten.cs` | reine Logik |
| `Tests/` | 11 EditMode-Tests |
| `Editor/KampfSetup.cs` | Katalog-Eintrag, Materialien, Szene, Import-Regeln für FBX, Texturen, Musik |
| `Modelle/` | Echse.fbx, Schildkroete.fbx, Texturen 2k |
| `Fx/`, `Musik/` | Flipbooks, Kampfmusik |

## Geschichte
- 27.11. vormittags: Windows-Prototyp (`Desktop/VR_Brille/Monsterkampf`, Built-in) mit Grundformen, dann Bildfiguren, realistische Arena, dann 3D-Echse (Hugging Face) und 3D-Schildkröte (hy3d.tencent.ai).
- 27.11. mittags: als Demo in CardboardXR (Commit af8a9a5), erster iOS-Bau.
- 27.11. nachmittags: auf dem iPhone, nach UnityRuntime-Fix (3ea8730). Youssef: „funktioniert eigentlich ziemlich gut“.
- 27.11. abends: Gesten und Musik (48c24a3), Gesten reagierten schlecht, robuster gemacht (ef35ce9), aufgespielt, Test offen.

## Ideen
- Soundeffekte, Siegesfanfare, Kamera-Wackeln bei Volltreffern.
- Mehr Angriffe pro Figur, Figurenauswahl, weitere Monster (gleicher Weg über hy3d.tencent.ai).
- Zwei Spieler, siehe [[Fahrplan]].
