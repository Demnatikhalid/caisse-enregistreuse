namespace MercaPOS.Desktop.ViewModels.Modules;

public interface IAsyncInitializableModule
{
    Task InitializeAsync();
}
