HS-Raumbuch 1.11.1
==================
HubeSoft - MIT License - https://hubesoft.de

Room data for planning and operation: one central room book for the whole
team, used in the browser.

The full manual is Manual.en.pdf next to this file. In the program, the "?"
button opens it.

Installation
------------
Requirement: Windows 10/11 or Windows Server 2019 or later (64-bit) on ONE
computer in the network (the "server"). It must be switched on while people
are working. The workplaces only need a current browser.

1. Run HS-Raumbuch_Setup.exe on the server (administrator rights required).
   It sets up the Windows service "HS-Raumbuch" and, if you like, the
   firewall rule for private and domain networks.
2. On the server, open https://localhost:5443 and create the administrator
   account. For security this first step only works on the server itself.
3. Under "Users", create the accounts for your colleagues. They open
   https://<server name>:5443

Windows SmartScreen: Program and setup are not digitally signed. Windows may
therefore report "Windows protected your PC". Choose "More info" > "Run
anyway".

Certificate warning in the browser
----------------------------------
The connection is encrypted. The program creates the certificate for this
itself, so browsers do not know it and show a warning. You have two options.
The manual describes them step by step, also for tablets and company networks.

- Register the certificate: copy https.cer from the data folder to each
  workplace and run there as administrator:
    certutil -addstore Root https.cer
  Only do this with the file from your own server.
- Use your own certificate: enter the PFX file under "Certificate" and its
  password under "CertificatePassword" in settings.json. The service account
  needs read access to the file.

If the server gets a new name or address, delete https.pfx and restart the
service. A new certificate is then created. It is also renewed automatically
before it expires (after about two years); register https.cer again then.

Data and settings
-----------------
Data folder: C:\ProgramData\HubeSoft\HS-Raumbuch
Only administrators and the service may open it.

  raumbuch.db      Database. Must be on a local disk, not on a network share.
  backup\          Daily backups
  modelle\         Building models for the model view, not in the backup
  settings.json    Port, certificate, time and number of backups
                   (BackupHour, BackupKeep), other backup folder
                   (BackupFolder; the account "NT SERVICE\HS-Raumbuch"
                   needs write access there)

Changes to settings.json take effect after restarting the service. If you
change the port, the address and the shortcuts change as well.
The backups are on the same disk. Copy them regularly to another device.

Command line
------------
In a command prompt run as administrator, in the program folder:

  HS-Raumbuch.exe /backup            Create a backup now
  HS-Raumbuch.exe /restore:FILE      Restore a backup. Stop the service first
                                     (net stop HS-Raumbuch), then start it
                                     again (net start HS-Raumbuch).
  HS-Raumbuch.exe /reset-admin       New password for the administrator
  HS-Raumbuch.exe /help              All parameters

Trying it out without installation
----------------------------------
Extract the ZIP file and run in a command prompt:
  HS-Raumbuch.exe /data:C:\Folder /demo
This creates a sample project. The window shows the address, user name and
password. Ctrl+C quits the program.

Notes
-----
- Language and appearance (light, dark, like system) are chosen at the top
  right.
- The structure of the output is oriented towards VDI 6070. Conformity with
  the guideline has not been checked and is not claimed.
- The IFC file contains rooms with room type, targets, equipment,
  properties and quantities. Only rooms imported from an IFC model have 3D geometry.
- Uninstalling keeps the data folder.

License
-------
HS-Raumbuch: MIT License, Copyright (c) 2026 HubeSoft (see LICENSE.txt).
Included components: see THIRD-PARTY-NOTICES.txt.

Versions
--------
1.11.1 Improved: image attachments are recognised by their content instead of
       the type reported by the browser. Files that only pretend to be images
       are no longer displayed, only offered for download.
1.11.0 New: room units group rooms across several storeys, such as
       stairwells, shafts and atria. Requirements, smoke extraction and
       shared equipment are entered once on the unit, areas and components
       still on the room. Also in lists, Excel, JSON and IFC.
       New: fire protection as a requirement in the target/actual comparison.
1.10.0 New: the model view shows doors and windows that are in the room book
       but missing from the IFC model: highlighted, optional and listed with
       a link to the room.
       Fixed: for rooms with an imported outline, opposite walls (N and S,
       E and W) could be swapped in the 3D view.
1.9.0  New: own properties for rooms (text, number, yes/no, selection),
       defined per project. With targets on the room type, discipline and a
       free choice of name in IFC files; also in lists, Excel and JSON.
       Fixed: typing right after opening a page could lose the first entry.
1.8.0  New: download the model with room data. Writes the room book data to
       the rooms in a copy of the IFC model (IFC 2x3, 4, 4x3); components and
       geometry stay unchanged. The room list and JSON contain the GlobalId
       of the rooms.
1.7.0  New: reference indicator and classification code for buildings,
       storeys, zones, rooms and components. Indicators are unique within
       the project. Codes appear in IFC files as classification references.
1.6.0  New: target and actual values are separate. Requirements are met, deviate
       or are open; rooms can have their own targets, and room types also cover
       humidity, cooling, sound level and reverberation time. Created rooms no
       longer contain target values as actual values. Rooms created earlier
       stay unchanged, please check them.
       New: IFC files contain room type, targets, services and equipment.
       Changed: yes/no fields can be “not specified”. The update turns every
       “No” into “not specified”. “Cooling required” and “Sound level, max.”
       are now part of the room’s targets. Please download Excel templates
       again.
       Fixed: the room overview includes walls, radiators, luminaires and
       connections again.
1.5.2  Changed: only administrators can change VAT, price adjustment and
       contingency of a project.
1.5.1  New: VAT, price adjustment and contingency can be changed for each
       project directly on the costs page.
       Fixed: after deleting the sample project, /demo can create it again. An
       existing central price list is no longer changed by it.
1.5.0  New: model view. Shows the whole building from an IFC file in the
       browser; click a room to open its data.
1.4.0  New: rooms from an IFC model are recognised by their identifier, even
       after renumbering, and are exported with 3D geometry at their position
       in the model. The IFC import reads more kinds of geometry and lists
       anything it could not import.
1.3.0  New: tendering with GAEB DA XML 3.3 and 3.4. Export X81, X82 and
       X83 files, import bids (X84) and take over prices.
1.2.0  New: 3D view of each room to rotate and zoom. DXF and IFC imports now
       keep the outline of the room; windows, doors and radiators have a
       field for their position in the wall.
1.1.0  New: room programme, costs, comparison of planning states, building
       site with schedule, checklists, defects and acceptance, maintenance,
       site management role, Word output, bill of quantities, import of your
       own lists, DXF drawings and IFC models, manual. New certificates come
       from their own issuer; an existing one stays in use.
1.0.0  First version in German, English, Spanish and French.
