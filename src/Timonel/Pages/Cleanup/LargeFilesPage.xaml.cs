using System.ComponentModel;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.Storage.Pickers;
using Timonel.Core.ViewModels;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages.Cleanup;

public sealed partial class LargeFilesPage : Page
{
    private CleanupPage? _host;

    public LargeFilesPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public LargeFilesViewModel ViewModel { get; } = App.Services.LargeFiles;

    private IReadOnlyList<LargeFileRow> Selected => [.. List.SelectedItems.OfType<LargeFileRow>()];

    protected override void OnNavigatedTo(NavigationEventArgs e) => _host = (CleanupPage)e.Parameter;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ViewModel.PropertyChanged += OnChanged;
        UpdateButtons();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => ViewModel.PropertyChanged -= OnChanged;

    private void OnChanged(object? sender, PropertyChangedEventArgs e) => UpdateButtons();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        bool isFree = ViewModel.Working.Length == 0;
        IReadOnlyList<LargeFileRow> rows = Selected;
        FindButton.IsEnabled = isFree;
        ChooseButton.IsEnabled = isFree;
        OpenButton.IsEnabled = rows.Count == 1;
        RecycleButton.IsEnabled = isFree && rows.Count > 0 && rows.All(r => !r.File.IsFromProgram);
    }

    private async void OnFindClick(object sender, RoutedEventArgs e) => await FindAsync(ViewModel.UserFolder);

    private async void OnChooseClick(object sender, RoutedEventArgs e)
    {
        PickFolderResult? folder = await new FolderPicker(XamlRoot.ContentIslandEnvironment.AppWindowId).PickSingleFolderAsync();
        if (folder is not null) await FindAsync(folder.Path);
    }

    private async Task FindAsync(string folder)
    {
        _host?.ShowResult("", isFine: true);
        await ViewModel.FindAsync(folder);
        App.Services.Memory.ReleaseSoon();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => ViewModel.Cancel();

    /// <summary>Abre el Explorador con el archivo ya elegido.</summary>
    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        if (Selected is not [{ } row]) return;

        // Un nombre de archivo no puede llevar comillas. El Explorador no entiende la forma normal de separar argumentos.
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"/select,\"{row.File.Path}\""))?.Dispose();
    }

    private async void OnRecycleClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<LargeFileRow> rows = Selected;
        string what = rows.Count == 1 ? rows[0].Name : T($"{rows.Count} archivos", $"{rows.Count} files");
        bool accepted = await DialogGate.AskAsync(
            XamlRoot,
            T($"¿Enviar {what} a la papelera?", $"Move {what} to the Recycle Bin?"),
            string.Join("\n", rows.Select(r => $"    {r.Name}, {r.SizeText}"))
                + "\n\n" + T(
                    "Se puede recuperar mientras no vacíes la papelera. Si algo no cabe en ella, Windows te avisará antes de borrarlo.",
                    "You can get it back until you empty the Recycle Bin. If something doesn’t fit, Windows will warn you before deleting it."),
            T("Enviar a la papelera", "Move to Recycle Bin"),
            isActionDefault: false);
        if (!accepted) return;

        (string message, bool isFine) = await ViewModel.RecycleAsync(rows);
        _host?.ShowResult(message, isFine);
        UpdateButtons();
    }
}
