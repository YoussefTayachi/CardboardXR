# Gemeinsam

Teile, die mehrere Spiele nutzen. Keine Demo (kein DemoSetup).

- `Scripts/Fackel.cs`: die VR-Fackel (M5Stack Atom Lite, Bluetooth LE), statisch: `Fackel.Starten()`, `Stoppen()`, `Verbunden`, `Gedrueckt`, `Zustand` (Text), `NaechstesEreignis()` (0 keins, 1 kurz, 2 lang, 3 doppelt), Ereignisse `Ereignis` und `Knopf`, `Farbe(Color)`, `Blitzen(Color)`.
- `Plugins/iOS/Fackel.mm`: CoreBluetooth-Anbindung. `Editor/FackelRecht.cs`: Bluetooth-Erklärung in der Info.plist.
- `Scripts/LedVerfolgung.cs`: findet die Fackel-LED (Magenta) im Kamerabild, 30-mal pro Sekunde. `LedVerfolgung.Starten(kopf)`, `Stoppen()`, `Sichtbar`, `Richtung` (Welt), `Ziel(kopf)` (LED oder Blick), `NaechsterWisch()` oder Ereignis `Gewischt` (Links, Rechts, Hoch, Runter). Solange sie läuft, bleibt die LED Magenta (`Fackel.FesteFarbe`), andere Farben und Blitzen werden ignoriert. Reine Logik in `LedSuche.cs`, getestet.
- Nutzen: in der eigenen asmdef `CardboardXR.Demos.Gemeinsam` eintragen.
