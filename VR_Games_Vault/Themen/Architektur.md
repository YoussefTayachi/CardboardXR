---
kurz: Wie CardboardXR und eine Spiel-Demo aufgebaut sind
stand: 2026-11-27
tags: [vrgames/thema]
---
# Architektur

## CardboardXR (die App)
Unity-App für Cardboard-Brillen (Original von brenpoly, Apache 2.0, Fork `YoussefTayachi/CardboardXR`). Kann:
- **Stereo**: geteiltes Bild mit Linsenkorrektur für die Brille. Ohne Brille kann man aufs geteilte Bild schauen, ein Tippen auf den Bildschirm zählt wie ein Pinch.
- **6DoF-Kopftracking** über ARKit, **Kamerabild** des Zimmers (Passthrough), **Boden und Flächen** erkennen, Objekte am Boden **verankern**.
- **Handtracking** über die Rückkamera (MediaPipe-Modelle auf dem Handy): 21 Gelenkpunkte in Weltkoordinaten, Pinch, Greifen.
- **Blick und Pinch** als Eingabe: auf etwas schauen und Daumen und Zeigefinger zusammenführen (oder Bildschirm tippen).

Kern ist die Szene `Assets/_Project/Scenes/Core.unity`. Spiele laden als **Demo** obendrauf.

## Eine Demo
Ein Ordner `Assets/_Project/Demos/<Name>/`:
- `Scripts/` mit Assembly `CardboardXR.Demos.<Name>` und `<Name>Demo.cs` (erbt von `Demo`)
- `Editor/<Name>Setup.cs` (erbt von `DemoSetup`): Eintrag in der App-Bibliothek und `BuildScene`, das die Startszene baut
- `Tests/` mit EditMode-Tests für reine Logik
- `<Name>.unity`: die Szene, wird **einmal** von `BuildScene` erzeugt und nie überschrieben

Die Demo bekommt in `OnDemoEnter(CoreServices core)` alles von Core:
| `core.` | Wofür |
|---|---|
| `Head` | Kopf/Kamera: Position, Blickrichtung |
| `Placer` | stellt `ObjectPrefab` dort auf den Boden, wo Blick und Pinch hinzeigen; Event `Placed` |
| `HandTracker` | `IsTracking`, `Joints[21]` (Weltkoordinaten), `IsPaused` während des Raumscans |
| `Boundary` | der Raum, Boden, Flächen |
| `Settings` | Einstellungspanel, Event `OpenChanged` (Spiel pausieren) |

Was die Demo braucht (6DoF, Kamerabild, Hände), steht im Katalog-Eintrag `Requirements`. **Achtung:** der Eintrag in `Assets/_Project/Demos/DemoCatalog.asset` wird beim Bau nur angelegt, nie überschrieben. Ändert man später `Requirements` im Setup, muss man den Eintrag im Katalog von Hand nachziehen (`Need`: 0 Any, 1 Off, 2 On).

Eingabe-Reihenfolge bei einem Pinch (`PinchRouter`): Einstellungen, Knopf unter dem Blick, dann die Demo (`IPinchHandler.TryBeginPinch`), dann Greifen, dann Klick auf das Angeschaute (darüber setzt der Placer Objekte).

UI: Panels zur Laufzeit mit `WorldUi.Panel`, `M3.Text`, `M3.Button`; Größen in dp. Icons nur aus `Scripts/UI/M3Icons.cs`.

Rendern: **URP**. Materialien als Assets im Demo-Ordner anlegen (in `BuildScene`), sonst fehlen Shader-Varianten im Bau. Figuren `Universal Render Pipeline/Lit`, Partikel `Universal Render Pipeline/Particles/Unlit` (durchsichtig oder additiv wie in `KampfSetup.Durchsichtig`). Erkannte Böden haben einen Schattenfänger, Figuren werfen echte Schatten aufs Zimmer.

Log: Zeilen mit `[<Name>]` landen im Sitzungsprotokoll auf dem Handy (`session.log`, siehe [[Bauen und Aufspielen]]).

## Monsterkampf als Beispiel
`Demos/Kampf/`: `KampfDemo` (Rahmen, Panel, Gesten, Musik), `KampfSpiel` (Arena, Figuren, Gegner-KI, Angriffe), `Kreatur` (Figur, Leben, Ausweichen, Treffer), `KampfFx` (Partikel), `KampfRegeln` und `KampfGesten` (reine Logik mit Tests). Die Arena hängt am verankerten Punkt und ist um `KampfRegeln.k_Massstab = 0.2` verkleinert: alles rechnet in Arena-Einheiten. Details: [[Monsterkampf]].
