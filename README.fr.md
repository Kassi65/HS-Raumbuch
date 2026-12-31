[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Français**

# HS-Raumbuch

HS-Raumbuch est un livre des locaux gratuit et open source pour les projets de construction. Toutes les informations sur les locaux se trouvent en un seul endroit, et toute l’équipe y travaille en même temps dans le navigateur : du premier programme à la réception sur le chantier.

L’idée n’est pas nouvelle : le premier livre des locaux de HubeSoft.de est né en 2003 sous la forme d’un programme Windows en Visual Basic 6. HS-Raumbuch prolonge cette expérience, mais a été entièrement redéveloppé en 2026 : comme application web pour toute l’équipe.

<p>
  <img src="docs/screenshot-fr-hell.png" alt="Local avec onglets par discipline, apparence claire" width="49%">
  <img src="docs/screenshot-fr-dunkel.png" alt="Liste des locaux, apparence sombre" width="49%">
</p>

## À quoi il sert

Le programme se concentre sur **l’avant-projet, le projet d’exécution et le chantier**. Il s’adresse aux agences d’architecture, bureaux d’études, directions de travaux et maîtres d’ouvrage qui gèrent aujourd’hui les données des locaux dans de nombreuses listes Excel.

- **Avant-projet :** définir les besoins, créer les locaux, suivre les surfaces et le cadre des coûts
- **Projet d’exécution :** décrire finitions, portes, fenêtres et équipements techniques de chaque local, calculer métrés et coûts
- **Chantier :** suivre l’avancement et le planning, saisir les réserves, réceptionner les corps d’état

Les dates de maintenance sont également incluses. HS-Raumbuch n’est pas un système complet de gestion de patrimoine.

## Points forts

- **Fonctionne dans le navigateur.** Rien à installer sur les postes. Le bureau et le chantier utilisent la même application web, sur PC, tablette ou téléphone.
- **Conçu pour plusieurs utilisateurs à la fois.** Toute l’équipe travaille sur le même projet avec ses propres comptes et droits. Les modifications des autres apparaissent aussitôt. Si deux personnes modifient la même chose, vous choisissez ce qui compte ; rien n’est écrasé en silence.
- **Une seule source pour tous.** Chaque donnée n’est saisie qu’une fois. Métrés, coûts et rapports en découlent et concordent toujours.
- **Chaque local en 3D.** Les murs, fenêtres, portes et radiateurs sont dessinés directement à partir des données du local. Tournez, zoomez et déplacez la vue dans le navigateur, sans logiciel de CAO ni module complémentaire. Avec une maquette IFC, vous voyez aussi le bâtiment entier avec ses locaux.
- **Vos données restent chez vous.** Le programme fonctionne sur votre propre ordinateur Windows du réseau, sans cloud, sans abonnement et sans limite du nombre d’utilisateurs.
- **Vite installé.** Un seul programme d’installation suffit. Ni serveur de base de données, ni IIS, ni .NET ; les postes n’ont besoin que d’un navigateur.
- **Traçable.** L’historique montre qui a modifié quoi et quand, avec l’ancienne et la nouvelle valeur.
- **Quatre langues, accessible.** Allemand, anglais, espagnol et français ; chacun utilise sa langue dans le même projet. Entièrement utilisable au clavier, apparence claire, sombre et contrastée.

## Vues 3D

Les deux vues fonctionnent dans le navigateur et sont dessinées à partir des données des locaux et du fichier IFC. Les images montrent le projet d’exemple avec un bâtiment inventé.

<table>
  <tr>
    <td width="50%" valign="top"><a href="src/HSRaumbuch.Web/wwwroot/handbuch/fr/raum-3d.png"><img src="src/HSRaumbuch.Web/wwwroot/handbuch/fr/raum-3d.png" alt="Local en 3D avec cotes, fenêtres, porte et radiateur"></a><br>Un local, dessiné à partir de ses murs, fenêtres, portes et radiateurs</td>
    <td width="50%" valign="top"><a href="docs/modell-fr-deckend.png"><img src="docs/modell-fr-deckend.png" alt="Bâtiment entier en 3D avec éléments opaques"></a><br>Le bâtiment entier d’un fichier IFC</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/modell-fr-durchsichtig.png"><img src="docs/modell-fr-durchsichtig.png" alt="Bâtiment transparent avec ses locaux et une porte mise en évidence"></a><br>Les locaux dans le bâtiment ; la porte orange figure dans le livre des locaux mais manque dans la maquette</td>
    <td width="50%" valign="top"><a href="docs/modell-fr-geschoss.png"><img src="docs/modell-fr-geschoss.png" alt="Rez-de-chaussée du bâtiment avec un local sélectionné"></a><br>Un seul niveau avec un local sélectionné</td>
  </tr>
</table>

## Fonctions

**Locaux et éléments**
- Projet → bâtiment → niveau → zone → local, avec recherche et arborescence
- Architecture, murs, fenêtres avec protection solaire, portes avec contrôle d’accès, composition des sols et plafonds avec couleurs
- Chauffage, refroidissement, ventilation, radiateurs, appareils sanitaires, raccordements techniques, évacuations
- Luminaires, raccordements électriques et informatiques, détecteurs d’incendie
- Protection incendie, acoustique et thermique, accessibilité, hygiène, eau potable
- Mobilier, appareils et équipements de laboratoire
- Volumes, surfaces de murs, plinthes et débits d’air toujours calculés
- Vue 3D de chaque local, à tourner et zoomer, selon le contour importé ou calculée à partir des murs
- Vue du bâtiment entier à partir d’un fichier IFC : afficher un seul niveau, cliquer sur un local et ouvrir ses données
- Voir les différences : les portes et fenêtres présentes dans le livre des locaux mais absentes de la maquette IFC sont mises en évidence et énumérées
- Données des locaux dans la maquette : copie du fichier IFC dont les locaux portent les données du livre des locaux comme propriétés ; le reste est inchangé
- Cages d’escalier, gaines et atriums sur plusieurs niveaux : exigences, désenfumage et équipement commun saisis une fois pour toute l’unité, surfaces et éléments par niveau
- Identifiant de référence et code de classification pour bâtiments, locaux et éléments, aussi par Excel et dans IFC
- Caractéristiques propres des locaux, par exemple selon les exigences du maître d’ouvrage : texte, nombre, oui/non ou choix, avec exigence sur le type de local, dans les listes, Excel et IFC
- Dupliquer des locaux, reprendre des valeurs d’autres locaux, joindre plans et photos

**Besoins et coûts**
- Types de locaux avec exigences, exigences propres à chaque local, comparaison prévu/réel (respectée, écart, en attente), création des locaux manquants en un clic
- Surfaces selon la norme allemande DIN 277
- Cadre des coûts issu des besoins et calcul à partir des métrés et des prix, structurés selon DIN 276
- Liste de prix centrale et prix propres à chaque projet, liste des prix manquants
- Métrés par corps d’état pour Excel, base des appels d’offres
- Appel d’offres avec GAEB DA XML 3.3 et 3.4 (format d’échange allemand) : exporter le descriptif (X81), l’estimation des coûts (X82) et la demande d’offre (X83), importer les offres (X84) et reprendre les prix

**Évolution du projet**
- Conserver et comparer des états du projet, avec graphique et écarts de métrés et de coûts
- Toutes les modifications d’une période quelconque, filtrées par personne et par genre

**Chantier**
- Avancement par local et corps d’état, planning en barres, retards signalés
- Listes de contrôle, réserves avec photos, délais et entreprises, aussi sur tablette
- Réception avec procès-verbal et zones de signature, liste de contrôle aussi à imprimer

**Maintenance**
- Dates de maintenance et de rinçage par échéance, plusieurs déclarées effectuées à la fois

**Listes, import et export**
- Listes sur tous les locaux avec filtres, tri, vues enregistrées et modification groupée
- Import avec aperçu : modèle Excel, vos propres listes (Excel, CSV), plans CAO (DXF), maquettes numériques (IFC), données de radiateurs selon VDI 3805 partie 6
- Export : fiches de local (PDF, Word), métrés, listes de caractéristiques, sécurité, Excel, CSV, JSON, GAEB et IFC 4

**Administration et sécurité**
- Rôles par projet : lecture, planification (par discipline), direction de travaux, administration ; droit distinct pour les coûts
- Catalogues adaptables en quatre langues
- Connexion chiffrée avec un certificat généré ou le vôtre
- Sauvegarde quotidienne et avant chaque mise à jour

## Comparaison avec la directive VDI 6070

Il existe une directive allemande consacrée aux livres des locaux : [VDI 6070 partie 1 « Raumbuch – Allgemeine Anforderungen und Grundlagen » (exigences générales et principes)](https://www.vdi.de/en/home/vdi-standards/details/vdi-6070-blatt-1-raumbuch-allgemeine-anforderungen-und-grundlagen), édition de juin 2024. Elle décrit les principes, une structure et les contenus pour les phases de conception, de planification, de construction, puis d’exploitation et d’utilisation. Les parties 2 à 5, consacrées à chaque phase, étaient encore en préparation lors de sa parution.

| Thème de la directive | HS-Raumbuch | État |
|---|---|---|
| Forme : feuille imprimée, tableau, base de données à interfaces ouvertes ou partie d’une maquette BIM | Base de données avec interface web ; échange par IFC, Excel, CSV et JSON ; fiches de local en PDF et Word. Les données peuvent être écrites dans une copie de la maquette IFC, mais pas directement dans un logiciel de CAO | oui |
| Données des locaux pour tous les corps d’état | Architecture, CVC, électricité/IT, protection, hygiène et équipements de chaque local | oui |
| Conception | Besoins, types de locaux, comparaison prévu/réel, cadre des coûts | oui |
| Planification | Éléments et équipements techniques de chaque local, métrés, coûts, comparaison d’états du projet | oui |
| Construction | Avancement, planning, listes de contrôle, réserves et réception par local et corps d’état | oui |
| Exploitation et utilisation | Dates de maintenance et de rinçage, sans gestion complète du patrimoine | en partie |
| Données lisibles par machine, lien avec IFC (DIN EN ISO 16739-1) | IFC 4 avec locaux, types de locaux, exigences, équipements, portes, fenêtres, caractéristiques et métrés ; géométrie 3D seulement pour les locaux issus d’une maquette IFC | en partie |
| Modèles de feuilles imprimées | Fiches de local propres, pas les modèles de la directive | en partie |
| Structure et attributs de structure | Structure fixe du projet au local ; liste de caractéristiques qui s’en inspire, non comparée en détail | en partie |
| Identifiants de référence | Un identifiant par bâtiment, niveau, zone, local et élément, unique dans le projet. Le projet en définit la structure ; les règles de la directive ne sont pas intégrées | en partie |
| Classification (DIN EN ISO 12006) | Code d’un système au choix par bâtiment, niveau, zone, unité de locaux, local, type de local et élément, dans IFC comme référence de classification. Aucun système n’est fourni, les codes ne sont pas vérifiés | en partie |

La base est la [partie de la directive accessible au public](https://www.vdi.de/fileadmin/pages/vdi_de/redakteure/richtlinien/inhaltsverzeichnisse/3542162.pdf), avec table des matières, introduction et domaine d’application. Le texte complet n’a pas été évalué. Cette comparaison est notre propre appréciation, ni un contrôle ni une garantie de conformité.

Autres règles dont s’inspire HS-Raumbuch : DIN 276 (structure des coûts), DIN 277 (types de surface) et VDI 3805 partie 6 (lecture de données de radiateurs).

## Limites

- Enregistrez d’abord les fichiers DWG en DXF et les anciens `.xls` en `.xlsx`
- La vue de la maquette sert uniquement à consulter : les éléments ne sont pas modifiables et les maquettes enregistrées ne font pas partie de la sauvegarde
- Le fichier IFC contient les locaux avec type, exigences et équipements, les portes et fenêtres avec caractéristiques et métrés. Seuls les locaux importés d’une maquette IFC ont une géométrie 3D
- Les caractéristiques propres n’existent que pour les locaux, pas pour les portes, fenêtres ou équipements
- GAEB uniquement pour l’appel d’offres : ni commandes, ni avenants, ni facturation, ni tableaux comparatifs, ni anciens formats (GAEB 90, GAEB 2000). Les fichiers sont contrôlés avec les schémas GAEB, mais l’interface n’est pas certifiée
- Une connexion au serveur est nécessaire pour travailler
- La structure *s’inspire* de VDI 6070, DIN 276 et DIN 277. La conformité n’a pas été vérifiée et n’est pas garantie.

## Manuel

Le manuel explique l’installation, le certificat et tous les écrans : **[Manual.fr.pdf](docs/Manual.fr.pdf)**. Il est aussi intégré au programme : le bouton **?** ouvre le chapitre de la page affichée.

## Installation

Condition : Windows 10/11 ou Windows Server 2019 ou ultérieur (64 bits) sur **un** ordinateur du réseau. Les autres postes n’ont besoin que d’un navigateur récent.

| Fichier | Description |
|---|---|
| `HS-Raumbuch_Setup.exe` | Programme d’installation (recommandé). Configure un service Windows et, au choix, la règle de pare-feu. Nécessite des droits d’administrateur. |
| `HS-Raumbuch.zip` | Version portable pour essayer : décompressez puis lancez `HS-Raumbuch.exe /data:C:\Dossier /demo`. Un projet d’exemple est créé ; le mot de passe s’affiche dans la fenêtre. |

Après l’installation, ouvrez <https://localhost:5443> sur le serveur et créez le compte administrateur. Les autres utilisent ensuite `https://<nom du serveur>:5443`.

> **Avertissement de certificat :** Le programme crée son propre certificat, inconnu des navigateurs. Le manuel décrit quatre façons de supprimer l’avertissement, de l’installation sur les appareils au certificat acheté. Le [ReadMe](ReadMe.fr.txt) en contient une version courte.
>
> **Remarque sur SmartScreen :** Le programme et l’installation ne sont pas signés numériquement. Windows peut afficher « Windows a protégé votre ordinateur ». Choisissez *Informations complémentaires › Exécuter quand même*.

## Compiler soi-même

Nécessaire : [.NET SDK 10](https://dotnet.microsoft.com/download) et, pour l’installation, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`). Les tests utilisent Microsoft Edge.

```powershell
.\build.ps1        # Tests, programme, ZIP et installation → dist\
```

## Licence

HS-Raumbuch est publié sous [licence MIT](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de). Licences des composants inclus : [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
