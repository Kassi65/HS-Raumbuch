[English](README.md) · **Deutsch** · [Español](README.es.md) · [Français](README.fr.md)

# HS-Raumbuch

HS-Raumbuch ist ein kostenloses, quelloffenes Raumbuch für Bauvorhaben. Alle Angaben zu den Räumen stehen an einer Stelle, und das ganze Team arbeitet gleichzeitig im Browser daran: vom ersten Raumprogramm bis zur Abnahme auf der Baustelle.

<p>
  <img src="docs/screenshot-de-hell.png" alt="Raum mit Fachreitern in heller Darstellung" width="49%">
  <img src="docs/screenshot-de-dunkel.png" alt="Raumliste in dunkler Darstellung" width="49%">
</p>

## Wofür es gedacht ist

Der Schwerpunkt liegt auf **Entwurf, Ausführungsplanung und Baustelle**. HS-Raumbuch richtet sich an Architektur- und Ingenieurbüros, Fachplaner, Bauleitungen und Bauherren, die Raumdaten bisher in vielen Excel-Listen pflegen.

- **Entwurf:** Bedarf festlegen, Räume erzeugen, Flächen und Kostenrahmen im Blick behalten
- **Ausführungsplanung:** Aufbauten, Türen, Fenster und Technik je Raum beschreiben, Mengen und Kosten berechnen
- **Baustelle:** Stand und Termine verfolgen, Mängel erfassen, Gewerke abnehmen

Wartungstermine sind ebenfalls enthalten. Ein vollständiges System für die Gebäudebewirtschaftung ist HS-Raumbuch nicht.

## Stärken

- **Eine Quelle für alle.** Jede Angabe steht nur einmal. Mengen, Kosten und Berichte entstehen daraus und passen immer zusammen.
- **Echtes gemeinsames Arbeiten.** Änderungen anderer erscheinen sofort. Bei gleichzeitigen Änderungen wählst du, was gilt; nichts wird still überschrieben.
- **Deine Daten bleiben bei dir.** Das Programm läuft auf einem eigenen Windows-Rechner im Netz, ohne Cloud, ohne Abo und ohne Begrenzung der Nutzerzahl.
- **Schnell eingerichtet.** Ein Installationsprogramm genügt. Datenbankserver, IIS oder .NET sind nicht nötig, die Arbeitsplätze brauchen nur einen Browser.
- **Nachvollziehbar.** Der Verlauf zeigt, wer wann was geändert hat, mit altem und neuem Wert.
- **Viersprachig und barrierearm.** Deutsch, Englisch, Spanisch und Französisch, jeder in seiner Sprache am selben Projekt. Vollständig per Tastatur bedienbar, mit heller, dunkler und Kontrastdarstellung.

## Funktionen

**Räume und Bauteile**
- Projekt → Gebäude → Geschoss → Bereich → Raum, mit Suche und Raumbaum
- Architektur, Wände, Fenster mit Sonnenschutz, Türen mit Zutrittskontrolle, Boden- und Deckenaufbauten mit Farben
- Heizung, Kühlung, Lüftung, Heizkörper, Sanitärobjekte, Medienanschlüsse, Entwässerung
- Leuchten, Elektro- und Datenanschlüsse, Brandmelder
- Brand-, Schall- und Wärmeschutz, Barrierefreiheit, Hygiene, Trinkwasser
- Möbel, Geräte und Laborausstattung
- Volumen, Wandflächen, Sockelleisten und Luftmengen werden immer berechnet
- Räume duplizieren, Werte aus anderen Räumen übernehmen, Pläne und Fotos anhängen

**Bedarf und Kosten**
- Raumtypen mit Anforderungen, Soll-Ist-Vergleich, fehlende Räume auf Knopfdruck erzeugen
- Flächen nach DIN 277
- Kostenrahmen aus dem Bedarf und Kostenberechnung aus Mengen und Preisen, gegliedert nach DIN 276
- Zentrale Preisliste und eigene Preise je Projekt, Liste fehlender Preise
- Mengenliste je Gewerk für Excel als Grundlage für Leistungsverzeichnisse

**Entwicklung des Projekts**
- Planungsstände festhalten und vergleichen, mit Diagramm und Unterschieden bei Mengen und Kosten
- Alle Änderungen für beliebige Zeiträume, nach Person und Art gefiltert

**Baustelle**
- Stand je Raum und Gewerk, Termine als Balkenplan, Anzeige des Verzugs
- Checklisten, Mängel mit Fotos, Fristen und Firmen, auch auf dem Tablet
- Abnahme mit Protokoll und Unterschriftsfeldern, Checkliste auch zum Ausdrucken

**Wartung**
- Wartungs- und Spültermine nach Fälligkeit, gesammelt als erledigt melden

**Listen, Import und Ausgabe**
- Fachlisten über alle Räume mit Filter, Sortierung, gespeicherten Ansichten und Sammeländerung
- Import mit Vorschau: Excel-Vorlage, eigene Raumlisten (Excel, CSV), CAD-Pläne (DXF), Gebäudemodelle (IFC), Heizkörperdaten nach VDI 3805 Blatt 6
- Ausgabe: Raumblätter (PDF, Word), Massen, Merkmallisten, Sicherheitstechnik, Excel, CSV, JSON und IFC 4

**Verwaltung und Sicherheit**
- Rollen je Projekt: Lesen, Planung (je Fachbereich), Bauleitung, Verwaltung; eigenes Recht für Kosten
- Anpassbare Kataloge in vier Sprachen
- Verschlüsselte Verbindung mit selbst erzeugtem oder eigenem Zertifikat
- Tägliche Sicherung und Sicherung vor jedem Update

## Grenzen

- DWG-Dateien vorher als DXF speichern, alte `.xls`-Dateien als `.xlsx`
- Keine 3D-Ansicht; die IFC-Ausgabe enthält Räume, Türen und Fenster mit Merkmalen und Mengen, aber keine Geometrie
- Keine GAEB-Dateien
- Die Arbeit braucht eine Verbindung zum Server
- Die Gliederung ist an VDI 6070, DIN 276 und DIN 277 *orientiert*. Eine Übereinstimmung ist nicht geprüft und wird nicht zugesagt.

## Handbuch

Das Handbuch erklärt Installation, Zertifikat und alle Masken: **[Manual.de.pdf](docs/Manual.de.pdf)**. Es ist auch im Programm eingebaut, der Knopf **?** öffnet das Kapitel zur aktuellen Seite.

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
