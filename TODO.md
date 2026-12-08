# TODO — MercaPOS

## Phase 1 — Fondations (Terminée)
- [x] Inspection environnement et installation SDK .NET 10 LTS (`10.0.404`)
- [x] Création solution `MercaPOS.sln` et des 7 projets (`Domain`, `Application`, `Infrastructure`, `Licensing`, `Desktop`, `LicenseServer`, `Tests`)
- [x] Modèle Domain : Rôles (`USER`, `ADMIN`, `TECHNICIAN`), Permissions (`PermissionCode`), Utilisateurs, Sessions, Paramètres commerce, Journal d'activité
- [x] Infrastructure SQLite + EF Core (`InitialCreate` migration) + Hachage PBKDF2-SHA256 + Seed initial
- [x] Services Application : Authentification, Limitation des tentatives, Verrouillage, Timeout d'inactivité, Vérification centralisée des permissions, Audit
- [x] Design System WPF (palette officielle MercaPOS, typographie, contrôles, icônes vectorielles)
- [x] Écran de connexion moderne + Coquille multi-rôles (Caissier / Admin / Technicien) + Modules Phase 1
- [x] Tests unitaires et d'intégration Phase 1

## Phase 2 — Caisse (Terminée)
- [x] Entités Produit, Catégorie, Vente, LigneVente, Paiement, MouvementStock, Panier en attente + migration EF Core (`Phase2PosCore`) + catalogue initial de démarrage
- [x] Recherche instantanée (nom, code-barres, référence) + support scanner USB clavier (`Entrée` / `F2`)
- [x] Catégories configurables et grille produits tactile rapide + fiche produit rapide Admin (`Produits & Catégories`)
- [x] Panier, quantités (`+` / `-`), remises, taxes configurables, total haute lisibilité, article manuel (si permission)
- [x] Paiements (espèces avec calcul précis `decimal` de monnaie, carte, autre, mixte)
- [x] Ventes en attente / reprise, historique filtré par rôle, annulation / remboursement tracés et aperçu/impression ticket thermique 58 mm / 80 mm
- [x] Tests unitaires et d'intégration Phase 2

## Phase 3 — Administration (Prochaine étape)
- [ ] Dashboard KPIs réels (CA jour/semaine/mois, panier moyen, top produits, alertes stock)
- [ ] Gestion avancée Produits & Catégories (import/export CSV, variantes)
- [ ] Gestion Stocks (entrées, sorties, ajustements, inventaire, seuils minimum)
- [ ] Gestion Clients et Fournisseurs

## Phase 4 — Gestion
- [ ] Promotions (%, fixe, prix promo, dates, règles de non-cumul)
- [ ] Dépenses et rapports financiers
- [ ] Historique avancé et consultation enrichie du Journal d'activité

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
