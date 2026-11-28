---
kurz: Was schiefging, warum, und wie es gelöst wurde. Vor jeder Arbeit überfliegen.
stand: 2026-11-27
tags: [vrgames/thema]
---
# Lehren

## Aufs iPhone bringen
- **Sideloadly-Fehler 0xe8008001 „Failed to verify code signature of … UnityRuntime.framework“:** Unity 6 legt ein 33-KB-Platzhalter-Framework `UnityRuntime.framework` in die App, das niemand lädt (Install-Name ist ein Temp-Pfad, kein Binary verweist darauf). Daran scheitert das Neu-Signieren. Lösung: aus der IPA entfernen, steht jetzt im Workflow. Universal-Binary verschlanken half nicht.
- **Sideloadly „Retry“ nimmt die alte, schon entpackte IPA.** Nach einer geänderten Datei: Abbrechen, Datei neu wählen, Start.
- **winget installiert iTunes ohne „Apple Mobile Device Support“.** Ohne den Dienst sieht Sideloadly kein iPhone. Aus dem iTunes-Setup entpacken (`tar -xf iTunes64Setup.exe AppleMobileDeviceSupport64.msi`) und installieren.
- **winget-Prüfwert für Sideloadly falsch** (neue Version beim Hersteller), Installer unsigniert. Youssef hat ihn selbst von sideloadly.io geladen, dann still mit `/S` installiert.
- **Kein USB-C am PC:** Windows meldet einen „NVIDIA USB Type-C Port Policy Controller“, die GTX 1660 Super hat aber keine Buchse dafür. Erst Foto prüfen, bevor man jemanden hinter den PC schickt. Gelöst mit dem Winkeladapter aus ROYOs Lager.
- **Erst im Bestand suchen** (ROYO-Lagerliste, Fehlbestellungen), nicht Kaufen vorschlagen. Youssef fand den Adapter-Vorschlag gut, Kaufvorschläge „Blödsinn“.
- IPA per Webseite herunterladen geht bei iOS grundsätzlich nicht (Signatur), egal ob Netlify oder Chat.

## Bauen
- **GitHub schaltet Workflows auf Forks ab** („Workflows on this fork have been disabled“). Dann startet kein Bau, auch kein manueller (HTTP 422). Auf der Actions-Seite „I understand my workflows, go ahead and re-enable them“.
- Ein Commit mit `[skip ci]` im Push kann den Bau auch für Folge-Commits auslassen: nach dem Push prüfen, ob ein Lauf startet.
- **Mehrere Sitzungen im selben Ordner:** nie `git add -A`, nur die eigenen Pfade stagen (27.11. hat die Monsterkampf-Sitzung so die halbfertige Duell-Demo mitgepusht). `C:/cxrp` ist auch geteilt: vor einem Unity-Lauf absprechen, sonst meldet Unity „Projekt gesperrt“.
- **Core hat keinen AudioListener:** ohne einen am Kopf bleibt jede Demo stumm. Duell und Kampf hängen beim Start einen an `core.Head`, falls keiner da ist.
- **Zwei Sitzungen im selben Ordner:** `git add -A` nimmt die halbfertigen Dateien der anderen mit. Nur eigene Pfade adden. Für Unity-Batchläufe sperrt Unity das Projekt selbst, gleichzeitige Läufe in `C:/cxrp` scheitern also sichtbar statt still.
- **Mikrofon auf iOS:** `microphoneUsageDescription` setzen, dazu `Prepare IOS For Recording` und `Force IOS Speakers When Recording` auf 1, sonst kommt der Ton aus der Hörmuschel.
- **Scaffold-Skript schreibt Umlaute in Windows-Codepage** (`scaffold.py` unter Windows): Dateien danach neu in UTF-8 schreiben.
- **Katalog-Eintrag wird nie überschrieben:** `Requirements` (etwa Hands) im `DemoCatalog.asset` von Hand nachziehen.
- **Szene wird nie überschrieben:** neue serialisierte Felder brauchen eine neu erzeugte Szene, siehe [[Lokal prüfen]].
- **Lokale Unity-Version 6000.6.11f1 vs. Projekt 6000.6.8f1:** nur in der Kopie `C:/cxrp` öffnen, iOS-Datei dort entfernen, kurzer Pfad wegen Windows-Pfadlänge.
- **Der Unity-Editor hält ein offenes Projekt gesperrt:** Batch-Bau braucht eine Kopie oder geschlossenen Editor.
- Bash-Heredocs mit langen C#-Texten scheiterten im Werkzeug („unexpected EOF“): lieber Python-Skript in eine Datei schreiben und ausführen.

## Figuren
- **Fertige Menschen mit Bewegungen:** Quaternius (itch.io, CC0) „Universal Base Characters“ und „Universal Animation Library“ haben dasselbe Skelett (65 Knochen), die Clips passen ohne Umbau. Gratis-Fassungen: 43 Bewegungen, 2 Körper, 8 Frisuren.
- **FBX-Export aus Blender mit NLA-Spuren:** stumm geschaltete Spuren werden nicht exportiert, die FBX hatte dann 0 Takes. Spuren nicht stumm schalten, Export durch Re-Import prüfen.
- **Nie `read_factory_settings` über das Blender-MCP:** setzt das offene Blender zurück und entlädt das MCP-Addon. Für Skripte Blender im Hintergrund starten (`blender.exe -b --factory-startup --python skript.py`).
- Quaternius-Figuren schauen in Unity nach -Z; das Spiel prüft die Augenlage und dreht die Figur selbst.
- Generierte Netze sind nicht geschlossen, automatische Gewichte scheitern still (alle Punkte ohne Gewicht). Hilfsform mit Voxel-Remesh, siehe [[Figuren und Assets]].
- Erster Blender-Skriptversuch mit Grundformen sah nach Gummispielzeug aus: generieren statt modellieren.
- Bekannte Figuren (Glurak, Glumanda, Shiggy) als Vorlage abgelehnt. Erste Grundform-Figuren ähnelten ihnen zu sehr, die neuen Designs sind bewusst eigen.
- Tripo-Guthaben war leer, Hugging-Face-Kontingent reicht für ein Modell pro Tag, hy3d.tencent.ai für fünf.

