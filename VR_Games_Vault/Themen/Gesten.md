---
kurz: Steuerung mit Handgesten über das Handtracking, Stand und offene Abstimmung
stand: 2026-11-27
tags: [vrgames/thema]
---
# Gesten

Youssefs Wunsch (27.11.): keine Knöpfe, sondern Bewegungen. Auf den Gegner zeigen ist Flammenwurf, Kratzbewegung ist Kratzer, Hand nach rechts oder links schwingen ist Ausweichen in diese Richtung.

## Umsetzung (`KampfGesten.cs`, reine Funktionen mit Tests)
- Handpunkte: MediaPipe-Reihenfolge, 0 Handgelenk, 5/9/13/17 Fingeransätze, 8/12/16/20 Fingerspitzen, in Weltkoordinaten aus `core.HandTracker.Joints`.
- **Streckung** eines Fingers = Abstand Spitze zum Handgelenk geteilt durch Abstand Ansatz zum Handgelenk. Gestreckt um 1,8 bis 2, eingerollt unter 1,3.
- **Zeigen:** Zeigefinger über 1,45 und mindestens zwei der anderen eingerollt, und die Fingerspitze liegt aus Sicht der Augen höchstens 9° neben dem Gegner (oder der Finger zeigt in 3D höchstens 35° daneben). 0,15 s halten.
- **Schwung:** Handmitte über 0,45 s verfolgt. Seitlich oder nach unten mindestens 10 cm mit mindestens 0,6 m/s. Seitlich ist Wischen rechts/links (relativ zum Kopf), nach unten ist Kratzen.
- Nach einer Geste 0,6 s Pause.
- Kurze Tracking-Aussetzer bis 0,5 s überbrücken: schnelle Bewegungen verschwimmen im Kamerabild und die Hand geht kurz verloren. Der Verlauf bleibt, taucht die Hand woanders auf, zählt das als Schwung.
- Panel zeigt „Hand erkannt“ oder „Keine Hand“ und die zuletzt erkannte Geste. Log: `[Kampf] Geste …`.
- Knöpfe auf dem Panel bleiben als Ersatz, Laufen geht per Blick und Pinch auf die Arena.

## Verlauf
- Fassung 1 (Commit 48c24a3): reagierte schlecht. Ursachen vermutet: Verlauf wurde bei jedem Aussetzer gelöscht (genau bei schnellen Bewegungen), Zeigen über 3D-Fingerrichtung (Tiefe nur geschätzt, Finger zeigt von der Kamera weg), Schwellen zu streng (1 m/s, 14 cm).
- Fassung 2 (Commit ef35ce9): siehe oben. Test von Youssef steht aus.

## Nächste Schritte
- `session.log` vom Handy holen (Dateien-App, siehe [[Bauen und Aufspielen]]) und echte Werte ansehen: wie oft `[Hands]` die Hand verliert, mit welchem Takt das Tracking läuft.
- Messwerte jeder Bewegung ins Log schreiben (Weg, Dauer, Tempo), um die Schwellen an echte Bewegungen anzupassen.
- Für eigene Elementkräfte später: Handzeichen (Fingerkombinationen) als Muster über `Streckung` je Finger.
