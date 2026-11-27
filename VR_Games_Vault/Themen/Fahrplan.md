---
kurz: Wohin es geht, Mehrspieler, eigene Elementkräfte, offene Punkte
stand: 2026-11-27
tags: [vrgames/thema]
---
# Fahrplan

## Ziel von Youssef
1. Monsterkampf gegen einen Freund: beide tragen die Brille mit ihrem iPhone (alle haben iPhones), jeder steuert seine Figur, beide sehen denselben Kampf an derselben Stelle im Raum.
2. Danach selbst kämpfen: mit Handzeichen Techniken auslösen (Genre wie Ninja-Anime) und Elemente steuern (Genre wie Elementbändigen). **Eigene** Techniken, Namen und Look, keine Kopie von Naruto oder Avatar.
3. Mehrere Spiele, alle als Demos in dieser App.

## Stufen
| Stufe | Inhalt | Stand |
|---|---|---|
| 1 | Spiel in Mixed Reality auf einem iPhone | erledigt (Monsterkampf) |
| 2 | Steuerung mit der Hand, Brille | Gesten in Abstimmung, Brille wird gedruckt |
| 3 | Zwei Spieler | offen |
| 4 | Selbst kämpfen mit Elementkräften | offen |

## Stufe 3: zwei Spieler, Ideen
- **Gemeinsamer Bezugspunkt:** ein ausgedrucktes Bild am Boden (ARKit Image Tracking) oder ARKit-Collaborative-Session. Das Bild ist am einfachsten und robust.
- **Netzwerk:** Unity Netcode for GameObjects über WLAN, ein iPhone ist Host. Synchronisiert werden nur Eingaben und Treffer, die Figuren rechnet jeder selbst (wie `KampfRegeln`).
- **Verteilen an Freunde:** Sideloadly braucht jedes iPhone einmal am PC. Sauberer: TestFlight mit Apple-Entwicklerkonto (99 € im Jahr), dann reicht ein Link.

## Stufe 4: selbst kämpfen
- Hand-Erkennung ist schon da (21 Punkte). Handzeichen über die Streckung jedes Fingers erkennen, Folgen von Zeichen als Technik.
- Die Position des anderen iPhones ist sein Körper, also seine Trefferzone.
- Effekte aus den bestehenden Flipbooks (Feuer, Wasser), dazu neue (Wind, Blitz, Erde).

## Offen (27.11.)
- [ ] Gesten Fassung 2 testen, mit `session.log` abstimmen → [[Gesten]]
- [ ] Musik anhören und bewerten → [[Effekte und Musik]]
- [ ] WLAN-Aufspielen (Bonjour) oder SideStore → [[Bauen und Aufspielen]]
- [ ] Brille fertig drucken (Platte 2, Klappe, TPU-Ecken), siehe `Desktop/VR_Brille/LIES-MICH.md`
- [ ] Soundeffekte (Flamme, Treffer, Wasser), Siegesfanfare
- [ ] App läuft 7 Tage, dann neu aufspielen (zuletzt 27.11.)
