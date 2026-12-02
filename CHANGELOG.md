# Changelog — MercaPOS

## [0.1.0] — Phase 1 : Fondations
### Ajouté
- Solution modulaire `MercaPOS.sln` (.NET 10 LTS) regroupant `MercaPOS.Domain`, `MercaPOS.Application`, `MercaPOS.Infrastructure`, `MercaPOS.Licensing`, `MercaPOS.Desktop`, `MercaPOS.LicenseServer` et `MercaPOS.Tests`.
- Modèle de domaine sécurité et configuration (`User`, `UserPermission`, `UserSession`, `StoreSettings`, `AuditLogEntry`, `RolePermissionDefaults`, `PermissionCode`, `UserRole`, `BusinessSector`).
- Persistance locale SQLite avec EF Core 10 et migration initiale `InitialCreate`.
- Hachage sécurisé des mots de passe `PBKDF2-SHA256` (120 000 itérations, sel aléatoire 128 bits, comparaison en temps constant).
- Authentification complète : limitation des tentatives échouées avec verrouillage temporaire, sessions tracées, verrouillage manuel et timeout d'inactivité.
- Contrôle d'accès centralisé côté métier (`IPermissionService.EnsurePermissionAsync`) et journalisation des accès refusés (`AuditOutcome.Denied`).
- Interface WPF moderne (palette MercaPOS, écran de connexion avec bascule affichage/masquage du mot de passe, overlay de verrouillage, coquille de navigation par rôle et vues opérationnelles Employés/Permissions, Paramètres commerce, Journal d'activité, Session et Diagnostic).
- Suite de 9 tests unitaires et d'intégration validant le hachage, l'authentification, les verrouillages, les sessions et la sécurité métier.
