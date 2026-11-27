---
kurz: Cloud-Bau der iPhone-App, IPA holen, mit Sideloadly aufspielen, am iPhone freigeben
stand: 2026-11-27
tags: [vrgames/thema]
---
# Bauen und Aufspielen

## 1. Cloud-Bau (GitHub Actions)
- Workflow `.github/workflows/ios-ipa.yml`: Job 1 exportiert mit Unity (game-ci, Linux) das Xcode-Projekt, Job 2 baut auf macOS eine **unsignierte** `.ipa`. Dauer rund 25 bis 30 Minuten.
- Start: `gh workflow run ios-ipa.yml -R YoussefTayachi/CardboardXR --ref main`. Läuft auch von selbst bei Push auf `main` mit Änderungen unter `Assets/`, `Packages/`, `ProjectSettings/`, und bei Tags `v1.2.3`.
- Warten: `gh run watch <id> -R YoussefTayachi/CardboardXR --exit-status`
- Holen: `gh run download <id> -R YoussefTayachi/CardboardXR -n CardboardXR-ipa -D <ordner>`
- Fehler lesen: `gh run view <id> -R YoussefTayachi/CardboardXR --log-failed`
- Secrets im Repo: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` (seit 26.11. gesetzt). Repo ist öffentlich, macOS-Minuten kosten nichts.
- Der Workflow entfernt `UnityRuntime.framework` aus der App, sonst scheitert Sideloadly (siehe [[Lehren]]).

## 2. Aufspielen mit Sideloadly (Windows-PC)
Auf dem PC installiert: iTunes (winget), **Apple Mobile Device Support** (aus `Downloads/iTunes64Setup.exe` mit `tar -xf ... AppleMobileDeviceSupport64.msi` entpackt und per `msiexec /i ... /qn` installiert, fehlte nach der winget-Installation), Sideloadly 0.72 (`AppData/Local/Sideloadly`).

**Kabel:** Der PC hat nur USB-A. Youssefs Kabel ist USB-C auf Lightning. Lösung: der ungenutzte **USB-A-auf-USB-C-Winkeladapter aus ROYOs Lager** (falsch bestellt für das Display). PC → Adapter → Kabel → iPhone.

Ablauf:
1. iPhone anstecken, entsperren, bei „Diesem Computer vertrauen?“ auf Vertrauen.
2. Sideloadly: Gerät erscheint als „iPhone von Youssef (26.5) … @USB“. IPA wählen (Dateidialog: Pfad tippen), Apple-ID `youtaybusiness@gmail.com` ist eingetragen, Passwort ist gespeichert.
3. Start, nach etwa 60 s steht „Done.“
4. Nur beim ersten Mal am iPhone: Einstellungen → Allgemein → VPN und Geräteverwaltung → Entwickler-App → Vertrauen. Einstellungen → Datenschutz und Sicherheit → Entwicklermodus an (Neustart).

Grenzen des kostenlosen Apple-Kontos: App läuft **7 Tage**, dann neu aufspielen. 10 App-IDs pro Woche (Stand 27.11.: 9 übrig).

**WLAN-Aufspielen:** In iTunes ist „Mit diesem iPhone über WLAN synchronisieren“ an und automatisches Synchronisieren aus. Sideloadly findet das iPhone im WLAN trotzdem noch nicht. Vermutung: Apples **Bonjour**-Dienst fehlt (im aktuellen iTunes-Paket nicht mehr enthalten). Offen.

## 3. Sitzungsprotokoll vom Handy
Die App schreibt `session.log` (und `session-previous.log` vom Lauf davor) in ihre Dokumente. Dateifreigabe ist an: **Dateien-App → Auf meinem iPhone → CardboardXR**. Youssef kann die Datei teilen. Darin stehen `[Kampf]`-Zeilen (Gesten, Treffer, Runden), `[Hands]`, `[Frames]` usw.

## 4. Sitzungsprotokoll per Kabel holen (ohne Youssef)
`pymobiledevice3` liegt in `C:/pmd` (eigene venv, kurzer Pfad wegen Windows-Pfadlänge). iPhone angesteckt und entsperrt:
```bash
MSYS_NO_PATHCONV=1 /c/pmd/Scripts/python -m pymobiledevice3 apps pull --documents com.brenpoly.cardboardxr.W88R4HF9W9 /Documents/session.log C:/q/log
```
Ohne `MSYS_NO_PATHCONV=1` macht Git Bash aus `/Documents` einen Windows-Pfad. Den ganzen Ordner (`/`) darf man nicht lesen, einzelne Dateien schon.

## Andere Wege (geprüft, nicht genommen)
- IPA per Link oder Netlify herunterladen: geht nicht, iOS installiert nur signierte Apps.
- TestFlight: sauberster Weg für Freunde (Link genügt), braucht Apple-Entwicklerkonto 99 € im Jahr. Für den Mehrspieler-Teil wieder ansehen.
- Fremde Signier-Dienste mit geleakten Zertifikaten: abgelehnt (Risiko, Sperren).
- SideStore: erneuert die App selbst über WLAN, braucht einmal eine Kopplungsdatei per Kabel. Gute Alternative, falls WLAN mit Sideloadly nicht klappt.
