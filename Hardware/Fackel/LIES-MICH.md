# VR-Fackel (Atom Lite als Controller)

Der M5Stack **Atom Lite** (aus dem Sesame-Projekt) als Funk-Controller für alle VR-Spiele: ein großer Knopf als zuverlässiger Auslöser und eine Farb-LED. Kein Bewegungssensor, also keine Handrichtung (dafür später Atom Matrix oder AtomS3 mit eingebautem Sensor).

## Verhalten
- Ohne Verbindung atmet die LED blau, verbunden leuchtet sie in der Farbe, die das Spiel schickt, gedrückt blitzt sie weiß.
- Bluetooth LE, Name `VR-Fackel`, nach dem Trennen sofort wieder sichtbar.

## Schnittstelle
| Was | UUID | Art | Inhalt |
|---|---|---|---|
| Dienst | `7a1e0001-5c3a-4e8b-9f1d-6a2b0c4d8e01` | | |
| Knopf | `7a1e0002-...` | lesen, melden | 1 Byte: 1 gedrückt, 0 losgelassen |
| Farbe | `7a1e0003-...` | schreiben | 3 Byte R, G, B |
| Ereignis | `7a1e0004-...` | melden | 1 Byte: 1 kurz, 2 lang (ab 0,5 s), 3 doppelt |

## LED-Verfolgung (28.11.)
Die LED leuchtet jetzt in voller Helligkeit und Magenta, damit die iPhone-Kamera sie findet (`Assets/_Project/Demos/Gemeinsam/Scripts/LedVerfolgung.cs`). Gedrückt bleibt sie in der Farbe statt weiß. Eingebaut: Monsterkampf (Wischen links/rechts ist Ausweichen), Elementduell und Elementarena (Zielen mit der LED, Wischen hoch ist Hand hochreißen, runter Stampfen, seitlich Stoß).

## Aufspielen (Windows)
arduino-cli liegt in `%LOCALAPPDATA%\arduino-cli\arduino-cli.exe`, Atom Lite meldet sich als FTDI (bei Youssef COM4). Upload **nur mit 115200**, schneller bricht der FTDI-Chip ab.
```bash
arduino-cli compile --fqbn esp32:esp32:m5stack_atom:PartitionScheme=min_spiffs fackel
arduino-cli upload  --fqbn esp32:esp32:m5stack_atom:PartitionScheme=min_spiffs,UploadSpeed=115200 -p COM4 fackel
```
Prüfen ohne Bluetooth (Youssefs PC hat keins): seriell mit 115200 mitlesen, jeder Knopfdruck erscheint als `[Fackel] Knopf unten/oben`.

## Stand 28.11.2026
Aufgespielt (esp32-Kern 3.3.12, 1,1 MB), startet und wirbt als `VR-Fackel`. Knopf über USB geprüft (10:23): 13 Drücke in 30 s, kurz, lang (bis 2 s) und schnell hintereinander, alle sauber erkannt, kein Prellen. Bluetooth am iPhone noch ungetestet. App-Anbindung (CoreBluetooth) von der Elementduell-Sitzung gebaut (36f4f71), ungetestet.
