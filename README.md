# GameOn

**GameOn** est une plateforme de jeux pour entreprises, en application de bureau Windows.
Les employés de plusieurs compagnies résolvent chaque jour le même **Sudoku du jour**.
Ils se mesurent à leurs collègues dans un classement quotidien et hebdomadaire, se lancent des duels et visent le **Hall of Fame**.

> Projet scolaire, sujet 4 : « Plateforme de jeux ».

---

## Sommaire

- [Fonctionnalités](#fonctionnalités)
- [Technologies](#technologies)
- [Installation (utilisateur)](#installation-utilisateur)
- [Installation (développeur)](#installation-développeur)
- [Configuration du fichier `.env`](#configuration-du-fichier-env)
- [Base de données](#base-de-données)
- [Premiers pas](#premiers-pas)
- [Tests](#tests)
- [Créer une release](#créer-une-release)
- [Structure du projet](#structure-du-projet)
- [Dépannage](#dépannage)
- [Équipe](#équipe)

---

## Fonctionnalités

| | |
|---|---|
| **Sudoku du jour** | Une grille par jour et par difficulté (Easy, Normal, Hard), la même pour tous les employés. Le chrono démarre à l'affichage de la grille. |
| **Mode entraînement** | Des grilles hors classement, avec indices. En défi classé, les indices sont désactivés. |
| **Aide au jeu** | Surlignage de la ligne, de la colonne, du bloc et des chiffres identiques, notes, compteur de chiffres restants. Jeu complet au clavier (1–9, flèches, Retour arrière, `N` pour les notes). |
| **Sauvegarde** | La partie est enregistrée en continu et reprend là où le joueur l'a laissée. |
| **Points** | Chaque jour, dans chaque compagnie, les 4 plus rapides de chaque difficulté gagnent **10 / 6 / 3 / 1 points**. |
| **Leaderboard** | Classement de la compagnie par jeu, difficulté et période (aujourd'hui, cette semaine, la semaine dernière, depuis le début). |
| **Hall of Fame** | Le champion de chaque département, toutes compagnies confondues. Visible sans être connecté. |
| **Duels** | Une fois sa grille terminée, le joueur défie un collègue sur la même grille. |
| **Série** | Nombre de jours consécutifs avec un Sudoku terminé, affiché dans la barre du haut. |
| **Jeux bonus** | *Battle Robot* (duel local à deux joueurs dans deux consoles) et *Black Ops* (jeu navigateur). |
| **Administration** | Les administrateurs choisissent quels jeux sont accessibles à chaque département. |
| **Comptes** | Inscription avec un courriel professionnel : la compagnie est reconnue à partir du domaine. Le formulaire vérifie le format et la longueur de chaque champ. Les mots de passe sont hachés avec BCrypt. |

---

## Technologies

- **C# / .NET 10**, interface **WPF** en architecture **MVVM**
- **Entity Framework Core 9** + **Pomelo** (MySQL)
- **MySQL 8**
- **BCrypt.Net** pour les mots de passe
- **MaterialDesignThemes** pour les icônes, police **Archivo** (incluse, licence OFL)
- **API Ninjas** pour la génération des grilles de Sudoku
- **xUnit** pour les tests

---

## Installation (utilisateur)

Pour simplement utiliser l'application, sans rien compiler.

### Prérequis

- Windows 10 ou 11, 64 bits
- Une base de données MySQL 8 prête (voir [Base de données](#base-de-données))
- Une clé API gratuite sur [api-ninjas.com](https://api-ninjas.com)

Rien d'autre à installer : .NET est inclus dans l'application.

### Étapes

1. Téléchargez `GameOn-v1.0.0-win-x64.zip` depuis la page **[Releases](https://github.com/kaloou/GameOn/releases)** du dépôt.
2. Décompressez-le. Vous obtenez un dossier `GameOn`.
3. Dans ce dossier, copiez `.env.example` et renommez la copie en `.env`.
4. Ouvrez `.env` avec le Bloc-notes et remplissez-le (voir [Configuration du fichier `.env`](#configuration-du-fichier-env)).
5. Double-cliquez sur **`GameOn.exe`**.

> **Windows a protégé votre ordinateur ?** L'application n'est pas signée numériquement.
> Cliquez sur **Informations complémentaires**, puis sur **Exécuter quand même**.

> Laissez `BattleRobot-solo-server.exe` et `BattleRobot-solo-client.exe` à côté de `GameOn.exe` : le jeu Battle Robot en a besoin.

---

## Installation (développeur)

### Prérequis

- Windows 10 ou 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Visual Studio 2022+](https://visualstudio.microsoft.com/) avec la charge de travail **Développement .NET Desktop** (ou Rider)
- [Git](https://git-scm.com/)
- MySQL 8 (local ou distant)

### Étapes

```bash
# 1. Cloner le dépôt AVEC le sous-module Battle Robot
git clone --recursive https://github.com/kaloou/GameOn.git
cd GameOn

# (déjà cloné sans --recursive ?)
git submodule update --init

# 2. Créer le fichier de configuration
copy .env.example .env
#    puis remplir .env (voir plus bas)

# 3. Installer l'outil Entity Framework (une seule fois)
dotnet tool install --global dotnet-ef --version 9.0.22

# 4. Créer les tables dans la base
dotnet ef database update --project GameOn

# 5. Lancer l'application
dotnet run --project GameOn
```

Dans Visual Studio : ouvrez `GameOn.slnx`, définissez **GameOn** comme projet de démarrage, puis appuyez sur **F5**.
Pour l'étape 4, vous pouvez aussi utiliser la **Console du Gestionnaire de package** (`Update-Database`, projet par défaut : `GameOn`).

---

## Configuration du fichier `.env`

Le fichier `.env` contient les secrets de l'application. **Il ne doit jamais être commité** (il est déjà dans le `.gitignore`).

```env
API_NINJAS_KEY=votre_cle_api_ninjas
DB_CONNECTION=Server=adresse_du_serveur;Port=3306;Database=nom_de_la_base;User=utilisateur;Password=mot_de_passe;
```

| Variable | Rôle |
|---|---|
| `API_NINJAS_KEY` | Clé de l'API qui génère les grilles de Sudoku. Sans elle, aucune nouvelle grille ne peut être créée. |
| `DB_CONNECTION` | Chaîne de connexion MySQL. |

**Où placer le fichier ?**
- Version téléchargée : dans le même dossier que `GameOn.exe`.
- Depuis le code source : à la racine du dépôt (l'application le cherche aussi dans les dossiers parents).

---

## Base de données

L'application utilise **MySQL 8**. Le schéma est créé par les migrations Entity Framework, qui ajoutent aussi les données de départ :

- **Compagnies** reconnues à l'inscription grâce au domaine du courriel :

  | Compagnie | Domaine du courriel |
  |---|---|
  | Hourglass Unlimited | `@hourglass.test` |
  | Mathieu Tech | `@math.test` |
  | edgardCoorp Tech | `@bbk.test` |

- **Départements** (pour chaque compagnie) : Gestion de projet, Analyse d'affaires, Analyse d'applications, Développement, Assurance qualité
- **Jeux** : Sudoku, Battle Robot, Black Ops

### Créer ou mettre à jour la base

Depuis le code source, avec le `.env` rempli :

```bash
dotnet ef database update --project GameOn
```

À relancer après chaque mise à jour de l'application qui ajoute une migration (dossier `GameOn/Migrations`).

> **Version utilisateur sans le code source ?** Demandez à un développeur de lancer cette commande une fois sur la base visée.

### Créer un administrateur

Les nouveaux comptes sont des employés. Pour donner le rôle d'administrateur à un compte existant :

```sql
UPDATE Employees SET Role = 'ADMIN' WHERE Email = 'prenom.nom@hourglass.test';
```

Reconnectez-vous ensuite : l'onglet **Administration** apparaît dans la barre du haut.

---

## Premiers pas

1. Cliquez sur **Login**, puis sur **Créer un compte**.
2. Entrez un courriel d'une compagnie reconnue (par exemple `prenom.nom@hourglass.test`). La compagnie s'affiche quand le champ perd le focus.
3. Choisissez votre département et un mot de passe de 8 à 64 caractères, avec au moins une lettre et un chiffre.
4. Sur l'accueil, choisissez une difficulté puis **Jouer**.
5. Dans la fenêtre **Prêt ?**, choisissez **Défi classé** (compte pour les points) ou **Entraînement**.

---

## Tests

```bash
dotnet test
```

Les tests couvrent le moteur de Sudoku, le calcul des points et la série de jours joués. Le projet cible Windows : lancez-les sous Windows.

---

## Créer une release

```bash
dotnet publish GameOn/GameOn.csproj -c Release -r win-x64 --self-contained true -p:DebugType=none -o publish/GameOn
```

Le dossier `publish/GameOn` contient `GameOn.exe` et tout ce qu'il faut pour le lancer, .NET compris.
Ajoutez-y `.env.example`, compressez le dossier, puis joignez le zip à une nouvelle release sur GitHub (**Releases → Draft a new release**).
Ne mettez **jamais** votre `.env` dans le zip.

---

## Structure du projet

```
GameOn/
├── GameOn/                  Application WPF
│   ├── Assets/              Images des jeux et polices
│   ├── Commande/            Commandes MVVM (RelaisCommande)
│   ├── Data/                AppDbContext et identifiants des données de départ
│   ├── Games/               Sudoku (API, moteur) et lanceur Battle Robot
│   ├── Migrations/          Migrations Entity Framework
│   ├── Models/              Entités (Employee, Company, GameSession, Duel...)
│   ├── Services/            Logique métier (authentification, scores, classement, duels, admin)
│   ├── ViewModels/          ViewModels MVVM
│   ├── Views/               Pages et fenêtres XAML
│   └── App.xaml             Thème commun (couleurs, styles, polices)
├── GameOn.Tests/            Tests xUnit
├── external/BattleRobot-solo/  Sous-module git du jeu Battle Robot
└── docs/                    Sujet, maquette et diagramme de classes
```

---

## Dépannage

| Problème | Solution |
|---|---|
| « Connexion à la base de données impossible » | Vérifiez `DB_CONNECTION` dans `.env`. Vérifiez aussi que la machine peut joindre le serveur MySQL : certains réseaux (VM, réseau d'école) bloquent le port. Test sous Windows : `Test-NetConnection adresse_du_serveur -Port 3306`. |
| « Clé API manquante » | Ajoutez `API_NINJAS_KEY` dans `.env`. |
| « Ce courriel n'appartient à aucune entreprise reconnue » | Utilisez un domaine de la liste des [compagnies](#base-de-données). |
| Battle Robot ne se lance pas | Depuis le code : `git submodule update --init`, puis recompilez. Version téléchargée : gardez les deux `BattleRobot-solo-*.exe` à côté de `GameOn.exe`. |
| Le jeu n'apparaît pas pour mon département | Un administrateur doit l'autoriser dans **Administration**. |
| Erreur de colonne ou de table au lancement | La base n'est pas à jour : lancez `dotnet ef database update --project GameOn`. |

---

## Équipe

- **Lucas Paludetto** ([@kaloou](https://github.com/kaloou))
- **Mathieu Tenret** ([@mathieutenret](https://github.com/mathieutenret))
- **Edgard** ([@bbk-edgard](https://github.com/bbk-edgard))
