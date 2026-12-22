# MediaLib

Application de gestion de bibliothèque avec ASP.NET Core, Blazor WebAssembly et un module de recommandation basé sur Gemini.

## Fonctionnalités

- Accueil avec les derniers livres ajoutés
- Catalogue public : recherche, filtres, tri, pagination et fiches détaillées
- Inscription, connexion, déconnexion et modification du nom et du prénom
- Emprunts personnels et historique
- Gestion des livres, auteurs, catégories, prêts et retours (Bibliothecaire, Admin)
- Gestion des utilisateurs, rôles et activation des comptes (Admin)
- Recommandation de livres avec Gemini (utilisateurs connectés)

## Aperçu

### Accueil
![Accueil de MediaLib](docs/images/01-accueil.png)

### Catalogue
![Catalogue des livres](docs/images/02-catalogue.png)

### Recommandation avec Gemini
![Recommandations de livres par IA](docs/images/03-recommandation-ia.png)

### Gestion des livres
![Page de gestion des livres](docs/images/04-gestion.png)

## Architecture

| Projet | Rôle |
|---|---|
| `MediaLib.Api` | API REST ASP.NET Core 10, EF Core, Identity, JWT et refresh tokens |
| `MediaLib.Shared` | DTOs partagés |
| `MediaLib.Web/MediaLib.Web` | Hôte de la Blazor Web App |
| `MediaLib.Web/MediaLib.Web.Client` | Pages Blazor WebAssembly |

## Prérequis

- Windows et PowerShell
- SDK .NET 10 ou plus récent, avec le runtime ASP.NET Core 10
- SQL Server LocalDB
- Une clé API Gemini

## Installation

Après avoir cloné le dépôt, exécutez depuis sa racine :

```powershell
dotnet restore .\MediaLib.slnx
dotnet tool install --global dotnet-ef --version "10.*"
dotnet dev-certs https --trust
```

## Configuration des secrets

Remplacez chaque valeur entre chevrons. Ne commitez jamais de vraie valeur.

```powershell
$api = ".\MediaLib.Api"
dotnet user-secrets set "ConnectionStrings:MediaLib" "Server=(localdb)\MSSQLLocalDB;Database=MediaLibDb;Trusted_Connection=True;TrustServerCertificate=True" --project $api
$octets = New-Object byte[] 64
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($octets)
$cle = [Convert]::ToBase64String($octets)
dotnet user-secrets set "Jwt:SigningKey" $cle --project $api | Out-Nulldotnet user-secrets set "Gemini:ApiKey" "<VOTRE_CLE_GEMINI>" --project $api
dotnet user-secrets set "Gemini:Model" "gemini-3.6-flash" --project $api
dotnet user-secrets set "ComptesTest:Membre" "<MOT_DE_PASSE_MEMBRE>" --project $api
dotnet user-secrets set "ComptesTest:Bibliothecaire" "<MOT_DE_PASSE_BIBLIOTHECAIRE>" --project $api
dotnet user-secrets set "ComptesTest:Admin" "<MOT_DE_PASSE_ADMIN>" --project $api
```

Mots de passe : au moins 8 caractères, dont une majuscule et un chiffre.

## Base de données

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project .\MediaLib.Api
```

Au premier démarrage de l’API en développement, le jeu de données est ajouté : auteurs, catégories, livres, rôles et comptes de démonstration.

| Rôle | E-mail |
|---|---|
| Membre | `membre@medialib.test` |
| Bibliothecaire | `bibliothecaire@medialib.test` |
| Admin | `admin@medialib.test` |

Les mots de passe sont ceux que vous avez définis dans les secrets.

## Lancement

Ouvrez deux terminaux à la racine.

Terminal 1, l’API :

```powershell
dotnet run --project .\MediaLib.Api --launch-profile https
```

Terminal 2, le site :

```powershell
dotnet run --project .\MediaLib.Web\MediaLib.Web --launch-profile https
```

- Site : https://localhost:7176
- OpenAPI : https://localhost:7198/openapi/v1.json

`MediaLib.Web.Client` ne se lance pas séparément.

## Scénario de démonstration

1. Parcourir le catalogue et ouvrir une fiche.
2. Se connecter avec le compte Membre.
3. Demander « un livre Roman » dans « Trouver un livre avec l’IA ».
4. Ouvrir une fiche recommandée et emprunter le livre.
5. Constater la diminution du stock disponible.

## Tests confirmés

Vérifications manuelles dans le navigateur :

- Catalogue, fiche, inscription, connexion et affichage du profil
- Recherche IA « un livre Roman » : deux recommandations
- « Voir la fiche » ouvre le livre recommandé testé
- Emprunt depuis cette fiche : stock passé de 3 à 2
- Recherche sans correspondance : aucun livre recommandé

- Retour d’un livre enregistré par le Bibliothecaire : stock rétabli
- Compte Membre : pages de gestion et d’administration inaccessibles dans l’interface

Pas encore validé : le contrôle des autorisations par des appels directs à l’API.

## Module IA : fonctionnement et limites

- L’API envoie à Gemini la demande du lecteur et au maximum 10 fiches candidates ; le modèle en propose au plus 3.
- Les identifiants renvoyés sont vérifiés. Titres, auteurs, catégories et disponibilité viennent de SQL Server.
- Un livre absent des candidats ne peut pas être recommandé.
- Les explications générées peuvent être inexactes.
- Le module dépend d’une clé valide, du réseau et des quotas Gemini.
- L’e-mail et l’historique d’emprunt ne sont pas envoyés. Ne saisissez pas de données personnelles dans la demande.

## Session

Le frontend conserve la session en mémoire. Il faut se reconnecter à son expiration : Blazor ne renouvelle pas automatiquement le jeton.