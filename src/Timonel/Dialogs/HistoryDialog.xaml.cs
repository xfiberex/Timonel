using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.Processes;

namespace Timonel.Dialogs;

/// <summary>Un cierre, escrito para leerse.</summary>
public sealed record HistoryLine(string Title, string Detail)
{
    public static HistoryLine From(CloseRecord record)
    {
        string count = record.Count == 1 ? "1 proceso" : $"{record.Count} procesos";
        string ports = record.Ports.Count > 0 ? $", puerto {string.Join(", ", record.Ports)}" : "";
        string origin = record.Origin switch
        {
            CloseOrigin.Batch => ", en lote",
            CloseOrigin.Hotkey => ", con el atajo",
            CloseOrigin.AutoKill => ", por el Auto-Kill",
            _ => "",
        };
        return new HistoryLine(
            record.Name, $"{record.When.ToString("g", CultureInfo.CurrentCulture)}: {record.ImageName}, {count}{ports}{origin}");
    }

    public override string ToString() => $"{Title}, {Detail}";
}

/// <summary>Lo que se ha cerrado desde Timonel.</summary>
public sealed partial class HistoryDialog : ContentDialog
{
    private readonly CloseHistory _history;

    public HistoryDialog(CloseHistory history)
    {
        _history = history;
        InitializeComponent();
        Fill();
    }

    private void Fill()
    {
        IReadOnlyList<CloseRecord> records = _history.Records;
        List.ItemsSource = records.Select(HistoryLine.From).ToList();
        Empty.Visibility = records.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        IsSecondaryButtonEnabled = records.Count > 0;
    }

    private async void OnClearClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        // El diálogo se queda abierto, para que se vea que quedó vacío.
        args.Cancel = true;
        await Task.Run(_history.Clear);
        Fill();
    }
}
