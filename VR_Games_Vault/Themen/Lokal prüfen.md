---
kurz: Kompilieren, Szene erzeugen und Tests auf Youssefs Windows-PC
stand: 2026-11-27
tags: [vrgames/thema]
---
# Lokal prüfen

Vor jedem Cloud-Bau lokal kompilieren und testen spart 30 Minuten pro Fehler.

## Aufbau
- Auf dem PC ist **Unity 6000.6.11f1** installiert, das Projekt nutzt 6000.6.8f1. Darum nie im Repo selbst öffnen (Unity würde Versionen und Pakete umschreiben), sondern in einer **Kopie unter `C:/cxrp`**.
- Kurzer Pfad ist Pflicht: Im Temp-Ordner scheiterte der Import an der Windows-Pfadlänge (DirectoryNotFoundException in PackageCache).
- Das **iOS-Modul fehlt** lokal: `Assets/Editor/ProjectBootstrap/IosProMotion.cs` braucht `UnityEditor.iOS.Xcode`. In der Kopie die Datei samt `.meta` löschen, im Repo bleibt sie.

## Ablauf
```bash
P=C:/cxrp
# Kopie auffrischen (Library bleibt, das spart Zeit)
for d in Assets Packages ProjectSettings; do rm -rf "${P:?}/${d:?}"; cp -r "$d" "$P/"; done
rm -f $P/Assets/Editor/ProjectBootstrap/IosProMotion.cs*
U="/c/Program Files/Unity/Hub/Editor/6000.6.11f1/Editor/Unity.exe"
# fehlende Demo-Szenen erzeugen, kompilieren
"$U" -batchmode -quit -projectPath $P -executeMethod ProjectBootstrap.DemoScenes.MakeMissing -logFile $P/make.log
grep -E "error CS|\[DemoScenes\]" $P/make.log
# Tests einer Demo
"$U" -batchmode -projectPath $P -runTests -testPlatform EditMode -testFilter "CardboardXR.Demos.Kampf" -testResults $P/results.xml -logFile $P/tests.log
grep -o 'result="[A-Za-z]*" total="[0-9]*" passed="[0-9]*" failed="[0-9]*"' $P/results.xml
```
Nach `MakeMissing` den erzeugten Demo-Ordner (mit allen `.meta`, der Szene, den Materialien) aus `C:/cxrp` zurück ins Repo kopieren, dazu `DemoCatalog.asset`.

## Szene neu erzeugen
`BuildScene` läuft nur, wenn `<Name>.unity` fehlt. Neue Felder in der Demo (etwa `m_Musik`) brauchen eine neue Szene: in der Kopie `<Name>.unity` und `.meta` löschen, `MakeMissing`, ganzen Demo-Ordner zurückkopieren (die Materialien bekommen dabei neue GUIDs, darum immer den ganzen Ordner).

## Ohne Unity (Cloud-Sitzung)
Kein Unity verfügbar. Reine Logik in statische Funktionen legen und Tests schreiben, dann pushen und den Cloud-Bau als Compiler nutzen (`gh run view --log-failed`). Die EditMode-Tests laufen im Cloud-Bau nicht mit: in der Sitzung sagen, dass sie ungeprüft sind.
