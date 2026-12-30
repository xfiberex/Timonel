using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages.Cleanup;

/// <summary>Las dos pestañas de Limpieza y el resultado de lo último que se hizo.</summary>
public sealed partial class CleanupPage : Page
{
    public CleanupPage()
    {
        InitializeComponent();
        Tabs.SelectedItem = Tabs.Items[0];

        // La página se reutiliza: lo que ya se contó no se repite al volver. Lo que acabe mientras no se ve, sí.
        PageVisits.Track(this, enter: () => { }, leave: () => Result.IsOpen = false);
    }

    /// <summary>El título del aviso. Con poca altura no se pone: gasta una línea en repetir el de la página.</summary>
    public static string NoticeTitle(bool isLow) => isLow ? "" : T("Limpieza", "Cleanup");

    /// <summary>Cuenta cómo acabó algo; con un texto vacío, quita lo que hubiera.</summary>
    internal void ShowResult(string message, bool isFine)
    {
        Result.IsOpen = false;
        if (message.Length == 0) return;

        Result.Message = message;
        Result.Severity = isFine ? InfoBarSeverity.Success : InfoBarSeverity.Warning;
        Result.IsOpen = true;
    }

    private void OnTabChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        TabFrame.Navigate(sender.SelectedItem == LargeTab ? typeof(LargeFilesPage) : typeof(TemporaryPage), this, new SuppressNavigationTransitionInfo());
        TabFrame.BackStack.Clear();
    }
}
