---
kurz: 1-gegen-1-Elementkampf mit fünf Elementen (Feuer, Erde, Blitz, Luft, Arkan), echtem Zielen, Ausweichen und Kontrolle
stand: 2026-11-28
status: gebaut
tags: [vrgames/spiel]
---
# Elementduell

## Stand 28.11.2026, mittags (Commit 2b28122, Bau mit e1ae464)
Youssefs Test von Bau 46131011236: „schon viel besser, macht Spaß“. Probleme:
| Rückmeldung | Ursache im Code | Jetzt |
|---|---|---|
| Feuer und Blitz sind Point-and-Click | Zielhilfe 28 Grad, Kugelblitz lenkte nach, Einschläge immer auf den Füßen des Gegners | Zielhilfe 3 Grad, nichts lenkt nach, Einschlag am gezielten Bodenpunkt (höchstens 9 m) |
| Ausweichen nicht verstanden | keine Rückmeldung, Gegner traf fast immer | Computer zeigt eine Ziellinie und hält das Ziel; wer rausgeht, sieht AUSGEWICHEN, bekommt +12 Kraft und kurz Zeitlupe |
| eigenes Leben nie gesehen | Leisten 34 Grad unter dem Blick | Leisten oben im Blickfeld: du links (Leben, Kraft), Gegner rechts, Stand in der Mitte; Treffer lassen sie wackeln, weißer Rest schmilzt ab |
| unklar, was welche Technik auslöst | Text klein im Panel | Technikkarte beim Blick nach unten (und 7 s zu Beginn): Rolle, Bewegung, Fackel-Druck |
| Charakter selbst sehen | nur die Hand | Unterarm mit Ärmel in Elementfarbe und leuchtendem Armband, Hand flammt beim Wirken auf |

Neu: jedes Element hat **schnell, stark, Kontrolle, Schutz** (Fackel kurz, doppelt, lang = die ersten drei). Kontrolle betäubt, wirft um oder hält fest; in der Zeit kann man nichts wirken, danach 2 s Schutz.

| Element | Schnell | Stark | Kontrolle | Schutz |
|---|---|---|---|---|
| Feuer | Funkenschlag (Schnipsen) | Feuerdrache (2x Schnipsen, Stoß) | Feuerwelle, umgeworfen 1,2 s (Stampfen) | Flammenschild |
| Erde | Steinfaust (Faust vor) | Felssäule (Hand hoch) | Stachelwelle, gefangen 1,6 s (Stampfen) | Steinwand |
| Blitz | Blitzstrahl (Zeigen) | Donnerschlag (Stampfen) | Kugelblitz, betäubt 1,5 s (Schnipsen) | Blitzschild |
| Luft | Windklinge (Schnipsen) | Wirbelsturm, zieht am Boden (Stoß) | Aufwind, schleudert hoch 1,5 s (Hand hoch, Stampfen) | Sturmwand |
| Arkan | Arkanpfeil (Zeigen, Schnipsen) | Sternenfall vom Himmel (Hand hoch) | Bannkreis, gefangen 1,8 s (Stampfen) | Spiegelschild, wirft Geschosse zurück |

Offene Hand ist überall der Schild. Klänge Sturm und Glocke neu aus Code. Effekte in `Scripts/DuellFxNeu.cs`. 21 Tests grün. **Auf dem iPhone noch nicht gesehen.**

## Stand 27.11.2026, spät (Fassung 3, Commit 271d4be)
Auswertung des ersten echten Tests (`session.log` vom iPhone, 21:28):
| Messung | Wert | Folge |
|---|---|---|
| Abstand zum Gegner | 2,0 m | jetzt mindestens 5 m |
| echte Schnipser | Helligkeit 0,67 bis 1,07, Spitze 0,14 bis 0,65 | Schwelle Helligkeit 0,6, Spitze 0,12 |
| eigene Spielklänge im Mikrofon | Helligkeit 0,30 bis 0,47, Spitze bis 0,91 | lösten Funken in Serie aus, jetzt ausgefiltert |
| Stampfen | 0,20 bis 0,37 g | Schwelle 0,18 g (vorher 0,32, griff fast nie) |
| Steinwand | 3x in 0,9 s bei offener Hand | nur noch, wenn keine eigene steht |
| Bildrate | 120 fps, GPU rund 4 ms von 8,3 | Luft für mehr Effekte |

