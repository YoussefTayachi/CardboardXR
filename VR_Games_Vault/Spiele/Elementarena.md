---
kurz: Elementduell in voller VR, Arena mit Publikum, drei Elemente mit je vier Techniken, zwei Spieler im WLAN
stand: 2026-11-28
status: gebaut
tags: [vrgames/spiel]
---
# Elementarena

Demo `Arena` (Katalog-Id `arena`, Index 7), Ordner `Assets/_Project/Demos/Arena/`. Nutzt den Kampf-Code des Duells (`Demos/Duell/Scripts`) und dessen Effekte über `Duell Assets.asset`.

## Stand 28.11.2026 (Commit f95c891)
- Gebaut, lokal kompiliert, 16 Tests grün, alle 12 Techniken im Editor ohne Fehler gewirkt. **Auf dem iPhone ungetestet, Netzmodus mit zwei iPhones ungetestet.**
- Volle VR (Passthrough aus): Steinboden (Poly Haven `monastery_stone_floor`), Mauer und vier Ränge (`cliff_side`), 18 Zuschauer aus gebackenen Posen der Bändiger-Figur (springen bei Treffern), 8 Fackeln, 8 Banner, Nachthimmel (Kugel mit Verlauf und Sternen), Hologramm-Tafel, Publikum als Geräuschschleife.
- Du stehst am Startpunkt, Gegner 6 m vor dir. Ausweichen nur körperlich im Zimmer (Arena bewegt sich nicht, gegen Schwindel). Ohne Kamerabild: Platz schaffen.
- Menü: Element wählen, dann gegen Computer, Spiel im WLAN erstellen oder beitreten.

## Elemente und Techniken (`DuellRegeln`)
| Element | Technik | Bewegung | Art |
|---|---|---|---|
| Feuer | Funkenschlag | Schnipsen | Geschoss |
| Feuer | Feuerdrache | zweimal Schnipsen oder Schnipsen und Stoß | Geschoss, Drachenkopf mit Flammenleib |
| Feuer | Feuerwelle | Stampfen | Welle am Boden |
| Feuer | Flammenschild | Hand offen halten | Schild |
| Erde | Steinfaust | Faust nach vorn | Geschoss |
| Erde | Stachelwelle | Stampfen | Welle |
| Erde | Felssäule | Hand hochreißen | Einschlag nach 0,9 s am Gegner |
| Erde | Steinwand | Hand offen halten | Schild |
| Blitz | Blitzstrahl | Zeigen (0,22 s halten) | Geschoss 30 m/s |
| Blitz | Kugelblitz | Schnipsen | Geschoss, lenkt nach |
| Blitz | Donnerschlag | Stampfen | Einschlag nach 0,8 s, Blitz aus dem Himmel |
| Blitz | Blitzschild | Hand offen halten | Schild |

## Zwei Spieler (`DuellNetz`)
- UDP auf Port 47810, kein Server. Ersteller wartet, Beitretender schickt „HALLO“ einzeln an alle 254 Adressen seines /24-Netzes (iOS erlaubt Rundrufe nur mit Sonderrecht), Ersteller antwortet.
- 20-mal pro Sekunde Zustand (Kopf, Blick, Leben), Ereignisse dreifach: W (Technik gewirkt), T (getroffen, meldet der Getroffene), K (K.O.), N (neue Runde vom Ersteller).
- Jeder rechnet im eigenen Arena-Raum, der andere steht gespiegelt (`DuellRegeln.Gespiegelt`).
- iOS fragt nach „Lokales Netzwerk“: erlauben. Text kommt aus `ArenaSetup` (Info.plist, NSLocalNetworkUsageDescription).

## Dateien
| Datei | Inhalt |
|---|---|
| `Arena/Scripts/ArenaDemo.cs` | Menü, Spielstart, Tafel, Publikum |
| `Arena/Scripts/ArenaBau.cs` | Arena, Zuschauer, Fackeln, Banner, Himmel |
| `Duell/Scripts/DuellSpiel.cs` | Kampf für Computer und Netz |
| `Duell/Scripts/DuellNetz.cs` | WLAN |
| `Duell/Scripts/DuellEingabe.cs` | Mikrofon, Beschleunigung, Hand zu Signalen |
| `Duell/Scripts/DuellFxElemente.cs` | Drache, Blitze, Säule, Schilde |
