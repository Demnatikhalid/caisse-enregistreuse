# Changelog — MercaPOS

## [0.2.0] — Phase 2 : Caisse & Catalogue initial
### Ajouté
- Modèle métier Caisse & Catalogue (`Category`, `Product`, `StockMovement`, `Sale`, `SaleLine`, `Payment`, `HeldCart`) et calculateur décimal exact `PosPriceCalculator` (`MAD` / `DH`).
- Migration EF Core `Phase2PosCore` et catalogue initial de démarrage (catégories `Boissons`, `Épicerie`, `Alimentaire`, `Hygiène`, `Informatique`, `Accessoires`, `Autres` + 12 produits avec codes-barres).
- Écran de caisse rapide (`PosModuleView`) : scan code-barres USB clavier, recherche instantanée, filtres par catégorie, grille produits tactile, panier avec `+`/`-`, remise (selon permission), article manuel (selon permission) et raccourcis clavier (`F2`, `F4`, `F8`, `F9`, `F12`).
- Dialogue d'encaissement (`PaymentDialog`) : Espèces (calcul temps réel de la monnaie à rendre + montants rapides), Carte, Autre et Mixte.
- Enregistrement transactionnel atomique SQLite des ventes, paiements et déductions/mouvements de stock (`ISaleRepository.CompleteSaleAtomicAsync`).
- Ventes en attente / reprise (`HeldCartsModuleView`), historique des ventes avec annulation/remboursement tracés (`SalesHistoryModuleView`) et module `Produits & Catégories` (`ProductsModuleView`) permettant d'ajouter/modifier produits et catégories immédiatement.
- Générateur et aperçu/impression de tickets thermiques 58 mm et 80 mm (`ReceiptFormatter`, `ReceiptPreviewDialog`).
- Nouveaux tests unitaires et d'intégration Phase 2 (`PosSaleAndStockTests`, `DesktopViewModelsTests`).

## [0.1.0] — Phase 1 : Fondations
### Ajouté
- Solution modulaire `MercaPOS.sln` (.NET 10 LTS), modèle sécurité, SQLite + EF Core, authentification `PBKDF2-SHA256`, contrôle d'accès centralisé, Design System WPF et suite de tests Phase 1.
