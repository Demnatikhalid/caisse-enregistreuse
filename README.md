# MercaPOS

**Votre commerce, notre priorité.**

MercaPOS est un logiciel professionnel de caisse enregistreuse (POS) et de gestion commerciale destiné aux petits et moyens commerces au Maroc (épiceries/hanouts, mini-markets, magasins alimentaires, vêtements, snacks/cafés, informatique, cosmétiques, quincailleries).

## Stack technique

- **Client Windows** : C#, .NET 10 LTS, WPF, XAML, MVVM (`CommunityToolkit.Mvvm`), Dependency Injection (`Microsoft.Extensions.DependencyInjection`).
- **Base de données locale** : SQLite + Entity Framework Core 10 (migrations, transactions, fonctionnement 100 % hors ligne pour la caisse).
- **Serveur de licences** : ASP.NET Core Web API (.NET 10 LTS).
- **Tests** : xUnit.

## Architecture de la solution (`MercaPOS.sln`)

| Projet | Responsabilité |
| --- | --- |
| `MercaPOS.Domain` | Entités métier, énumérations, règles métier, interfaces fondamentales (calculs monétaires `decimal` en `MAD`/`DH`). |
| `MercaPOS.Application` | Cas d'utilisation, services métier (authentification, permissions centralisées, sessions, audit), DTOs et validations. |
| `MercaPOS.Infrastructure` | SQLite via EF Core, migrations, repositories, hachage PBKDF2-SHA256, journalisation d'activité, configuration. |
| `MercaPOS.Licensing` | Identification matérielle (HWID), validation locale des licences signées, contrat client API. |
| `MercaPOS.Desktop` | Application WPF (thème global MercaPOS, écran de connexion, espaces Caissier / Administrateur / Technicien). |
| `MercaPOS.LicenseServer` | Serveur ASP.NET Core Web API indépendant pour l'éditeur (gestion des clients, licences, activations). |
| `MercaPOS.Tests` | Tests unitaires et d'intégration (sécurité, permissions, authentification, sessions, audit). |

## Palette & Identité visuelle

- Bleu marine : `#142D50`
- Bleu : `#2463C5`
- Turquoise : `#16B8AD`
- Vert : `#178453`
- Gris clair : `#F4F7FA`
- Blanc : `#FFFFFF`
- Orange : `#F0A43A`
- Rouge : `#DC3545`

## Comptes initiaux de démonstration (environnement de développement)

Lors du premier démarrage en développement, la base SQLite locale initialise les profils suivants (à modifier impérativement en production) :

| Rôle | Utilisateur | Mot de passe initial |
| --- | --- | --- |
| `ADMIN` | `admin` | `Admin@2026!` |
| `USER` (Caissier) | `caissier` | `Caissier@2026!` |
| `TECHNICIAN` | `technicien` | `Tech@2026!` |

## Commandes de build et de test

```powershell
dotnet restore MercaPOS.sln
dotnet build MercaPOS.sln -c Release
dotnet test MercaPOS.sln
```