Neu in Fassung 3 (Spielgefühl nach Recherche zu „Game Juice“):
- Trefferstopp 50 ms (Volltreffer 90 ms), Zeitlupe beim K.O., Vibration bei eigenem Treffer. Nie Kamerawackeln (VR).
- Schwebende Schadenszahlen, VOLLTREFFER, Kombo bis +50 % Schaden in Folge (3 s Fenster).
- Hologramm-Ansagen über dem Ring: RUNDE n, KAMPF!, K.O., SIEG, NIEDERLAGE.
- Hologramm-Leisten (Leben, Kraft, Kombo) tief vor der Brust, folgen dem Blick träge.
- Ring mit umlaufender Lichtwelle.
- Fels mit Foto-Textur und Normalenkarte (Poly Haven `cliff_side`, CC0). Funken, Lichthof, Mündungsblitz und Brandflecken aus dem Kenney Particle Pack (CC0). Quellen in `Modelle/Quellen.txt`.
- Einschlagklänge in drei Schichten (Knack, Körper, Nachhall), Tonhöhe streut.

## Stand 27.11.2026, abends (Fassung 2, Commit ed25460)
- Fassung 1 lief auf dem iPhone. Youssef: sieht cool aus, aber eng, Gegner zu nah, Steinwand verdeckt alles, Gegner soll ein Mensch sein, Feuer mehr leuchten und Anime-Stil.
- **Gegner ist jetzt ein menschlicher Bändiger**: Figur aus Quaternius „Universal Base Characters“ (Superhero Male, CC0), Haare „SimpleParted“, Kampfanzug in Blender aus dem Körpernetz geschnitten (rotes Oberteil, dunkle Hose, goldener Gürtel). 14 Bewegungen aus der „Universal Animation Library“ (CC0): Bereit, Zauber, Schlag, Stampfen, Wand, Treffer, TrefferKopf, Rolle, Tod, Jubel, Gehen, Laufen, Ruhe, Stoss. Bau-Skript: `C:/q/skripte/bauen.py` (Blender im Hintergrund).
- **Anime-Look:** eigener Shader `Shader/DuellToon.shader` mit zwei Lichtstufen, glühendem Randlicht, dunklem Umriss (zweiter Durchgang `SRPDefaultUnlit`) und Schatten aufs Zimmer.
- **Feuer leuchtet mehr:** weiß glühender Kern, zwei Lichthöfe, Leuchtspur (`TrailRenderer`), Druckwellen-Ringe beim Wurf und Einschlag, flackerndes Punktlicht, Blitze klingen weich aus.
- **Steinwand realistischer:** sechs schräge Platten brechen versetzt mit Nachfedern aus dem Boden, Bodenrisse, Staub, beim Zerfallen Brocken. Die eigene Wand ist durchscheinend, damit man den Gegner sieht.
- **Mehr Platz:** Gegner steht mindestens 5 m weg (in Blickrichtung des Pinch), Ring breiter, er bewegt sich 1,6 m zur Seite, weich gedämpft, weicht mit einer Rolle aus. Geschosse schneller passend zur Entfernung.
- Panel weiter weg und tiefer am linken Rand.
- Lokal: kompiliert, 10 Tests grün, Figur in Unity geprüft (schaut zum Spieler, 14 Clips, Shader ohne Meldungen). **Auf dem iPhone noch nicht gesehen.**
- Das Sitzungsprotokoll konnte nicht gelesen werden: iPhone war nicht angesteckt. Werkzeug dafür steht: `C:/pmd` (pymobiledevice3).

![[Elementduell_Baendiger.png]]

## Dateien
| Datei | Inhalt |
|---|---|
| `Scripts/DuellDemo.cs` | Rahmen: Gegner setzen, Mikrofon, Beschleunigung, Hand, Gesten auslösen, Panel, roter Rand bei Treffer |
| `Scripts/DuellSpiel.cs` | Ring, Geschosse, Bodenwellen, Wände, Gegner-KI, Treffer, Runden; `Stachel` |
| `Scripts/Baendiger.cs` | Gegnerfigur, Animationen, Hände, Ausweichen |
| `Scripts/DuellFx.cs`, `DuellKlang.cs` | Felsnetz, Partikel, Klänge |
| `Scripts/DuellRegeln.cs`, `DuellGesten.cs` | reine Logik, getestet in `Tests/DuellTests.cs` |
| `Editor/DuellSetup.cs` | Katalog, Materialien, Steintextur, Szene |