## Spiel
- **Mikrofon hört das eigene Spiel:** Einschläge und Fauchen aus dem Lautsprecher lösten „Schnipser“ in Serie aus. Unterscheidbar an der Helligkeit (Schnipser über 0,6, Spielklänge unter 0,5). Schwellen immer aus dem `session.log` ableiten, nicht schätzen.
- **Stampfen kommt am Kopf schwach an:** 0,2 bis 0,37 g. Die erste Schwelle 0,32 g griff fast nie.
- **Gesten mit Halten (offene Hand) feuern wiederholt,** solange die Hand bleibt: Sperre, bis die Wirkung vorbei ist.
- Kenney-Downloads laufen über JavaScript, per curl nicht erreichbar; Kenney Particle Pack liegt auf OpenGameArt als direkte ZIP. Poly Haven verlangt einen User-Agent.
- **Kein Ton in der ganzen App:** Core-Szene und Kamerabau haben keinen `AudioListener`. Jede Demo mit Ton hängt sich einen an `core.Head` (wenn keiner da ist) und entfernt ihn beim Verlassen. Dazu verstummt Unity auf iOS mit dem Lautlos-Schalter (Kategorie Ambient): Plugin `Plugins/iOS/KampfAudio.mm` setzt die Audiositzung auf Wiedergabe. Plugin-`.meta` von Hand auf iOS stellen, die automatische war leer.
- Partikel an Knochen hängen dreht sie mit der Knochenachse: Flammenwurf flog nach oben. Nur der Position folgen.
- Additives Feuer auf hellem Grund wirkt blass, Alpha mit sattem Orange plus additivem Kern sieht nach Feuer aus.
- Bildfiguren (Billboards) reichen für einen Prototyp, in Mixed Reality (herumgehen) sind sie zu flach.
- Gesten: Verlauf nicht bei jedem Tracking-Aussetzer löschen, schnelle Bewegungen verlieren die Hand. Zeigen über die Sichtlinie (Auge, Fingerspitze, Ziel) messen, nicht über die geschätzte 3D-Fingerrichtung.
- **Selbstgebaute Netze schwarz:** geteilte Eckpunkte mit gemischter Windung, die Normalen heben sich auf. Jedes Viereck einzeln mit vorgegebener Soll-Normale bauen und danach ausrichten.
- Lichthöfe und Ringe auf Quads mit URP Unlit additiv, nicht mit dem Partikel-Shader: der braucht Vertexfarben, die ein Quad nicht hat.
- Am PC prüfen ohne iPhone: in der Prüfkopie `C:/cxk` rendert `Assets/Editor/KampfVorschau.cs` den Stadion-Modus als Bilder (Unity im Batchmodus mit `-executeMethod KampfVorschau.Render`).
- **secret-guard blockt große Commits** („too big to check whole“): in Stücke teilen (Code, Materialien, Audio, FBX).
- **Handtracking per iPhone-Kamera reicht nicht als Hauptsteuerung:** Hand nur in rund der Hälfte der Bilder, 15 Bilder/s, 3 erkannte Gesten in 9 min. Stimme und Kopf (Lagesensor) zuerst, Hand nur zusätzlich. Vor dem Bauen einer Steuerung erst das `session.log` messen.
- Ein Gegner, der sich während seines Angriffs weiter zum Ziel dreht, macht Ausweichen sinnlos. Richtung beim Ausholen festhalten.

## Windows-Prototyp (VR_Brille/Monsterkampf, Built-in-Pipeline)
- Materialien müssen als Assets in `Resources` liegen, sonst wirft Unity die Shader aus dem Bau (alles magenta).
- Nebel-Varianten werden gestrippt, wenn die Szene keinen Nebel hat: Nebel in der Szene einschalten.
- Erster Prüflauf nach einem frischen Bau hing einmal nach dem Laden, zweiter lief durch (vermutlich Shader-Cache).
- Demo-Szenen entstehen beim Bau nur, wenn sie fehlen (`DemoScenes.EnsureScene`). Neue Felder in `BuildScene` kommen also nie aufs Gerät, solange die Szene im Repo liegt. Neue Figuren darum über `Resources/` laden.
- Handgesten im Weltraum messen ist falsch: geht oder dreht der Spieler mit dem Handy, wandert die Hand in der Welt mit und gilt als Wischen. Im Kopfraum messen (`Head.InverseTransformPoint`). Und wer eine Fackel hält, bewegt beim Drücken die Hand: mit Fackel kein Handwischen.
- Kopfneigen ab 14 Grad löst beim normalen Spielen dauernd aus (Log: 4 mal in 45 s mit 15 bis 18 Grad). 22 Grad und 110 Grad/s sind der neue Versuch.
- NSLog aus Plugins landet nicht in session.log. Was man im Log sehen will, in Unity mit Debug.Log schreiben.
