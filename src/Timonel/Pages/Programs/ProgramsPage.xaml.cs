using Microsoft.UI.Xaml.Controls;
using Timonel.Shell;

namespace Timonel.Pages.Programs;

/// <summary>Las tres pestañas de Programas.</summary>
public sealed partial class ProgramsPage : Page
{
    public ProgramsPage()
    {
        InitializeComponent();
        Tabs = new TabHost(TabBar, TabFrame);
        TabBar.SelectedItem = TabBar.Items[0];

        // La página se reutiliza: lo que ya se contó no se repite al volver. Lo que acabe mientras no se ve, sí.
        PageVisits.Track(this, enter: () => { }, leave: Tabs.Close);
    }

    internal TabHost Tabs { get; }

    private void OnTabChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args) => Tabs.Open(
        sender.SelectedItem == CatalogueTab ? typeof(CataloguePage)
            : sender.SelectedItem == InstalledTab ? typeof(InstalledPage)
            : typeof(UpdatesPage),
        this);
}
