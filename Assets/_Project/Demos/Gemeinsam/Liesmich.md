# Gemeinsam

Teile, die mehrere Spiele nutzen. Keine Demo (kein DemoSetup).

- `Scripts/Fackel.cs`: die VR-Fackel (M5Stack Atom Lite, Bluetooth LE), statisch: `Fackel.Starten()`, `Stoppen()`, `Verbunden`, `Gedrueckt`, `Zustand` (Text), `NaechstesEreignis()` (0 keins, 1 kurz, 2 lang, 3 doppelt), Ereignisse `Ereignis` und `Knopf`, `Farbe(Color)`, `Blitzen(Color)`.
- `Plugins/iOS/Fackel.mm`: CoreBluetooth-Anbindung. `Editor/FackelRecht.cs`: Bluetooth-Erklärung in der Info.plist.
- Nutzen: in der eigenen asmdef `CardboardXR.Demos.Gemeinsam` eintragen.
