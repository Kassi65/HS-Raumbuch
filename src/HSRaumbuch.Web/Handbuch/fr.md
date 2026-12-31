# HS-Raumbuch – Manuel d’utilisation

HS-Raumbuch rassemble en un seul endroit toutes les informations sur les locaux d’un projet de construction : du programme à la réception sur le chantier, en passant par l’avant-projet et le projet d’exécution. Tous les intervenants travaillent en même temps, dans le navigateur, avec les mêmes données.

Le manuel comporte trois parties : **mise en place** (pour la personne qui s’occupe du serveur), **utilisation** (pour tous) et **administration** (pour les administrateurs). Le bouton **?** en haut du programme ouvre le chapitre de la page affichée.

## Installation {#installation}

### Configuration requise {#voraussetzungen}

- **Un ordinateur comme serveur** sous Windows 10, Windows 11 ou Windows Server 2019 ou plus récent (64 bits). Il doit être allumé tant que l’on travaille. Aucun autre logiciel, comme .NET ou une base de données, n’est nécessaire.
- **Les postes de travail et les tablettes** n’ont besoin que d’un navigateur récent (Edge, Chrome, Firefox ou Safari) et d’une connexion au serveur.
- L’installation demande des **droits d’administrateur** sur le serveur.

> HS-Raumbuch est conçu pour votre propre réseau. N’ouvrez pas le port sur Internet. Pour un accès de l’extérieur, par exemple depuis le chantier, utilisez un VPN.

### Lancer l’installation {#setup}