## Schwellen (zum Nachjustieren nach dem ersten Test)
| Was | Wert | Datei |
|---|---|---|
| Knall | Spitze ab 0,16, 5x Grundpegel, Helligkeit ab 0,3 | `DuellGesten.k_Knall…` |
| Stampfen | 0,32 g entlang der Schwerkraft, Kopf unter 0,7 m/s | `k_StampfG` |
| Stoß nach vorn | 11 cm in 0,35 s, ab 0,75 m/s | `k_Stoss…` |
| Faust / offen | Streckung unter 1,4 / über 1,6 | `k_Eingerollt`, `k_Gestreckt` |
| Wand | offene Hand 0,35 s ruhig (6 cm) | `k_Still…` |

# Plan (vom 27.11.)

Arbeitstitel. Genre wie Elementbändigen und Ninja-Anime, aber eigene Techniken, Namen und Look (Regel aus [[Start]]). Demo `Duell`, Katalog-Id `duell`, Index 6.

## Entscheidung: Mixed Reality, nicht volle VR

| | Mixed Reality (Zimmer sichtbar) | Volle VR-Arena |
|---|---|---|
| Schon vorhanden | Kamerabild, Boden, Hände, Verankern laufen im Monsterkampf | eigene Welt, Himmel, Boden bauen, Hände trotzdem nur in der Kamera |
| Sicherheit | man sieht Möbel beim Ausweichen und Stampfen | blind im Zimmer herumspringen |
| Mehrspieler später | der Gegner steht als echter Mensch im Raum, das Feuer fliegt auf ihn | Gegner muss als Avatar gebaut und übertragen werden |
| Aufwand | klein | deutlich größer |

**Mixed Reality ist leichter und cooler.** Damit es trotzdem nach Arena aussieht: Kampfring am Boden (glühende Linie, Risse), Staub und Glut in der Luft. Eine Umschaltung auf volle Arena geht später, weil `Passthrough` nur ein Schalter im Katalog ist.

