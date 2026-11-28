---
kurz: Steuerung des Monsterkampfs: Stimme zuerst, Kopfgesten als Rückfall, Hand nur noch zusätzlich
stand: 2026-11-28
tags: [vrgames/thema]
---
# Gesten

Youssefs Wunsch (27.11.): keine Knöpfe, sondern Bewegungen. Auf den Gegner zeigen ist Flammenwurf, Kratzbewegung ist Kratzer, Hand nach rechts oder links schwingen ist Ausweichen in diese Richtung.

## Messung 28.11. (session.log, 9 min Spiel)
- Hand im Schnitt nur in 51 % der Bilder erkannt, Handtracking läuft mit 15 Bildern/s, schnelle Bewegungen verlieren die Hand.
- In 9 Minuten nur **3 Gesten** erkannt. Spiel lief mit 60 fps.
- Folgerung: Hand taugt nicht als Hauptsteuerung. Recherche: Cardboard-Spiele steuern über Kopfblick plus einfache Bestätigung, Monsterspiele in VR (Cartridge Monsters) über Sprachbefehle.

## Steuerung ab Fassung 5 (`KampfSteuerung.cs`, Tests in `KampfSteuerungTests.cs`)
- **Stimme** (Hauptweg, wie ein Trainer): Apples Spracherkennung auf dem Gerät (`Plugins/iOS/KampfSprache.mm`, Speech-Framework, de-DE). Wörter: Feuer/Flamme, Kratzer/Kralle, Angriff/los (je nach Abstand), Weg/Ausweichen/Spring, Links, Rechts, Dahin/Lauf/Hier (zum Blickpunkt am Boden), Ran, Zurück. Der Satz wächst während der Erkennung, `KampfBefehle.Lesen` liefert jeden Befehl nur einmal und wartet beim letzten Wort, bis es fertig ist.
- **Kopf** (Rückfall, Lagesensor fällt nie aus): Kopf schnell zur Seite kippen (14°, 70°/s) ist Ausweichen dorthin, Nicken (9° runter, 90°/s, gleich wieder hoch) ist Angriff.
- **VR-Fackel** (Atom Lite per Bluetooth, gemeinsame Komponente `Demos/Gemeinsam/Fackel.cs`): kurz = Angriff (Feuer, nah Kratzer), lang = Glutsturm, doppelt = Ausweichen. LED orange, blitzt rot bei Treffer, weiß beim Ausweichen.
- **Hand** bleibt zusätzlich, Sichtwinkel fürs Zeigen auf 14° gelockert.
- Ohne Befehl hält die Echse selbst Abstand und tänzelt, angreifen tut sie nur auf Befehl.
- Gegner fairer: Wasserstrahl 1,3 s Ansage statt 0,9, alle 3,6 s statt 2,6, dreht sich während des Angriffs nicht mehr mit (Ausweichen wirkt). Ausweichen 0,7 s unverwundbar.
- Info.plist braucht `NSSpeechRecognitionUsageDescription` (sonst beendet iOS die App), steht in `KampfSetup.cs`. Speech.framework über `FrameworkDependencies` in der Plugin-Meta.

## Handgesten im Detail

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
