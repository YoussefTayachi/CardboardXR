---
kurz: Was andere AR/VR-Monster- und Gestenspiele gut machen, Lehren für Gesten, Spielideen (Recherche 27.11.)
stand: 2026-11-27
tags: [vrgames/thema]
---
# Recherche Spiele

[B] belegt in den Quellen, [E] Einschätzung.

## Monster und Kreaturen in AR/MR
- **Pokémon GO** [B]: einfaches AR-Overlay galt als banal. Spannender erst mit AR+, wo die Kreatur auf Nähe und Bewegung des Spielers reagiert. PvP bewusst kurz. ([gamedeveloper](https://www.gamedeveloper.com/design/pokemon-go-ingenious-idea-disappointing-execution), [techcrunch](https://techcrunch.com/2018/12/04/pokemon-go-is-finally-getting-player-versus-player-battles-heres-how-theyll-work))
- **Hello, Dot** (Niantic, Quest 3) [B]: Kreatur im echten Zimmer, Zeigen lenkt sie, Füttern per Geste, Verdeckung durch Möbel. ([roadtovr](https://roadtovr.com/niantic-spatial-hello-dot-peridot-quest-3-release/))
- **Eggy** [B]: Drachen großziehen, nur mit Händen. **Little Critters** [B]: kleine Monster in der Wohnung abwehren (klatschen, werfen). **Toy Monsters** [B]: lockeres Hand-Tracking-Spiel.
- [E] Was in AR trägt: Kreaturen reagieren auf Körper und Nähe, echte Möbel verdecken, einfache Gesten, kurze Kämpfe.

## Beliebte Hand- und MR-Spiele
- **Laser Dance** [B]: Laserparcours zwischen zwei Wandpunkten, körperlich ausweichen. **Maestro** [B]: dirigieren mit Gesten. **Cubism** [B]: Hand-Tracking und MR passen perfekt. ([uploadvr 2025](https://uploadvr.com/best-2025-hand-tracking-mixed-reality-early-access-games), [uploadvr 2024](https://uploadvr.com/best-2024-hand-tracking-and-mixed-reality))
- **Spatial Ops** [B]: MR-Laser-Tag bis 8 Spieler im selben Raum, Möbel als Deckung. ([uploadvr](https://uploadvr.com/spatial-ops-full-release-impressions))
- **Super Fruit Ninja, What The Golf?, Synth Riders** auf Vision Pro [B]: verzeihen ungenaue Gesten. Präzise schnelle Spiele fühlen sich mit Hand-Tracking träge an.
- **Wizard's Duel AR** [B]: Handy-Zauberduell mehrerer Spieler über gemeinsamen Anker. ([medium](https://medium.com/kennethlng/a-wizards-duel-in-augmented-reality-18dbf0cdba7b))
- Mehrspieler auf dem iPhone [B]: ARKit Collaborative Session oder gemeinsamer Anker, beide schauen kurz auf dieselbe Fläche. ([Apple](https://developer.apple.com/documentation/arkit/creating-a-multiuser-ar-experience))

## Lehren für Gesten
- [B] Ein **kleiner, zuverlässiger Gestensatz** ist der wichtigste Faktor. ([Meta](https://developers.meta.com/vr/design/hands-gesture-design/))
- [B] Tiny Castles: statische Faust löst ständig aus, **Pose plus Bewegung** nicht. Posen über ein kurzes Zeitfenster prüfen. Eine Elementkraft pro Szene statt Auswahl. ([Meta-Blog](https://developers.meta.com/horizon/blog/hand-tracking-in-tiny-castles/))
- [B] Eigene Gesten, die Pinch oder Greifen ähneln, lösen falsch aus. Gesten mit animierter 3D-Hand erklären. ([Unity XR Hands](https://docs.unity3d.com/Packages/com.unity.xr.hands@1.5/manual/gestures/gesture-design.html))
- [B] Waltz of the Wizard: ohne Haptik braucht **jede erkannte Geste sofort Ton und Licht**. Tracking hängt stark vom Licht ab.
- [B] The Unspoken: nur drei Grundgesten (Angriff, Salve, Schild) plus Ressource.
- [E] Für die Rückkamera: Gesten vor dem Körper im Kamerabild, Wischen über Tempo statt Handform, sofortige Rückmeldung.

## Spielideen für unsere Technik [E]
1. **Elementduell mit Ausdauer:** zeigen ist Angriff, flache Hand ist Schild, wischen ist ausweichen, Energiebalken gegen Spammen.
2. **Monster füttern und trainieren:** Futter per Pinch auf den Boden, Bindung schaltet Angriffe frei.
3. **Turmverteidigung am Boden:** Wellen kleiner Wesen, man klatscht oder zielt sie weg, ungenaue Gesten reichen.
4. **Koop-Boss:** zwei iPhones, gemeinsamer Anker, großes Monster in der Raummitte, einer schützt, einer greift an.
5. **Elementkombos:** Feuer plus Wasser gibt Dampf, zwei Spieler stimmen sich ab.
6. **Ausweich-Parcours:** Monster schießt Linien über den Boden, man weicht körperlich aus, nur Kopf-Tracking.
7. **Beschwörungsritual:** langsame Gestenfolge (Pinch, dann nach oben ziehen) ruft das Monster, sicher erkennbar.

## Folgen für den Monsterkampf
- Gesten auf drei robuste reduzieren, jede mit Ton und Lichtblitz bestätigen.
- Erkennung über Pose plus kurze Bewegung, nicht über Pose allein.
- Figur reagiert auf die Nähe des Spielers (wie AR+).
