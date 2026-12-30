using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Timonel.Core.ViewModels;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages.Programs;

/// <summary>Las tres pestañas de Programas y lo que comparten: el trabajo en marcha y su resultado.</summary>
public sealed partial class ProgramsPage : Page
{
    public ProgramsPage()
    {
        InitializeComponent();
        Tabs.SelectedItem = Tabs.Items[0];

        // La página se reutiliza: lo que ya se contó no se repite al volver. Lo que acabe mientras no se ve, sí.
        PageVisits.Track(this, enter: () => { }, leave: () => Result.IsOpen = false);
    }

    /// <summary>El título del aviso. Con poca altura no se pone: gasta una línea en repetir el de la página.</summary>
    public static string NoticeTitle(bool isLow) => isLow ? "" : T("Programas", "Programs");

    public ProgramWorker Worker { get; } = App.Services.ProgramWorker;

    public static bool Not(bool value) => !value;

    /// <summary>Cuenta cómo acabó un trabajo.</summary>
    /// <param name="summary">El texto; vacío si no hay nada que contar.</param>
    /// <param name="isFine">Si salió todo bien.</param>
    internal void ShowResult(string summary, bool isFine)
    {
        Result.IsOpen = false;
        if (summary.Length == 0) return;

        Result.Message = summary;
        Result.Severity = isFine ? InfoBarSeverity.Success : InfoBarSeverity.Warning;
        Result.IsOpen = true;
    }

    private void OnTabChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        Type page = sender.SelectedItem == CatalogueTab ? typeof(CataloguePage)
            : sender.SelectedItem == InstalledTab ? typeof(InstalledPage)
            : typeof(UpdatesPage);
        TabFrame.Navigate(page, this, new SuppressNavigationTransitionInfo());
        TabFrame.BackStack.Clear();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => Worker.Cancel();
}
