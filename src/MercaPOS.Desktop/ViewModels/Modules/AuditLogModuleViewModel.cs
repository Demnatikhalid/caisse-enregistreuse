using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class AuditLogModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly IAuditService _auditService;

    public ObservableCollection<AuditLogEntry> Entries { get; } = [];

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public AuditLogModuleViewModel(IAuditService auditService)
    {
        _auditService = auditService;
    }

    public Task InitializeAsync() => RefreshAsync();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        try
        {
            ErrorMessage = string.Empty;
            var logs = await _auditService.GetRecentLogsAsync(150);
            Entries.Clear();
            foreach (var entry in logs)
            {
                Entries.Add(entry);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
