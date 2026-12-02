using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Desktop.ViewModels.Modules;

public sealed partial class PermissionToggleItem : ObservableObject
{
    public PermissionCode Code { get; }
    public string Label { get; }

    [ObservableProperty]
    private bool _isGranted;

    public PermissionToggleItem(PermissionCode code, string label, bool isGranted)
    {
        Code = code;
        Label = label;
        _isGranted = isGranted;
    }
}

public partial class EmployeesModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly IUserManagementService _userService;
    private readonly IPermissionService _permissionService;

    public ObservableCollection<UserSummaryDto> Users { get; } = [];
    public ObservableCollection<PermissionToggleItem> SelectedUserPermissions { get; } = [];

    public IReadOnlyList<UserRole> AvailableRoles { get; } = [UserRole.User, UserRole.Admin, UserRole.Technician];

    [ObservableProperty]
    private UserSummaryDto? _selectedUser;

    [ObservableProperty]
    private string _newFullName = string.Empty;

    [ObservableProperty]
    private string _newUsername = string.Empty;

    [ObservableProperty]
    private string _newPassword = string.Empty;

    [ObservableProperty]
    private UserRole _newRole = UserRole.User;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isError;

    public EmployeesModuleViewModel(IUserManagementService userService, IPermissionService permissionService)
    {
        _userService = userService;
        _permissionService = permissionService;
    }

    public async Task InitializeAsync()
    {
        await RefreshUsersAsync();
    }

    partial void OnSelectedUserChanged(UserSummaryDto? value)
    {
        _ = LoadSelectedUserPermissionsAsync(value);
    }

    [RelayCommand]
    private async Task RefreshUsersAsync()
    {
        try
        {
            var list = await _userService.GetUsersAsync();
            var previousId = SelectedUser?.Id;
            Users.Clear();
            foreach (var user in list)
            {
                Users.Add(user);
            }
            SelectedUser = Users.FirstOrDefault(u => u.Id == previousId) ?? Users.FirstOrDefault();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    [RelayCommand]
    private async Task CreateUserAsync()
    {
        try
        {
            var created = await _userService.CreateUserAsync(new CreateUserRequest(NewFullName, NewUsername, NewPassword, NewRole));
            NewFullName = string.Empty;
            NewUsername = string.Empty;
            NewPassword = string.Empty;
            await RefreshUsersAsync();
            SelectedUser = Users.FirstOrDefault(u => u.Id == created.Id);
            ShowSuccess($"Compte '{created.Username}' créé avec succès.");
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedUser is null)
        {
            return;
        }

        try
        {
            await _userService.SetUserActiveAsync(SelectedUser.Id, !SelectedUser.IsActive);
            await RefreshUsersAsync();
            ShowSuccess("Statut du compte mis à jour.");
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    [RelayCommand]
    private async Task TogglePermissionAsync(PermissionToggleItem? item)
    {
        if (SelectedUser is null || item is null)
        {
            return;
        }

        try
        {
            await _permissionService.SetUserPermissionOverrideAsync(SelectedUser.Id, item.Code, item.IsGranted);
            ShowSuccess($"Permission '{item.Code}' mise à jour pour {SelectedUser.Username}.");
        }
        catch (Exception ex)
        {
            await LoadSelectedUserPermissionsAsync(SelectedUser);
            ShowError(ex.Message);
        }
    }

    private async Task LoadSelectedUserPermissionsAsync(UserSummaryDto? user)
    {
        SelectedUserPermissions.Clear();
        if (user is null)
        {
            return;
        }

        try
        {
            var effective = await _permissionService.GetEffectivePermissionsAsync(user.Id);
            var editablePermissions = new[]
            {
                (PermissionCode.PosSell, "Effectuer des ventes"),
                (PermissionCode.PosHoldResume, "Mettre en attente / reprendre"),
                (PermissionCode.PosDiscount, "Appliquer des remises"),
                (PermissionCode.PosModifyPrice, "Modifier un prix en caisse"),
                (PermissionCode.PosCancelSale, "Annuler une vente"),
                (PermissionCode.PosRefund, "Effectuer un remboursement"),
                (PermissionCode.PosOpenCashDrawer, "Ouvrir le tiroir-caisse"),
                (PermissionCode.PosViewOwnHistory, "Voir son historique"),
                (PermissionCode.PosViewAllHistory, "Voir tout l'historique"),
                (PermissionCode.StockAdjust, "Ajuster le stock"),
                (PermissionCode.ReportsView, "Consulter les rapports")
            };

            foreach (var (code, label) in editablePermissions)
            {
                SelectedUserPermissions.Add(new PermissionToggleItem(code, label, effective.Contains(code)));
            }
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ShowSuccess(string message)
    {
        IsError = false;
        StatusMessage = message;
    }

    private void ShowError(string message)
    {
        IsError = true;
        StatusMessage = message;
    }
}
