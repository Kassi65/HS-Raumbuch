# HS-Raumbuch – Bedienhandbuch

HS-Raumbuch sammelt alle Angaben zu den Räumen eines Bauvorhabens an einer Stelle: von der Bedarfsplanung über Entwurf und Ausführungsplanung bis zur Abnahme auf der Baustelle. Alle Beteiligten arbeiten gleichzeitig im Browser mit denselben Daten.

Das Handbuch hat drei Teile: **Einrichten** (für die Person, die den Server betreut), **Bedienen** (für alle) und **Verwalten** (für Administratoren). Der Knopf **?** oben im Programm öffnet das Kapitel zur Seite, die du gerade siehst.

## Installation {#installation}

### Voraussetzungen {#voraussetzungen}

- **Ein Rechner als Server** mit Windows 10, Windows 11 oder Windows Server ab 2019 (64 Bit). Er muss laufen, solange gearbeitet wird. Weitere Programme wie .NET oder eine Datenbank sind nicht nötig.
- **Arbeitsplätze und Tablets** brauchen nur einen aktuellen Browser (Edge, Chrome, Firefox oder Safari) und eine Verbindung zum Server.
- Für die Installation brauchst du auf dem Server **Administratorrechte**.

> HS-Raumbuch ist für das eigene Netz gedacht. Gib den Port nicht im Internet frei. Für den Zugriff von außen, etwa von der Baustelle, eignet sich ein VPN.

### Installationsprogramm ausführen {#setup}

