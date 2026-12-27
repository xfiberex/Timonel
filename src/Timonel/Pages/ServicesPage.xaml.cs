using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.Services;
using Timonel.Core.ViewModels;
using Timonel.Dialogs;

namespace Timonel.Pages;

public sealed partial class ServicesPage : Page
{
    private bool _dialogOpen;

    public ServicesPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public ServicesViewModel ViewModel { get; } = App.Services.Services;

    private ServiceRow? Selected => List.SelectedItem as ServiceRow;

    public static Visibility IsRunning(ServiceState state) => state == ServiceState.Running ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility HasText(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        App.Services.Heartbeat.Beat += OnBeat;
        ViewModel.PropertyChanged += OnViewModelChanged;
        UpdateButtons();
        await RefreshAsync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        App.Services.Heartbeat.Beat -= OnBeat;
        ViewModel.PropertyChanged -= OnViewModelChanged;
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
        ServiceState? state = Selected?.State;
        StartButton.IsEnabled = free && state == ServiceState.Stopped;
        StopButton.IsEnabled = free && state == ServiceState.Running;
        RestartButton.IsEnabled = free && state == ServiceState.Running;
        StartModeButton.IsEnabled = free && Selected is { StartMode: not StartMode.Unknown };
        ChangesButton.IsEnabled = free;
        ChangesButton.Visibility = ViewModel.Changes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // ── Acciones ───────────────────────────────────────────────────────────
    private async void OnStartClick(object sender, RoutedEventArgs e)
    {
        if (Selected is { } row) await ControlAsync(row, ServiceVerb.Start);
    }

    private async void OnStopClick(object sender, RoutedEventArgs e) => await StopAsync(ServiceVerb.Stop, "Detener");

    private async void OnRestartClick(object sender, RoutedEventArgs e) => await StopAsync(ServiceVerb.Restart, "Reiniciar");

    private async Task StopAsync(ServiceVerb verb, string action)
    {
        if (Selected is not { } row) return;

        IReadOnlyList<string> dependents = await ViewModel.GetDependentsAsync(row);
        if (dependents.Count > 0)
        {
            Show(row.DisplayName, ServiceMessages.Blocked(dependents), InfoBarSeverity.Warning);
            return;
        }

        string port = row.PortText.Length > 0 ? $" Escucha en el puerto {row.PortText}." : "";
        var dialog = new ContentDialog
        {
            Title = $"¿{action} {row.DisplayName}?",
            Content = new TextBlock
            {
                Text = $"Lo que esté conectado a él perderá la conexión.{port} Después, Windows te pedirá permiso.",
                TextWrapping = TextWrapping.Wrap,
            },
            PrimaryButtonText = action,
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Primary,
        };
        if (await ShowAsync(dialog) == ContentDialogResult.Primary) await ControlAsync(row, verb);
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
                if (row.StartMode != mode) await SetStartModeAsync(row.Name, row.DisplayName, mode);
            };
            StartModeMenu.Items.Add(item);
        }
    }

    private async Task SetStartModeAsync(string name, string displayName, StartMode mode)
    {
        ServiceReport report = await ViewModel.SetStartModeAsync(name, displayName, mode);
        Show(displayName, ServiceMessages.DescribeStart(mode, report), SeverityOf(report.Outcome));
        UpdateButtons();
    }

    private async void OnChangesClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ServiceChangesDialog(ViewModel.Changes);
        await ShowAsync(dialog);
        if (dialog.Chosen is { } change) await SetStartModeAsync(change.Name, change.DisplayName, change.Original);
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

    private async Task<ContentDialogResult> ShowAsync(ContentDialog dialog)
    {
        // WinUI lanza si se abre un segundo diálogo.
        if (_dialogOpen) return ContentDialogResult.None;

        _dialogOpen = true;
        try
        {
            dialog.XamlRoot = XamlRoot;
            return await dialog.ShowAsync();
        }
        finally
        {
            _dialogOpen = false;
        }
    }
}
