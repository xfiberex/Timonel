using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.Services;
using Timonel.Core.ViewModels;
using Timonel.Dialogs;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages;

public sealed partial class ServicesPage : Page
{
    public ServicesPage()
    {
        InitializeComponent();
        PageVisits.Track(this, OnEnter, OnLeave);
        ViewBar.SelectedItem = ViewModel.IsAll ? AllItem : DevelopmentItem;
    }

    public ServicesViewModel ViewModel { get; } = App.Services.Services;

    private ServiceRow? Selected => List.SelectedItem as ServiceRow;

    public static Visibility IsRunning(ServiceState state) => state == ServiceState.Running ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility HasText(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    private async void OnEnter()
    {
        App.Services.Heartbeat.Beat += OnBeat;
        ViewModel.PropertyChanged += OnViewModelChanged;
        UpdateButtons();
        ViewModel.Forget();
        await RefreshAsync();
    }

    private async void OnViewChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        await ViewModel.ShowAsync(sender.SelectedItem == AllItem);
        UpdateButtons();
    }

    private void OnLeave()
    {
        App.Services.Heartbeat.Beat -= OnBeat;
        ViewModel.PropertyChanged -= OnViewModelChanged;

        // La página se reutiliza: que no vuelva con un servicio elegido ni con el resultado de la otra vez.
        List.SelectedItem = null;
        Result.IsOpen = false;
    }

    private async void OnBeat() => await RefreshAsync();

