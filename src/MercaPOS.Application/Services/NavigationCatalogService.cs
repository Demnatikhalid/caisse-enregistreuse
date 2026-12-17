using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Interfaces;

namespace MercaPOS.Application.Services;

public sealed class NavigationCatalogService : INavigationCatalogService
{
    private readonly ICurrentSessionContext _sessionContext;
    private readonly IPermissionService _permissionService;

    private static readonly IReadOnlyList<NavigationModuleDescriptor> CashierModules =
    [
        new("pos.register", "Caisse", "Vente rapide, scan & encaissement", "PosIcon", PermissionCode.PosSell, true),
        new("pos.held", "Ventes en attente", "Reprendre un ticket suspendu", "PauseIcon", PermissionCode.PosHoldResume, true),
        new("pos.history", "Mon historique", "Consulter mes tickets autorisés", "HistoryIcon", PermissionCode.PosViewOwnHistory, true),
        new("pos.xzreports", "Rapports X & Z", "État de caisse en cours & clôture Z", "ChartIcon", PermissionCode.PosViewOwnHistory, true),
        new("session.overview", "Ma session", "État de session et raccourcis sécurité", "ShieldIcon", null, true)
    ];

    private static readonly IReadOnlyList<NavigationModuleDescriptor> AdminModules =
    [
        new("admin.dashboard", "Dashboard", "Vue d'ensemble et indicateurs réels", "DashboardIcon", PermissionCode.DashboardView, false),
        new("admin.products", "Produits & Catégories", "Catalogue, prix et codes-barres", "PackageIcon", PermissionCode.ProductsManage, true),
        new("admin.stock", "Stocks", "Mouvements, seuils et inventaire", "BoxesIcon", PermissionCode.StockView, false),
        new("admin.sales", "Ventes & Historique", "Tickets, annulations et retours", "ReceiptIcon", PermissionCode.PosViewAllHistory, true),
        new("admin.customers", "Clients & Fournisseurs", "Fichiers tiers et historiques", "UsersIcon", PermissionCode.CustomersManage, false),
        new("admin.employees", "Employés & Permissions", "Comptes, rôles et droits d'accès", "ShieldIcon", PermissionCode.EmployeesManage, true),
        new("admin.promotions", "Promotions & Dépenses", "Offres commerciales et charges", "TagIcon", PermissionCode.PromotionsManage, false),
        new("admin.reports", "Rapports", "Chiffre d'affaires, marges et TVA", "ChartIcon", PermissionCode.ReportsView, false),
        new("admin.xzreports", "Rapports X & Z", "État de caisse en cours & clôture Z", "ReceiptIcon", PermissionCode.ReportsView, true),
        new("admin.settings", "Paramètres commerce", "Enseigne, devise MAD, TVA et sécurité", "SettingsIcon", PermissionCode.SettingsManage, true),
        new("admin.audit", "Journal d'activité", "Traçabilité sécurité et opérations", "AuditIcon", PermissionCode.AuditLogView, true)
    ];

    private static readonly IReadOnlyList<NavigationModuleDescriptor> TechnicianModules =
    [
        new("tech.setup", "Installation & Secteur", "Initialisation commerce et profil métier", "WrenchIcon", PermissionCode.SystemInstall, true),
        new("tech.settings", "Configuration entreprise", "Informations légales et poste local", "SettingsIcon", PermissionCode.SettingsManage, true),
        new("tech.license", "Licence & Activation", "HWID, statut et validation hors ligne", "KeyIcon", PermissionCode.LicenseView, false),
        new("tech.hardware", "Imprimante & Scanner", "Thermique 58/80 mm et lecteur USB", "PrinterIcon", PermissionCode.HardwareConfigure, false),
        new("tech.diagnostics", "Diagnostic système", "Environnement, base SQLite et santé", "ActivityIcon", PermissionCode.DiagnosticsView, true),
        new("tech.backup", "Sauvegarde & Import", "Sauvegarde, restauration et import initial", "DatabaseIcon", PermissionCode.BackupCreate, false)
    ];

    public NavigationCatalogService(ICurrentSessionContext sessionContext, IPermissionService permissionService)
    {
        _sessionContext = sessionContext;
        _permissionService = permissionService;
    }

    public IReadOnlyList<NavigationModuleDescriptor> GetModulesForCurrentUser()
    {
        if (!_sessionContext.IsAuthenticated || _sessionContext.CurrentUser is null)
        {
            return [];
        }

        var source = _sessionContext.CurrentUser.Role switch
        {
            UserRole.User => CashierModules,
            UserRole.Admin => AdminModules,
            UserRole.Technician => TechnicianModules,
            _ => []
        };

        return source
            .Where(m => m.RequiredPermission is null || _permissionService.HasPermission(m.RequiredPermission.Value))
            .ToList();
    }
}
