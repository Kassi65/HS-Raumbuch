HS-Raumbuch 1.11.1
==================
HubeSoft – Licence MIT – https://hubesoft.de

Données des locaux pour la conception et l’exploitation : un livre des locaux
central pour toute l’équipe, dans le navigateur.

Le manuel complet est Manual.fr.pdf, à côté de ce fichier. Dans le
programme, le bouton « ? » l’ouvre.

Installation
------------
Condition : Windows 10/11 ou Windows Server 2019 ou ultérieur (64 bits) sur
UN ordinateur du réseau (le « serveur »). Il doit être allumé pendant le
travail. Les postes n’ont besoin que d’un navigateur récent.

1. Lancez HS-Raumbuch_Setup.exe sur le serveur (droits d’administrateur
   nécessaires). Il configure le service Windows « HS-Raumbuch » et, au
   choix, la règle de pare-feu pour les réseaux privés et de domaine.
2. Sur le serveur, ouvrez https://localhost:5443 et créez le compte
   administrateur. Par sécurité, cette première étape n’est possible que sur
   le serveur lui-même.
3. Sous « Utilisateurs », créez les comptes des autres personnes. Elles
   ouvrent https://<nom du serveur>:5443

Windows SmartScreen : le programme et l’installation ne sont pas signés
numériquement. Windows peut afficher « Windows a protégé votre ordinateur ».
Choisissez « Informations complémentaires » > « Exécuter quand même ».

Avertissement de certificat dans le navigateur
----------------------------------------------
La connexion est chiffrée. Le programme crée lui-même le certificat ; les
navigateurs ne le connaissent donc pas et avertissent. Il y a deux
possibilités. Le manuel les décrit pas à pas, aussi pour les tablettes et les
réseaux d’entreprise.

- Enregistrer le certificat : copiez https.cer du dossier de données sur
  chaque poste et exécutez-y en tant qu’administrateur :
    certutil -addstore Root https.cer
  Uniquement avec le fichier de votre propre serveur.
- Utiliser votre certificat : indiquez dans settings.json le fichier PFX sous
  « Certificate » et son mot de passe sous « CertificatePassword ». Le compte
  du service doit pouvoir lire le fichier.

Si le serveur change de nom ou d’adresse, supprimez https.pfx et redémarrez
le service. Un nouveau certificat est alors créé. Il est aussi renouvelé avant
son expiration (après environ deux ans) ; enregistrez alors https.cer à
nouveau.

Données et réglages
-------------------
Dossier de données : C:\ProgramData\HubeSoft\HS-Raumbuch
Seuls les administrateurs et le service peuvent l’ouvrir.

  raumbuch.db      Base de données. Doit se trouver sur un disque local, pas
                   sur un partage réseau.
  backup\          Sauvegardes quotidiennes
  modelle\         Maquettes pour la vue de la maquette, non comprises
                   dans la sauvegarde
  settings.json    Port, certificat, heure et nombre de sauvegardes
                   (BackupHour, BackupKeep), autre dossier de sauvegarde
                   (BackupFolder ; le compte « NT SERVICE\HS-Raumbuch » doit
                   pouvoir y écrire)

Les modifications de settings.json prennent effet au redémarrage du service.
Si vous changez le port, l’adresse et les raccourcis changent aussi.
Les sauvegardes sont sur le même disque. Copiez-les régulièrement sur un
autre appareil.

Ligne de commande
-----------------
Dans une invite de commandes en tant qu’administrateur, dans le dossier du
programme :

  HS-Raumbuch.exe /backup            Sauvegarder maintenant
  HS-Raumbuch.exe /restore:FICHIER   Restaurer une sauvegarde. Arrêtez d’abord
                                     le service (net stop HS-Raumbuch), puis
                                     redémarrez-le (net start HS-Raumbuch).
  HS-Raumbuch.exe /reset-admin       Nouveau mot de passe administrateur
  HS-Raumbuch.exe /help              Tous les paramètres

Essayer sans installation
-------------------------
Décompressez le fichier ZIP et lancez dans une invite de commandes :
  HS-Raumbuch.exe /data:C:\Dossier /demo
Un projet d’exemple est créé. La fenêtre affiche l’adresse, le nom
d’utilisateur et le mot de passe. Ctrl+C quitte le programme.

Remarques
---------
- La langue et l’apparence (claire, sombre, comme le système) se choisissent
  en haut à droite.
- La structure de la sortie s’inspire de la VDI 6070. La conformité à la
  directive n’a pas été vérifiée et n’est pas garantie.
- Le fichier IFC contient des locaux avec type, exigences, équipement,
  propriétés et quantités. Seuls les locaux importés d’une maquette IFC ont une géométrie 3D.
- La désinstallation conserve le dossier de données.

