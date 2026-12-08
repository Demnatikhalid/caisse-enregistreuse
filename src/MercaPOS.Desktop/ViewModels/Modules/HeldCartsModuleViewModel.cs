using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class HeldCartsModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly IPosSaleService _saleService;
    private readonly IPendingCartResumeBuffer _resumeBuffer;

    public ObservableCollection<HeldCart> HeldCarts { get; } = [];

    [ObservableProperty]
    private HeldCart? _selectedCart;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public Func<Task>? RequestNavigateToPos { get; set; }

    public HeldCartsModuleViewModel(IPosSaleService saleService, IPendingCartResumeBuffer resumeBuffer)
    {
        _saleService = saleService;
        _resumeBuffer = resumeBuffer;
    }

    public Task InitializeAsync() => RefreshAsync();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        try
        {
            StatusMessage = string.Empty;
            var items = await _saleService.GetHeldCartsAsync();
            HeldCarts.Clear();
            foreach (var item in items)
            {
                HeldCarts.Add(item);
            }
            SelectedCart = HeldCarts.FirstOrDefault();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task ResumeCartAsync(HeldCart? cart)
    {
        var target = cart ?? SelectedCart;
        if (target is null)
        {
            return;
        }

        try
        {
            var payload = await _saleService.ResumeHeldCartAsync(target.Id);
            _resumeBuffer.Set(payload);
            if (RequestNavigateToPos is not null)
            {
                await RequestNavigateToPos();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task DeleteCartAsync(HeldCart? cart)
    {
        var target = cart ?? SelectedCart;
        if (target is null)
        {
            return;
        }

        try
        {
            await _saleService.DeleteHeldCartAsync(target.Id);
            await RefreshAsync();
            StatusMessage = "Ticket en attente supprimé.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }
}
