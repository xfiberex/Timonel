using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace Timonel.Pages.Cleanup;

/// <summary>Las dos pestañas de Limpieza y el resultado de lo último que se hizo.</summary>
public sealed partial class CleanupPage : Page
{
    /// <summary>La última pestaña abierta, para volver a ella.</summary>
    private static int _lastTab;

    public CleanupPage()
    {
        InitializeComponent();
        Tabs.SelectedItem = Tabs.Items[_lastTab];
    }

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
        _lastTab = sender.Items.IndexOf(sender.SelectedItem);
        TabFrame.Navigate(sender.SelectedItem == LargeTab ? typeof(LargeFilesPage) : typeof(TemporaryPage), this, new SuppressNavigationTransitionInfo());
        TabFrame.BackStack.Clear();
    }
}
