using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.Processes;
using Timonel.Core.Programs;

namespace Timonel.Dialogs;

/// <summary>Una línea de un historial, escrita para leerse.</summary>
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

    public static HistoryLine From(UpdateRecord record)
    {
        string result = record.Problem is null ? "" : $". Falló: {record.Problem}";
        return new HistoryLine(
            record.Name, $"{record.When.ToString("g", CultureInfo.CurrentCulture)}: de {record.From} a {record.To}{result}");
    }

    public override string ToString() => $"{Title}, {Detail}";
}

/// <summary>Algo que se ha hecho desde Timonel: cierres o actualizaciones.</summary>
public sealed partial class HistoryDialog : ContentDialog
{
    private readonly Func<IReadOnlyList<HistoryLine>> _read;
    private readonly Action _clear;

    /// <param name="title">Título del diálogo.</param>
    /// <param name="empty">Qué decir si no hay nada.</param>
    /// <param name="read">Da las líneas, de la más reciente a la más antigua.</param>
    /// <param name="clear">Lo borra todo.</param>
    public HistoryDialog(string title, string empty, Func<IReadOnlyList<HistoryLine>> read, Action clear)
    {
        _read = read;
        _clear = clear;
        InitializeComponent();
        Title = title;
        Empty.Text = empty;
        Fill();
    }

    private void Fill()
    {
        IReadOnlyList<HistoryLine> lines = _read();
        List.ItemsSource = lines;
        Empty.Visibility = lines.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        IsSecondaryButtonEnabled = lines.Count > 0;
    }

    private void OnClearClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        // El diálogo se queda abierto, para que se vea que quedó vacío.
        args.Cancel = true;
        _clear();
        Fill();
    }
}