    private async Task RefreshAsync()
    {
        await ViewModel.RefreshAsync();
        UpdateButtons();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel.Working)) UpdateButtons();
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void OnListSizeChanged(object sender, SizeChangedEventArgs e) => ViewModel.Columns.Fit(e.NewSize.Width);

    private void UpdateButtons()
    {
        bool free = ViewModel.Working.Length == 0;
        ServiceState? state = Selected is { IsEssential: false } row ? row.State : null;
        StartButton.IsEnabled = free && state == ServiceState.Stopped;
        StopButton.IsEnabled = free && state == ServiceState.Running;
        RestartButton.IsEnabled = free && state == ServiceState.Running;
        StartModeButton.IsEnabled = free && Selected is { CanChangeStart: true };
        ChangesButton.IsEnabled = free;
        ChangesButton.Visibility = ViewModel.Changes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // ── Acciones ───────────────────────────────────────────────────────────
    private async void OnStartClick(object sender, RoutedEventArgs e)
    {
        if (Selected is { } row) await ControlAsync(row, ServiceVerb.Start);
    }

    private async void OnStopClick(object sender, RoutedEventArgs e) => await StopAsync(ServiceVerb.Stop, T("Detener", "Stop"));

    private async void OnRestartClick(object sender, RoutedEventArgs e) => await StopAsync(ServiceVerb.Restart, T("Reiniciar", "Restart"));

    private async Task StopAsync(ServiceVerb verb, string action)
    {
        if (Selected is not { } row) return;

        IReadOnlyList<string> dependents = await ViewModel.GetDependentsAsync(row);
        if (dependents.Count > 0)
        {
            Show(row.DisplayName, ServiceMessages.Blocked(dependents), InfoBarSeverity.Warning);
            return;
        }

        string port = row.PortText.Length == 0 ? ""
            : row.PortText.Contains(',') ? T($" Escucha en los puertos {row.PortText}.", $" It listens on ports {row.PortText}.")
            : T($" Escucha en el puerto {row.PortText}.", $" It listens on port {row.PortText}.");
        string effect = row.IsDevelopment ? T("Lo que esté conectado a él perderá la conexión.", "Anything connected to it will lose its connection.")
            : verb == ServiceVerb.Stop ? T("Lo que lo use dejará de funcionar hasta que vuelva a arrancar.", "Anything that uses it will stop working until it starts again.")
            : T("Lo que lo use dejará de funcionar un momento.", "Anything that uses it will stop working for a moment.");
        bool accepted = await DialogGate.AskAsync(
            XamlRoot, T($"¿{action} {row.DisplayName}?", $"{action} {row.DisplayName}?"),
            $"{effect}{port} {T("Después, Windows te pedirá permiso.", "Windows will then ask for your permission.")}", action);
        if (accepted) await ControlAsync(row, verb);
    }

    private async Task ControlAsync(ServiceRow row, ServiceVerb verb)
    {
        ServiceReport report = await ViewModel.ControlAsync(row, verb);
        Show(row.DisplayName, ServiceMessages.Describe(verb, report), SeverityOf(report.Outcome));
    }

    private void OnStartModeOpening(object? sender, object e)
    {
        StartModeMenu.Items.Clear();
        if (Selected is not { } row) return;

        foreach (StartMode mode in ServiceMessages.Choices)
        {
            var item = new RadioMenuFlyoutItem { Text = ServiceMessages.NameOf(mode), IsChecked = row.StartMode == mode };
            item.Click += async (_, _) =>
            {
                if (row.StartMode != mode && await ConfirmAsync(row.Name, row.DisplayName, mode)) await SetStartModeAsync(row.Name, row.DisplayName, mode);
            };
            StartModeMenu.Items.Add(item);
        }
    }

    /// <summary>Deshabilitar algo que no es de desarrollo se pregunta: el fallo aparece otro día y en otro programa.</summary>
    /// <param name="isUndo">Si es para deshacer: después ya no queda nada que deshacer, y no se puede prometer.</param>
    private async Task<bool> ConfirmAsync(string name, string displayName, StartMode mode, bool isUndo = false) => DevServices.Classify(name) is not null || mode != StartMode.Disabled || await DialogGate.AskAsync(
        XamlRoot,
        T($"¿Deshabilitar {displayName}?", $"Disable {displayName}?"),
        isUndo
            ? T(
                "Timonel tiene apuntado que antes estaba así. No podrá arrancar aunque Windows o un programa lo necesiten.",
                "Timonel’s notes say it was like that before. It won’t be able to start even if Windows or a program needs it.")
            : T(
                "No podrá arrancar aunque Windows o un programa lo necesiten. Se puede volver atrás con «Deshacer cambios». Si solo quieres que no arranque con Windows, elige Manual.",
                "It won’t be able to start even if Windows or a program needs it. You can go back with “Undo changes”. If you just don’t want it to start with Windows, choose Manual."),
        T("Deshabilitar", "Disable"),
        isActionDefault: false);

    private async Task SetStartModeAsync(string name, string displayName, StartMode mode)
    {
        ServiceReport report = await ViewModel.SetStartModeAsync(name, displayName, mode);
        Show(displayName, ServiceMessages.DescribeStart(mode, report), SeverityOf(report.Outcome));
        UpdateButtons();
    }

    private async void OnChangesClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<ServiceChange> changes = await ViewModel.ReadChangesAsync();
        UpdateButtons();
        if (changes.Count == 0) return;

        var dialog = new ServiceChangesDialog(changes);
        await DialogGate.ShowAsync(dialog, XamlRoot);
        if (dialog.Chosen is { } change && await ConfirmAsync(change.Name, change.DisplayName, change.Original, isUndo: true))
            await SetStartModeAsync(change.Name, change.DisplayName, change.Original);
    }

    private static InfoBarSeverity SeverityOf(ServiceOutcome outcome) => outcome switch
    {
        ServiceOutcome.Done => InfoBarSeverity.Success,
        ServiceOutcome.Cancelled or ServiceOutcome.StillChanging => InfoBarSeverity.Informational,
        _ => InfoBarSeverity.Warning,
    };

    private void Show(string title, string message, InfoBarSeverity severity)
    {
        Result.IsOpen = false;
        Result.Title = title;
        Result.Message = message;
        Result.Severity = severity;
        Result.IsOpen = true;
    }
}
