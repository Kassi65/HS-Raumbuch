HS-Raumbuch 1.11.1
==================
HubeSoft – MIT-Lizenz – https://hubesoft.de

Raumdaten für Entwurf, Ausführungsplanung und Baustelle: ein zentrales
Raumbuch für das ganze Team, bedient im Browser.

Das ausführliche Handbuch liegt als Manual.de.pdf neben dieser Datei. Im
Programm öffnet es der Knopf „?“.

Installation
------------
Voraussetzung: Windows 10/11 oder Windows Server ab 2019 (64 Bit) auf EINEM
Rechner im Netz (dem „Server“). Er muss eingeschaltet sein, solange
gearbeitet wird. Die Arbeitsplätze brauchen nur einen aktuellen Browser.

1. HS-Raumbuch_Setup.exe auf dem Server starten (Administratorrechte nötig).
   Es richtet den Windows-Dienst „HS-Raumbuch“ ein und auf Wunsch die
   Firewallregel für private und Domänennetze.
2. Auf dem Server https://localhost:5443 öffnen und das Administratorkonto
   anlegen. Dieser erste Schritt geht zur Sicherheit nur am Server selbst.
3. Unter „Benutzer“ die Konten für alle anderen anlegen. Sie öffnen
   https://<Servername>:5443

Windows SmartScreen: Programm und Installationsprogramm sind nicht digital
signiert. Windows kann daher „Der Computer wurde durch Windows geschützt“
melden. Starten über „Weitere Informationen“ > „Trotzdem ausführen“.

Zertifikatswarnung im Browser
-----------------------------
Die Verbindung ist verschlüsselt. Das Zertifikat dafür erzeugt das Programm
selbst, deshalb kennen Browser es nicht und warnen. Es gibt zwei Wege. Das
Handbuch beschreibt sie Schritt für Schritt, auch für Tablets und Firmennetze.

- Zertifikat eintragen: https.cer aus dem Datenordner auf jeden Arbeitsplatz
  kopieren und dort als Administrator ausführen:
    certutil -addstore Root https.cer
  Nur mit der Datei vom eigenen Server machen.
- Eigenes Zertifikat verwenden: in settings.json die PFX-Datei unter
  „Certificate“ und ihr Passwort unter „CertificatePassword“ eintragen. Das
  Dienstkonto muss die Datei lesen dürfen.

Bekommt der Server einen neuen Namen oder eine neue Adresse, https.pfx
löschen und den Dienst neu starten. Dann entsteht ein neues Zertifikat. Vor
dem Ablauf (nach gut zwei Jahren) wird es ebenfalls erneuert; https.cer dann
erneut eintragen.

Daten und Einstellungen
-----------------------
Datenordner: C:\ProgramData\HubeSoft\HS-Raumbuch
Öffnen dürfen ihn nur Administratoren und der Dienst.

  raumbuch.db      Datenbank. Muss auf einer lokalen Platte liegen, nicht auf
                   einer Netzwerkfreigabe.
  backup\          Tägliche Sicherungen
  modelle\         Gebäudemodelle für die Modellansicht, nicht in der
                   Sicherung enthalten
  settings.json    Port, Zertifikat, Uhrzeit und Anzahl der Sicherungen
                   (BackupHour, BackupKeep), anderer Sicherungsordner
                   (BackupFolder; das Konto „NT SERVICE\HS-Raumbuch“ braucht
                   dort Schreibrechte)

Änderungen an settings.json gelten nach einem Neustart des Dienstes. Mit dem
Port ändern sich auch die Adresse und die Verknüpfungen.
Die Sicherungen liegen auf derselben Platte. Kopiere sie regelmäßig auf ein
anderes Gerät.

Befehlszeile
------------
In einer Eingabeaufforderung als Administrator, im Programmordner:

  HS-Raumbuch.exe /backup            Jetzt sichern
  HS-Raumbuch.exe /restore:DATEI     Sicherung zurückspielen. Vorher den
                                     Dienst anhalten (net stop HS-Raumbuch),
                                     danach starten (net start HS-Raumbuch).
  HS-Raumbuch.exe /reset-admin       Neues Passwort für den Administrator
  HS-Raumbuch.exe /help              Alle Parameter

Ohne Installation ausprobieren
------------------------------
ZIP-Datei entpacken und in einer Eingabeaufforderung starten:
  HS-Raumbuch.exe /data:C:\Ordner /demo
Dabei entsteht ein Beispielprojekt. Adresse, Benutzername und Passwort
stehen im Fenster. Strg+C beendet das Programm.

Hinweise
--------
- Sprache und Darstellung (hell, dunkel, wie System) stellst du oben rechts
  ein.
- Die Gliederung der Ausgabe ist an VDI 6070 orientiert. Eine Übereinstimmung
  mit der Richtlinie ist nicht geprüft und wird nicht zugesagt.
- Die IFC-Datei enthält Räume mit Raumtyp, Soll, Ausstattung, Merkmalen und
  Mengen. 3D-Geometrie haben nur Räume, die aus einem IFC-Modell eingelesen wurden.
- Beim Deinstallieren bleibt der Datenordner erhalten.

Lizenz
------
HS-Raumbuch: MIT-Lizenz, Copyright (c) 2026 HubeSoft (siehe LICENSE.txt).
Enthaltene Bausteine: siehe THIRD-PARTY-NOTICES.txt.