## Was es schon gibt (Recherche)
- [Elements Divided](https://store.steampowered.com/app/2805770/Elements_Divided) (Quest, 2025): Bändigen mit Bewegungen, PvP-Duelle.
- [Elemental Combat](https://www.pocketgamer.com/elemental-combat/perform-spells-with-your-actual-hands-in-vr-battler-elemental-combat): 1-gegen-1, Feuer vom Himmel, Erdwände hochziehen.
- [Dojo Legends](https://www.meta.com/experiences/1392733180586218/) und [Drakheir](https://sidequestvr.com/app/16026/drakheir-the-first-hand-tracking-arpg): Handzeichen lösen Techniken aus.
- [Wizardtag](https://uploadvr.com/wizardtag-quest-3-spellcasting-version-of-lasertag): Mixed-Reality-Duell im selben Raum.

Lehre aus allen: **Fingerzeichen, bei denen Finger sich überdecken, erkennt keine Kamera zuverlässig**, große Armbewegungen schon. Deshalb setzt der Plan auf Bewegung plus Ton plus Erschütterung, nicht auf verschränkte Finger. Alle laufen auf Quest mit mehreren Kameras; bei uns ist es eine Rückkamera mit 68° mal 42° Sicht (siehe `KNOWN_ISSUES.md`).

## Die Techniken und wie sie erkannt werden

Jede Technik nutzt **zwei Signale**, damit sie robust ist, auch wenn die Hand kurz aus dem Bild fällt.

| Technik | Bewegung | Signal 1 | Signal 2 |
|---|---|---|---|
| **Funkenschlag** (Feuer) | schnipsen, Hand zeigt zum Gegner | **Mikrofon:** kurzer, scharfer Knall (Schnipsen ist ein Ton von unter 10 ms) | Hand im Bild, Daumen und Mittelfinger waren eben zusammen; ohne Hand fliegt der Funke in Blickrichtung |
| **Flammenwurf** (Feuer) | nach dem Schnipsen Hand kräftig nach vorn stoßen | Handmitte bewegt sich schnell vom Kopf weg | Hand wird im Bild kleiner (rückt von der Kamera weg) |
| **Felsstoß** (Erde) | auf den Boden stampfen | **Beschleunigungssensor:** Stoß von unten durch den Körper in die Brille | Kopf geht kurz runter und wieder hoch (ARKit) |
| **Steinfaust** (Erde) | Faust ballen, nach vorn schlagen | alle Finger eingerollt | Faust rückt schnell nach vorn; vor dir schießt ein Fels aus dem Boden und fliegt zum Gegner |
| **Steinwand** (Schild) | offene Handfläche nach vorn halten, 0,3 s | alle Finger gestreckt, Handfläche zur Kamera | Hand ruhig; Wand wächst aus dem Boden, hält 2 s, bricht nach 2 Treffern |
| **Ausweichen** | echt mit dem Körper zur Seite oder ducken | Kopfposition aus ARKit 6DoF | Treffer zählt nur, wenn das Geschoss deinen Kopf und Oberkörper wirklich trifft |

Ausweichen ist damit kein Knopf mehr, sondern echt: Geschosse fliegen sichtbar und langsam genug (etwa 6 bis 8 m/s), dass man sie kommen sieht.

## Gegner im Prototyp
Ein eigener Kämpfer (Figur über hy3d.tencent.ai wie die Monster, eigenes Design, z. B. Krieger mit Steinrüstung), steht 4 bis 5 m entfernt im Zimmer. KI wirft Feuerbälle und Felsen auf **deinen Kopf**, baut Wände, weicht aus. Später wird er durch den zweiten Spieler ersetzt.

## Spielregeln (Start, wird getestet)
- Beide 100 Leben, Runde gewinnt, wer zuerst auf 0 bringt, beste von drei.
- **Kraft** statt Abklingzeiten: Leiste füllt sich von selbst, Funkenschlag 15, Flammenwurf 35, Felsstoß 30, Steinfaust 20, Wand 25. Verhindert Dauerfeuer, erlaubt Kombos.
- Feuer gegen Wand: Wand hält. Fels gegen Feuer: Fels löscht den Feuerball. Feuer trifft schneller, Erde schlägt härter.
- Treffer: Bildrand blitzt rot, kurzes Wackeln der Effekte (nie der Ansicht, Designregel), Ton.

## Mehrspieler (Stufe 2, nach dem Prototyp)
- Gemeinsamer Bezugspunkt: ausgedrucktes Bild am Boden (ARKit Image Tracking), beide iPhones schauen einmal drauf.
- Netz: Unity Netcode über WLAN, ein iPhone ist Host. Übertragen werden Kopfposition, Hände (21 Punkte, gedrosselt) und Techniken. Die Trefferzone ist der Kopf des anderen.
- Der Gegner ist der echte Mensch im Kamerabild, darüber nur ein leichter Umriss oder Aura.
- Verteilen an Freunde: Sideloadly je iPhone am PC, sauberer TestFlight (99 € Entwicklerkonto).

## Bauplan Prototyp
1. **Gerüst** `Demos/Duell/` per `scaffold.py` (Hands On, Passthrough On, 6DoF On), Umlaute neu in UTF-8.
2. **Erkennung als reine Logik mit Tests** (`DuellGesten.cs`): Schnipsen aus Tonhüllkurve, Stampfen aus Beschleunigung, Faust, offene Hand, Stoß nach vorn. Jede Erkennung schreibt Messwerte ins Log (`[Duell] Geste …`), damit wir die Schwellen an echten Bewegungen einstellen.
3. **Sensoren:** Mikrofon über `Microphone`-Klasse von Unity (neu: iOS-Berechtigung `NSMicrophoneUsageDescription` in den Player-Einstellungen, Kern-Änderung, im Logbuch begründen). Beschleunigung über `Accelerometer.current` (Input System, wird im Kern schon genutzt).
4. **Effekte:** Feuer aus den Monsterkampf-Flipbooks, neu: Funken, Glut, Steinbrocken (Netz mit Rissen), Staubwolke, Bodenriss als Ansage. Töne: Schnipsen-Zischen, Flammenrauschen, Felsbrechen, Einschlag.
5. **Gegner** generieren, animieren (Weg aus [[Figuren und Assets]]), KI in `DuellSpiel.cs`, Regeln in `DuellRegeln.cs` mit Tests.
6. **Bauen** über GitHub Actions, aufspielen mit Sideloadly, Youssef testet, Log zurück, Schwellen anpassen.

Aufwand grob: Schritte 1 bis 3 und 6 heute machbar, Gegnerfigur und Feinschliff ein weiterer Abend.

## Risiken
- **Schnipsen per Mikrofon** kann auch Klatschen oder Klopfen auslösen. Gegenmittel: Hand muss kurz vorher im Bild gewesen sein, und Frequenzprüfung (Schnipsen ist hell, Stampfen dumpf).
- **Stampfen** schüttelt auch die Brille beim Springen. Gegenmittel: Kopf muss danach wieder auf gleicher Höhe sein.
- **Faust nach vorn** verlässt schnell den Kamerakegel. Deshalb zählt der Beginn der Bewegung, nicht das Ende.
- Hände plus Mikrofon plus Kamera machen das iPhone warm, Runden kurz halten (etwa 90 s).
