[English](README.md) · **Deutsch** · [Español](README.es.md) · [Français](README.fr.md)

# HS-Raumbuch

Raumdaten für Entwurf, Ausführungsplanung und Baustelle: ein zentrales Raumbuch für das ganze Team, bedient im Browser.

<p>
  <img src="docs/screenshot-de-hell.png" alt="Raum mit Fachreitern in heller Darstellung" width="49%">
  <img src="docs/screenshot-de-dunkel.png" alt="Raumliste in dunkler Darstellung" width="49%">
</p>

## Funktionen

- Projekt → Gebäude → Geschoss → Bereich → Raum, mit Wänden, Fenstern, Türen, HLS, ELT/IT, Schutz und Hygiene sowie Ausstattung
- Mehrere arbeiten gleichzeitig. Ändern zwei denselben Datensatz, zeigt ein Dialog beide Fassungen; nichts wird still überschrieben
- Konten mit Rollen je Projekt: Lesen, Planung (je Fachbereich), Bauleitung, Verwaltung. Kosten haben ein eigenes Recht. Der Verlauf hält jede Änderung fest
- Volumen, Wandflächen, Sockelleisten und Luftwechsel werden immer berechnet, nie doppelt gespeichert
- Bedarfsprogramm: Raumtypen mit Anforderungen, Soll-Ist-Vergleich, fehlende Räume auf Knopfdruck erzeugen
- Kosten, gegliedert nach DIN 276: Kostenrahmen aus dem Bedarf, Kostenberechnung aus Mengen und Preisen, LV-Mengenliste für Excel
- Planungsstände festhalten und vergleichen, Änderungen für beliebige Zeiträume
- Baustelle: Stand und Termine je Raum und Gewerk, Checklisten, Mängel mit Fotos, Abnahmeprotokoll
- Wartungs- und Spültermine nach Fälligkeit
- Fachlisten mit Filter, Sortierung, gespeicherten Ansichten und Sammeländerung
- Ausgabe nach Excel, Word, PDF, CSV, JSON und IFC 4 (Räume mit Merkmalen und Mengen, ohne 3D-Geometrie)
- Import mit Vorschau: Excel-Vorlage, eigene Raumlisten (Excel, CSV), Räume aus CAD-Plänen (DXF) und Gebäudemodellen (IFC) sowie Heizkörperdaten nach VDI 3805 Blatt 6
- Oberfläche und Installationsprogramm in Deutsch, Englisch, Spanisch und Französisch; helle, dunkle und Kontrastdarstellung; vollständig per Tastatur bedienbar
- Die Daten bleiben auf dem eigenen Server in einer SQLite-Datenbank, mit täglicher Sicherung

Die Gliederung der Ausgabe ist an VDI 6070 *orientiert*. Eine Übereinstimmung mit der Richtlinie ist nicht geprüft und wird nicht zugesagt.

## Handbuch

Das Bedienhandbuch ist eingebaut: Der Knopf **?** öffnet das Kapitel zur aktuellen Seite. Es erklärt Installation, Zertifikat und alle Masken. Als Datei liegt es unter [docs/Manual.de.html](docs/Manual.de.html) (herunterladen und im Browser öffnen) und im Programmordner.

## Installation

Voraussetzung: Windows 10/11 oder Windows Server ab 2019 (64 Bit) auf **einem** Rechner im Netz. Die übrigen Arbeitsplätze brauchen nur einen aktuellen Browser.

| Datei | Beschreibung |
|---|---|
| `HS-Raumbuch_Setup.exe` | Installationsprogramm (empfohlen). Richtet einen Windows-Dienst und auf Wunsch die Firewallregel ein. Braucht Administratorrechte. |
| `HS-Raumbuch.zip` | Portable Version zum Ausprobieren: entpacken und `HS-Raumbuch.exe /data:C:\Ordner /demo` starten. Dabei entsteht ein Beispielprojekt; das Passwort steht im Fenster. |

Nach der Installation auf dem Server <https://localhost:5443> öffnen und das Administratorkonto anlegen. Alle anderen nutzen danach `https://<Servername>:5443`.

> **Zertifikatswarnung:** Das Programm erzeugt ein eigenes Zertifikat, das Browser nicht kennen. Das Handbuch erklärt vier Wege, die Warnung zu beseitigen, vom Eintragen auf den Geräten bis zum gekauften Zertifikat. Die Kurzfassung steht in der [ReadMe](ReadMe.de.txt).
>
> **Hinweis zu SmartScreen:** Programm und Setup sind nicht digital signiert. Windows meldet eventuell „Der Computer wurde durch Windows geschützt“. Starten über *Weitere Informationen › Trotzdem ausführen*.

## Selbst bauen

Benötigt: [.NET SDK 10](https://dotnet.microsoft.com/download) und für das Setup [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`). Die Tests verwenden Microsoft Edge.

```powershell
.\build.ps1        # Tests, Programm, ZIP und Setup → dist\
```

## Lizenz

HS-Raumbuch steht unter der [MIT-Lizenz](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de). Lizenzen der enthaltenen Bausteine: [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
