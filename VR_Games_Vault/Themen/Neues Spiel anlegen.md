---
kurz: Rezept für ein neues Spiel, lokal und in der Cloud-Sitzung, mit Vorlage für den Auftrag
stand: 2026-11-27
tags: [vrgames/thema]
---
# Neues Spiel anlegen

## Ablauf
1. **Idee festziehen:** Was tut der Spieler, was ist neu gegenüber den vorhandenen Demos? Spielt es im Zimmer (Kamerabild an) oder in einer eigenen Welt? Braucht es die Hand (Gesten) oder reichen Blick und Pinch? Designregeln in `ADDING_A_DEMO.md` prüfen (Ansicht nie ohne Kopfbewegung verschieben, verlorene Hand bricht nichts ab).
2. **Gerüst:** `python Tools/new-demo/scaffold.py --name <Name> --id <id> --title "<Titel>" --description "…" --tagline "…" --icon <icon> --tint r,g,b --sixdof On --passthrough On --hands On`. Danach die erzeugten `.cs` in UTF-8 neu schreiben (Umlaute!). Icon nur aus `Assets/_Project/Scripts/UI/M3Icons.cs`.
3. **Code:** Vorbild ist `Demos/Kampf/`. Reine Regeln in eine statische Klasse mit Tests (wie `KampfRegeln`, `KampfGesten`), Spielablauf in eine Komponente unter dem verankerten Punkt, Materialien in `<Name>Setup.BuildScene` als Assets anlegen.
4. **Figuren:** siehe [[Figuren und Assets]]. **Effekte, Musik:** siehe [[Effekte und Musik]], Skripte in `Werkzeuge/` kopieren und anpassen.
5. **Prüfen:** lokal nach [[Lokal prüfen]] (Szene erzeugen, Tests). In der Cloud-Sitzung: pushen und den Cloud-Bau lesen.
6. **Bauen und aufspielen:** [[Bauen und Aufspielen]]. Startet direkt in der Demo mit Startoption `demo <index>` (Index im Katalog, Monsterkampf ist 5).
7. **Doku:** neue Seite unter `VR_Games_Vault/Spiele/<Name>.md` (Vorbild [[Monsterkampf]]), in [[Start]] verlinken, Lehren nachtragen, Logbuch.

## Cloud-Sitzung starten
Auf claude.ai/code mit dem Repo `YoussefTayachi/CardboardXR`, Zweig `main`. Die Sitzung liest `CLAUDE.md` und von dort diesen Vault. Grenzen der Cloud: kein Unity, kein Blender, kein iPhone. Sie kann Code und Tests schreiben, Skripte aus `Werkzeuge/` laufen lassen (Python), pushen und den Bau anstoßen. Figuren aus hy3d.tencent.ai und das Aufspielen laufen auf Youssefs PC.

Vorlage für den Auftrag:
> Lies `VR_Games_Vault/Start.md` und `VR_Games_Vault/Themen/Neues Spiel anlegen.md`. Baue ein neues Spiel als Demo `<Name>`: <Idee in 2 bis 3 Sätzen, was der Spieler tut, womit er steuert>. Halte dich an die Regeln dort (eigene Figuren, Deutsch, keine Gedankenstriche). Reine Logik mit Tests, Materialien im Setup. Push auf `main`, warte den Cloud-Bau ab und behebe Kompilierfehler, bis er grün ist. Schreib am Ende, was ungetestet ist, und trag das Spiel im Vault ein.

Für eine Verbesserung am Monsterkampf genauso, mit `VR_Games_Vault/Spiele/Monsterkampf.md` als Einstieg.
