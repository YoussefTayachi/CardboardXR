# Gemeinsam

Teile, die mehrere Spiele nutzen. Keine Demo (kein DemoSetup).

- `Scripts/Fackel.cs`: die VR-Fackel (M5Stack Atom Lite, Bluetooth LE). `Fackel.Instanz` sucht von selbst, Ereignisse `Ereignis` (kurz, lang, doppelt) und `Knopf` (gedrückt, los), `Farbe(Color)` für die LED.
- `Plugins/iOS/Fackel.mm`: CoreBluetooth-Anbindung. `Editor/FackelRecht.cs`: Bluetooth-Erklärung in der Info.plist.
- Nutzen: in der eigenen asmdef `CardboardXR.Demos.Gemeinsam` eintragen.
