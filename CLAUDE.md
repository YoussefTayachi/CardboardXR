# VR Games (CardboardXR-Fork von Youssef)

Youssefs Mixed-Reality-Spiele fürs iPhone in einer gedruckten Handy-VR-Brille. Jedes Spiel ist eine Demo in
CardboardXR unter `Assets/_Project/Demos/<Name>/`.

**Zuerst `VR_Games_Vault/Start.md` lesen**, dann die dort verlinkte Themenseite zur Aufgabe. Für ein neues Spiel:
`VR_Games_Vault/Themen/Neues Spiel anlegen.md`. Was schon schiefging: `VR_Games_Vault/Themen/Lehren.md`. Die
englische Projektanleitung `ADDING_A_DEMO.md` gilt zusätzlich (Demo-Vertrag, Designregeln).

## Kurz
- Unity 6000.6.8f1, URP, AR Foundation 6.7 (ARKit), Legacy-Animation für Figuren, Material-UI über `M3`/`WorldUi`.
- Bauen: GitHub Actions `iOS IPA` (`.github/workflows/ios-ipa.yml`). Start mit
  `gh workflow run ios-ipa.yml -R YoussefTayachi/CardboardXR --ref main`, läuft rund 25 bis 30 Minuten, Ergebnis
  als Artefakt `CardboardXR-ipa`. Push auf `main` mit Änderungen unter `Assets/`, `Packages/` oder
  `ProjectSettings/` startet den Bau von selbst.
- Aufspielen macht Youssef (oder Claude auf seinem PC) mit Sideloadly, siehe `VR_Games_Vault/Themen/Bauen und Aufspielen.md`.
- In einer Cloud-Sitzung gibt es kein Unity: Code schreiben, reine Logik in Tests fassen, pushen, Bau abwarten,
  Fehler im Bau-Log lesen (`gh run view --log-failed`). Nichts als getestet melden, was nur kompiliert.

## Regeln
- Deutsch in Kommentaren, Commits, UI und Doku. Keine Gedankenstriche.
- Keine bekannten Figuren oder Marken nachbauen (Pokémon, Naruto, Avatar). Eigene Designs, eigene Namen.
- Committen und pushen in einem Zug. Commits enden mit `Co-Authored-By`.
- Neue Erkenntnisse und Stolpersteine in `VR_Games_Vault/Themen/Lehren.md`, Arbeitsschritte ins Logbuch
  `VR_Games_Vault/Logbuch/<JJJJ-MM-TT>.md`, `VR_Games_Vault/Start.md` aktuell halten.
- Kernteile von CardboardXR (außerhalb des eigenen Demo-Ordners) nur ändern, wenn nötig, und dann im Logbuch
  begründen.
