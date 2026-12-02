using CommunityToolkit.Mvvm.ComponentModel;
using MercaPOS.Application.DTOs;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class RoadmapModuleViewModel : ObservableObject
{
    public string Title { get; }
    public string Subtitle { get; }
    public string ModuleKey { get; }
    public string PlannedPhase { get; }

    public RoadmapModuleViewModel(NavigationModuleDescriptor descriptor)
    {
        Title = descriptor.Title;
        Subtitle = descriptor.Subtitle;
        ModuleKey = descriptor.Key;
        PlannedPhase = descriptor.Key switch
        {
            var k when k.StartsWith("pos.") => "Phase 2 — Caisse & Encaissement",
            var k when k.StartsWith("admin.promotions") || k.StartsWith("admin.reports") => "Phase 4 — Gestion & Rapports",
            var k when k.StartsWith("admin.") => "Phase 3 — Administration commerciale",
            var k when k.StartsWith("tech.license") => "Phase 6 — Licences & Activation serveur",
            var k when k.StartsWith("tech.") => "Phase 5 — Technicien & Maintenance",
            _ => "Phase suivante"
        };
    }
}
