namespace MercaPOS.Domain.Enums;

/// <summary>
/// Permissions granulaires vérifiées par les services métier (jamais uniquement dans l'interface).
/// </summary>
public enum PermissionCode
{
    // Caisse & Ventes
    PosSell = 100,
    PosHoldResume = 101,
    PosDiscount = 102,
    PosModifyPrice = 103,
    PosCancelSale = 104,
    PosRefund = 105,
    PosOpenCashDrawer = 106,
    PosViewOwnHistory = 107,
    PosViewAllHistory = 108,

    // Catalogue & Stocks
    ProductsManage = 200,
    CategoriesManage = 201,
    StockView = 202,
    StockAdjust = 203,

    // Commerce & Finance
    DashboardView = 300,
    CustomersManage = 301,
    SuppliersManage = 302,
    PromotionsManage = 303,
    ExpensesManage = 304,
    ReportsView = 305,

    // Administration & Sécurité
    EmployeesManage = 400,
    PermissionsManage = 401,
    SettingsManage = 402,
    AuditLogView = 403,
    BackupCreate = 404,
    BackupRestore = 405,

    // Technicien & Licences
    SystemInstall = 500,
    HardwareConfigure = 501,
    DiagnosticsView = 502,
    LicenseView = 503,
    LicenseActivate = 504,
    InitialImport = 505
}
