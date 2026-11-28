---
kurz: Startseite des VR-Games-Vaults, zuerst lesen
stand: 2026-11-27
tags: [vrgames/start]
---
# VR Games

Youssefs eigene Mixed-Reality-Spiele fürs iPhone, gespielt in einer selbst gedruckten Handy-VR-Brille. Grundlage ist die App **CardboardXR** (Fork `YoussefTayachi/CardboardXR`): Stereo-Bild für die Brille, ARKit mit Kamerabild des Zimmers, Boden-Erkennung, Handtracking über die Rückkamera. Jedes Spiel ist eine **Demo** in dieser App.

## Stand 27.11.2026
- **Monsterkampf läuft auf dem iPhone 14 Pro** (iOS 26.5): Feuer-Echse gegen Wasser-Schildkröte auf dem Zimmerboden, 3D-Figuren mit Animationen, Feuer- und Wassereffekte, eigene Kampfmusik, Steuerung per Handgesten. → [[Monsterkampf]]
- **Elementduell gebaut** (27.11. abends): eins gegen eins gegen den Felsgeist, Feuer per Schnipsen (Mikrofon), Felswelle per Stampfen, Steinfaust, Steinwand, Ausweichen mit dem Körper. Auf dem iPhone noch ungetestet. → [[Elementduell]]
- **Elementarena gebaut** (28.11.): volle VR mit Publikum, Feuer, Erde, Blitz mit je vier Techniken, zwei Spieler im WLAN. Ungetestet. → [[Elementarena]]
- Gesten gehen auch in Fassung 2 noch nicht. Kein Ton (fehlender AudioListener), Fix gebaut. Fassung 3 misst die Hand jede Sekunde im Protokoll. → [[Gesten]]
- Aufspielen geht per Kabel mit Sideloadly. WLAN-Aufspielen ist eingerichtet, findet das iPhone aber noch nicht (Bonjour fehlt). → [[Bauen und Aufspielen]]

## Wo was liegt
| Was | Wo |
|---|---|
| Code, alle Spiele | dieser Ordner (`Desktop/VR_Games`), GitHub `YoussefTayachi/CardboardXR`, Zweig `main` |
| Ein Spiel | `Assets/_Project/Demos/<Name>/` (Monsterkampf: `Demos/Kampf/`) |
| Werkzeuge (Bild zu 3D, Flipbooks, Musik, Freistellen) | `Werkzeuge/` |
| Blender-Dateien der Figuren (nur lokal, groß) | `Werkzeuge/Blender/` |
| Fertige App zum Aufspielen | `Desktop/VR_Brille/app/Monsterkampf.ipa` (oder neu aus dem Cloud-Bau) |
| Alter Windows-Prototyp und Druckdateien der Brille | `Desktop/VR_Brille/` (Monsterkampf-Unity-Projekt, Brille in `VR_Brille/LIES-MICH.md`) |

## Themen
- [[Architektur]]: wie CardboardXR und eine Demo aufgebaut sind
- [[Neues Spiel anlegen]]: Rezept für ein neues Spiel, auch für Cloud-Sitzungen
- [[Bauen und Aufspielen]]: Cloud-Bau, IPA, Sideloadly, iPhone freigeben
- [[Lokal prüfen]]: Kompilieren und Tests auf Youssefs PC
- [[Figuren und Assets]]: vom Konzeptbild zur animierten 3D-Figur
- [[Effekte und Musik]]: Partikel, Flipbooks, Kampfmusik
- [[Gesten]]: Steuerung mit der Hand
- [[Lehren]]: was schiefging und wie es gelöst wurde
- [[Fahrplan]]: Mehrspieler, eigene Elementkräfte, nächste Spiele
- [[Recherche Spiele]]: was andere AR/VR-Spiele gut machen, Gesten-Lehren, Ideen

## Spiele
- [[Monsterkampf]]
- [[Elementduell]]
- [[Elementarena]]

## Regeln
- Deutsch in Kommentaren, Commits, UI, Doku. Bezeichner englisch oder deutsch wie im Spiel. Keine Gedankenstriche.
- **Keine bekannten Figuren nachbauen** (Pokémon, Naruto, Avatar usw.): Genre und Mechaniken ja, Namen, Figuren, Look nein. Eigene Designs.
- Committen und pushen in einem Zug.
- Erst messen, dann behaupten. Auf dem Handy testet Youssef, Claude kann es nicht sehen: nach jedem Bau sagen, was ungetestet ist.
- Fehlt ein Teil, erst im Bestand suchen (ROYO-Lager), nicht Kaufen vorschlagen. Standard-Lizenzen bei Installationen einfach akzeptieren.
- Nach getaner Arbeit: Zeile ins Logbuch (`VR_Games_Vault/Logbuch/<datum>.md`), diese Seite aktualisieren.
