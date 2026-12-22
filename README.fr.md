[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Français**

# HS-Raumbuch

Données des locaux pour la conception et l’exploitation : un livre des locaux central pour toute l’équipe, dans le navigateur.

<p>
  <img src="docs/screenshot-fr-hell.png" alt="Local avec onglets par discipline, apparence claire" width="49%">
  <img src="docs/screenshot-fr-dunkel.png" alt="Liste des locaux, apparence sombre" width="49%">
</p>

## Fonctions

- Projet → bâtiment → étage → zone → local, avec murs, fenêtres, portes, CVC et sanitaire, électricité/informatique, protection et hygiène, équipements
- Plusieurs personnes travaillent en même temps. Si deux modifient le même enregistrement, une fenêtre montre les deux versions ; rien n’est écrasé en silence
- Comptes avec rôles par projet : lecture, conception (par discipline), administration. L’historique consigne chaque modification
- Volumes, surfaces de murs, plinthes et renouvellements d’air sont toujours calculés, jamais enregistrés en double
- Types de locaux avec exigences et comparaison prévu/réel
- Listes par discipline avec filtres, tri, vues enregistrées et modification groupée
- Sortie vers Excel, PDF, CSV, JSON et IFC 4 (locaux avec propriétés et quantités, sans géométrie 3D)
- Import depuis un modèle Excel avec aperçu, et de données de radiateurs selon VDI 3805 partie 6
- Interface et programme d’installation en allemand, anglais, espagnol et français ; apparence claire, sombre et contrastée ; entièrement utilisable au clavier
- Les données restent sur votre propre serveur dans une base SQLite, avec sauvegarde quotidienne

La structure de la sortie *s’inspire* de la VDI 6070. La conformité à la directive n’a pas été vérifiée et n’est pas garantie.

## Installation

Condition : Windows 10/11 ou Windows Server 2019 ou ultérieur (64 bits) sur **un** ordinateur du réseau. Les autres postes n’ont besoin que d’un navigateur récent.

| Fichier | Description |
|---|---|
| `HS-Raumbuch_Setup.exe` | Programme d’installation (recommandé). Configure un service Windows et, au choix, la règle de pare-feu. Nécessite des droits d’administrateur. |
| `HS-Raumbuch.zip` | Version portable pour essayer : décompressez puis lancez `HS-Raumbuch.exe /data:C:\Dossier /demo`. Un projet d’exemple est créé ; le mot de passe s’affiche dans la fenêtre. |

Après l’installation, ouvrez <https://localhost:5443> sur le serveur et créez le compte administrateur. Les autres utilisent ensuite `https://<nom du serveur>:5443`.

> **Avertissement de certificat :** Le programme crée son propre certificat, inconnu des navigateurs. Le [ReadMe](ReadMe.fr.txt) explique comment l’enregistrer sur les postes ou utiliser le vôtre.
>
> **Remarque sur SmartScreen :** Le programme et l’installation ne sont pas signés numériquement. Windows peut afficher « Windows a protégé votre ordinateur ». Choisissez *Informations complémentaires › Exécuter quand même*.

## Compiler soi-même

Nécessaire : [.NET SDK 10](https://dotnet.microsoft.com/download) et, pour l’installation, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`). Les tests utilisent Microsoft Edge.

```powershell
.\build.ps1        # Tests, programme, ZIP et installation → dist\
```

## Licence

HS-Raumbuch est publié sous [licence MIT](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de). Licences des composants inclus : [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