1. Starte `HS-Raumbuch_Setup.exe` auf dem Server. Das Programm ist nicht digital signiert. Meldet Windows „Der Computer wurde durch Windows geschützt“, wähle **Weitere Informationen** und dann **Trotzdem ausführen**.
2. Wähle die Sprache und bestätige die Lizenz und den Programmordner.
3. Lass die Aufgabe **Zugriff von anderen Rechnern im Netz erlauben** angehakt. Sie legt eine Regel in der Windows-Firewall an, und zwar für private Netze und Domänennetze. In einem Netz, das Windows als „öffentlich“ führt, bleibt der Zugriff gesperrt.
4. Am Ende öffnet sich die Seite `https://localhost:5443`. Die Zertifikatswarnung ist beim ersten Mal normal, siehe [Zertifikat](#zertifikat).

Das Setup richtet den Windows-Dienst „HS-Raumbuch“ ein. Er startet mit dem Rechner, auch ohne dass sich jemand anmeldet.

Ohne Rückfragen installierst du so:

```
HS-Raumbuch_Setup.exe /VERYSILENT /LANG=de /TASKS="firewall"
```

### Erster Start {#ersteinrichtung}

1. Öffne auf dem Server `https://localhost:5443`. Diese **{{U_Einrichtung}}** geht aus Sicherheitsgründen nur direkt am Server.
2. Gib Anzeigename, Benutzername und Passwort für das erste Administratorkonto ein. Das Passwort braucht mindestens 10 Zeichen.
3. Lege unter **{{U_Benutzer}}** Konten für alle anderen an, siehe [Benutzer](#benutzer).
4. Gib die Adresse weiter: `https://<Servername>:5443`. Den Servernamen zeigt Windows unter **Einstellungen › System › Info**.

### Ohne Installation ausprobieren {#ausprobieren}

Entpacke `HS-Raumbuch.zip` und starte in einer Eingabeaufforderung:

```
HS-Raumbuch.exe /data:C:\RaumbuchTest /demo
```

Es entsteht ein Beispielprojekt mit erfundenen Daten. Adresse, Benutzername und Passwort stehen im Fenster. **Strg+C** beendet das Programm.

### Datenordner und Einstellungen {#datenordner}

Alle Daten liegen in `C:\ProgramData\HubeSoft\HS-Raumbuch`. Nur Administratoren und der Dienst dürfen den Ordner öffnen.

| Datei | Inhalt |
|---|---|
| `raumbuch.db` | Datenbank. Sie muss auf einer lokalen Platte liegen, nicht auf einer Netzwerkfreigabe. |
| `backup\` | tägliche Sicherungen |
| `modelle\` | Gebäudemodelle für die [Modellansicht](#modell) |
| `settings.json` | Einstellungen, siehe unten |
| `https.pfx`, `https.cer` | selbst erzeugtes Zertifikat, siehe [Zertifikat](#zertifikat) |

In `settings.json` stehen:

| Name | Bedeutung | Vorgabe |
|---|---|---|
| `Port` | Port der Webseite. Mit 443 entfällt die Zahl in der Adresse. Vorher prüfen, ob ihn schon ein anderes Programm belegt. | 5443 |
| `Certificate` | eigenes Zertifikat (PFX-Datei) | leer |
| `CertificatePassword` | Passwort dieser Datei | leer |
| `BackupHour` | Stunde der täglichen Sicherung | 2 |
| `BackupKeep` | Anzahl der aufbewahrten Sicherungen | 14 |
| `BackupFolder` | anderer Ordner für Sicherungen. Das Konto `NT SERVICE\HS-Raumbuch` braucht dort Schreibrechte. | leer |

Bearbeite die Datei mit einem Editor, den du **als Administrator** startest. Backslashes in Pfaden werden verdoppelt: `"D:\\Sicherung"`. Änderungen gelten nach einem Neustart des Dienstes:

```
net stop HS-Raumbuch
net start HS-Raumbuch
```

Änderst du den Port, passe auch die Verknüpfungen im Startmenü und auf dem Desktop an.

### Sichern und zurückspielen {#sicherung}

Das Programm sichert die Datenbank jede Nacht und vor jeder Aktualisierung. Sofort sichern kannst du unter **{{U_Benutzer}}** mit **{{U_JetztSichern}}**.

> Die Sicherungen liegen zunächst auf derselben Platte wie die Daten. Kopiere sie regelmäßig auf ein anderes Gerät oder trage bei `BackupFolder` eine zweite Platte ein.

Die Gebäudemodelle im Ordner `modelle\` sind nicht in der Sicherung enthalten. Hebe die IFC-Dateien auf, dann kannst du sie jederzeit neu ablegen. Raumdaten sind davon nicht betroffen.

So spielst du eine Sicherung zurück. Starte dazu eine Eingabeaufforderung als Administrator:

```
cd "C:\Program Files\HubeSoft\HS-Raumbuch"
net stop HS-Raumbuch
HS-Raumbuch.exe /restore:"C:\ProgramData\HubeSoft\HS-Raumbuch\backup\DATEI.db"
net start HS-Raumbuch
```

Der bisherige Stand wird vorher selbst gesichert.

### Aktualisieren und entfernen {#aktualisieren}

**Aktualisieren:** Starte das neue Installationsprogramm auf dem Server. Es hält den Dienst an, ersetzt das Programm und startet ihn wieder. Daten und Einstellungen bleiben erhalten. Wähle eine Zeit, in der niemand arbeitet.

**Von einer Version vor 1.6.0:** Ein „Nein“ war früher nicht von „nicht angegeben“ zu unterscheiden. Beim Aktualisieren wird deshalb jedes „Nein“ zu „nicht angegeben“, jedes „Ja“ bleibt. „Kühlung erforderlich“ und „Schallpegel höchstens“ stehen danach im eigenen Soll des Raums (Reiter Architektur). Vorher heruntergeladene Excel-Vorlagen lade bitte neu herunter. Räume, die eine frühere Version aus dem Bedarf erzeugt hat, enthalten weiterhin Sollwerte als Istwerte. Das Programm kann sie nicht von geplanten Werten unterscheiden, prüfe sie bitte selbst.

**Entfernen:** unter **Einstellungen › Apps**. Der Datenordner bleibt bestehen, bis du ihn selbst löschst.

### Befehlszeile {#befehlszeile}

| Parameter | Wirkung |
|---|---|
| `/port:5443` | Port für HTTPS |
| `/data:ORDNER` | anderer Datenordner |
| `/lang:de` | Vorgabesprache: `de`, `en`, `es` oder `fr` |
| `/demo` | Beispielprojekt anlegen, wenn es noch kein Projekt gibt |
| `/backup` oder `/backup:ORDNER` | Datenbank sichern und beenden |
| `/restore:DATEI` | Sicherung zurückspielen, Dienst vorher anhalten |
| `/reset-admin` oder `/reset-admin:NAME` | neues Passwort für ein Administratorkonto |
| `/version`, `/help` | Version oder Hilfe anzeigen |

## Zertifikat für die Webseite {#zertifikat}

### Worum es geht {#zertifikat-grundlagen}

Der Browser spricht mit dem Server nur verschlüsselt (HTTPS). Das Zertifikat belegt dabei, dass wirklich dein Server antwortet. Der Browser warnt, solange er den Aussteller des Zertifikats nicht kennt. Die Verbindung ist auch dann verschlüsselt, aber die Warnung stört, und niemand kann eine echte Gefahr von ihr unterscheiden. Richte das Zertifikat deshalb gleich zu Beginn ein.

| Weg | Geeignet für | Aufwand |
|---|---|---|
| **A** – selbst erzeugtes Zertifikat eintragen | kleine Büros, wenige Geräte | einmal je Gerät, nach gut zwei Jahren erneut |
| **B** – selbst signiertes Zertifikat mit eigenem Namen | wie A, wenn der Server unter einem anderen Namen erreichbar sein soll | wie A, dazu einmal PowerShell |
| **C** – Zertifizierungsstelle der Firma | Firmen mit Windows-Domäne | nur am Server, die Arbeitsplätze vertrauen ihr schon |
| **D** – Zertifikat einer öffentlichen Stelle | Firmen mit eigener Internet-Domain | nur am Server, jährlich oder öfter erneuern |

### Weg A: Selbst erzeugtes Zertifikat eintragen {#zertifikat-selbst}

Beim ersten Start erzeugt HS-Raumbuch selbst ein Zertifikat. Es gilt für den Rechnernamen, für `localhost` und für die IP-Adressen, die der Server in diesem Moment hat. Es fehlt nur noch, dass die Geräte ihm vertrauen.

**1. Datei besorgen.** Am sichersten kopierst du `https.cer` aus dem Datenordner des Servers, etwa per USB-Stick. Einfacher ist der Download unter `https://<Servername>:5443/zertifikat`. Vergleiche dann vor dem Eintragen den Fingerabdruck (SHA-256) mit dem, den Administratoren unter **{{U_Benutzer}}** im Abschnitt **{{U_Zertifikat}}** sehen. Unter Windows zeigt ihn dieser Befehl:

```
certutil -hashfile HS-Raumbuch.cer SHA256
```

**2. Auf dem Gerät eintragen.**

| Gerät | So geht es |
|---|---|
| Windows, einzelner Rechner | Eingabeaufforderung als Administrator: `certutil -addstore Root HS-Raumbuch.cer`. Danach den Browser ganz schließen und neu öffnen. |
| Windows, viele Rechner in der Domäne | Gruppenrichtlinie: **Computerkonfiguration › Richtlinien › Windows-Einstellungen › Sicherheitseinstellungen › Richtlinien für öffentliche Schlüssel › Vertrauenswürdige Stammzertifizierungsstellen › Importieren** |
| Firefox | Aktuelle Fassungen übernehmen die Einträge von Windows und macOS. Falls nicht: `about:config` öffnen und `security.enterprise_roots.enabled` auf `true` setzen. |
| macOS | Datei doppelklicken und im Schlüsselbund **System** ablegen. Dann den Eintrag öffnen und unter **Vertrauen** die Einstellung **Immer vertrauen** wählen. |
| iPhone, iPad | Datei in Safari laden und das Profil unter **Einstellungen › Allgemein › VPN und Geräteverwaltung** installieren. Danach unter **Einstellungen › Allgemein › Info › Zertifikatsvertrauenseinstellungen** einschalten. Ohne diesen zweiten Schritt bleibt die Warnung. |
| Android | In den Einstellungen nach „CA-Zertifikat“ suchen und die Datei installieren. Der Weg dorthin heißt je nach Hersteller anders. Android weist danach darauf hin, dass das Netzwerk überwacht werden könnte. Das ist bei selbst eingetragenen Zertifikaten üblich. |

**3. Prüfen.** Öffne `https://<Servername>:5443`. Die Warnung ist verschwunden. Benutze dabei den Rechnernamen, nicht einen anderen Namen, den das Zertifikat nicht enthält.

> Trage nur die Datei deines eigenen Servers ein. Wer dir ein fremdes Zertifikat unterschiebt, könnte deine Verbindungen mitlesen. Der geheime Schlüssel, mit dem dieses Zertifikat ausgestellt wurde, wird sofort verworfen. Niemand kann damit weitere Zertifikate ausstellen.

**Neues Zertifikat nötig?** Hat der Server einen neuen Namen oder eine neue Adresse, halte den Dienst an, lösche `https.pfx` und starte ihn wieder. Rund 30 Tage vor dem Ablauf (nach gut zwei Jahren) entsteht beim Start des Dienstes selbst ein neues. In beiden Fällen trägst du `https.cer` auf den Geräten erneut ein.

### Weg B: Selbst signiertes Zertifikat mit eigenem Namen {#zertifikat-powershell}

Soll der Server zum Beispiel unter `raumbuch.firma.local` erreichbar sein, muss dieser Name im Zertifikat stehen. Lege zuerst im DNS deines Netzes einen Eintrag an, der auf den Server zeigt. Öffne dann auf dem Server die Windows PowerShell und passe die ersten drei Zeilen an:

```powershell
$namen = 'raumbuch.firma.local', 'SERVER01'
$aussteller = 'Firma Raumbuch CA'
$ordner = "$env:USERPROFILE\Desktop"

$ca = New-SelfSignedCertificate -Type Custom -Subject "CN=$aussteller" -KeyUsage CertSign, CRLSign -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddYears(5) -TextExtension '2.5.29.19={critical}{text}ca=true&pathlength=0' -CertStoreLocation Cert:\CurrentUser\My
$web = New-SelfSignedCertificate -Subject "CN=$($namen[0])" -DnsName $namen -Signer $ca -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddDays(820) -CertStoreLocation Cert:\CurrentUser\My
$passwort = Read-Host 'Passwort für die PFX-Datei' -AsSecureString
Export-PfxCertificate -Cert $web -FilePath "$ordner\raumbuch.pfx" -Password $passwort -ChainOption EndEntityCertOnly
Export-Certificate -Cert $ca -FilePath "$ordner\raumbuch-ca.cer"
```

- `raumbuch.pfx` bindest du am Server ein, siehe [Zertifikat einbinden](#zertifikat-einbinden).
- `raumbuch-ca.cer` trägst du auf den Geräten ein, wie bei Weg A.

Läuft das Zertifikat ab, stellst du mit dem noch vorhandenen Aussteller ein neues aus. Ersetze dafür die Zeile mit `$ca =` durch `$ca = Get-ChildItem Cert:\CurrentUser\My | Where-Object Subject -eq "CN=$aussteller"`. Die Geräte brauchen dann keine Änderung. Den Aussteller mit seinem Schlüssel findest du auf dem Server in `certmgr.msc` unter **Eigene Zertifikate**. Schütze dieses Windows-Konto gut: Wer den Schlüssel hat, kann Zertifikate ausstellen, denen deine Geräte vertrauen.

### Weg C: Zertifizierungsstelle der Firma {#zertifikat-firma}

Betreibt deine Firma Active-Directory-Zertifikatdienste, beantrage dort ein Webserver-Zertifikat. Es braucht den Verwendungszweck „Serverauthentifizierung“, alle Namen des Servers als „alternative Antragstellernamen“ (DNS) und einen exportierbaren Schlüssel. Exportiere es als PFX-Datei mit der Option **Wenn möglich, alle Zertifikate im Zertifizierungspfad einbeziehen**. Danach bindest du es ein, siehe unten. Rechner in der Domäne vertrauen der Stelle schon, private Tablets meist nicht.

### Weg D: Zertifikat einer öffentlichen Stelle {#zertifikat-gekauft}

Öffentliche Stellen stellen nur Zertifikate für Namen aus, die dir im Internet gehören, etwa `raumbuch.meinefirma.de`. Für `SERVER01`, `raumbuch.firma.local` oder interne IP-Adressen gibt es keine.

1. Lege im DNS den Namen an und lass ihn auf die **interne** Adresse des Servers zeigen. Der Server muss dafür nicht aus dem Internet erreichbar sein.
2. Beantrage das Zertifikat bei deinem Anbieter und weise die Domain über einen DNS-Eintrag nach. Auch kostenlose Stellen wie Let’s Encrypt bieten das an.
3. Du bekommst entweder eine PFX-Datei oder mehrere Textdateien (`.crt`, `.key`, `.pem`). Textdateien fasst du mit OpenSSL zusammen, das zum Beispiel in „Git für Windows“ enthalten ist:

```
openssl pkcs12 -export -inkey server.key -in server.crt -certfile kette.crt -out raumbuch.pfx
```

`kette.crt` enthält die Zwischenzertifikate des Anbieters. Lass sie nicht weg, sonst warnen manche Geräte trotzdem.

### Zertifikat einbinden {#zertifikat-einbinden}

Das gilt für die Wege B, C und D:

1. Kopiere die PFX-Datei in den Datenordner `C:\ProgramData\HubeSoft\HS-Raumbuch`. Dort hat der Dienst Leserechte, andere Benutzer nicht.
2. Trage Datei und Passwort in `settings.json` ein. Ein Dateiname ohne Pfad bezieht sich auf den Datenordner.

```json
{
  "Port": 5443,
  "Certificate": "raumbuch.pfx",
  "CertificatePassword": "dein Passwort"
}
```

3. Starte den Dienst neu: `net stop HS-Raumbuch`, dann `net start HS-Raumbuch`.
4. Prüfe unter **{{U_Benutzer}}** im Abschnitt **{{U_Zertifikat}}**, ob Name und Ablaufdatum stimmen.

Zum **Erneuern** ersetzt du die PFX-Datei und startest den Dienst neu. HS-Raumbuch verlängert eigene Zertifikate nicht selbst. Notiere dir den Ablauf; 30 Tage vorher erscheint unter **{{U_Benutzer}}** ein Hinweis.

### Wenn es nicht klappt {#zertifikat-probleme}

| Meldung | Ursache und Abhilfe |
|---|---|
| Der Dienst startet nicht | Öffne die Windows-Ereignisanzeige, **Windows-Protokolle › Anwendung**, Quelle „HS-Raumbuch“. Dort steht der Grund: falsches Passwort, fehlende Datei, fehlende Leserechte oder eine Datei ohne privaten Schlüssel. |
| `NET::ERR_CERT_AUTHORITY_INVALID` | Das Gerät kennt den Aussteller nicht. Trage das Zertifikat ein (Weg A) und starte den Browser neu. |
| `NET::ERR_CERT_COMMON_NAME_INVALID` | Der Name in der Adresszeile steht nicht im Zertifikat. Benutze den richtigen Namen oder erstelle ein passendes Zertifikat. |
| `NET::ERR_CERT_DATE_INVALID` | Das Zertifikat ist abgelaufen, oder die Uhr des Geräts geht falsch. |
| Warnung nur auf dem Tablet | iPhone, iPad: Vertrauenseinstellung einschalten. Android: als CA-Zertifikat installieren. Bei Weg D fehlt meist das Zwischenzertifikat. |
| Seite nicht erreichbar | Das liegt nicht am Zertifikat. Prüfe Dienst, Firewall, Netzprofil („privat“ statt „öffentlich“) und den Namen. Beachte `https://` am Anfang. |

## Grundlagen der Bedienung {#grundlagen}

### Anmelden {#anmelden}

![Anmeldeseite mit Benutzername und Passwort](bild:anmelden)

Gib Benutzername und Passwort ein. Nach fünf falschen Versuchen ist das Konto 15 Minuten gesperrt. Dein Passwort änderst du, indem du oben rechts auf deinen Namen klickst. Sprache und Darstellung (hell, dunkel, wie System) wählst du daneben. Beides gilt nur für dich in diesem Browser.

Unter **online** siehst du, wer gerade angemeldet ist und welchen Raum er geöffnet hat.

### Speichern und gleichzeitig arbeiten {#speichern}

- **{{U_Speichern}}** wird aktiv, sobald du etwas geändert hast. Beim Verlassen einer Seite mit ungespeicherten Eingaben fragt das Programm nach.
- Speichert jemand anderes, siehst du den neuen Stand sofort.
- Habt ihr denselben Datensatz gleichzeitig geändert, erscheint der Dialog **{{U_Konflikt}}** mit beiden Fassungen. Du wählst je Feld, was gelten soll. Nichts wird still überschrieben.
- Jede Änderung steht im Verlauf: wer, wann, vorher, nachher.

### Tabellen und Dialoge {#tabellen}

In allen Tabellen legst du mit dem Knopf **+** einen Eintrag an. **{{U_Bearbeiten}}** öffnet das Formular, das Symbol mit zwei Blättern kopiert einen Eintrag, das Kreuz löscht ihn nach Rückfrage. Die Rückfrage nennt alles, was mit gelöscht wird. Felder mit Stern sind Pflicht.

Bei Ja/Nein-Angaben bedeutet der Strich „nicht angegeben“. Wähle **{{A_Nein}}** nur, wenn es wirklich nicht vorgesehen ist.

Alles lässt sich mit der Tastatur bedienen: Tabulator zum nächsten Feld, Pfeiltasten zwischen den Reitern, Esc schließt Dialoge.

### Rollen {#rollen}

Was du siehst und ändern darfst, hängt von deiner Rolle im Projekt ab:

| Rolle | Darf |
|---|---|
| **{{E_Rolle_Lesen}}** | alles ansehen und ausgeben, nichts ändern |
| **{{E_Rolle_Planung}}** | Daten der eigenen Fachbereiche ändern: Architektur, HLS, ELT/IT, Labor/Ausstattung |
| **{{E_Rolle_Bauleitung}}** | Stand, Checklisten, Mängel und Abnahmen bearbeiten, keine Planungsdaten |
| **{{E_Rolle_Verwaltung}}** | alles im Projekt, außer den [Prozentsätzen für die Kosten](#kosten-sichten) |

Preise und Kosten sieht nur, wer den Haken **{{U_KostenSehen}}** hat, und die Verwaltung.

## Projekt und Räume {#projekte}

### Projekte {#projekt}

![Projektseite mit Projektbaum links und Angaben rechts](bild:projekt)

Die Startseite zeigt alle Projekte, für die du Rechte hast. Administratoren legen mit **{{U_ProjektAnlegen}}** neue an.

Im Projekt steht links der Baum: Gebäude, Geschosse, Bereiche, [Raumeinheiten](#raumeinheiten) und Räume. Mit **{{U_RaumSuchen}}** findest du einen Raum über Nummer oder Bezeichnung. Rechts bearbeitest du, was im Baum gewählt ist. Auf der Projektseite selbst sind das:

- **Anschrift und Bauherr.**
- **{{G_Abzug}}:** Fenster- und Türöffnungen werden erst ab der eingestellten Größe von der Wandfläche abgezogen, Unterbrechungen erst ab der eingestellten Länge von der Sockelleiste.
- **{{G_Kosten}}:** Mehrwertsteuer, Preisanpassung und Unvorhergesehenes in Prozent. Ändern können sie nur Administratoren.
- **{{G_Austausch}}:** Sprache der Texte in IFC-Dateien. Sie gilt für das ganze Projekt, damit alle dieselbe Datei erhalten.
- **{{G_Klassifizierung}}:** Name und Ausgabe des Systems, aus dem die [Klassifizierungscodes](#kennzeichen) stammen.
- **{{Typen_Raumtyp}}:** Vorlagen mit Anforderungen, zum Beispiel „Büro Standard“ mit Temperatur, Beleuchtungsstärke und Zahl der Steckdosen. Sie sind die Grundlage für den Soll-Ist-Vergleich, den Bedarf und den Kostenrahmen.
- **{{Typen_Merkmaldefinition}}:** zusätzliche Angaben, für die das Programm kein Feld hat, siehe [Eigene Merkmale](#eigene-merkmale).

**Empfohlene Reihenfolge für ein neues Projekt:** Gebäude und Geschosse anlegen, Raumtypen festlegen, Bedarf eintragen, Räume erzeugen oder importieren, dann Fachplanung.

### Gebäude, Geschosse und Bereiche {#gebaeude}

Wähle im Baum ein Gebäude, um dessen Geschosse, Bereiche und Türen zu bearbeiten. Die Höhenlage bestimmt die Reihenfolge der Geschosse. Bereiche sind frei wählbar, etwa Gebäudeflügel oder Abteilungen. Wähle ein Geschoss, um seine Räume zu sehen und neue anzulegen. Die nächste freie Raumnummer wird vorgeschlagen.

Geschosse, Bereiche und Raumeinheiten lassen sich erst löschen, wenn keine Räume mehr zugeordnet sind. Mit einem Gebäude werden auch seine Räume gelöscht; der Dialog nennt vorher, was alles verschwindet.

### Raumeinheiten: Treppenhäuser, Schächte, Atrien {#raumeinheiten}

![Raumeinheit mit ihren Räumen von unten nach oben](bild:raumeinheit)

Ein Raum gehört zu genau einem Geschoss. Ein Treppenhaus reicht über mehrere. Dafür fasst eine **{{Typ_Raumeinheit}}** die Räume zusammen: „TH-01“ steht für das ganze Treppenhaus, „TH-01-EG“ für den Teil im Erdgeschoss. Genauso gehst du bei Aufzugs- und Installationsschächten und Atrien vor. Bereiche wie „Nordflügel“ bleiben davon unberührt, ein Raum kann beides haben.

1. Wähle im Baum das Gebäude und lege unter **{{Typen_Raumeinheit}}** eine neue an.
2. Mit **{{U_JeGeschossAnlegen}}** entsteht je angekreuztem Geschoss ein Raum. Gibt es die Räume schon, nimm **{{U_RaeumeZuordnen}}** oder wähle die Einheit am Raum im Reiter Architektur.
3. Trage Fläche, Höhe, Wände, Leuchten und alles Übrige wie gewohnt am einzelnen Raum ein.

**Was gehört wohin?**

- **{{G_Soll}}** gelten für alle Räume der Einheit, etwa „F 90“ bei **{{F_SollBrandschutz}}**. Im [Soll-Ist-Vergleich](#raum-uebersicht) geht das eigene Soll des Raums vor, dann folgt die Raumeinheit, dann der Raumtyp. Die Mindestfläche gibt es nur am Raum, am Raumtyp und im Bedarf.
- **Brandschutz** wird auf Gleichheit geprüft. Das Programm weiß nicht, welche Klasse eine andere ersetzt: „F 120“ statt „F 90“ erscheint als Abweichung. Prüfe solche Fälle selbst.
- **{{G_Rauch}}:** Soll und geplanter Stand stehen an der Einheit, weil sie das ganze Treppenhaus betreffen. Ob das Bauordnungsrecht erfüllt ist, prüft das Programm nicht.
- **{{U_GemeinsameAusstattung}}**, zum Beispiel eine Rauchabzugsanlage mit ihrer Wartung, gehört zur Einheit. Sie zählt in Kosten, Mengen und Wartungen genau einmal. In den Kosten nach Geschoss steht sie unter „{{A_OhneGeschoss}}“. Wertest du nur ein Geschoss aus, fehlt sie.

Das Programm berechnet die Geschosse von–bis, die Fläche aller Räume und die **{{B_Gesamthoehe}}**: vom Boden des untersten bis zur Decke des obersten Raums. Dafür braucht es die Höhenlage der Geschosse und die lichte Höhe des obersten Raums. Fehlt eine davon, bleibt der Wert leer. Hat ein Geschoss dazwischen keinen Raum der Einheit, erscheint ein Hinweis.

Die [Excel-Vorlage](#import-vorlage) hat ein Blatt für Raumeinheiten und bei Räumen, Ausstattung und Wartungen eine Spalte dafür. Gib bei Ausstattung entweder einen Raum oder eine Raumeinheit an. In IFC-Dateien ist die Einheit eine Zone (`IfcZone`) mit allen ihren Räumen.

### Kennzeichen und Klassifizierung {#kennzeichen}

Gebäude, Geschosse, Bereiche, Raumeinheiten, Räume, Wände und alle Bauteile haben die Gruppe **{{G_Kennzeichen}}**, beim Raum im Reiter Architektur. Beide Angaben sind freiwillig.

- **{{F_Kennzeichen}}:** benennt genau ein Objekt, zum Beispiel `+A.EG.0.1.2`. Es kommt im ganzen Projekt nur einmal vor. Ist es vergeben, nennt die Meldung das Objekt, das es schon trägt. Wie die Kennzeichen aufgebaut sind, legt ihr im Projekt fest.
- **{{F_Klasse}}:** ordnet das Objekt einer Klasse zu, zum Beispiel „Büroraum“. Viele Objekte können denselben Code haben, auch Raumtypen. Trage auf der Projektseite unter **{{G_Klassifizierung}}** ein, aus welchem System die Codes stammen.

Bei vielen Räumen und Bauteilen geht es schneller über die [Excel-Vorlage](#import-vorlage). Den Klassifizierungscode kannst du auch in den [Fachlisten](#listen) für mehrere Zeilen auf einmal setzen. Beim Duplizieren wird der Code übernommen, das Kennzeichen nicht.

In der [IFC-Ausgabe](#ausgabe) stehen die Codes als Klassifikationsverweise und die Kennzeichen als Merkmale. Das gilt für alles, was die Datei als eigenes Objekt enthält: Gebäude, Geschosse, Bereiche, Raumeinheiten, Räume, Türen, Fenster und Ausstattung, bei Raumtypen nur der Code.

Das Programm liefert keine Klassifikation mit und prüft weder Codes noch den Aufbau der Kennzeichen. Die Regeln von VDI 6070 zu Referenzkennzeichen sind nicht hinterlegt.

### Eigene Merkmale {#eigene-merkmale}

Verlangt der Auftraggeber Raumdaten, für die es kein Feld gibt, etwa die Nutzlast, legt die Projektverwaltung sie auf der Projektseite unter **{{Typen_Merkmaldefinition}}** fest. Eigene Merkmale gibt es nur für Räume und nur in dem Projekt, in dem sie angelegt sind.

- **{{F_Name}}:** Bezeichnung in Formularen und Listen. Das Programm übersetzt sie nicht, alle Nutzer sehen denselben Text.
- **{{F_Kennung}}:** fester Kurzname für Dateien. Bleibt das Feld leer, entsteht er aus dem Namen. Später lässt er sich nicht mehr ändern.
- **{{F_Art}}:** {{E_Merkmalart_Text}}, {{E_Merkmalart_Zahl}}, {{E_Merkmalart_JaNein}} oder {{E_Merkmalart_Auswahl}} aus einer eigenen Liste.
- **{{F_Fach}}:** Wer diesen Fachbereich bearbeiten darf, trägt die Werte ein.
- **{{F_Vergleich}}:** Mit „mindestens“, „höchstens“ oder „gleich“ gibst du am Raumtyp oder an der [Raumeinheit](#raumeinheiten) ein Soll vor. Der [Soll-Ist-Vergleich](#raum-uebersicht) prüft es an jedem zugehörigen Raum.
- **{{G_IfcZiel}}:** Eigenschaftssatz und Name, wenn der Auftraggeber sie vorgibt. Sonst steht das Merkmal unter seiner Kennung im Satz `HSRaumbuch_Merkmale`.

Die Werte trägst du im Reiter **{{G_Merkmale}}** des Raums ein, für viele Räume schneller über die [Fachliste](#listen) oder die [Excel-Vorlage](#import-vorlage). Sie stehen auch in Raumblatt, Merkmalliste, JSON und IFC. Der Import eigener Listen und der IFC-Import lesen sie nicht ein.

Sind schon Werte gespeichert, lässt sich ein Merkmal nicht löschen und seine Art nicht ändern. Nimm stattdessen das Häkchen **{{F_Aktiv}}** weg: Das Merkmal verschwindet überall, die Werte bleiben erhalten.

### Der Raum {#raum}

Jeder Raum hat Reiter für die Fachbereiche. Oben rechts gibst du das **{{A_Raumblatt}}** als PDF aus oder kopierst den Raum mit **{{U_Duplizieren}}**. Kopiert werden Angaben, Wände, Fenster und Ausstattung, nicht aber Türen, Anhänge, Mängel und Einzelwerte wie Fläche oder Wärmebedarf.

**{{U_WerteUebernehmen}}** in den Fachreitern holt Angaben aus einem anderen Raum. Du wählst die Feldgruppen und siehst vorher, was sich ändert.

### Reiter Übersicht {#raum-uebersicht}

![Übersicht eines Raums mit berechneten Werten und Soll-Ist-Vergleich](bild:raum-uebersicht)

- **{{A_Berechnet}}:** Volumen, Luftmengen, Wandflächen und Umfang. Das Programm rechnet sie immer neu aus, du kannst sie nicht überschreiben.
- **{{U_SollIst}}:** alle Anforderungen an den Raum mit Soll, Herkunft des Solls, Ist und Zustand. **{{E_Erfuellung_Offen}}** heißt, dass es noch keinen Istwert gibt.
- **{{Typen_Anhang}}:** Grundrisse, Fotos und Datenblätter zum Raum.

### Reiter 3D {#raum-3d}

![3D-Ansicht eines Raums mit Wänden, Fenstern, Tür und Heizkörper](bild:raum-3d)

Der Raum als drehbares Bild mit Wänden, Fenstern, Türen und Heizkörpern. Wände, die den Blick versperren, sind nur als Linien zu sehen.

- **Drehen:** mit gedrückter Maustaste oder einem Finger ziehen.
- **Zoomen:** Mausrad oder zwei Finger.
- **Verschieben:** mit der rechten Maustaste ziehen.
- Dasselbe geht mit den Knöpfen über dem Bild, auch per Tastatur. **{{U_3dZurueck}}** stellt den Anfang wieder her.

Die Form berechnet das Programm immer neu aus den Raumdaten:

1. Nach einem Import aus [DXF](#import-dxf) oder [IFC](#import-ifc) gilt der Umriss aus dem Plan, auch mit schrägen und runden Wänden. Räume aus einem früheren Import bekommen ihn, wenn du dieselbe Datei noch einmal einliest.
2. Sonst ergibt sie sich aus den Wandlängen. Benenne die Wände nach der Himmelsrichtung im Uhrzeigersinn: N, O, S, W, bei mehreren N1, N2 und so weiter. Verwinkelte Räume mit rechten Ecken erkennt das Programm, wenn auch die Fläche eingetragen ist.
3. Passen die Längen nicht zusammen, erscheint ersatzweise ein Rechteck mit der richtigen Fläche.

**{{F_AbstandMm}}** legt bei Fenstern, Türen und Heizkörpern die Lage in der Wand fest, gemessen von der linken Ecke, wenn du im Raum vor der Wand stehst. Bleibt das Feld leer, verteilt das Programm die Bauteile gleichmäßig. Unter dem Bild steht, was angenommen wurde oder nicht passt. Farben erscheinen, wenn sie als RAL-Nummer eingetragen sind, und nur ungefähr.

### Reiter Architektur {#raum-architektur}

![Reiter Architektur mit Raumangaben, Boden und Decke](bild:raum-architektur)

Hier stehen Nummer, Bezeichnung, Raumtyp, Nutzungsart, Flächenart nach DIN 277, Fläche und Höhe sowie Boden- und Deckenaufbau mit Farbe. Die Aufbauten kommen aus den [Katalogen](#kataloge). Nach ihnen richten sich später auch die Mengen und Preise.

Unter **{{G_Soll}}** gibst du dem Raum ein eigenes Soll. Es geht dem Soll aus dem Bedarf (Fläche) und aus dem Raumtyp vor. Leere Felder übernehmen das Soll von dort.

### Reiter Wände {#raum-waende}

Lege zuerst die Wände an: Fenster, Türen, Heizkörper und Sanitärobjekte gehören immer zu einer Wand. Hake **{{F_Aussenwand}}** an, wo es zutrifft. Davon hängt die Kostengruppe ab.

### Reiter Fenster {#raum-fenster}

Maße, Verglasung, Einbruchschutz und **{{F_Sonnenschutz}}** je Fenster.

### Reiter Türen {#raum-tueren}

Eine Tür gibt es nur einmal, auch wenn sie zwei Räume verbindet. **+ {{Typ_Tuer}}** legt eine neue an. **+ {{Typ_Tuerseite}}** ordnet eine vorhandene Tür der Wand dieses Raums zu. Eine Tür verbindet höchstens zwei Wände. Bei jeder Zuordnung stehen Zugangskontrolle, Türöffner und die Bandseite.

### Reiter HLS {#raum-hls}

![Reiter HLS mit Raumklima und Lüftung](bild:raum-hls)

Heizung, Kühlung und Lüftung des Raums, darunter Heizkörper, Sanitärobjekte, TGA-Anschlüsse und Entwässerung. Bei der Lüftung bestimmst du mit **{{F_Luftvorgabe}}**, was fest ist: der Luftwechsel oder die Zuluft. Den anderen Wert rechnet das Programm aus. Weichen Zuluft und Abluft voneinander ab, erscheint ein Hinweis.

Heizkörper kannst du mit **{{U_AusVdi}}** aus Herstellerdaten übernehmen, sobald ein Administrator diese eingelesen hat.

### Reiter ELT/IT {#raum-elt}

Leuchten, Elektro- und Datenanschlüsse und Brandmelder.

### Reiter Schutz & Hygiene {#raum-schutz}

Brand-, Schall- und Wärmeschutz, Barrierefreiheit, Hygiene und Trinkwasser-Entnahmestellen mit Spülintervall.

### Reiter Ausstattung {#raum-ausstattung}

Möbel, Geräte und Laborausstattung mit Hersteller und Wartung. Ausstattung der [Raumeinheit](#raumeinheiten) steht darunter nur zum Lesen.

### Reiter Eigene Merkmale {#raum-merkmale}

Zusätzliche Angaben, die für dieses Projekt festgelegt sind. Der Reiter erscheint nur, wenn es welche gibt, siehe [Eigene Merkmale](#eigene-merkmale).

### Reiter Abnahme {#raum-abnahme}

![Reiter Abnahme mit Gewerken und Checkliste](bild:raum-abnahme)

Dieser Reiter ist für die Arbeit vor Ort gemacht, auch auf dem Tablet. Es braucht eine Verbindung zum Server.

1. **{{U_GewerkeWaehlen}}:** Lege einmal fest, welche Gewerke diesen Raum betreffen. Vorgeschlagen sind die Gewerke zu den erfassten Bauteilen.
2. Tippe ein Gewerk an. Darunter erscheinen Termine, Checkliste und Mängel.
3. Beantworte die Prüfpunkte mit **{{E_Ergebnis_InOrdnung}}**, **{{E_Ergebnis_NichtInOrdnung}}** oder **{{E_Ergebnis_Entfaellt}}**. Bei „nicht in Ordnung“ kannst du gleich einen Mangel aufnehmen.
4. **{{U_MangelAnlegen}}:** Beschreibung, Firma, Frist und Fotos. Hake **{{F_Wesentlich}}** an, wenn der Mangel die Abnahme verhindert.
5. **{{U_AusgefuehrtMelden}}**, sobald die Arbeit fertig ist.
6. **{{U_Abnehmen}}** dürfen nur Bauleitung und Verwaltung. Das geht erst, wenn alle Prüfpunkte beantwortet und keine wesentlichen Mängel mehr offen sind. Danach sind die Ergebnisse gesperrt.

Ist ein Mangel beseitigt, meldet ihn die Planung oder Bauleitung als behoben. Die Bauleitung bestätigt ihn mit **{{U_MangelGeprueft}}**. Eine Abnahme lässt sich mit Begründung zurücknehmen.

**{{A_Checkliste}}** gibt ein Blatt zum Ausfüllen auf Papier aus, **{{A_Abnahmeprotokoll}}** die Ergebnisse mit Unterschriftsfeldern.

### Reiter Verlauf {#raum-verlauf}

Alle Änderungen an diesem Raum und seinen Bauteilen, die neuesten zuerst. Änderungen im ganzen Projekt findest du unter [Entwicklung](#entwicklung).

## Modell {#modell}

Hier siehst du das ganze Gebäude aus einer IFC-Datei, mit den Räumen des Raumbuchs darin. Das CAD-Programm wird dafür nicht gebraucht.

1. Lies die Datei unter **{{U_Import}}** ein, siehe [Gebäudemodell (IFC)](#import-ifc).
2. Wähle dort **{{U_ModellAblegen}}**. Dafür brauchst du das Recht, Architekturdaten zu ändern. Eine Datei mit demselben Namen ersetzt die frühere Fassung.
3. Übernimm die Räume mit **{{U_Uebernehmen}}**, damit sie im Modell erscheinen.

In der Ansicht:

- **{{Typ_Geschoss}}** zeigt nur ein Geschoss.
- **{{U_Bauteile}}** stellt Wände, Decken und alles andere durchsichtig oder deckend dar oder blendet sie aus.
- **{{U_NurRaumbuch}}** hebt Türen und Fenster farbig hervor, die im Modell fehlen, siehe [Unterschiede](#modell-unterschiede).
- **Raum wählen:** in der Zeichnung anklicken oder unter **{{Typ_Raum}}** aussuchen. **{{U_RaumOeffnen}}** führt zu seinen Daten.
- **Drehen und zoomen:** wie im [Reiter 3D](#raum-3d), mit der Maus oder den Knöpfen.

Die Bauteile stammen aus der Datei, die Räume aus dem Raumbuch. Weicht ein Raum vom Modell ab, ist einer der beiden Stände veraltet. Räume ohne lesbaren Umriss fehlen in der Ansicht, die Zahl steht über der Zeichnung.

Das Modell wird im Browser berechnet. Bei großen Dateien dauert das einige Sekunden bis etwa eine Minute, und ein Tablet kann an seine Grenzen kommen. Bearbeiten lässt sich das Modell nicht.

### Türen und Fenster, die im Modell fehlen {#modell-unterschiede}

Trägst du im Raumbuch eine Tür oder ein Fenster nach, steht das Bauteil noch nicht in der IFC-Datei. Die Ansicht vergleicht deshalb beide Stände und hebt hervor, was nur im Raumbuch steht. Was es im Modell schon gibt, erscheint nicht doppelt.

- Unter der Zeichnung stehen die fehlenden Bauteile als Liste, jeweils mit dem Weg zum Raum.
- Verglichen werden Art, Wand, Lage und Höhe. Ist der Abstand in der Wand nicht erfasst, genügt ein Bauteil derselben Art in derselben Wand. In der Zeichnung steht ein solches Bauteil dann an einer angenommenen Stelle.
- Voraussetzung ist, dass der Raum aus diesem Modell übernommen wurde. Wie viele Bauteile sich nicht vergleichen ließen, steht bei der Liste.
- Bauteile, die nur im Modell stehen, werden nicht gemeldet.

Die IFC-Datei bleibt unverändert, auch beim Herunterladen mit Raumdaten. Ergänze die Bauteile im CAD-Programm und lies die neue Datei ein, dann verschwindet der Hinweis.

### Raumdaten zurück ins Modell {#modell-raumdaten}

**{{U_ModellRaumdaten}}** erzeugt eine Kopie des abgelegten Modells, in der die Räume die Angaben des Raumbuchs tragen. Leserechte genügen.

- **Vorher** siehst du, welche Räume in beiden vorkommen und welche nur im Modell oder nur im Raumbuch stehen. Verknüpft wird über die Kennung (GlobalId), nicht über die Raumnummer.
- **Dazu kommen** Eigenschaftssätze mit Namen wie `HSRaumbuch_Soll`: Raumdaten, geltendes Soll, technische Ausstattung, Kennzeichen und Klassifizierungscode, in der Sprache aus **{{G_Austausch}}**. Nicht Angegebenes fehlt, Preise sind nie enthalten. [Eigene Merkmale](#eigene-merkmale) stehen in dem Satz, der für sie festgelegt ist. Hat ein Raum im Modell schon einen fremden Satz mit diesem Namen, bleibt der unverändert, und die Werte stehen in `HSRaumbuch_Merkmale`.
- **Unverändert** bleiben Bauteile, Geometrie, Mengen und vorhandene Merkmale. Enthält das Modell schon Sätze aus einem früheren Durchgang, werden nur diese ersetzt.

Möglich ist das mit IFC 2x3, IFC 4 und IFC 4x3.

Dein CAD-Modell ändert sich dadurch nicht, auch die abgelegte Datei bleibt, wie sie ist. Ob und wie ein CAD-Programm die Merkmale aus der neuen Datei übernimmt, hängt vom Programm ab. In IFC-Betrachtern stehen sie bei den Eigenschaften des Raums.

## Bedarf {#bedarf}

![Bedarf mit Soll-Ist-Vergleich](bild:bedarf)

Hier legst du fest, wie viele Räume welchen Typs gebraucht werden, wenn gewünscht je Gebäude und mit Sollfläche. Der **{{U_SollIst}}** zeigt, wie viele Räume es schon gibt. Gezählt werden nur Räume mit zugeordnetem Raumtyp. Darunter stehen die Flächen nach DIN 277.

**{{U_RaeumeErzeugen}}** legt fehlende Räume an. Wähle Geschoss, Bereich, Anfang der Raumnummer und Anzahl. Vor dem Anlegen siehst du die Nummern. Die Räume erhalten Bezeichnung, Nutzungsart und Flächenart des Raumtyps. Fläche und technische Werte bleiben leer, bis sie geplant sind oder aus einem [Import](#import) kommen. Solange zeigt die Tabelle, wie viele Räume noch keine Fläche haben. Ist eine Nummer schon vergeben, wird kein Raum angelegt.

## Kosten {#kosten}

![Kostenberechnung mit Summen je Kostengruppe](bild:kosten)

Die Seite siehst du nur mit dem Kostenrecht. Alle Einzelpreise sind netto. Die Kostengruppen sind nach DIN 276 gegliedert.

### Zwei Sichten auf die Kosten {#kosten-sichten}

- **{{A_Kostenrahmen}}** (früh): Sollflächen aus dem Bedarf mal Kostenkennwert des Raumtyps.
- **{{A_Kostenberechnung}}** (später): Mengen aus dem Raumbuch mal Einheitspreise des Projekts.

Beide stehen für sich und werden nie addiert.

Mehrwertsteuer, Preisanpassung und Unvorhergesehenes gelten für beide Sichten und werden je Projekt festgelegt. Nur Administratoren können sie ändern, bei der Summe mit **{{U_ProzenteAendern}}**.

### Preise pflegen {#kosten-preise}

1. Hole auf dem Reiter **{{Typen_Preisposition}}** mit **{{U_ZentraleUebernehmen}}** die Preisliste des Büros. Das Projekt arbeitet danach mit einer eigenen Kopie.
2. Ergänze fehlende Preise. Der Reiter **{{U_FehlendeAngaben}}** nennt alle Bauteile ohne Preis oder ohne Menge. Sie fehlen in der Summe.

Die wichtigsten Felder eines Preises:

| Feld | Bedeutung |
|---|---|
| **{{F_Preisposition_Schluessel}}** | Aufbau, Typ oder Art, für die der Preis gilt. Leer heißt: für alle Bauteile dieser Art ohne eigenen Preis. |
| **{{F_Kostengruppe}}** | Zuordnung nach DIN 276 |
| **{{F_Gewerk}}**, **{{F_Langtext}}** | für **{{A_Lv}}** und die Ausschreibung |
| **{{F_Zaehlweise}}** | „Je Raumseite“ für Putz und Farbe. „Geteiltes Bauteil“ für den Kern einer Innenwand: Sie ist in beiden Räumen erfasst und zählt deshalb je Raum zur Hälfte. |

Mehrere Preise je Bauteil sind möglich, etwa Türblatt und Zarge. Türen zählen einmal je Tür. Setze den Rohbau einer Geschossdecke **nur beim Boden oder nur bei der Decke** an, sonst zählt er doppelt.

### Ausgaben {#kosten-ausgaben}

PDF und Excel enthalten Summen und Einzelmengen. **{{A_Lv}}** ist eine Excel-Mappe mit Mengen und Texten je Gewerk und leerer Preisspalte. Sie dient als Grundlage für die Ausschreibung. Deine Preise stehen nicht darin. Für GAEB-Dateien lege eine [Ausschreibung](#kosten-ausschreibung) an.

### Ausschreibung mit GAEB {#kosten-ausschreibung}

GAEB ist in Deutschland das übliche Format, um Leistungsverzeichnisse zwischen Planern, AVA-Programmen und Bietern auszutauschen.

1. Trage bei den Preisen einen ausführlichen Text unter **{{F_Langtext}}** ein. Er beschreibt für Bieter die Leistung. Fehlt er, steht dort nur die Bezeichnung.
2. Lege auf dem Reiter **{{U_Ausschreibung}}** mit **{{U_AusschreibungNeu}}** ein Leistungsverzeichnis an und wähle die Gewerke. Nur Bauteile mit Preis und Menge kommen hinein.
3. Lade die passende Datei herunter:

| Datei | Zweck | Preise |
|---|---|---|
| **X83** | Aufforderung zum Angebot, für die Bieter | keine |
| **X81** | Leistungsbeschreibung, zum Weiterbearbeiten in einem AVA-Programm | keine |
| **X82** | Kostenanschlag, nur für den eigenen Gebrauch | deine Preise |

Eine Ausschreibung ist eingefroren: Spätere Änderungen an Räumen oder Preisen wirken nicht mehr darauf. Haben sich die Mengen geändert, lege eine neue an.

**{{U_GaebFassung}}:** Voreingestellt ist 3.3. Fassung 3.4 vom September 2026 ist neuer, aber nicht mit 3.3 verträglich. Frage im Zweifel den Empfänger.

**{{U_AngebotEinlesen}}:** Wähle bei der Ausschreibung die X84-Datei des Bieters. Du siehst je Position den bisherigen und den angebotenen Preis und hakst an, welche Preise das Projekt übernehmen soll. Positionen mit Unstimmigkeiten lassen sich nicht auswählen, der Grund steht daneben. Nachlässe rechnet das Programm nicht ein. Mehrere Angebote kannst du nacheinander ansehen, einen Preisspiegel gibt es nicht.

Aufträge, Nachträge, Aufmaß und Rechnungen gehören weiterhin in ein AVA-Programm.

## Entwicklung {#entwicklung}

![Entwicklung mit Verlaufsbild und gespeicherten Ständen](bild:entwicklung)

- **{{U_StaendeVergleichen}}:** Halte mit **{{U_StandFesthalten}}** Mengen und Kosten zu einem Meilenstein fest, zum Beispiel „Entwurf“. Nach Arbeitstagen mit Änderungen speichert das Programm selbst einen Stand. Dann wählst du zwei Stände und siehst die Unterschiede je Kostengruppe, Gewerk, Gebäude, Geschoss, Raum oder Position.
- **{{U_Aenderungen}}:** Wer hat im gewählten Zeitraum was geändert? Filtern kannst du nach Person und Art.

Beides lässt sich als Excel ausgeben. Kosten sind nur mit Kostenrecht enthalten.

## Baustelle {#baustelle}

### Bauablauf {#baustelle-bauablauf}

![Bauablauf: Räume und Gewerke mit ihrem Stand](bild:baustelle)

Die Tabelle zeigt für jeden Raum und jedes Gewerk den Stand: geplant, ausgeführt oder abgenommen. Ein Strich heißt, dass das Gewerk den Raum nicht betrifft. Hake mehrere Räume an, um sie zusammen zu bearbeiten:

- **{{U_GewerkeVorschlagen}}** legt die Gewerke zu den erfassten Bauteilen an.
- **{{U_TermineSetzen}}** setzt Beginn und Ende eines Gewerks.
- **{{U_StandSetzen}}** ändert den Stand. Es wird alles oder nichts gespeichert.

### Termine {#baustelle-termine}

![Termine als Balkenplan je Gewerk](bild:termine)

Je Gewerk zeigt ein Balken den geplanten Zeitraum über alle Räume. Der blaue Anteil ist ausgeführt, die gestrichelte Linie ist heute. **{{U_ImVerzug}}** zählt Räume, deren geplantes Ende vorbei ist und die nicht ausgeführt sind. Abhängigkeiten zwischen Gewerken berechnet das Programm nicht.

### Mängel {#baustelle-maengel}

Alle Mängel des Projekts, filterbar nach Gebäude, Gewerk, Firma und Status. Die Ausgabe als PDF enthält die Fotos und eignet sich zum Weitergeben an eine Firma. Aufgenommen und bearbeitet werden Mängel im Raum auf dem Reiter [Abnahme](#raum-abnahme).

## Wartungen {#wartung}

![Wartungen nach Fälligkeit](bild:wartung)

Die Seite listet alle Bauteile mit Wartungs- oder Spülintervall nach Fälligkeit. Das Intervall trägst du beim Bauteil ein: bei Ausstattung, Heizkörpern, Türen, Brandmeldern und Entnahmestellen. Fehlt der Beginn, steht dort **{{E_Friststufe_Unbekannt}}**. Hake erledigte Einträge an und wähle **{{U_ErledigtMelden}}**. Die Intervalle legst du selbst fest, gesetzliche Fristen gibt das Programm nicht vor.

## Fachlisten {#listen}

![Fachliste der Räume mit Filterzeile](bild:listen)

Fachlisten zeigen ein Thema über alle Räume, etwa alle Türen oder Leuchten.

- **Filtern und sortieren:** in der Zeile unter den Überschriften filtern, Klick auf eine Überschrift sortiert.
- **{{U_Spalten}}** wählt die gezeigten Merkmale.
- **{{U_AnsichtSpeichern}}** merkt sich Spalten und Filter für alle im Projekt.
- **{{U_Sammelaendern}}** gibt allen angehakten Einträgen denselben Wert. Vorher siehst du, wie viele sich ändern.
- **Excel, PDF und CSV** enthalten genau das, was die Liste zeigt.
- **{{A_GlobalId}}** ist eine zusätzliche Spalte der Raumliste: die Kennung des Raums in IFC-Dateien, nur zum Lesen.

## Berichte und Export {#ausgabe}

![Berichte und Export](bild:ausgabe)

Wähle zuerst den Umfang: ganzes Projekt, ein Gebäude oder ein Geschoss.

| Ausgabe | Wofür |
|---|---|
| **{{A_Raumblatt}}** (PDF, Word) | alle Angaben je Raum. Die Word-Datei kannst du weiterbearbeiten. |
| **{{A_Massen}}** (PDF, Excel) | Flächen je Aufbau, Sockelleisten, Türgruppen, Leuchten, Luftauslässe |
| **{{A_Sicherheit}}** (PDF) | Zugangskontrollen, Kontakte und Widerstandsklassen |
| **{{A_Merkmalliste}}** (Excel) | alle Merkmale untereinander. Die Gliederung ist an VDI 6070 orientiert, eine Konformität wird nicht zugesagt. |
| **{{U_Vorlage}}** (Excel) | zum Ausfüllen und Wiedereinlesen |
| **{{U_Bim}}** | Räume mit Raumtyp, Soll und Ausstattung, Türen und Fenster, jeweils mit Merkmalen und Mengen für BIM-Programme. Nicht Angegebenes fehlt, Kosten sind nie enthalten. 3D-Geometrie nur für [Räume aus einem IFC-Modell](#import-ifc) |
| **{{U_Austausch}}** (JSON) | alle Daten für andere Programme |

## Import {#import}

Jeder Import zeigt zuerst eine Vorschau: Was ist neu, was ändert sich, was ist fehlerhaft? Gespeichert wird erst mit **{{U_ImportUebernehmen}}**, und zwar alles oder nichts. Räume, die in der Datei fehlen, werden nie gelöscht.

### Excel-Vorlage {#import-vorlage}

Lade die Vorlage mit den vorhandenen Daten herunter, ergänze sie in Excel und lies sie wieder ein. Sie enthält alle Fachlisten und Auswahllisten. Lass die Spalte **ID** unverändert: Zeilen ohne ID werden neu angelegt. Hat inzwischen jemand einen Datensatz geändert, meldet die Vorschau das als Fehler.

### Eigene Liste (Excel, CSV) {#import-liste}

![Import einer eigenen Liste mit zugeordneten Spalten](bild:import-liste)

Für Raumlisten aus anderen Quellen, etwa das Raumprogramm des Bauherrn:

1. Datei wählen (`.xlsx` oder `.csv`). Alte `.xls`-Dateien vorher in Excel als `.xlsx` speichern.
2. Blatt und Zeile der Überschriften prüfen.
3. Spalten zuordnen. Übliche Bezeichnungen erkennt das Programm selbst. Die Raumnummer ist Pflicht.
4. **{{U_VorschauErstellen}}** und dann übernehmen. Zeilen mit Fehlern kannst du auslassen.

Höhen in Metern rechnet das Programm in Millimeter um. Fehlende Gebäude, Geschosse und Bereiche entstehen neu, wenn du das Recht dazu hast.

### CAD-Plan (DXF) {#import-dxf}

![Import eines CAD-Plans](bild:import-dxf)

1. Zeichne im CAD-Programm jeden Raum als **geschlossene Polylinie** auf einem eigenen Layer. Nummer und Name stehen als Text oder Raumstempel innerhalb des Umrisses.
2. Speichere den Plan als **DXF im Textformat (ASCII)**. DWG-Dateien kann HS-Raumbuch nicht lesen.
3. Wähle die Datei, dann den Layer der Umrisse, die Zeichnungseinheit und das Geschoss. Kontrolliere in der Vorschau eine bekannte Raumfläche. Stimmt sie nicht, ist meist die Einheit falsch.
4. Mit **{{U_WaendeAusUmriss}}** entsteht je Kante eine Wand mit ihrer Länge.

Die Fläche kommt aus dem Umriss, auch bei runden Wänden. Den Umriss zeigt danach der [Reiter 3D](#raum-3d) des Raums.

### Gebäudemodell (IFC) {#import-ifc}

Übernommen werden Gebäude, Geschosse und Räume mit Fläche und Höhe, auf Wunsch auch die Einrichtung. Exportiere das Modell aus dem CAD-Programm mit Räumen (`IfcSpace`) als `.ifc` oder `.ifczip`. Gibt es einen neuen Modellstand, lies ihn einfach erneut ein. Deine übrigen Angaben bleiben erhalten. Der [Reiter 3D](#raum-3d) zeigt danach jeden Raum einzeln mit seinem Umriss. Das ganze Gebäude siehst du unter [Modell](#modell), wenn du die Datei mit **{{U_ModellAblegen}}** ablegst.

- **Wiedererkennung:** Räume werden an ihrer Kennung im Modell (GlobalId) erkannt, auch wenn sich die Raumnummer ändert. Räume ohne gespeicherte Kennung findet das Programm über Gebäude und Nummer. Ist die neue Nummer schon vergeben, meldet die Vorschau einen Fehler und ändert nichts.
- **Umriss:** Gelesen werden senkrecht hochgezogene Körper und Körper aus ebenen Flächen. Was nicht übernommen wurde, etwa Aussparungen, steht in der Vorschau.
- **Zurück ins CAD-Programm:** Räume aus einem Modell stehen in der IFC-Ausgabe mit 3D-Körper, an ihrer Stelle im Modell und mit ihrer Kennung. Wurden sie vor Version 1.4.0 eingelesen, lies das Modell dafür noch einmal ein. Alle anderen Räume enthalten nur Merkmale und Mengen. Soll das ganze Gebäude enthalten sein, nimm [Modell mit Raumdaten](#modell-raumdaten).

## Verwaltung {#verwaltung}

Diese Seiten sehen nur Administratoren.

### Zentrale Preise {#preise}

Die Preisliste des Büros als Vorlage für alle Projekte. Änderungen wirken in einem Projekt erst, wenn dort jemand die Preise erneut übernimmt. Gute Projektpreise lassen sich auf der Kostenseite mit **{{U_InZentraleUebernehmen}}** zurückgeben.

### Kataloge {#kataloge}

![Kataloge mit Auswahlwerten in vier Sprachen](bild:kataloge)

Alle Auswahllisten des Programms: Nutzungsarten, Wand-, Boden- und Deckenaufbauten, Gewerke, Prüfpunkte, Kostengruppen und mehr. Jeder Wert hat Texte in vier Sprachen. Löschen lässt sich ein Wert nicht, weil Räume ihn verwenden können. Nimm stattdessen den Haken **{{F_Aktiv}}** weg.

**{{U_VdiTitel}}** liest Herstellerdateien nach VDI 3805 Blatt 6 ein.

### Benutzer {#benutzer}

![Benutzer, Datensicherung und Zertifikat](bild:benutzer)

1. **{{U_KontoAnlegen}}:** Benutzername, Anzeigename und Startpasswort. Bitte die Person, das Passwort nach der ersten Anmeldung zu ändern.
2. Öffne das Konto danach mit **{{U_Bearbeiten}}** und vergib je Projekt Rolle, Fachbereiche und Kostenrecht, siehe [Rollen](#rollen).
3. Scheidet jemand aus, nimm den Haken **{{F_Aktiv}}** weg. Der Verlauf behält dann den Namen.

Wurde ein Passwort vergessen, setzt ein Administrator hier ein neues. Hat der einzige Administrator sein Passwort vergessen, hilft am Server `HS-Raumbuch.exe /reset-admin`.

Darunter stehen die Datensicherung und das Zertifikat mit Ablaufdatum und Fingerabdruck.

## Häufige Fragen {#fragen}

**Ein Feld ist grau.** Dir fehlt das Recht für diesen Fachbereich, oder das Gewerk ist schon abgenommen.

**Die Wandfläche ist 0.** Es sind noch keine Wände angelegt, oder Länge oder Höhe fehlt.

**Eine Tür steht im falschen Raum.** Lösche die Türzuordnung, nicht die Tür, und ordne sie der richtigen Wand zu.

**Die Kostensumme wirkt zu niedrig.** Prüfe den Reiter **{{U_FehlendeAngaben}}**.

**„Die Verbindung zum Server ist unterbrochen“.** Das WLAN war kurz weg, oder der Server wurde neu gestartet. Das Programm verbindet sich selbst wieder. Nicht gespeicherte Eingaben können dabei verloren gehen.

**Kann ich ohne Netz arbeiten?** Nein. Für Keller ohne Empfang druckst du die leere **{{A_Checkliste}}** aus und trägst die Ergebnisse später nach.