Versionen
---------
1.11.1 Verbessert: Bilder in Anhängen werden am Inhalt erkannt statt an der
       Typangabe des Browsers. Dateien, die sich nur als Bild ausgeben, werden
       nicht mehr angezeigt, sondern nur zum Herunterladen angeboten.
1.11.0 Neu: Raumeinheiten fassen Räume über mehrere Geschosse zusammen, etwa
       Treppenhäuser, Schächte und Atrien. Anforderungen, Rauchableitung und
       gemeinsame Ausstattung stehen einmal an der Einheit, Flächen und
       Bauteile weiter am Raum. Auch in Listen, Excel, JSON und IFC.
       Neu: Brandschutz als Anforderung im Soll-Ist-Vergleich.
1.10.0 Neu: Die Modellansicht zeigt Türen und Fenster, die im Raumbuch
       stehen, aber im IFC-Modell fehlen: hervorgehoben, abschaltbar und als
       Liste mit dem Weg zum Raum.
       Behoben: Bei Räumen mit importiertem Umriss konnten in der
       3D-Ansicht gegenüberliegende Wände (N und S, O und W) vertauscht sein.
1.9.0  Neu: eigene Merkmale für Räume (Text, Zahl, Ja/Nein, Auswahl), je
       Projekt festgelegt. Mit Soll am Raumtyp, Fachbereich und frei
       wählbarem Namen in IFC-Dateien; auch in Listen, Excel und JSON.
       Behoben: Wer direkt nach dem Öffnen einer Seite tippte, konnte die
       erste Eingabe verlieren.
1.8.0  Neu: Modell mit Raumdaten herunterladen. Schreibt die Angaben des
       Raumbuchs an die Räume einer Kopie des IFC-Modells (IFC 2x3, 4, 4x3);
       Bauteile und Geometrie bleiben unverändert. Die Raumliste und JSON
       enthalten die GlobalId der Räume.
1.7.0  Neu: Referenzkennzeichen und Klassifizierungscode für Gebäude,
       Geschosse, Bereiche, Räume und Bauteile. Kennzeichen sind im ganzen
       Projekt eindeutig. Codes stehen in IFC-Dateien als
       Klassifikationsverweise.
1.6.0  Neu: Soll und Ist sind getrennt. Anforderungen sind erfüllt, weichen ab
       oder sind offen; Räume können ein eigenes Soll haben, Raumtypen auch
       Vorgaben zu Feuchte, Kühlung, Schallpegel und Nachhallzeit. Erzeugte
       Räume enthalten keine Sollwerte als Istwerte mehr. Früher erzeugte
       Räume bleiben unverändert, bitte prüfen.
       Neu: IFC-Dateien enthalten Raumtyp, Soll, Technik und Ausstattung.
       Geändert: Ja/Nein-Angaben kennen „nicht angegeben“. Beim Update wird
       jedes „Nein“ zu „nicht angegeben“. „Kühlung erforderlich“ und
       „Schallpegel höchstens“ stehen jetzt im Soll des Raums. Excel-Vorlagen
       bitte neu herunterladen.
       Behoben: Die Raumübersicht rechnet wieder mit Wänden, Heizkörpern,
       Leuchten und Anschlüssen.
1.5.2  Geändert: Mehrwertsteuer, Preisanpassung und Unvorhergesehenes eines
       Projekts können nur noch Administratoren ändern.
1.5.1  Neu: Mehrwertsteuer, Preisanpassung und Unvorhergesehenes lassen sich
       je Projekt direkt auf der Kostenseite ändern.
       Behoben: Nach dem Löschen des Beispielprojekts legt /demo es wieder an.
       Eine vorhandene zentrale Preisliste bleibt dabei unverändert.
1.5.0  Neu: Modellansicht. Zeigt das ganze Gebäude aus einer IFC-Datei im
       Browser; ein Klick auf einen Raum führt zu seinen Daten.
1.4.0  Neu: Räume aus einem IFC-Modell werden an ihrer Kennung erkannt, auch
       nach einer Umnummerierung, und mit 3D-Geometrie an ihrer Stelle im
       Modell wieder ausgegeben. Der IFC-Import liest mehr Arten von
       Geometrie und nennt, was nicht übernommen wurde.
1.3.0  Neu: Ausschreibung mit GAEB DA XML 3.3 und 3.4. Dateien X81, X82
       und X83 ausgeben, Angebote (X84) einlesen und Preise übernehmen.
1.2.0  Neu: 3D-Ansicht jedes Raums zum Drehen und Zoomen. Der Import aus DXF
       und IFC behält jetzt den Umriss; Fenster, Türen und Heizkörper haben
       ein Feld für ihre Lage in der Wand.
1.1.0  Neu: Bedarfsprogramm, Kosten, Vergleich von Planungsständen, Baustelle
       mit Terminen, Checklisten, Mängeln und Abnahme, Wartung, Rolle
       Bauleitung, Word-Ausgabe, LV-Mengenliste, Import eigener Listen, von
       DXF-Plänen und IFC-Modellen, Handbuch. Neue Zertifikate stammen von
       einem eigenen Aussteller; ein vorhandenes bleibt in Gebrauch.
1.0.0  Erste Version in Deutsch, Englisch, Spanisch und Französisch.