1. Lancez `HS-Raumbuch_Setup.exe` sur le serveur. Le programme n’est pas signé numériquement. Si Windows affiche « Windows a protégé votre ordinateur », choisissez **Informations complémentaires**, puis **Exécuter quand même**.
2. Choisissez la langue, puis confirmez la licence et le dossier du programme.
3. Laissez cochée la tâche **Autoriser l’accès depuis d’autres ordinateurs du réseau**. Elle crée une règle dans le pare-feu Windows pour les réseaux privés et de domaine. Sur un réseau que Windows considère comme « public », l’accès reste bloqué.
4. À la fin, la page `https://localhost:5443` s’ouvre. Un avertissement de certificat est normal la première fois, voir [Certificat](#zertifikat).

L’installation crée le service Windows « HS-Raumbuch ». Il démarre avec l’ordinateur, même si personne n’ouvre de session.

Pour installer sans aucune question :

```
HS-Raumbuch_Setup.exe /VERYSILENT /LANG=fr /TASKS="firewall"
```

### Premier démarrage {#ersteinrichtung}

1. Ouvrez `https://localhost:5443` sur le serveur. Pour des raisons de sécurité, cette étape (**{{U_Einrichtung}}**) n’est possible que directement sur le serveur.
2. Indiquez le nom affiché, le nom d’utilisateur et le mot de passe du premier compte administrateur. Le mot de passe doit comporter au moins 10 caractères.
3. Créez les comptes des autres personnes sous **{{U_Benutzer}}**, voir [Utilisateurs](#benutzer).
4. Communiquez l’adresse : `https://<nom du serveur>:5443`. Windows affiche le nom du serveur sous **Paramètres › Système › Informations système**.

### Essayer sans installer {#ausprobieren}

Décompressez `HS-Raumbuch.zip` et lancez dans une invite de commandes :

```
HS-Raumbuch.exe /data:C:\RaumbuchTest /demo
```

Un projet d’exemple avec des données inventées est créé. La fenêtre affiche l’adresse, le nom d’utilisateur et le mot de passe. **Ctrl+C** arrête le programme.

### Dossier de données et réglages {#datenordner}

Toutes les données se trouvent dans `C:\ProgramData\HubeSoft\HS-Raumbuch`. Seuls les administrateurs et le service peuvent ouvrir ce dossier.

| Fichier | Contenu |
|---|---|
| `raumbuch.db` | Base de données. Elle doit se trouver sur un disque local, pas sur un partage réseau. |
| `backup\` | sauvegardes quotidiennes |
| `modelle\` | maquettes pour la [vue de la maquette](#modell) |
| `settings.json` | réglages, voir ci-dessous |
| `https.pfx`, `https.cer` | certificat généré par le programme, voir [Certificat](#zertifikat) |

`settings.json` contient :

| Nom | Signification | Valeur initiale |
|---|---|---|
| `Port` | Port du site web. Avec 443, l’adresse n’a pas besoin de numéro. Vérifiez d’abord qu’aucun autre programme ne l’utilise. | 5443 |
| `Certificate` | votre propre certificat (fichier PFX) | vide |
| `CertificatePassword` | mot de passe de ce fichier | vide |
| `BackupHour` | heure de la sauvegarde quotidienne | 2 |
| `BackupKeep` | nombre de sauvegardes conservées | 14 |
| `BackupFolder` | autre dossier pour les sauvegardes. Le compte `NT SERVICE\HS-Raumbuch` doit pouvoir y écrire. | vide |

Modifiez le fichier avec un éditeur lancé **en tant qu’administrateur**. Dans les chemins, doublez les barres obliques inverses : `"D:\\Sauvegarde"`. Les modifications prennent effet après le redémarrage du service :

```
net stop HS-Raumbuch
net start HS-Raumbuch
```

Si vous changez le port, adaptez aussi les raccourcis du menu Démarrer et du bureau.

### Sauvegarder et restaurer {#sicherung}

Le programme sauvegarde la base de données chaque nuit et avant chaque mise à jour. Pour sauvegarder tout de suite, allez sous **{{U_Benutzer}}** et choisissez **{{U_JetztSichern}}**.

> Au départ, les sauvegardes se trouvent sur le même disque que les données. Copiez-les régulièrement sur un autre appareil ou indiquez un second disque dans `BackupFolder`.

Les maquettes du dossier `modelle\` ne font pas partie de la sauvegarde. Conservez les fichiers IFC pour pouvoir les enregistrer à nouveau à tout moment. Les données des locaux ne sont pas concernées.

Pour restaurer une sauvegarde, ouvrez une invite de commandes en tant qu’administrateur :

```
cd "C:\Program Files\HubeSoft\HS-Raumbuch"
net stop HS-Raumbuch
HS-Raumbuch.exe /restore:"C:\ProgramData\HubeSoft\HS-Raumbuch\backup\FICHIER.db"
net start HS-Raumbuch
```

L’état actuel est d’abord sauvegardé.

### Mettre à jour et désinstaller {#aktualisieren}

**Mettre à jour :** lancez le nouveau programme d’installation sur le serveur. Il arrête le service, remplace le programme et le redémarre. Les données et réglages sont conservés. Choisissez un moment où personne ne travaille.

**Depuis une version antérieure à la 1.6.0 :** un « Non » ne se distinguait pas de « non renseigné ». Lors de la mise à jour, chaque « Non » devient donc « non renseigné », chaque « Oui » est conservé. « Refroidissement requis » et « Niveau sonore max. » figurent ensuite dans les exigences propres au local (onglet Architecture). Téléchargez de nouveau les modèles Excel déjà téléchargés. Les locaux créés à partir des besoins par une version antérieure contiennent toujours des valeurs cibles comme valeurs réelles. Le programme ne peut pas les distinguer des valeurs étudiées ; vérifiez-les vous-même.

**Désinstaller :** sous **Paramètres › Applications**. Le dossier de données reste en place jusqu’à ce que vous le supprimiez.

### Ligne de commande {#befehlszeile}

| Paramètre | Effet |
|---|---|
| `/port:5443` | port HTTPS |
| `/data:DOSSIER` | autre dossier de données |
| `/lang:fr` | langue par défaut : `de`, `en`, `es` ou `fr` |
| `/demo` | créer le projet d’exemple s’il n’y a encore aucun projet |
| `/backup` ou `/backup:DOSSIER` | sauvegarder la base de données et quitter |
| `/restore:FICHIER` | restaurer une sauvegarde, arrêter le service auparavant |
| `/reset-admin` ou `/reset-admin:NOM` | nouveau mot de passe pour un compte administrateur |
| `/version`, `/help` | afficher la version ou l’aide |

## Certificat du site web {#zertifikat}

### De quoi s’agit-il ? {#zertifikat-grundlagen}

Le navigateur ne communique avec le serveur que de façon chiffrée (HTTPS). Le certificat prouve que c’est bien votre serveur qui répond. Le navigateur affiche un avertissement tant qu’il ne connaît pas l’émetteur du certificat. La connexion est chiffrée même dans ce cas, mais l’avertissement est gênant et personne ne peut le distinguer d’un vrai danger. Configurez donc le certificat dès le début.

| Voie | Convient pour | Travail |
|---|---|---|
| **A** – installer le certificat généré | petits bureaux, peu d’appareils | une fois par appareil, puis à nouveau après un peu plus de deux ans |
| **B** – certificat autosigné avec votre propre nom | comme A, si le serveur doit porter un autre nom | comme A, plus PowerShell une fois |
| **C** – autorité de certification de l’entreprise | entreprises avec un domaine Windows | uniquement sur le serveur, les postes lui font déjà confiance |
| **D** – certificat d’une autorité publique | entreprises ayant leur propre domaine Internet | uniquement sur le serveur, à renouveler chaque année ou plus souvent |

### Voie A : installer le certificat généré {#zertifikat-selbst}

Au premier démarrage, HS-Raumbuch génère lui-même un certificat. Il est valable pour le nom de l’ordinateur, pour `localhost` et pour les adresses IP que le serveur possède à ce moment. Il ne reste plus qu’à faire en sorte que les appareils lui fassent confiance.

**1. Obtenir le fichier.** Le plus sûr est de copier `https.cer` depuis le dossier de données du serveur, par exemple avec une clé USB. Il est plus simple de le télécharger sous `https://<nom du serveur>:5443/zertifikat`. Dans ce cas, avant de l’installer, comparez l’empreinte (SHA-256) avec celle que les administrateurs voient sous **{{U_Benutzer}}**, section **{{U_Zertifikat}}**. Sous Windows, cette commande l’affiche :

```
certutil -hashfile HS-Raumbuch.cer SHA256
```

**2. L’installer sur l’appareil.**

| Appareil | Marche à suivre |
|---|---|
| Windows, un seul ordinateur | Invite de commandes en tant qu’administrateur : `certutil -addstore Root HS-Raumbuch.cer`. Fermez ensuite complètement le navigateur et rouvrez-le. |
| Windows, nombreux ordinateurs dans un domaine | Stratégie de groupe : **Configuration ordinateur › Stratégies › Paramètres Windows › Paramètres de sécurité › Stratégies de clé publique › Autorités de certification racines de confiance › Importer** |
| Firefox | Les versions récentes reprennent les entrées de Windows et macOS. Sinon, ouvrez `about:config` et réglez `security.enterprise_roots.enabled` sur `true`. |
| macOS | Double-cliquez sur le fichier et enregistrez-le dans le trousseau **Système**. Ouvrez ensuite l’entrée et, sous **Se fier**, choisissez **Toujours approuver**. |
| iPhone, iPad | Téléchargez le fichier dans Safari et installez le profil sous **Réglages › Général › VPN et gestion de l’appareil**. Activez-le ensuite sous **Réglages › Général › Informations › Réglages des certificats**. Sans cette seconde étape, l’avertissement demeure. |
| Android | Cherchez « certificat CA » dans les paramètres et installez le fichier. Le chemin varie selon le fabricant. Android signale ensuite que le réseau est peut-être surveillé. C’est habituel pour les certificats que l’on installe soi-même. |

**3. Vérifier.** Ouvrez `https://<nom du serveur>:5443`. L’avertissement a disparu. Utilisez le nom de l’ordinateur, et non un autre nom absent du certificat.

> N’installez que le fichier de votre propre serveur. Une personne qui vous ferait installer un certificat étranger pourrait lire vos connexions. La clé secrète qui a servi à émettre ce certificat est aussitôt détruite. Personne ne peut l’utiliser pour émettre d’autres certificats.

**Besoin d’un nouveau certificat ?** Si le serveur a changé de nom ou d’adresse, arrêtez le service, supprimez `https.pfx` et redémarrez-le. Environ 30 jours avant l’expiration (après un peu plus de deux ans), un nouveau certificat est généré au démarrage du service. Dans les deux cas, installez à nouveau `https.cer` sur les appareils.

### Voie B : certificat autosigné avec votre propre nom {#zertifikat-powershell}

Si le serveur doit être accessible, par exemple, sous `raumbuch.entreprise.local`, ce nom doit figurer dans le certificat. Créez d’abord dans le DNS de votre réseau une entrée qui pointe vers le serveur. Ouvrez ensuite Windows PowerShell sur le serveur et adaptez les trois premières lignes :

```powershell
$noms = 'raumbuch.entreprise.local', 'SERVER01'
$emetteur = 'Entreprise Raumbuch CA'
$dossier = "$env:USERPROFILE\Desktop"

$ca = New-SelfSignedCertificate -Type Custom -Subject "CN=$emetteur" -KeyUsage CertSign, CRLSign -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddYears(5) -TextExtension '2.5.29.19={critical}{text}ca=true&pathlength=0' -CertStoreLocation Cert:\CurrentUser\My
$web = New-SelfSignedCertificate -Subject "CN=$($noms[0])" -DnsName $noms -Signer $ca -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddDays(820) -CertStoreLocation Cert:\CurrentUser\My
$motdepasse = Read-Host 'Mot de passe du fichier PFX' -AsSecureString
Export-PfxCertificate -Cert $web -FilePath "$dossier\raumbuch.pfx" -Password $motdepasse -ChainOption EndEntityCertOnly
Export-Certificate -Cert $ca -FilePath "$dossier\raumbuch-ca.cer"
```

- `raumbuch.pfx` se configure sur le serveur, voir [Utiliser le certificat](#zertifikat-einbinden).
- `raumbuch-ca.cer` s’installe sur les appareils, comme pour la voie A.

À l’expiration du certificat, émettez-en un nouveau avec l’émetteur que vous possédez encore. Remplacez pour cela la ligne commençant par `$ca =` par `$ca = Get-ChildItem Cert:\CurrentUser\My | Where-Object Subject -eq "CN=$emetteur"`. Les appareils n’ont alors besoin d’aucune modification. L’émetteur et sa clé se trouvent sur le serveur, dans `certmgr.msc`, sous **Personnel**. Protégez bien ce compte Windows : quiconque possède la clé peut émettre des certificats auxquels vos appareils font confiance.

### Voie C : autorité de certification de l’entreprise {#zertifikat-firma}

Si votre entreprise utilise les services de certificats Active Directory, demandez-y un certificat de serveur web. Il lui faut l’usage « Authentification du serveur », tous les noms du serveur comme « autres noms de l’objet » (DNS) et une clé exportable. Exportez-le au format PFX avec l’option **Inclure tous les certificats dans le chemin d’accès de certification, si possible**. Configurez-le ensuite comme décrit plus bas. Les ordinateurs du domaine font déjà confiance à cette autorité, les tablettes privées en général non.

### Voie D : certificat d’une autorité publique {#zertifikat-gekauft}

Les autorités publiques n’émettent de certificats que pour les noms qui vous appartiennent sur Internet, par exemple `raumbuch.monentreprise.fr`. Il n’en existe pas pour `SERVER01`, `raumbuch.entreprise.local` ou des adresses IP internes.

1. Créez le nom dans le DNS et faites-le pointer vers l’adresse **interne** du serveur. Le serveur n’a pas besoin d’être accessible depuis Internet.
2. Demandez le certificat à votre fournisseur et prouvez la propriété du domaine par une entrée DNS. Des autorités gratuites comme Let’s Encrypt le proposent aussi.
3. Vous recevez soit un fichier PFX, soit plusieurs fichiers texte (`.crt`, `.key`, `.pem`). Réunissez les fichiers texte avec OpenSSL, fourni par exemple avec « Git pour Windows » :

```
openssl pkcs12 -export -inkey server.key -in server.crt -certfile chaine.crt -out raumbuch.pfx
```

`chaine.crt` contient les certificats intermédiaires du fournisseur. Ne les omettez pas, sinon certains appareils afficheront toujours un avertissement.

### Utiliser le certificat {#zertifikat-einbinden}

Cela vaut pour les voies B, C et D :

1. Copiez le fichier PFX dans le dossier de données `C:\ProgramData\HubeSoft\HS-Raumbuch`. Le service peut l’y lire, les autres utilisateurs non.
2. Indiquez le fichier et le mot de passe dans `settings.json`. Un nom de fichier sans chemin se rapporte au dossier de données.

```json
{
  "Port": 5443,
  "Certificate": "raumbuch.pfx",
  "CertificatePassword": "votre mot de passe"
}
```

3. Redémarrez le service : `net stop HS-Raumbuch`, puis `net start HS-Raumbuch`.
4. Sous **{{U_Benutzer}}**, section **{{U_Zertifikat}}**, vérifiez que le nom et la date d’expiration sont corrects.

Pour le **renouveler**, remplacez le fichier PFX et redémarrez le service. HS-Raumbuch ne renouvelle pas vos propres certificats. Notez la date d’expiration ; 30 jours avant, un avis apparaît sous **{{U_Benutzer}}**.

### En cas de problème {#zertifikat-probleme}

| Message | Cause et solution |
|---|---|
| Le service ne démarre pas | Ouvrez l’Observateur d’événements Windows, **Journaux Windows › Application**, source « HS-Raumbuch ». La raison y figure : mot de passe erroné, fichier manquant, droits de lecture insuffisants ou fichier sans clé privée. |
| `NET::ERR_CERT_AUTHORITY_INVALID` | L’appareil ne connaît pas l’émetteur. Installez le certificat (voie A) et redémarrez le navigateur. |
| `NET::ERR_CERT_COMMON_NAME_INVALID` | Le nom dans la barre d’adresse ne figure pas dans le certificat. Utilisez le bon nom ou créez un certificat adapté. |
| `NET::ERR_CERT_DATE_INVALID` | Le certificat a expiré ou l’horloge de l’appareil est fausse. |
| Avertissement uniquement sur la tablette | iPhone, iPad : activez le réglage de confiance. Android : installez-le comme certificat CA. Avec la voie D, il manque le plus souvent le certificat intermédiaire. |
| Page inaccessible | Le certificat n’est pas en cause. Vérifiez le service, le pare-feu, le profil réseau (« privé » au lieu de « public ») et le nom. N’oubliez pas `https://` au début. |

## Notions de base {#grundlagen}

### Se connecter {#anmelden}

![Page de connexion avec nom d’utilisateur et mot de passe](bild:anmelden)

Saisissez le nom d’utilisateur et le mot de passe. Après cinq essais erronés, le compte est bloqué pendant 15 minutes. Pour changer votre mot de passe, cliquez sur votre nom en haut à droite. À côté, vous choisissez la langue et l’apparence (clair, sombre, comme le système). Ces deux réglages ne valent que pour vous, dans ce navigateur.

Sous **en ligne**, vous voyez qui est connecté et quel local chacun a ouvert.

### Enregistrer et travailler à plusieurs {#speichern}

- **{{U_Speichern}}** devient actif dès que vous avez modifié quelque chose. Si vous quittez une page avec des saisies non enregistrées, le programme vous interroge d’abord.
- Quand une autre personne enregistre, vous voyez aussitôt le nouvel état.
- Si deux personnes ont modifié la même fiche en même temps, la fenêtre **{{U_Konflikt}}** affiche les deux versions. Vous choisissez pour chaque champ celle qui compte. Rien n’est écrasé à votre insu.
- Chaque modification figure dans l’historique : qui, quand, avant, après.

### Tableaux et fenêtres {#tabellen}

Dans tous les tableaux, le bouton **+** crée une entrée. **{{U_Bearbeiten}}** ouvre le formulaire, le symbole à deux feuilles copie une entrée, la croix la supprime après confirmation. La confirmation indique tout ce qui sera supprimé avec elle. Les champs marqués d’un astérisque sont obligatoires.

Pour les champs oui/non, le tiret signifie « non renseigné ». Choisissez **{{A_Nein}}** seulement si ce n’est vraiment pas prévu.

Tout peut se faire au clavier : tabulation vers le champ suivant, flèches entre les onglets, Échap pour fermer les fenêtres.

### Rôles {#rollen}

Ce que vous voyez et pouvez modifier dépend de votre rôle dans le projet :

| Rôle | Peut |
|---|---|
| **{{E_Rolle_Lesen}}** | tout consulter et exporter, sans rien modifier |
| **{{E_Rolle_Planung}}** | modifier les données de ses spécialités : architecture, CVC et plomberie, électricité/IT, laboratoire/équipement |
| **{{E_Rolle_Bauleitung}}** | gérer l’avancement, les listes de contrôle, les réserves et les réceptions, mais pas les données de conception |
| **{{E_Rolle_Verwaltung}}** | tout dans le projet, sauf les [pourcentages des coûts](#kosten-sichten) |

Seules les personnes ayant la case **{{U_KostenSehen}}** et l’administration du projet voient les prix et les coûts.

## Projet et locaux {#projekte}

### Projets {#projekt}

![Page du projet avec l’arborescence à gauche et les données à droite](bild:projekt)

La page d’accueil affiche tous les projets pour lesquels vous avez des droits. Les administrateurs en créent de nouveaux avec **{{U_ProjektAnlegen}}**.

Dans un projet, l’arborescence se trouve à gauche : bâtiments, niveaux, zones, [unités de locaux](#raumeinheiten) et locaux. **{{U_RaumSuchen}}** trouve un local par numéro ou par nom. À droite, vous modifiez ce qui est sélectionné dans l’arborescence. Sur la page du projet elle-même, il s’agit de :

- **Adresse et maître d’ouvrage.**
- **{{G_Abzug}} :** les ouvertures de fenêtres et de portes ne sont déduites de la surface des murs qu’à partir de la taille indiquée, les interruptions de la plinthe qu’à partir de la longueur indiquée.
- **{{G_Kosten}} :** TVA, ajustement des prix et imprévus en pour cent. Seuls les administrateurs peuvent les modifier.
- **{{G_Austausch}} :** langue des textes dans les fichiers IFC. Elle vaut pour tout le projet, afin que chacun reçoive le même fichier.
- **{{G_Klassifizierung}} :** nom et édition du système d’où proviennent les [codes de classification](#kennzeichen).
- **{{Typen_Raumtyp}} :** modèles avec des exigences, par exemple « bureau standard » avec température, éclairement et nombre de prises. Ils servent de base à la comparaison entre prévu et réel, aux besoins et au cadre des coûts.
- **{{Typen_Merkmaldefinition}} :** données supplémentaires pour lesquelles le programme n’a pas de champ, voir [Caractéristiques propres](#eigene-merkmale).

**Ordre conseillé pour un nouveau projet :** créer les bâtiments et les niveaux, définir les types de locaux, saisir les besoins, générer ou importer les locaux, puis les études techniques.

### Bâtiments, niveaux et zones {#gebaeude}

Sélectionnez un bâtiment dans l’arborescence pour modifier ses niveaux, zones et portes. L’altitude détermine l’ordre des niveaux. Les zones sont libres, par exemple des ailes ou des services. Sélectionnez un niveau pour voir ses locaux et en créer de nouveaux. Le prochain numéro libre est proposé.

Les niveaux, zones et unités de locaux ne peuvent être supprimés que lorsqu’aucun local ne leur est plus attribué. Supprimer un bâtiment supprime aussi ses locaux ; la boîte de dialogue indique auparavant tout ce qui disparaîtra.

### Unités de locaux : cages d’escalier, gaines, atriums {#raumeinheiten}

![Unité de locaux avec ses locaux de bas en haut](bild:raumeinheit)

Un local appartient à un seul niveau. Une cage d’escalier en traverse plusieurs. Une **{{Typ_Raumeinheit}}** regroupe donc les locaux : « TH-01 » désigne toute la cage d’escalier, « TH-01-EG » sa partie au rez-de-chaussée. Il en va de même pour les gaines d’ascenseur, les gaines techniques et les atriums. Les zones comme « aile nord » en sont indépendantes ; un local peut avoir les deux.

1. Sélectionnez le bâtiment dans l’arborescence et créez une entrée sous **{{Typen_Raumeinheit}}**.
2. **{{U_JeGeschossAnlegen}}** crée un local pour chaque niveau coché. Si les locaux existent déjà, utilisez **{{U_RaeumeZuordnen}}** ou choisissez l’unité dans l’onglet Architecture du local.
3. Saisissez surface, hauteur, murs, luminaires et tout le reste dans chaque local, comme d’habitude.

**Que saisir à quel endroit ?**

- **{{G_Soll}}** : valables pour tous les locaux de l’unité, par exemple « F 90 » pour **{{F_SollBrandschutz}}**. Dans la [comparaison entre prévu et réel](#raum-uebersicht), l’exigence propre au local est prioritaire, puis vient l’unité de locaux, puis le type de local. La surface minimale n’existe que pour le local, le type de local et les besoins.
- **La protection incendie** est contrôlée par égalité. Le programme ne sait pas quelle classe peut en remplacer une autre : « F 120 » au lieu de « F 90 » apparaît comme un écart. Vérifiez vous-même ces cas.
- **{{G_Rauch}} :** l’exigence et l’état prévu se saisissent dans l’unité, car ils concernent toute la cage d’escalier. Le programme ne vérifie pas la conformité à la réglementation de la construction.
- **{{U_GemeinsameAusstattung}}**, par exemple une installation de désenfumage avec sa maintenance : il appartient à l’unité et compte une seule fois dans les coûts, les métrés et les maintenances. Dans les coûts par niveau, il figure sous « {{A_OhneGeschoss}} ». Si vous n’évaluez qu’un seul niveau, il n’est pas compris.

Le programme calcule les niveaux couverts, la surface de tous les locaux et la **{{B_Gesamthoehe}}** : du sol du local le plus bas au plafond du plus haut. Il lui faut pour cela l’altitude des niveaux et la hauteur libre du local le plus haut. S’il en manque une, la valeur reste vide. Si un niveau intermédiaire n’a aucun local de l’unité, une remarque apparaît.

Le [modèle Excel](#import-vorlage) contient une feuille pour les unités de locaux et une colonne correspondante pour les locaux, les équipements et les maintenances. Pour un équipement, indiquez soit un local, soit une unité de locaux. Dans les fichiers IFC, l’unité est une zone (`IfcZone`) avec tous ses locaux.

### Identifiants et classification {#kennzeichen}

Les bâtiments, niveaux, zones, unités de locaux, locaux, murs et tous les éléments ont le groupe **{{G_Kennzeichen}}** ; pour un local, il se trouve dans l’onglet Architecture. Les deux indications sont facultatives.

- **{{F_Kennzeichen}} :** désigne un seul objet, par exemple `+A.EG.0.1.2`. Il n’existe qu’une fois dans tout le projet. S’il est déjà pris, le message indique l’objet qui le porte. L’équipe du projet décide de la structure des identifiants.
- **{{F_Klasse}} :** rattache l’objet à une classe, par exemple « bureau ». Plusieurs objets peuvent porter le même code, y compris les types de locaux. Sur la page du projet, indiquez sous **{{G_Klassifizierung}}** de quel système proviennent les codes.

Pour de nombreux locaux et éléments, le [modèle Excel](#import-vorlage) est plus rapide. Le code de classification peut aussi être attribué à plusieurs lignes à la fois dans les [listes](#listen). La duplication reprend le code, mais pas l’identifiant.

Dans le [fichier IFC](#ausgabe), les codes figurent comme références de classification et les identifiants comme caractéristiques. Cela vaut pour tout ce que le fichier contient comme objet propre : bâtiments, niveaux, zones, unités de locaux, locaux, portes, fenêtres et équipements ; les types de locaux n’ont que le code.

Le programme ne fournit aucune classification et ne vérifie ni les codes ni la structure des identifiants. Les règles de VDI 6070 relatives aux identifiants de référence ne sont pas intégrées.

### Caractéristiques propres {#eigene-merkmale}

Si le maître d’ouvrage exige des données pour lesquelles il n’y a pas de champ, par exemple la charge d’exploitation, l’administration du projet les définit sur la page du projet sous **{{Typen_Merkmaldefinition}}**. Les caractéristiques propres n’existent que pour les locaux et que dans le projet où elles ont été créées.

- **{{F_Name}} :** libellé dans les formulaires et les listes. Le programme ne le traduit pas, tous les utilisateurs voient le même texte.
- **{{F_Kennung}} :** nom court fixe pour les fichiers. Si le champ reste vide, il est formé à partir du nom. Il n’est plus modifiable ensuite.
- **{{F_Art}} :** {{E_Merkmalart_Text}}, {{E_Merkmalart_Zahl}}, {{E_Merkmalart_JaNein}} ou {{E_Merkmalart_Auswahl}} dans une liste propre.
- **{{F_Fach}} :** les personnes autorisées à modifier cette spécialité saisissent les valeurs.
- **{{F_Vergleich}} :** avec « au moins », « au plus » ou « égal », vous fixez une exigence sur le type de local ou l’[unité de locaux](#raumeinheiten). La [comparaison entre prévu et réel](#raum-uebersicht) la vérifie pour chaque local concerné.
- **{{G_IfcZiel}} :** jeu de propriétés et nom, si le maître d’ouvrage les impose. Sinon, la caractéristique figure sous son identifiant dans le jeu `HSRaumbuch_Merkmale`.

Les valeurs se saisissent dans l’onglet **{{G_Merkmale}}** du local ; pour de nombreux locaux, la [liste](#listen) ou le [modèle Excel](#import-vorlage) est plus rapide. Elles figurent aussi dans la fiche de local, la liste des caractéristiques, JSON et IFC. L’import de listes libres et l’import IFC ne les lisent pas.

Si des valeurs sont déjà enregistrées, la caractéristique ne peut plus être supprimée et son type ne peut plus changer. Décochez plutôt **{{F_Aktiv}}** : la caractéristique disparaît partout, les valeurs sont conservées.

### Le local {#raum}

Chaque local a des onglets pour les spécialités. En haut à droite, vous exportez la **{{A_Raumblatt}}** en PDF ou copiez le local avec **{{U_Duplizieren}}**. Les données, murs, fenêtres et équipements sont copiés, mais pas les portes, les pièces jointes, les réserves ni les valeurs individuelles comme la surface ou les besoins de chaleur.

**{{U_WerteUebernehmen}}**, dans les onglets de spécialité, reprend des données d’un autre local. Vous choisissez les groupes de champs et voyez à l’avance ce qui change.

### Onglet Aperçu {#raum-uebersicht}

![Aperçu d’un local avec valeurs calculées et comparaison](bild:raum-uebersicht)

- **{{A_Berechnet}} :** volume, débits d’air, surfaces de murs et périmètre. Le programme les recalcule toujours ; vous ne pouvez pas les écraser.
- **{{U_SollIst}} :** toutes les exigences du local avec valeur cible, origine de la cible, valeur réelle et état. **{{E_Erfuellung_Offen}}** signifie qu’il n’y a pas encore de valeur réelle.
- **{{Typen_Anhang}} :** plans, photos et fiches techniques du local.

### Onglet 3D {#raum-3d}

![Vue 3D d’un local avec murs, fenêtres, porte et radiateur](bild:raum-3d)

Le local sous forme d’image orientable avec murs, fenêtres, portes et radiateurs. Les murs qui gêneraient la vue n’apparaissent que sous forme de lignes.

- **Tourner :** glisser avec le bouton de la souris enfoncé ou avec un doigt.
- **Zoomer :** molette ou deux doigts.
- **Déplacer :** glisser avec le bouton droit de la souris.
- Les boutons au-dessus de l’image font la même chose, y compris au clavier. **{{U_3dZurueck}}** revient à la vue de départ.

Le programme recalcule toujours la forme à partir des données du local :

1. Après un import [DXF](#import-dxf) ou [IFC](#import-ifc), le contour du plan s’applique, y compris avec des murs obliques ou courbes. Les locaux d’un import antérieur le reçoivent si vous réimportez le même fichier.
2. Sinon, elle résulte des longueurs des murs. Nommez les murs selon leur orientation dans le sens horaire : N, E, S, O, ou N1, N2, etc. s’il y en a plusieurs. Le programme reconnaît les locaux à décrochements et angles droits si la surface est également saisie.
3. Si les longueurs ne concordent pas, un rectangle de la bonne surface est affiché à la place.

**{{F_AbstandMm}}** fixe la position des fenêtres, portes et radiateurs dans le mur, mesurée depuis l’angle gauche lorsque vous faites face au mur dans le local. Si le champ est vide, le programme répartit les éléments régulièrement. Sous l’image figure ce qui a été supposé ou ne tient pas. Les couleurs apparaissent si elles sont saisies comme numéro RAL, et seulement de façon approximative.

### Onglet Architecture {#raum-architektur}

![Onglet Architecture avec données du local, sol et plafond](bild:raum-architektur)

On y trouve le numéro, le nom, le type de local, l’usage, le type de surface selon DIN 277, la surface et la hauteur, ainsi que la composition du sol et du plafond avec leur couleur. Les compositions proviennent des [catalogues](#kataloge). Les métrés et les prix en dépendent ensuite aussi.

Sous **{{G_Soll}}**, vous pouvez donner au local ses propres exigences. Elles priment sur celles des besoins (surface) et du type de local. Les champs vides reprennent l’exigence de ceux-ci.

### Onglet Murs {#raum-waende}

Créez d’abord les murs : fenêtres, portes, radiateurs et appareils sanitaires appartiennent toujours à un mur. Cochez **{{F_Aussenwand}}** le cas échéant. Le groupe de coûts en dépend.

### Onglet Fenêtres {#raum-fenster}

Dimensions, vitrage, protection contre l’effraction et **{{F_Sonnenschutz}}** de chaque fenêtre.

### Onglet Portes {#raum-tueren}

Une porte n’existe qu’une fois, même si elle relie deux locaux. **+ {{Typ_Tuer}}** en crée une nouvelle. **+ {{Typ_Tuerseite}}** attribue une porte existante au mur de ce local. Une porte relie au plus deux murs. Chaque attribution comporte le contrôle d’accès, l’ouvre-porte et le côté des paumelles.

### Onglet CVC {#raum-hls}

![Onglet CVC avec climat intérieur et ventilation](bild:raum-hls)

Chauffage, refroidissement et ventilation du local ; en dessous, radiateurs, appareils sanitaires, raccordements techniques et évacuations. Pour la ventilation, **{{F_Luftvorgabe}}** détermine la valeur fixe : le taux de renouvellement ou l’air soufflé. Le programme calcule l’autre. Si le soufflage et la reprise diffèrent, un avis apparaît.

Vous pouvez reprendre des radiateurs à partir des données du fabricant avec **{{U_AusVdi}}** dès qu’un administrateur les a importées.

### Onglet Électricité/IT {#raum-elt}

Luminaires, raccordements électriques et informatiques et détecteurs d’incendie.

### Onglet Protection et hygiène {#raum-schutz}

Protection incendie, acoustique et thermique, accessibilité, hygiène et points de puisage d’eau potable avec intervalle de rinçage.

### Onglet Équipements {#raum-ausstattung}

Mobilier, appareils et équipements de laboratoire avec fabricant et maintenance. Les équipements de l’[unité de locaux](#raumeinheiten) figurent en dessous, en lecture seule.

### Onglet Caractéristiques propres {#raum-merkmale}

Données supplémentaires définies pour ce projet. L’onglet n’apparaît que s’il y en a, voir [Caractéristiques propres](#eigene-merkmale).

### Onglet Réception {#raum-abnahme}

![Onglet Réception avec corps d’état et liste de contrôle](bild:raum-abnahme)

Cet onglet est fait pour le travail sur place, y compris sur tablette. Il nécessite une connexion au serveur.

1. **{{U_GewerkeWaehlen}} :** définissez une fois les corps d’état concernés par ce local. Ceux des éléments saisis sont proposés.
2. Touchez un corps d’état. Le planning, la liste de contrôle et les réserves apparaissent en dessous.
3. Répondez aux points de contrôle par **{{E_Ergebnis_InOrdnung}}**, **{{E_Ergebnis_NichtInOrdnung}}** ou **{{E_Ergebnis_Entfaellt}}**. Si un point n’est pas conforme, vous pouvez saisir aussitôt une réserve.
4. **{{U_MangelAnlegen}} :** description, entreprise, délai et photos. Cochez **{{F_Wesentlich}}** si la réserve empêche la réception.
5. **{{U_AusgefuehrtMelden}}** dès que le travail est terminé.
6. **{{U_Abnehmen}}** est réservé à la direction de travaux et à l’administration du projet. Il faut que tous les points soient renseignés et qu’aucune réserve majeure ne soit ouverte. Les résultats sont ensuite verrouillés.

Une fois une réserve levée, les concepteurs ou la direction de travaux la signalent comme corrigée. La direction de travaux la confirme avec **{{U_MangelGeprueft}}**. Une réception peut être annulée en indiquant un motif.

**{{A_Checkliste}}** produit une feuille à remplir sur papier, **{{A_Abnahmeprotokoll}}** les résultats avec des zones de signature.

### Onglet Historique {#raum-verlauf}

Toutes les modifications de ce local et de ses éléments, les plus récentes d’abord. Celles de tout le projet se trouvent sous [Évolution](#entwicklung).

## Maquette {#modell}

Cette page montre le bâtiment entier d’un fichier IFC, avec les locaux du livre des locaux à l’intérieur. Le logiciel de CAO n’est pas nécessaire.

1. Ouvrez le fichier sous **{{U_Import}}**, voir [Maquette numérique (IFC)](#import-ifc).
2. Choisissez-y **{{U_ModellAblegen}}**. Il faut pour cela le droit de modifier les données d’architecture. Un fichier du même nom remplace la version précédente.
3. Reprenez les locaux avec **{{U_Uebernehmen}}** pour qu’ils apparaissent dans la maquette.

Dans la vue :

- **{{Typ_Geschoss}}** n’affiche qu’un niveau.
- **{{U_Bauteile}}** rend les murs, les planchers et tout le reste transparents ou opaques, ou les masque.
- **{{U_NurRaumbuch}}** met en évidence les portes et fenêtres absentes de la maquette, voir [Différences](#modell-unterschiede).
- **Choisir un local :** cliquez dessus dans le dessin ou sélectionnez-le sous **{{Typ_Raum}}**. **{{U_RaumOeffnen}}** mène à ses données.
- **Tourner et zoomer :** comme dans l’[onglet 3D](#raum-3d), avec la souris ou les boutons.

Les éléments proviennent du fichier, les locaux du livre des locaux. Si un local ne correspond pas à la maquette, l’un des deux n’est plus à jour. Les locaux sans contour lisible manquent dans la vue ; leur nombre est indiqué au-dessus du dessin.

La maquette est calculée dans le navigateur. Avec de gros fichiers, cela prend de quelques secondes à une minute environ, et une tablette peut atteindre ses limites. La maquette n’est pas modifiable.

### Portes et fenêtres absentes de la maquette {#modell-unterschiede}

Si vous ajoutez une porte ou une fenêtre dans le livre des locaux, elle ne figure pas encore dans le fichier IFC. La vue compare donc les deux et met en évidence ce qui n’existe que dans le livre des locaux. Ce que la maquette contient déjà n’apparaît pas en double.

- Les éléments manquants sont énumérés sous le dessin, chacun avec un lien vers son local.
- La comparaison porte sur le type, le mur, la position et la hauteur. Si la distance dans le mur n’est pas saisie, un élément du même type dans le même mur suffit. Le dessin montre alors cet élément à une position supposée.
- Le local doit avoir été repris de cette maquette. La liste indique combien d’éléments n’ont pas pu être comparés.
- Les éléments présents uniquement dans la maquette ne sont pas signalés.

Le fichier IFC reste inchangé, même téléchargé avec les données des locaux. Ajoutez les éléments dans le logiciel de CAO et importez le nouveau fichier : l’indication disparaît.

### Données des locaux dans la maquette {#modell-raumdaten}

**{{U_ModellRaumdaten}}** crée une copie de la maquette enregistrée dans laquelle les locaux portent les données du livre des locaux. Le droit de lecture suffit.

- **Avant**, vous voyez quels locaux figurent des deux côtés et lesquels se trouvent seulement dans la maquette ou seulement dans le livre des locaux. Le lien se fait par l’identifiant (GlobalId), pas par le numéro du local.
- **S’ajoutent** des jeux de propriétés aux noms comme `HSRaumbuch_Soll` : données du local, exigences applicables, équipement technique, identifiant de référence et code de classification, dans la langue indiquée sous **{{G_Austausch}}**. Ce qui n’est pas renseigné est omis, les prix ne sont jamais inclus. Les [caractéristiques propres](#eigene-merkmale) figurent dans le jeu défini pour elles. Si un local de la maquette possède déjà un jeu étranger de ce nom, celui-ci reste inchangé et les valeurs figurent dans `HSRaumbuch_Merkmale`.
- **Restent inchangés** les éléments, la géométrie, les métrés et les propriétés existantes. Si la maquette contient déjà des jeux d’un passage précédent, seuls ceux-ci sont remplacés.

Cela fonctionne avec IFC 2x3, IFC 4 et IFC 4x3.

Votre maquette CAO ne change pas, et le fichier enregistré reste tel quel. La reprise des propriétés du nouveau fichier dépend du logiciel de CAO. Les visionneuses IFC les affichent parmi les propriétés du local.

## Besoins {#bedarf}

![Besoins avec comparaison entre prévu et réel](bild:bedarf)

Vous définissez ici combien de locaux de chaque type sont nécessaires, si vous le souhaitez par bâtiment et avec une surface cible. La **{{U_SollIst}}** montre combien de locaux existent déjà. Seuls les locaux auxquels un type est attribué sont comptés. Les surfaces selon DIN 277 figurent en dessous.

**{{U_RaeumeErzeugen}}** crée les locaux manquants. Choisissez le niveau, la zone, le début du numéro et la quantité. Vous voyez les numéros avant la création. Les locaux reçoivent la désignation, l’usage et la catégorie de surface du type de local. La surface et les valeurs techniques restent vides jusqu’à leur étude ou jusqu’à un [import](#import). En attendant, le tableau indique combien de locaux n’ont pas encore de surface. Si un numéro existe déjà, aucun local n’est créé.

## Coûts {#kosten}

![Calcul des coûts avec totaux par groupe de coûts](bild:kosten)

Vous ne voyez cette page que si vous avez le droit de voir les coûts. Tous les prix unitaires sont hors taxes. Les groupes de coûts suivent la structure de la norme allemande DIN 276.

### Deux approches des coûts {#kosten-sichten}

- **{{A_Kostenrahmen}}** (au début) : surfaces cibles des besoins multipliées par le ratio de coût du type de local.
- **{{A_Kostenberechnung}}** (plus tard) : métrés du livre des locaux multipliés par les prix unitaires du projet.

Elles sont indépendantes et ne sont jamais additionnées.

La TVA, l’ajustement des prix et les imprévus valent pour les deux et sont fixés pour chaque projet. Seuls les administrateurs peuvent les modifier, près du total avec **{{U_ProzenteAendern}}**.

### Gérer les prix {#kosten-preise}

1. Dans l’onglet **{{Typen_Preisposition}}**, reprenez la liste de prix du bureau avec **{{U_ZentraleUebernehmen}}**. Le projet travaille ensuite avec sa propre copie.
2. Complétez les prix manquants. L’onglet **{{U_FehlendeAngaben}}** énumère tous les éléments sans prix ou sans métré. Ils ne sont pas compris dans le total.

Les champs les plus importants d’un prix :

| Champ | Signification |
|---|---|
| **{{F_Preisposition_Schluessel}}** | Composition, type ou genre auquel s’applique le prix. Vide signifie : tous les éléments de ce genre sans prix propre. |
| **{{F_Kostengruppe}}** | classement selon DIN 276 |
| **{{F_Gewerk}}**, **{{F_Langtext}}** | pour **{{A_Lv}}** et l’appel d’offres |
| **{{F_Zaehlweise}}** | « Par face » pour l’enduit et la peinture. « Élément partagé » pour l’âme d’un mur intérieur : il est saisi dans les deux locaux et compte donc pour moitié dans chacun. |

Un élément peut avoir plusieurs prix, par exemple le vantail et l’huisserie. Chaque porte compte une fois. Chiffrez le gros œuvre d’un plancher **seulement dans le sol ou seulement dans le plafond**, sinon il compte deux fois.

### Exports {#kosten-ausgaben}

Le PDF et le fichier Excel contiennent les totaux et les métrés détaillés. **{{A_Lv}}** est un classeur Excel avec métrés et textes par corps d’état et une colonne de prix vide. Il sert de base à l’appel d’offres. Vos prix n’y figurent pas. Pour obtenir des fichiers GAEB, créez un [appel d’offres](#kosten-ausschreibung).

### Appel d’offres avec GAEB {#kosten-ausschreibung}

GAEB est le format habituel en Allemagne pour échanger des bordereaux entre concepteurs, logiciels d’appel d’offres et soumissionnaires.

1. Saisissez dans les prix un texte complet sous **{{F_Langtext}}**. Il décrit les travaux aux soumissionnaires. S’il manque, seule la désignation y figure.
2. Dans l’onglet **{{U_Ausschreibung}}**, créez un bordereau avec **{{U_AusschreibungNeu}}** et choisissez les corps d’état. Seuls les éléments ayant un prix et un métré y figurent.
3. Téléchargez le fichier voulu :

| Fichier | Usage | Prix |
|---|---|---|
| **X83** | demande d’offre, pour les soumissionnaires | aucun |
| **X81** | descriptif, à poursuivre dans un logiciel d’appel d’offres | aucun |
| **X82** | estimation des coûts, à usage interne uniquement | vos prix |

Un appel d’offres est figé : les modifications ultérieures des locaux ou des prix n’ont plus d’effet sur lui. Si les métrés ont changé, créez-en un nouveau.

**{{U_GaebFassung}} :** La valeur par défaut est 3.3. La version 3.4 de septembre 2026 est plus récente, mais n’est pas compatible avec la 3.3. En cas de doute, demandez au destinataire.

**{{U_AngebotEinlesen}} :** Choisissez à côté de l’appel d’offres le fichier X84 du soumissionnaire. Pour chaque poste, vous voyez le prix actuel et le prix proposé, et vous cochez les prix que le projet doit reprendre. Les postes présentant une divergence ne peuvent pas être choisis ; la raison est indiquée à côté. Les remises ne sont pas prises en compte. Vous pouvez consulter plusieurs offres l’une après l’autre, mais il n’y a pas de tableau comparatif des prix.

Les commandes, les avenants, les métrés de chantier et les factures relèvent toujours d’un logiciel spécialisé.

## Évolution {#entwicklung}

![Évolution avec graphique et états enregistrés](bild:entwicklung)

- **{{U_StaendeVergleichen}} :** avec **{{U_StandFesthalten}}**, vous conservez les métrés et les coûts à une étape, par exemple « Avant-projet ». Après les journées de travail avec des modifications, le programme enregistre lui-même un état. Choisissez ensuite deux états pour voir les écarts par groupe de coûts, corps d’état, bâtiment, niveau, local ou poste.
- **{{U_Aenderungen}} :** qui a modifié quoi pendant la période choisie ? Vous pouvez filtrer par personne et par genre.

Les deux peuvent être exportés vers Excel. Les coûts n’y figurent que si vous avez le droit de les voir.

## Chantier {#baustelle}

### Avancement {#baustelle-bauablauf}

![Avancement : locaux et corps d’état avec leur état](bild:baustelle)

Le tableau indique l’état de chaque local et corps d’état : prévu, exécuté ou réceptionné. Un tiret signifie que le corps d’état ne concerne pas le local. Cochez plusieurs locaux pour les traiter ensemble :

- **{{U_GewerkeVorschlagen}}** crée les corps d’état des éléments saisis.
- **{{U_TermineSetzen}}** fixe le début et la fin d’un corps d’état.
- **{{U_StandSetzen}}** change l’état. Tout est enregistré, ou rien.

### Planning {#baustelle-termine}

![Planning en barres par corps d’état](bild:termine)

Pour chaque corps d’état, une barre indique la période prévue sur tous les locaux. La partie bleue est exécutée, la ligne pointillée marque aujourd’hui. **{{U_ImVerzug}}** compte les locaux dont la fin prévue est passée et qui ne sont pas exécutés. Le programme ne calcule pas les dépendances entre corps d’état.

### Réserves {#baustelle-maengel}

Toutes les réserves du projet, filtrables par bâtiment, corps d’état, entreprise et statut. L’export PDF contient les photos et convient pour être transmis à une entreprise. Les réserves se saisissent et se modifient dans le local, onglet [Réception](#raum-abnahme).

## Maintenances {#wartung}

![Maintenances par échéance](bild:wartung)

La page présente par échéance tous les éléments ayant un intervalle de maintenance ou de rinçage. L’intervalle se saisit sur l’élément : équipements, radiateurs, portes, détecteurs d’incendie et points de puisage. Si le début manque, la mention **{{E_Friststufe_Unbekannt}}** apparaît. Cochez les entrées effectuées et choisissez **{{U_ErledigtMelden}}**. Vous fixez vous-même les intervalles ; le programme n’impose aucun délai légal.

## Listes {#listen}

![Liste des locaux avec ligne de filtres](bild:listen)

Les listes présentent un sujet pour tous les locaux, par exemple toutes les portes ou tous les luminaires.

- **Filtrer et trier :** filtrez dans la ligne sous les en-têtes, un clic sur un en-tête trie.
- **{{U_Spalten}}** choisit les caractéristiques affichées.
- **{{U_AnsichtSpeichern}}** conserve les colonnes et les filtres pour toutes les personnes du projet.
- **{{U_Sammelaendern}}** donne la même valeur à toutes les entrées cochées. Vous voyez à l’avance combien changent.
- **Excel, PDF et CSV** contiennent exactement ce que montre la liste.
- **{{A_GlobalId}}** est une colonne supplémentaire de la liste des locaux : l’identifiant du local dans les fichiers IFC, en lecture seule.

## Rapports et export {#ausgabe}

![Rapports et export](bild:ausgabe)

Choisissez d’abord l’étendue : tout le projet, un bâtiment ou un niveau.

| Export | Pour quoi faire |
|---|---|
| **{{A_Raumblatt}}** (PDF, Word) | toutes les données par local. Le fichier Word reste modifiable. |
| **{{A_Massen}}** (PDF, Excel) | surfaces par composition, plinthes, groupes de portes, luminaires, bouches d’air |
| **{{A_Sicherheit}}** (PDF) | contrôles d’accès, contacts et classes de résistance |
| **{{A_Merkmalliste}}** (Excel) | toutes les caractéristiques les unes sous les autres. La structure s’inspire de VDI 6070 ; la conformité n’est pas garantie. |
| **{{U_Vorlage}}** (Excel) | à remplir et à réimporter |
| **{{U_Bim}}** | locaux avec type, exigences et équipement, portes et fenêtres, avec caractéristiques et métrés pour les logiciels BIM. Ce qui n’est pas renseigné est omis, les coûts ne figurent jamais. Géométrie 3D seulement pour les [locaux issus d’une maquette IFC](#import-ifc) |
| **{{U_Austausch}}** (JSON) | toutes les données pour d’autres programmes |

## Import {#import}

Chaque import affiche d’abord un aperçu : qu’est-ce qui est nouveau, qu’est-ce qui change, qu’est-ce qui est erroné ? L’enregistrement n’a lieu qu’avec **{{U_ImportUebernehmen}}**, et alors tout ou rien. Les locaux absents du fichier ne sont jamais supprimés.

### Modèle Excel {#import-vorlage}

Téléchargez le modèle avec les données existantes, complétez-le dans Excel et réimportez-le. Il contient toutes les listes et valeurs de sélection. Ne modifiez pas la colonne **ID** : les lignes sans ID sont créées comme nouvelles. Si quelqu’un a modifié une fiche entre-temps, l’aperçu le signale comme erreur.

### Liste libre (Excel, CSV) {#import-liste}

![Import d’une liste libre avec colonnes attribuées](bild:import-liste)

Pour les listes de locaux d’autres sources, par exemple le programme du maître d’ouvrage :

1. Choisissez le fichier (`.xlsx` ou `.csv`). Enregistrez d’abord les anciens fichiers `.xls` au format `.xlsx` dans Excel.
2. Vérifiez la feuille et la ligne des en-têtes.
3. Attribuez les colonnes. Le programme reconnaît lui-même les noms courants. Le numéro de local est obligatoire.
4. **{{U_VorschauErstellen}}**, puis appliquer. Vous pouvez ignorer les lignes erronées.

Le programme convertit les hauteurs en mètres en millimètres. Les bâtiments, niveaux et zones manquants sont créés si vous en avez le droit.

### Plan CAO (DXF) {#import-dxf}

![Import d’un plan CAO](bild:import-dxf)

1. Dans le logiciel de CAO, dessinez chaque local comme **polyligne fermée** sur un calque séparé. Le numéro et le nom se trouvent à l’intérieur du contour, sous forme de texte ou d’étiquette.
2. Enregistrez le plan en **DXF au format texte (ASCII)**. HS-Raumbuch ne peut pas lire les fichiers DWG.
3. Choisissez le fichier, puis le calque des contours, l’unité du dessin et le niveau. Vérifiez dans l’aperçu une surface que vous connaissez. Si elle est fausse, l’unité est généralement en cause.
4. **{{U_WaendeAusUmriss}}** crée un mur avec sa longueur pour chaque côté.

La surface provient du contour, même avec des murs courbes. L’[onglet 3D](#raum-3d) du local affiche ensuite le contour.

### Maquette numérique (IFC) {#import-ifc}

Les bâtiments, niveaux et locaux sont repris avec leur surface et leur hauteur, et le mobilier si vous le souhaitez. Exportez la maquette depuis le logiciel de CAO avec les locaux (`IfcSpace`) au format `.ifc` ou `.ifczip`. S’il existe une nouvelle version de la maquette, réimportez-la simplement. Vos autres données sont conservées. L’[onglet 3D](#raum-3d) affiche ensuite chaque local séparément avec son contour. Pour voir le bâtiment entier sous [Maquette](#modell), enregistrez le fichier avec **{{U_ModellAblegen}}**.

- **Reconnaissance :** les locaux sont reconnus par leur identifiant dans la maquette (GlobalId), même si leur numéro change. Les locaux sans identifiant enregistré sont retrouvés par bâtiment et numéro. Si le nouveau numéro est déjà utilisé, l’aperçu signale une erreur et ne modifie rien.
- **Contour :** les corps extrudés verticalement et les corps à faces planes sont lus. L’aperçu indique ce qui n’a pas été repris, par exemple des évidements dans le plan.
- **Retour vers la CAO :** dans le fichier IFC exporté, les locaux issus d’une maquette ont un corps 3D, leur position dans la maquette et leur identifiant. S’ils ont été importés avant la version 1.4.0, réimportez la maquette. Les autres locaux ne contiennent que des caractéristiques et des métrés. Pour obtenir le bâtiment entier, utilisez la [maquette avec les données des locaux](#modell-raumdaten).

## Administration {#verwaltung}

Seuls les administrateurs voient ces pages.

### Prix centraux {#preise}

La liste de prix du bureau, modèle pour tous les projets. Les modifications n’ont d’effet dans un projet que lorsque quelqu’un y reprend à nouveau les prix. Les bons prix d’un projet peuvent être renvoyés depuis la page des coûts avec **{{U_InZentraleUebernehmen}}**.

### Catalogues {#kataloge}

![Catalogues avec valeurs de sélection en quatre langues](bild:kataloge)

Toutes les listes de sélection du programme : usages, compositions des murs, sols et plafonds, corps d’état, points de contrôle, groupes de coûts, etc. Chaque valeur a des textes en quatre langues. Une valeur ne peut pas être supprimée, car des locaux peuvent l’utiliser. Décochez plutôt **{{F_Aktiv}}**.

**{{U_VdiTitel}}** importe les fichiers de fabricants selon VDI 3805, partie 6.

### Utilisateurs {#benutzer}

![Utilisateurs, sauvegarde et certificat](bild:benutzer)

1. **{{U_KontoAnlegen}} :** nom d’utilisateur, nom affiché et mot de passe initial. Demandez à la personne de changer le mot de passe après sa première connexion.
2. Ouvrez ensuite le compte avec **{{U_Bearbeiten}}** et attribuez pour chaque projet le rôle, les spécialités et le droit de voir les coûts, voir [Rôles](#rollen).
3. Lorsqu’une personne quitte l’équipe, décochez **{{F_Aktiv}}**. L’historique conserve ainsi son nom.

Si un mot de passe a été oublié, un administrateur en définit un nouveau ici. Si l’unique administrateur a oublié le sien, `HS-Raumbuch.exe /reset-admin` sur le serveur permet d’en obtenir un autre.

En dessous figurent la sauvegarde et le certificat avec sa date d’expiration et son empreinte.

## Questions fréquentes {#fragen}

**Un champ est grisé.** Il vous manque le droit pour cette spécialité, ou le corps d’état est déjà réceptionné.

**La surface des murs est de 0.** Aucun mur n’a encore été créé, ou la longueur ou la hauteur manque.

**Une porte se trouve dans le mauvais local.** Supprimez l’attribution, pas la porte, et attribuez-la au bon mur.

**Le total des coûts semble trop bas.** Vérifiez l’onglet **{{U_FehlendeAngaben}}**.

**« La connexion au serveur est interrompue ».** Le Wi-Fi a été coupé un instant ou le serveur a redémarré. Le programme se reconnecte tout seul. Les saisies non enregistrées peuvent être perdues.

**Puis-je travailler sans réseau ?** Non. Pour les sous-sols sans réception, imprimez la **{{A_Checkliste}}** vide et saisissez les résultats plus tard.
