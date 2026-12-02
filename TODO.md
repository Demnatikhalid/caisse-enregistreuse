# TODO — MercaPOS

## Phase 1 — Fondations (Terminée)
- [x] Inspection environnement et installation SDK .NET 10 LTS (`10.0.404`)
- [x] Création solution `MercaPOS.sln` et des 7 projets (`Domain`, `Application`, `Infrastructure`, `Licensing`, `Desktop`, `LicenseServer`, `Tests`)
- [x] Modèle Domain : Rôles (`USER`, `ADMIN`, `TECHNICIAN`), Permissions (`PermissionCode`), Utilisateurs, Sessions, Paramètres commerce, Journal d'activité
- [x] Infrastructure SQLite + EF Core (`InitialCreate` migration) + Hachage PBKDF2-SHA256 + Seed initial
- [x] Services Application : Authentification, Limitation des tentatives, Verrouillage, Timeout d'inactivité, Vérification centralisée des permissions, Audit
- [x] Design System WPF (palette officielle MercaPOS, typographie, contrôles, icônes vectorielles)
- [x] Écran de connexion moderne + Coquille multi-rôles (Caissier / Admin / Technicien) + Modules Phase 1 (Employés & Permissions, Paramètres, Audit, Diagnostic, Session)
- [x] Tests unitaires et d'intégration Phase 1 (9/9 réussis)

## Phase 2 — Caisse (Prochaine étape)
- [ ] Entités Produit, Catégorie, Vente, LigneVente, Paiement, MouvementStock + migration EF Core
- [ ] Recherche instantanée (nom, code-barres, référence) + support scanner USB clavier
- [ ] Catégories configurables et grille produits rapide
- [ ] Panier, quantités, remises, taxes configurables, total haute lisibilité
- [ ] Paiements (espèces avec calcul précis de monnaie, carte, mixte)
- [ ] Ventes en attente / reprise et impression thermique 58 mm / 80 mm

## Phase 3 — Administration
- [ ] Dashboard KPIs réels (CA jour/semaine/mois, panier moyen, top produits, alertes stock)
- [ ] Gestion Produits & Catégories (import/export CSV, codes-barres, variantes)
- [ ] Gestion Stocks (mouvements tracés, inventaire, seuils minimum)
- [ ] Gestion Ventes, Clients, Fournisseurs, Employés & Permissions personnalisées

## Phase 4 — Gestion
- [ ] Promotions (%, fixe, prix promo, dates, règles de non-cumul)
- [ ] Dépenses et rapports financiers
- [ ] Historique avancé et consultation du Journal d'activité

## Phase 5 — Technicien
- [ ] Assistant d'installation et choix du secteur d'activité
- [ ] Configuration imprimante thermique & scanner USB
- [ ] Diagnostic système, import initial, sauvegarde & restauration vérifiée

## Phase 6 — Licences
- [ ] Génération HWID multi-composants tolérante
- [ ] Serveur ASP.NET Core Web API (`MercaPOS.LicenseServer`) + signature asymétrique ECDSA/RSA
- [ ] Activation, transfert, renouvellement, mode hors ligne avec période de grâce

## Phase 7 — Distribution
- [ ] Publication autonome Windows (`win-x64`)
- [ ] Installateur Windows (`MercaPOS Setup 1.0.0`)
- [ ] Documentation utilisateur et tests de recette complets
