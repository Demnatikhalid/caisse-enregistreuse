using MercaPOS.Domain.Enums;

namespace MercaPOS.Domain.Security;

/// <summary>
/// Matrice de permissions par défaut selon le rôle.
/// Les permissions effectives peuvent être personnalisées par utilisateur (sauf élévation interdite).
/// </summary>
public static class RolePermissionDefaults
{
    private static readonly IReadOnlySet<PermissionCode> UserDefaults = new HashSet<PermissionCode>
    {
        PermissionCode.PosSell,
        PermissionCode.PosHoldResume,
        PermissionCode.PosViewOwnHistory,
        PermissionCode.StockView
    };

    private static readonly IReadOnlySet<PermissionCode> AdminDefaults = new HashSet<PermissionCode>
    {
        PermissionCode.PosSell,
        PermissionCode.PosHoldResume,
        PermissionCode.PosDiscount,
        PermissionCode.PosModifyPrice,
        PermissionCode.PosCancelSale,
        PermissionCode.PosRefund,
        PermissionCode.PosOpenCashDrawer,
        PermissionCode.PosViewOwnHistory,
        PermissionCode.PosViewAllHistory,
        PermissionCode.ProductsManage,
        PermissionCode.CategoriesManage,
        PermissionCode.StockView,
        PermissionCode.StockAdjust,
        PermissionCode.DashboardView,
        PermissionCode.CustomersManage,
        PermissionCode.SuppliersManage,
        PermissionCode.PromotionsManage,
        PermissionCode.ExpensesManage,
        PermissionCode.ReportsView,
        PermissionCode.EmployeesManage,
        PermissionCode.PermissionsManage,
        PermissionCode.SettingsManage,
        PermissionCode.AuditLogView,
        PermissionCode.BackupCreate,
        PermissionCode.BackupRestore
    };

    private static readonly IReadOnlySet<PermissionCode> TechnicianDefaults = new HashSet<PermissionCode>
    {
        PermissionCode.SystemInstall,
        PermissionCode.HardwareConfigure,
        PermissionCode.DiagnosticsView,
        PermissionCode.LicenseView,
        PermissionCode.LicenseActivate,
        PermissionCode.InitialImport,
        PermissionCode.BackupCreate,
        PermissionCode.BackupRestore,
        PermissionCode.SettingsManage
    };

    public static IReadOnlySet<PermissionCode> GetDefaultsForRole(UserRole role) => role switch
    {
        UserRole.User => UserDefaults,
        UserRole.Admin => AdminDefaults,
        UserRole.Technician => TechnicianDefaults,
        _ => new HashSet<PermissionCode>()
    };
}