Licence
-------
HS-Raumbuch : licence MIT, Copyright (c) 2026 HubeSoft (voir LICENSE.txt).
Composants inclus : voir THIRD-PARTY-NOTICES.txt.

Versions
--------
1.11.1 Amélioré : les images jointes sont reconnues à leur contenu et non au
       type indiqué par le navigateur. Les fichiers qui se font passer pour
       des images ne sont plus affichés, seulement proposés au téléchargement.
1.11.0 Nouveau : les unités de locaux regroupent des locaux sur plusieurs
       niveaux, comme les cages d’escalier, gaines et atriums. Exigences,
       désenfumage et équipement commun sont saisis une fois dans l’unité,
       surfaces et éléments restent dans le local. Aussi dans les listes,
       Excel, JSON et IFC.
       Protection incendie comme exigence dans la comparaison prévu/réel.
1.10.0 Nouveau : la vue de la maquette montre les portes et fenêtres
       présentes dans le livre des locaux mais absentes du modèle IFC : mises
       en évidence, masquables et énumérées avec un lien vers le local.
       Corrigé : pour les locaux au contour importé, les murs opposés (N et S,
       E et O) pouvaient être inversés dans la vue 3D.
1.9.0  Nouveau : caractéristiques propres des locaux (texte, nombre, oui/non,
       choix), définies par projet. Avec exigence sur le type de local,
       spécialité et nom libre dans les fichiers IFC ; aussi dans les listes,
       Excel et JSON.
       Corrigé : une saisie faite juste après l’ouverture d’une page pouvait
       être perdue.
1.8.0  Nouveau : télécharger la maquette avec les données des locaux. Écrit
       les données du livre des locaux dans les locaux d’une copie de la
       maquette IFC (IFC 2x3, 4, 4x3) ; éléments et géométrie inchangés. La
       liste des locaux et JSON contiennent le GlobalId des locaux.
1.7.0  Nouveau : identifiant de référence et code de classification pour
       bâtiments, niveaux, zones, locaux et éléments. L’identifiant est
       unique dans le projet. Les codes figurent dans les fichiers IFC
       comme références de classification.
1.6.0  Nouveau : valeurs cibles et réelles sont séparées. Les exigences sont
       respectées, en écart ou en attente ; les locaux peuvent avoir leurs
       propres exigences, et les types de local couvrent aussi humidité,
       refroidissement, niveau sonore et réverbération. Les locaux créés ne
       contiennent plus de valeurs cibles comme valeurs réelles. Les locaux
       créés auparavant restent inchangés, veuillez les vérifier.
       Les fichiers IFC contiennent type de local, exigences, technique et
       équipement.
       Modifié : les champs oui/non admettent « non renseigné ». La mise à
       jour transforme chaque « Non » en « non renseigné ». « Refroidissement
       requis » et « Niveau sonore max. » figurent désormais dans les
       exigences du local. Téléchargez de nouveau les modèles Excel.
       Corrigé : l’aperçu du local tient de nouveau compte des murs,
       radiateurs, luminaires et raccordements.
1.5.2  Modifié : seuls les administrateurs peuvent modifier la TVA,
       l’ajustement des prix et les imprévus d’un projet.
1.5.1  Nouveau : la TVA, l’ajustement des prix et les imprévus se modifient
       pour chaque projet directement sur la page des coûts.
       Corrigé : après suppression du projet d’exemple, /demo le recrée. Une
       liste de prix centrale existante n’est plus modifiée.
1.5.0  Nouveau : vue de la maquette. Affiche dans le navigateur le bâtiment
       entier d’un fichier IFC ; un clic sur un local mène à ses données.
1.4.0  Nouveau : les locaux d’une maquette IFC sont reconnus par leur
       identifiant, même renumérotés, et exportés avec leur géométrie 3D à
       leur position dans la maquette. L’import IFC lit davantage de types de
       géométrie et indique ce qui n’a pas été repris.
1.3.0  Nouveau : appel d’offres avec GAEB DA XML 3.3 et 3.4. Exporter les
       fichiers X81, X82 et X83, importer les offres (X84) et reprendre
       les prix.
1.2.0  Nouveau : vue 3D de chaque local, à tourner et zoomer. L’import DXF et
       IFC conserve désormais le contour ; fenêtres, portes et radiateurs
       ont un champ pour leur position dans le mur.
1.1.0  Nouveau : programme des locaux, coûts, comparaison d’états du projet,
       chantier avec planning, listes de contrôle, réserves et réception,
       maintenance, rôle de direction de travaux, sortie Word, liste de
       métrés, import de listes propres, de plans DXF et de maquettes IFC,
       manuel. Les nouveaux certificats proviennent d’un émetteur propre ;
       un certificat existant reste utilisé.
1.0.0  Première version en allemand, anglais, espagnol et français.
