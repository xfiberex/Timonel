using Microsoft.UI.Xaml.Controls;
using Timonel.Shell;

namespace Timonel.Pages.Cleanup;

/// <summary>Las dos pestañas de Limpieza.</summary>
public sealed partial class CleanupPage : Page
{
    public CleanupPage()
    {
        InitializeComponent();
        Tabs = new TabHost(TabBar, TabFrame);
        TabBar.SelectedItem = TabBar.Items[0];

        // La página se reutiliza: lo que ya se contó no se repite al volver. Lo que acabe mientras no se ve, sí.
        PageVisits.Track(this, enter: () => { }, leave: Tabs.Close);
    }

    internal TabHost Tabs { get; }

    private void OnTabChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args) =>
        Tabs.Open(sender.SelectedItem == LargeTab ? typeof(LargeFilesPage) : typeof(TemporaryPage), this);
}
