# HS-Raumbuch – user manual

HS-Raumbuch keeps all information about the rooms of a building project in one place: from the brief through design and construction documents to acceptance on site. Everyone involved works in the browser with the same data at the same time.

The manual has three parts: **setting up** (for the person looking after the server), **using** (for everyone) and **administration** (for administrators). The **?** button at the top of the program opens the chapter for the page you are on.

## Installation {#installation}

### Requirements {#voraussetzungen}

- **One computer as server** with Windows 10, Windows 11 or Windows Server 2019 or later (64-bit). It must be running while people work. No other software such as .NET or a database is needed.
- **Workstations and tablets** only need a current browser (Edge, Chrome, Firefox or Safari) and a connection to the server.
- You need **administrator rights** on the server for the installation.

> HS-Raumbuch is made for your own network. Do not open the port to the internet. For access from outside, such as from the building site, use a VPN.

### Running Setup {#setup}

1. Start `HS-Raumbuch_Setup.exe` on the server. The program is not digitally signed. If Windows reports “Windows protected your PC”, choose **More info** and then **Run anyway**.
2. Choose the language and confirm the licence and the program folder.
3. Leave the task **Allow access from other computers in the network** ticked. It adds a Windows Firewall rule for private and domain networks. In a network that Windows treats as “public”, access remains blocked.
4. At the end the page `https://localhost:5443` opens. A certificate warning is normal the first time, see [Certificate](#zertifikat).

Setup creates the Windows service “HS-Raumbuch”. It starts with the computer, even if nobody signs in.

To install without any prompts:

```
HS-Raumbuch_Setup.exe /VERYSILENT /LANG=en /TASKS="firewall"
```

### First start {#ersteinrichtung}

1. Open `https://localhost:5443` on the server. For security reasons, this **{{U_Einrichtung}}** works only directly on the server.
2. Enter display name, user name and password for the first administrator account. The password needs at least 10 characters.
3. Create accounts for everyone else under **{{U_Benutzer}}**, see [Users](#benutzer).
4. Pass on the address: `https://<server name>:5443`. Windows shows the server name under **Settings › System › About**.

### Trying it without installation {#ausprobieren}

Unzip `HS-Raumbuch.zip` and run this in a command prompt:

```
HS-Raumbuch.exe /data:C:\RaumbuchTest /demo
```

This creates a sample project with invented data. The window shows address, user name and password. **Ctrl+C** ends the program.

### Data folder and settings {#datenordner}

All data is stored in `C:\ProgramData\HubeSoft\HS-Raumbuch`. Only administrators and the service may open this folder.

| File | Content |
|---|---|
| `raumbuch.db` | Database. It must be on a local drive, not on a network share. |
| `backup\` | daily backups |
| `modelle\` | building models for the [model view](#modell) |
| `settings.json` | settings, see below |
| `https.pfx`, `https.cer` | generated certificate, see [Certificate](#zertifikat) |

`settings.json` contains:

| Name | Meaning | Default |
|---|---|---|
| `Port` | Port of the website. With 443 the address needs no number. Check first whether another program already uses it. | 5443 |
| `Certificate` | your own certificate (PFX file) | empty |
| `CertificatePassword` | password of that file | empty |
| `BackupHour` | hour of the daily backup | 2 |
| `BackupKeep` | number of backups to keep | 14 |
| `BackupFolder` | another folder for backups. The account `NT SERVICE\HS-Raumbuch` needs write access there. | empty |

Edit the file with an editor that you start **as administrator**. Double the backslashes in paths: `"D:\\Backup"`. Changes take effect after restarting the service:

```
net stop HS-Raumbuch
net start HS-Raumbuch
```

If you change the port, also change the shortcuts in the Start menu and on the desktop.

### Backing up and restoring {#sicherung}

The program backs up the database every night and before every update. To back up right away, go to **{{U_Benutzer}}** and choose **{{U_JetztSichern}}**.

> Backups are first stored on the same drive as the data. Copy them to another device regularly, or enter a second drive as `BackupFolder`.

The building models in the `modelle\` folder are not part of the backup. Keep the IFC files so that you can save them again at any time. Room data is not affected.

To restore a backup, open a command prompt as administrator:

```
cd "C:\Program Files\HubeSoft\HS-Raumbuch"
net stop HS-Raumbuch
HS-Raumbuch.exe /restore:"C:\ProgramData\HubeSoft\HS-Raumbuch\backup\FILE.db"
net start HS-Raumbuch
```

The current state is backed up first.

### Updating and removing {#aktualisieren}

**Updating:** Start the new Setup on the server. It stops the service, replaces the program and starts it again. Data and settings are kept. Choose a time when nobody is working.

**From a version before 1.6.0:** A “No” used to be indistinguishable from “not specified”. Updating therefore turns every “No” into “not specified”; every “Yes” is kept. “Cooling required” and “Sound level, max.” then appear in the room’s own targets (Architecture tab). Please download Excel templates again if you downloaded them earlier. Rooms that an earlier version created from the requirements still contain target values as actual values. The program cannot tell them from planned values, so please check them yourself.

**Removing:** under **Settings › Apps**. The data folder remains until you delete it yourself.

### Command line {#befehlszeile}

| Parameter | Effect |
|---|---|
| `/port:5443` | port for HTTPS |
| `/data:FOLDER` | another data folder |
| `/lang:en` | default language: `de`, `en`, `es` or `fr` |
| `/demo` | create the sample project if there is no project yet |
| `/backup` or `/backup:FOLDER` | back up the database and exit |
| `/restore:FILE` | restore a backup, stop the service first |
| `/reset-admin` or `/reset-admin:NAME` | new password for an administrator account |
| `/version`, `/help` | show version or help |

## Certificate for the website {#zertifikat}

### What it is about {#zertifikat-grundlagen}

The browser only talks to the server over an encrypted connection (HTTPS). The certificate proves that it is really your server that answers. The browser shows a warning as long as it does not know who issued the certificate. The connection is encrypted even then, but the warning is a nuisance, and nobody can tell it from a real danger. So set up the certificate right at the start.

| Way | Suitable for | Effort |
|---|---|---|
| **A** – install the generated certificate | small offices, few devices | once per device, again after a good two years |
| **B** – self-signed certificate with your own name | as A, if the server is to have a different name | as A, plus PowerShell once |
| **C** – your company’s certification authority | companies with a Windows domain | only on the server, the workstations already trust it |
| **D** – certificate from a public authority | companies with their own internet domain | only on the server, to be renewed every year or more often |

### Way A: install the generated certificate {#zertifikat-selbst}

At the first start HS-Raumbuch generates a certificate itself. It is valid for the computer name, for `localhost` and for the IP addresses the server has at that moment. The only thing missing is that the devices trust it.

**1. Get the file.** The safest way is to copy `https.cer` from the server’s data folder, for example with a USB stick. It is easier to download it from `https://<server name>:5443/zertifikat`. In that case, before installing it, compare the fingerprint (SHA-256) with the one administrators see under **{{U_Benutzer}}** in the section **{{U_Zertifikat}}**. On Windows this command shows it:

```
certutil -hashfile HS-Raumbuch.cer SHA256
```

**2. Install it on the device.**

| Device | How to do it |
|---|---|
| Windows, single computer | Command prompt as administrator: `certutil -addstore Root HS-Raumbuch.cer`. Then close the browser completely and open it again. |
| Windows, many computers in a domain | Group policy: **Computer Configuration › Policies › Windows Settings › Security Settings › Public Key Policies › Trusted Root Certification Authorities › Import** |
| Firefox | Current versions use the entries of Windows and macOS. If not: open `about:config` and set `security.enterprise_roots.enabled` to `true`. |
| macOS | Double-click the file and store it in the **System** keychain. Then open the entry and under **Trust** choose **Always Trust**. |
| iPhone, iPad | Load the file in Safari and install the profile under **Settings › General › VPN & Device Management**. Then switch it on under **Settings › General › About › Certificate Trust Settings**. Without this second step the warning remains. |
| Android | Search the settings for “CA certificate” and install the file. The path differs between manufacturers. Android then points out that the network may be monitored. This is normal for certificates you install yourself. |

**3. Check.** Open `https://<server name>:5443`. The warning is gone. Use the computer name for this, not another name that the certificate does not contain.

> Only install the file from your own server. Anyone who gets you to install a foreign certificate could read your connections. The secret key that issued this certificate is discarded immediately. Nobody can use it to issue more certificates.

**Need a new certificate?** If the server has a new name or address, stop the service, delete `https.pfx` and start it again. About 30 days before expiry (after a good two years), a new one is generated when the service starts. In both cases, install `https.cer` on the devices again.

### Way B: self-signed certificate with your own name {#zertifikat-powershell}

If the server is to be reached as `raumbuch.company.local`, for example, this name must be in the certificate. First create an entry in your network’s DNS that points to the server. Then open Windows PowerShell on the server and adapt the first three lines:

```powershell
$names = 'raumbuch.company.local', 'SERVER01'
$issuer = 'Company Raumbuch CA'
$folder = "$env:USERPROFILE\Desktop"

$ca = New-SelfSignedCertificate -Type Custom -Subject "CN=$issuer" -KeyUsage CertSign, CRLSign -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddYears(5) -TextExtension '2.5.29.19={critical}{text}ca=true&pathlength=0' -CertStoreLocation Cert:\CurrentUser\My
$web = New-SelfSignedCertificate -Subject "CN=$($names[0])" -DnsName $names -Signer $ca -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddDays(820) -CertStoreLocation Cert:\CurrentUser\My
$password = Read-Host 'Password for the PFX file' -AsSecureString
Export-PfxCertificate -Cert $web -FilePath "$folder\raumbuch.pfx" -Password $password -ChainOption EndEntityCertOnly
Export-Certificate -Cert $ca -FilePath "$folder\raumbuch-ca.cer"
```

- Set up `raumbuch.pfx` on the server, see [Using the certificate](#zertifikat-einbinden).
- Install `raumbuch-ca.cer` on the devices as in way A.

When the certificate expires, issue a new one with the issuer you still have. To do so, replace the line starting with `$ca =` by `$ca = Get-ChildItem Cert:\CurrentUser\My | Where-Object Subject -eq "CN=$issuer"`. The devices then need no change. You find the issuer with its key on the server in `certmgr.msc` under **Personal**. Protect this Windows account well: whoever has the key can issue certificates that your devices trust.

### Way C: your company’s certification authority {#zertifikat-firma}

If your company runs Active Directory Certificate Services, request a web server certificate there. It needs the purpose “Server Authentication”, all names of the server as “Subject Alternative Names” (DNS) and an exportable key. Export it as a PFX file with the option **Include all certificates in the certification path if possible**. Then set it up as described below. Computers in the domain already trust this authority, private tablets usually do not.

### Way D: certificate from a public authority {#zertifikat-gekauft}

Public authorities only issue certificates for names you own on the internet, such as `raumbuch.mycompany.com`. There are none for `SERVER01`, `raumbuch.company.local` or internal IP addresses.

1. Create the name in DNS and let it point to the **internal** address of the server. The server does not have to be reachable from the internet.
2. Request the certificate from your provider and prove ownership of the domain with a DNS entry. Free authorities such as Let’s Encrypt offer this too.
3. You receive either a PFX file or several text files (`.crt`, `.key`, `.pem`). Combine text files with OpenSSL, which is part of “Git for Windows”, for example:

```
openssl pkcs12 -export -inkey server.key -in server.crt -certfile chain.crt -out raumbuch.pfx
```

`chain.crt` contains the provider’s intermediate certificates. Do not leave them out, otherwise some devices will still show a warning.

### Using the certificate {#zertifikat-einbinden}

This applies to ways B, C and D:

1. Copy the PFX file into the data folder `C:\ProgramData\HubeSoft\HS-Raumbuch`. The service can read it there, other users cannot.
2. Enter file and password in `settings.json`. A file name without a path refers to the data folder.

```json
{
  "Port": 5443,
  "Certificate": "raumbuch.pfx",
  "CertificatePassword": "your password"
}
```

3. Restart the service: `net stop HS-Raumbuch`, then `net start HS-Raumbuch`.
4. Under **{{U_Benutzer}}**, section **{{U_Zertifikat}}**, check that name and expiry date are correct.

To **renew** it, replace the PFX file and restart the service. HS-Raumbuch does not renew your own certificates. Make a note of the expiry date; 30 days before, a notice appears under **{{U_Benutzer}}**.

### If it does not work {#zertifikat-probleme}

| Message | Cause and remedy |
|---|---|
| The service does not start | Open the Windows Event Viewer, **Windows Logs › Application**, source “HS-Raumbuch”. It gives the reason: wrong password, missing file, missing read access or a file without a private key. |
| `NET::ERR_CERT_AUTHORITY_INVALID` | The device does not know the issuer. Install the certificate (way A) and restart the browser. |
| `NET::ERR_CERT_COMMON_NAME_INVALID` | The name in the address bar is not in the certificate. Use the right name or create a matching certificate. |
| `NET::ERR_CERT_DATE_INVALID` | The certificate has expired, or the clock of the device is wrong. |
| Warning only on the tablet | iPhone, iPad: switch on the trust setting. Android: install it as a CA certificate. With way D the intermediate certificate is usually missing. |
| Page cannot be reached | This is not caused by the certificate. Check service, firewall, network profile (“private” instead of “public”) and the name. Remember `https://` at the beginning. |

## Basics {#grundlagen}

### Signing in {#anmelden}

![Sign-in page with user name and password](bild:anmelden)

Enter user name and password. After five wrong attempts the account is locked for 15 minutes. To change your password, click your name at the top right. Next to it you choose language and appearance (light, dark, as system). Both apply only to you in this browser.

Under **online** you see who is signed in and which room they have open.

### Saving and working at the same time {#speichern}

- **{{U_Speichern}}** becomes active as soon as you have changed something. If you leave a page with unsaved entries, the program asks first.
- When someone else saves, you see the new state immediately.
- If two of you changed the same record at the same time, the dialog **{{U_Konflikt}}** shows both versions. You choose for each field which one applies. Nothing is overwritten silently.
- Every change is recorded in the history: who, when, before, after.

### Tables and dialogs {#tabellen}

In all tables, the **+** button creates an entry. **{{U_Bearbeiten}}** opens the form, the symbol with two sheets copies an entry, the cross deletes it after confirmation. The confirmation names everything that will be deleted with it. Fields with an asterisk are mandatory.

In yes/no fields, the dash means “not specified”. Choose **{{A_Nein}}** only if the item is really not intended.

Everything can be operated with the keyboard: Tab to the next field, arrow keys between tabs, Esc closes dialogs.

### Roles {#rollen}

What you can see and change depends on your role in the project:

| Role | May |
|---|---|
| **{{E_Rolle_Lesen}}** | view and export everything, change nothing |
| **{{E_Rolle_Planung}}** | change data of their own disciplines: architecture, HVAC and plumbing, electrical/IT, laboratory/equipment |
| **{{E_Rolle_Bauleitung}}** | edit progress, checklists, defects and acceptances, but no design data |
| **{{E_Rolle_Verwaltung}}** | everything in the project except the [percentages for the costs](#kosten-sichten) |

Prices and costs are visible only to people with the tick **{{U_KostenSehen}}** and to project managers.

## Project and rooms {#projekte}

### Projects {#projekt}

![Project page with project tree on the left and details on the right](bild:projekt)

The start page shows all projects you have rights for. Administrators create new ones with **{{U_ProjektAnlegen}}**.

Inside a project, the tree is on the left: buildings, storeys, zones, [room units](#raumeinheiten) and rooms. **{{U_RaumSuchen}}** finds a room by number or name. On the right you edit what is selected in the tree. On the project page itself these are:

- **Address and client.**
- **{{G_Abzug}}:** Window and door openings are deducted from the wall area only above the set size, interruptions from the skirting only above the set length.
- **{{G_Kosten}}:** VAT, price adjustment and contingency in per cent. Only administrators can change them.
- **{{G_Austausch}}:** language of the texts in IFC files. It applies to the whole project so that everybody receives the same file.
- **{{G_Klassifizierung}}:** name and edition of the system the [classification codes](#kennzeichen) come from.
- **{{Typen_Raumtyp}}:** Templates with requirements, for example “standard office” with temperature, illuminance and number of sockets. They are the basis for the target/actual comparison, the brief and the cost framework.
- **{{Typen_Merkmaldefinition}}:** additional data the program has no field for, see [own properties](#eigene-merkmale).

**Recommended order for a new project:** create building and storeys, define room types, enter the required rooms, generate or import rooms, then the specialist design.

### Buildings, storeys and zones {#gebaeude}

Select a building in the tree to edit its storeys, zones and doors. The elevation determines the order of the storeys. Zones are up to you, such as wings or departments. Select a storey to see its rooms and create new ones. The next free room number is suggested.

Storeys, zones and room units can only be deleted when no rooms are assigned to them any more. Deleting a building also deletes its rooms; the dialog lists beforehand everything that will be removed.

### Room units: stairwells, shafts, atria {#raumeinheiten}

![Room unit with its rooms from bottom to top](bild:raumeinheit)

A room belongs to exactly one storey. A stairwell spans several. A **{{Typ_Raumeinheit}}** therefore groups the rooms: “TH-01” stands for the whole stairwell, “TH-01-EG” for its part on the ground floor. Lift shafts, service shafts and atria work the same way. Zones such as “north wing” are independent of this; a room can have both.

1. Select the building in the tree and create a new entry under **{{Typen_Raumeinheit}}**.
2. **{{U_JeGeschossAnlegen}}** creates one room for each ticked storey. If the rooms already exist, use **{{U_RaeumeZuordnen}}** or select the unit on the room's Architecture tab.
3. Enter area, height, walls, luminaires and everything else on the individual room as usual.

**What goes where?**

- **{{G_Soll}}** apply to all rooms of the unit, for example “F 90” for **{{F_SollBrandschutz}}**. In the [target/actual comparison](#raum-uebersicht), the room's own target comes first, then the room unit, then the room type. The minimum area exists only on the room, on the room type and in the requirements.
- **Fire protection** is checked for equality. The program does not know which class can replace another: “F 120” instead of “F 90” appears as a deviation. Check such cases yourself.
- **{{G_Rauch}}:** target and planned state are entered on the unit because they concern the whole stairwell. The program does not check compliance with building regulations.
- **{{U_GemeinsameAusstattung}}**, such as a smoke extraction system with its maintenance, belongs to the unit. It counts exactly once in costs, quantities and maintenance. In costs by storey it is listed under “{{A_OhneGeschoss}}”. If you evaluate a single storey only, it is not included.

The program calculates the range of storeys, the area of all rooms and the **{{B_Gesamthoehe}}**: from the floor of the lowest room to the ceiling of the highest. This needs the elevation of the storeys and the clear height of the highest room. If one of them is missing, the value stays empty. If a storey in between has no room of the unit, a note appears.

The [Excel template](#import-vorlage) has a sheet for room units and a column for them with rooms, equipment and maintenance. For equipment, enter either a room or a room unit. In IFC files the unit is a zone (`IfcZone`) with all its rooms.

### Indicators and classification {#kennzeichen}

Buildings, storeys, zones, room units, rooms, walls and all components have the group **{{G_Kennzeichen}}**; for rooms it is on the Architecture tab. Both entries are optional.

- **{{F_Kennzeichen}}:** identifies exactly one object, for example `+A.EG.0.1.2`. It occurs only once in the whole project. If it is taken, the message names the object that already has it. Your project team decides how the indicators are structured.
- **{{F_Klasse}}:** assigns the object to a class, for example “office room”. Many objects can share the same code, including room types. On the project page, enter under **{{G_Klassifizierung}}** which system the codes come from.

For many rooms and components, the [Excel template](#import-vorlage) is quicker. You can also set the classification code for several rows at once in the [lists](#listen). Duplicating copies the code but not the indicator.

In the [IFC output](#ausgabe), codes are written as classification references and indicators as properties. This applies to everything the file contains as an object of its own: buildings, storeys, zones, room units, rooms, doors, windows and equipment; room types only have the code.

The program does not include a classification and checks neither codes nor the structure of indicators. The VDI 6070 rules for reference indicators are not built in.

### Own properties {#eigene-merkmale}

If the client requires room data that has no field, such as the live load, the project administration defines it on the project page under **{{Typen_Merkmaldefinition}}**. Own properties exist only for rooms and only in the project they were created in.

- **{{F_Name}}:** label in forms and lists. The program does not translate it, all users see the same text.
- **{{F_Kennung}}:** fixed short name for files. If the field is left empty, it is derived from the name. It cannot be changed later.
- **{{F_Art}}:** {{E_Merkmalart_Text}}, {{E_Merkmalart_Zahl}}, {{E_Merkmalart_JaNein}} or {{E_Merkmalart_Auswahl}} from your own list.
- **{{F_Fach}}:** whoever may edit this discipline enters the values.
- **{{F_Vergleich}}:** with “at least”, “at most” or “equal” you set a target on the room type or the [room unit](#raumeinheiten). The [target/actual comparison](#raum-uebersicht) checks it for every room concerned.
- **{{G_IfcZiel}}:** property set and name, if the client prescribes them. Otherwise the property is written under its identifier to the set `HSRaumbuch_Merkmale`.

Enter the values on the room’s **{{G_Merkmale}}** tab; for many rooms, the [list](#listen) or the [Excel template](#import-vorlage) is quicker. They also appear in the room data sheet, property list, JSON and IFC. The import of your own lists and the IFC import do not read them.

Once values are stored, a property can no longer be deleted and its type cannot be changed. Clear **{{F_Aktiv}}** instead: the property disappears everywhere, the values are kept.

### The room {#raum}

Every room has tabs for the disciplines. At the top right you export the **{{A_Raumblatt}}** as PDF or copy the room with **{{U_Duplizieren}}**. Details, walls, windows and equipment are copied, but not doors, attachments, defects or individual values such as area or heat demand.

**{{U_WerteUebernehmen}}** in the discipline tabs copies details from another room. You choose the groups of fields and see beforehand what will change.

### Overview tab {#raum-uebersicht}

![Overview of a room with calculated values and target/actual comparison](bild:raum-uebersicht)

- **{{A_Berechnet}}:** volume, air flows, wall areas and perimeter. The program always calculates them afresh; you cannot overwrite them.
- **{{U_SollIst}}:** all requirements for the room with target, origin of the target, actual value and state. **{{E_Erfuellung_Offen}}** means that there is no actual value yet.
- **{{Typen_Anhang}}:** floor plans, photos and data sheets for the room.

### 3D tab {#raum-3d}

![3D view of a room with walls, windows, door and radiator](bild:raum-3d)

The room as a rotatable picture with walls, windows, doors and radiators. Walls that would block the view are shown as lines only.

- **Rotate:** drag with the mouse button pressed or with one finger.
- **Zoom:** mouse wheel or two fingers.
- **Move:** drag with the right mouse button.
- The buttons above the picture do the same, also by keyboard. **{{U_3dZurueck}}** returns to the initial view.

The program always calculates the shape afresh from the room data:

1. After an import from [DXF](#import-dxf) or [IFC](#import-ifc), the outline from the drawing applies, including slanted and curved walls. Rooms from an earlier import receive it when you import the same file again.
2. Otherwise it follows from the wall lengths. Name the walls clockwise by compass direction: N, E, S, W, or N1, N2 and so on if there are several. The program recognises angled rooms with right-angled corners if the area is entered too.
3. If the lengths do not match, a rectangle with the correct area is shown instead.

**{{F_AbstandMm}}** sets the position of windows, doors and radiators in the wall, measured from the left corner when you stand in the room facing the wall. If the field is empty, the program spaces the components evenly. Below the picture you can read what was assumed or does not fit. Colours appear if they are entered as RAL numbers, and only approximately.

### Architecture tab {#raum-architektur}

![Architecture tab with room details, floor and ceiling](bild:raum-architektur)

This holds number, name, room type, use, area type according to DIN 277, area and height, and the floor and ceiling structure with colour. The structures come from the [catalogues](#kataloge). Quantities and prices later depend on them.

Under **{{G_Soll}}** you can give the room its own targets. They take precedence over the target from the requirements (area) and from the room type. Empty fields take the target from there.

### Walls tab {#raum-waende}

Create the walls first: windows, doors, radiators and sanitary items always belong to a wall. Tick **{{F_Aussenwand}}** where it applies. The cost group depends on it.

### Windows tab {#raum-fenster}

Dimensions, glazing, burglary protection and **{{F_Sonnenschutz}}** for each window.

### Doors tab {#raum-tueren}

A door exists only once, even if it connects two rooms. **+ {{Typ_Tuer}}** creates a new one. **+ {{Typ_Tuerseite}}** assigns an existing door to the wall of this room. A door connects at most two walls. Each assignment holds access control, door opener and hinge side.

### HVAC tab {#raum-hls}

![HVAC tab with indoor climate and ventilation](bild:raum-hls)

Heating, cooling and ventilation of the room, below them radiators, sanitary items, service connections and drainage. For ventilation, **{{F_Luftvorgabe}}** determines what is fixed: the air change rate or the supply air. The program calculates the other value. If supply and extract air differ, a notice appears.

You can take radiators from manufacturer data with **{{U_AusVdi}}** once an administrator has imported it.

### Electrical/IT tab {#raum-elt}

Luminaires, electrical and data connections and fire detectors.

### Protection & hygiene tab {#raum-schutz}

Fire, sound and thermal protection, accessibility, hygiene and drinking water outlets with flushing interval.

### Equipment tab {#raum-ausstattung}

Furniture, devices and laboratory equipment with manufacturer and maintenance. Equipment of the [room unit](#raumeinheiten) is shown below, read-only.

### Own properties tab {#raum-merkmale}

Additional data defined for this project. The tab only appears if there is any, see [own properties](#eigene-merkmale).

### Acceptance tab {#raum-abnahme}

![Acceptance tab with trades and checklist](bild:raum-abnahme)

This tab is made for work on site, also on a tablet. It needs a connection to the server.

1. **{{U_GewerkeWaehlen}}:** Define once which trades concern this room. The trades for the recorded components are suggested.
2. Tap a trade. Dates, checklist and defects appear below.
3. Answer the check items with **{{E_Ergebnis_InOrdnung}}**, **{{E_Ergebnis_NichtInOrdnung}}** or **{{E_Ergebnis_Entfaellt}}**. If something is not in order, you can record a defect straight away.
4. **{{U_MangelAnlegen}}:** description, company, deadline and photos. Tick **{{F_Wesentlich}}** if the defect prevents acceptance.
5. **{{U_AusgefuehrtMelden}}** as soon as the work is done.
6. **{{U_Abnehmen}}** is reserved for site management and project managers. It is possible only when all check items are answered and no major defects are open. The results are then locked.

Once a defect has been remedied, the designers or site management report it as fixed. Site management confirms it with **{{U_MangelGeprueft}}**. An acceptance can be withdrawn by giving a reason.

**{{A_Checkliste}}** prints a sheet to fill in on paper, **{{A_Abnahmeprotokoll}}** the results with signature fields.

### History tab {#raum-verlauf}

All changes to this room and its components, the latest first. Changes across the whole project are under [Development](#entwicklung).

## Model {#modell}

This page shows the whole building from an IFC file, with the rooms of the room book inside it. You do not need the CAD program for this.

1. Open the file under **{{U_Import}}**, see [Building model (IFC)](#import-ifc).
2. Choose **{{U_ModellAblegen}}** there. You need the right to change architecture data. A file with the same name replaces the earlier version.
3. Import the rooms with **{{U_Uebernehmen}}** so that they appear in the model.

In the view:

- **{{Typ_Geschoss}}** shows a single storey.
- **{{U_Bauteile}}** makes walls, slabs and everything else transparent or solid, or hides them.
- **{{U_NurRaumbuch}}** highlights doors and windows that are missing from the model, see [Differences](#modell-unterschiede).
- **Selecting a room:** click it in the drawing or choose it under **{{Typ_Raum}}**. **{{U_RaumOeffnen}}** takes you to its data.
- **Rotating and zooming:** as in the [3D tab](#raum-3d), with the mouse or the buttons.

The components come from the file, the rooms from the room book. If a room does not match the model, one of the two is out of date. Rooms without a readable outline are missing from the view; the number is shown above the drawing.

The browser calculates the model. Large files take from a few seconds to about a minute, and a tablet may reach its limits. The model cannot be edited.

### Doors and windows missing from the model {#modell-unterschiede}

If you add a door or window in the room book, it is not yet in the IFC file. The view therefore compares the two and highlights what is only in the room book. Anything already in the model is not shown twice.

- The missing components are listed below the drawing, each with a link to its room.
- Type, wall, position and height are compared. If the distance in the wall has not been entered, a component of the same type in the same wall is enough. The drawing then shows such a component at an assumed position.
- The room must have been imported from this model. The list states how many components could not be compared.
- Components that are only in the model are not reported.

The IFC file stays unchanged, also when you download it with room data. Add the components in the CAD program and import the new file, and the notice disappears.

### Room data back into the model {#modell-raumdaten}

**{{U_ModellRaumdaten}}** creates a copy of the saved model in which the rooms carry the data of the room book. Read access is enough.

- **Beforehand** you see which rooms exist in both and which only in the model or only in the room book. Rooms are linked by their identifier (GlobalId), not by room number.
- **Added** are property sets with names such as `HSRaumbuch_Soll`: room data, applicable targets, technical equipment, reference indicator and classification code, in the language set under **{{G_Austausch}}**. Anything not specified is left out, prices are never included. [Own properties](#eigene-merkmale) are written to the set defined for them. If a room in the model already has a set of that name from another source, that set stays unchanged and the values go to `HSRaumbuch_Merkmale`.
- **Unchanged** are components, geometry, quantities and existing properties. If the model already contains sets from an earlier run, only those are replaced.

This works with IFC 2x3, IFC 4 and IFC 4x3.

Your CAD model does not change, and the saved file stays as it is. Whether and how a CAD program takes over the properties from the new file depends on the program. IFC viewers show them among the properties of the room.

## Requirements {#bedarf}

![Room requirements with target/actual comparison](bild:bedarf)

Here you define how many rooms of each type are needed, per building and with a target area if you like. The **{{U_SollIst}}** shows how many rooms already exist. Only rooms with an assigned room type are counted. Below are the areas according to DIN 277.

**{{U_RaeumeErzeugen}}** creates missing rooms. Choose storey, zone, start of the room number and quantity. You see the numbers before creating them. The rooms receive name, use and area category of the room type. Area and technical values stay empty until they are planned or come from an [import](#import). Until then the table shows how many rooms have no area yet. If a number is already taken, no room is created.

## Costs {#kosten}

![Cost calculation with totals per cost group](bild:kosten)

You only see this page with the right to view costs. All unit prices are net. The cost groups are structured according to the German standard DIN 276.

### Two views of the costs {#kosten-sichten}

- **{{A_Kostenrahmen}}** (early): target areas from the requirements times the cost index of the room type.
- **{{A_Kostenberechnung}}** (later): quantities from the room book times the unit prices of the project.

They stand on their own and are never added together.

VAT, price adjustment and contingency apply to both views and are set for each project. Only administrators can change them, next to the total with **{{U_ProzenteAendern}}**.

### Maintaining prices {#kosten-preise}

1. On the tab **{{Typen_Preisposition}}**, fetch your office’s price list with **{{U_ZentraleUebernehmen}}**. The project then works with its own copy.
2. Add missing prices. The tab **{{U_FehlendeAngaben}}** lists all components without a price or quantity. They are missing from the total.

The most important fields of a price:

| Field | Meaning |
|---|---|
| **{{F_Preisposition_Schluessel}}** | Structure, type or kind the price applies to. Empty means: all components of this kind without a price of their own. |
| **{{F_Kostengruppe}}** | classification according to DIN 276 |
| **{{F_Gewerk}}**, **{{F_Langtext}}** | for **{{A_Lv}}** and the tender |
| **{{F_Zaehlweise}}** | “Per room side” for plaster and paint. “Shared component” for the core of an internal wall: it is recorded in both rooms and therefore counts half in each. |

Several prices per component are possible, such as door leaf and frame. Each door counts once. Price the structural slab of a storey **only in the floor or only in the ceiling**, otherwise it counts twice.

### Exports {#kosten-ausgaben}

PDF and Excel contain totals and individual quantities. **{{A_Lv}}** is an Excel workbook with quantities and texts per trade and an empty price column. It serves as a basis for tendering. Your prices are not included. For GAEB files, create a [tender](#kosten-ausschreibung).

### Tendering with GAEB {#kosten-ausschreibung}

GAEB is the usual format in Germany for exchanging bills of quantities between planners, tendering software and bidders.

1. Enter a detailed text under **{{F_Langtext}}** for the prices. It describes the work to the bidders. If it is missing, only the name appears there.
2. On the tab **{{U_Ausschreibung}}**, create a bill of quantities with **{{U_AusschreibungNeu}}** and select the trades. Only components with a price and a quantity are included.
3. Download the file you need:

| File | Purpose | Prices |
|---|---|---|
| **X83** | request for bids, for the bidders | none |
| **X81** | specification, for further work in tendering software | none |
| **X82** | cost estimate, for internal use only | your prices |

A tender is frozen: later changes to rooms or prices no longer affect it. If the quantities have changed, create a new one.

**{{U_GaebFassung}}:** The default is 3.3. Version 3.4 of September 2026 is newer but not compatible with 3.3. If in doubt, ask the recipient.

**{{U_AngebotEinlesen}}:** Choose the bidder’s X84 file next to the tender. For each item you see the current and the offered price, and you tick the prices the project should take over. Items with discrepancies cannot be selected; the reason is shown next to them. Discounts are not included. You can look at several bids one after the other, but there is no price comparison table.

Orders, variations, site measurement and invoices still belong in tendering software.

## Development {#entwicklung}

![Development with chart and saved states](bild:entwicklung)

- **{{U_StaendeVergleichen}}:** With **{{U_StandFesthalten}}** you record quantities and costs at a milestone, such as “Design”. After working days with changes, the program saves a state by itself. Then choose two states and see the differences per cost group, trade, building, storey, room or item.
- **{{U_Aenderungen}}:** Who changed what in the selected period? You can filter by person and kind.

Both can be exported to Excel. Costs are only included if you have the right to view them.

## Site {#baustelle}

### Construction status {#baustelle-bauablauf}

![Construction status: rooms and trades with their status](bild:baustelle)

The table shows the status for every room and trade: planned, completed or accepted. A dash means that the trade does not concern the room. Tick several rooms to edit them together:

- **{{U_GewerkeVorschlagen}}** creates the trades for the recorded components.
- **{{U_TermineSetzen}}** sets start and end of a trade.
- **{{U_StandSetzen}}** changes the status. Either everything is saved or nothing.

### Schedule {#baustelle-termine}

![Schedule as a bar chart per trade](bild:termine)

For each trade a bar shows the planned period across all rooms. The blue part is completed, the dashed line is today. **{{U_ImVerzug}}** counts rooms whose planned end has passed and that are not completed. The program does not calculate dependencies between trades.

### Defects {#baustelle-maengel}

All defects of the project, filtered by building, trade, company and status. The PDF export contains the photos and is suitable for passing on to a company. Defects are recorded and edited in the room on the [Acceptance](#raum-abnahme) tab.

## Maintenance {#wartung}

![Maintenance by due date](bild:wartung)

The page lists all components with a maintenance or flushing interval by due date. Enter the interval at the component: equipment, radiators, doors, fire detectors and water outlets. If the start is missing, it says **{{E_Friststufe_Unbekannt}}**. Tick completed entries and choose **{{U_ErledigtMelden}}**. You set the intervals yourself; the program does not specify legal deadlines.

## Lists {#listen}

![List of rooms with filter row](bild:listen)

Lists show one subject across all rooms, such as all doors or luminaires.

- **Filter and sort:** filter in the row below the headings, click a heading to sort.
- **{{U_Spalten}}** selects the attributes shown.
- **{{U_AnsichtSpeichern}}** stores columns and filters for everyone in the project.
- **{{U_Sammelaendern}}** gives all ticked entries the same value. You see beforehand how many will change.
- **Excel, PDF and CSV** contain exactly what the list shows.
- **{{A_GlobalId}}** is an additional column of the room list: the identifier of the room in IFC files, read-only.

## Reports and export {#ausgabe}

![Reports and export](bild:ausgabe)

First choose the scope: whole project, one building or one storey.

| Export | What for |
|---|---|
| **{{A_Raumblatt}}** (PDF, Word) | all details per room. You can continue editing the Word file. |
| **{{A_Massen}}** (PDF, Excel) | areas per structure, skirtings, door groups, luminaires, air outlets |
| **{{A_Sicherheit}}** (PDF) | access controls, contacts and resistance classes |
| **{{A_Merkmalliste}}** (Excel) | all attributes one below the other. The structure is based on VDI 6070; conformity is not promised. |
| **{{U_Vorlage}}** (Excel) | for filling in and importing again |
| **{{U_Bim}}** | rooms with room type, targets and equipment, doors and windows, each with attributes and quantities for BIM programs. Anything not specified is left out, costs are never included. 3D geometry only for [rooms from an IFC model](#import-ifc) |
| **{{U_Austausch}}** (JSON) | all data for other programs |

## Import {#import}

Every import first shows a preview: What is new, what changes, what is wrong? Data is saved only with **{{U_ImportUebernehmen}}**, and then all or nothing. Rooms missing from the file are never deleted.

### Excel template {#import-vorlage}

Download the template with the existing data, complete it in Excel and import it again. It contains all lists and selection values. Leave the column **ID** unchanged: rows without an ID are created as new. If someone has changed a record in the meantime, the preview reports this as an error.

### Your own list (Excel, CSV) {#import-liste}

![Importing your own list with assigned columns](bild:import-liste)

For room lists from other sources, such as the client’s room schedule:

1. Choose the file (`.xlsx` or `.csv`). Save old `.xls` files as `.xlsx` in Excel first.
2. Check the sheet and the row with the headings.
3. Assign the columns. The program recognises common names itself. The room number is mandatory.
4. **{{U_VorschauErstellen}}** and then apply. You can skip rows with errors.

The program converts heights in metres to millimetres. Missing buildings, storeys and zones are created if you have the right to do so.

### CAD drawing (DXF) {#import-dxf}

![Importing a CAD drawing](bild:import-dxf)

1. In your CAD program, draw every room as a **closed polyline** on a layer of its own. Number and name are placed inside the outline as text or room tag.
2. Save the drawing as **DXF in text format (ASCII)**. HS-Raumbuch cannot read DWG files.
3. Choose the file, then the layer of the outlines, the drawing unit and the storey. Check a room area you know in the preview. If it is wrong, the unit is usually the cause.
4. **{{U_WaendeAusUmriss}}** creates a wall with its length for each edge.

The area comes from the outline, even with curved walls. The [3D tab](#raum-3d) of the room then shows the outline.

### Building model (IFC) {#import-ifc}

Buildings, storeys and rooms with area and height are imported, and furnishings if you wish. Export the model from your CAD program including rooms (`IfcSpace`) as `.ifc` or `.ifczip`. If there is a new version of the model, simply import it again. Your other details are kept. The [3D tab](#raum-3d) then shows each room on its own with its outline. To see the whole building under [Model](#modell), save the file with **{{U_ModellAblegen}}**.

- **Recognition:** Rooms are recognised by their identifier in the model (GlobalId), even if the room number changes. Rooms without a stored identifier are found by building and number. If the new number is already in use, the preview reports an error and changes nothing.
- **Outline:** Vertically extruded bodies and bodies made of flat faces are read. The preview lists anything that was not imported, such as openings in the floor plan.
- **Back to your CAD program:** In the IFC output, rooms that came from a model have a 3D body, their position in the model and their identifier. If they were imported before version 1.4.0, import the model once more. All other rooms contain only properties and quantities. If the file should contain the whole building, use [model with room data](#modell-raumdaten).

## Administration {#verwaltung}

Only administrators see these pages.

### Central prices {#preise}

Your office’s price list as a template for all projects. Changes take effect in a project only when someone there copies the prices again. Good project prices can be returned from the costs page with **{{U_InZentraleUebernehmen}}**.

### Catalogues {#kataloge}

![Catalogues with selection values in four languages](bild:kataloge)

All selection lists of the program: uses, wall, floor and ceiling structures, trades, check items, cost groups and more. Every value has texts in four languages. A value cannot be deleted because rooms may use it. Remove the tick **{{F_Aktiv}}** instead.

**{{U_VdiTitel}}** imports manufacturer files according to VDI 3805 part 6.

### Users {#benutzer}

![Users, backup and certificate](bild:benutzer)

1. **{{U_KontoAnlegen}}:** user name, display name and initial password. Ask the person to change the password after signing in for the first time.
2. Then open the account with **{{U_Bearbeiten}}** and assign role, disciplines and the right to view costs for each project, see [Roles](#rollen).
3. When someone leaves, remove the tick **{{F_Aktiv}}**. The history then keeps the name.

If a password has been forgotten, an administrator sets a new one here. If the only administrator has forgotten their password, `HS-Raumbuch.exe /reset-admin` on the server helps.

Below are the backup and the certificate with expiry date and fingerprint.

## Common questions {#fragen}

**A field is grey.** You lack the right for this discipline, or the trade has already been accepted.

**The wall area is 0.** No walls have been created yet, or length or height is missing.

**A door is in the wrong room.** Delete the door assignment, not the door, and assign it to the right wall.

**The cost total looks too low.** Check the tab **{{U_FehlendeAngaben}}**.

**“The connection to the server was lost.”** The Wi-Fi was gone for a moment or the server was restarted. The program reconnects by itself. Unsaved entries may be lost.

**Can I work without a network?** No. For basements without reception, print the empty **{{A_Checkliste}}** and enter the results later.
