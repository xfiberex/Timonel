using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.Processes;
using Timonel.Core.Programs;
using static Timonel.Core.Text.Texts;

namespace Timonel.Dialogs;

/// <summary>Una línea de un historial, escrita para leerse.</summary>
public sealed record HistoryLine(string Title, string Detail)
{
    public static HistoryLine From(CloseRecord record)
    {
        string count = record.Count == 1 ? T("1 proceso", "1 process") : T($"{record.Count} procesos", $"{record.Count} processes");
        string numbers = string.Join(", ", record.Ports);
        string ports = record.Ports.Count switch
        {
            0 => "",
            1 => T($", puerto {numbers}", $", port {numbers}"),
            _ => T($", puertos {numbers}", $", ports {numbers}"),
        };
        string origin = record.Origin switch
        {
            CloseOrigin.Batch => T(", en lote", ", in bulk"),
            CloseOrigin.Hotkey => T(", con el atajo", ", with the shortcut"),
            CloseOrigin.AutoKill => T(", por el Auto-Kill", ", by Auto-Kill"),
            _ => "",
        };
        return new HistoryLine(
            record.Name, $"{record.When.ToString("g", CultureInfo.CurrentCulture)}: {record.ImageName}, {count}{ports}{origin}");
    }

    public static HistoryLine From(UpdateRecord record)
    {
        string result = record.Problem is null ? "" : $". {T("Falló:", "Failed:")} {record.Problem}";
        return new HistoryLine(
            record.Name, $"{record.When.ToString("g", CultureInfo.CurrentCulture)}: {T($"de {record.From} a {record.To}", $"from {record.From} to {record.To}")}{result}");
    }

    public override string ToString() => $"{Title}, {Detail}";
}

/// <summary>Algo que se ha hecho desde Timonel: cierres o actualizaciones.</summary>
public sealed partial class HistoryDialog : ContentDialog
{
    private readonly Func<List<HistoryLine>> _read;
    private readonly Action _clear;

    /// <param name="title">Título del diálogo.</param>
    /// <param name="empty">Qué decir si no hay nada.</param>
    /// <param name="read">Da las líneas, de la más reciente a la más antigua.</param>
    /// <param name="clear">Lo borra todo.</param>
    public HistoryDialog(string title, string empty, Func<List<HistoryLine>> read, Action clear)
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
        List<HistoryLine> lines = _read();
        List.ItemsSource = lines;
        Empty.Visibility = lines.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        IsSecondaryButtonEnabled = lines.Count > 0;
    }

    /// <summary>
    /// Pregunta dentro del mismo diálogo, porque no se puede abrir otro. Lo que borra es un botón distinto y en otro sitio: pulsar este dos
    /// veces no borra nada.
    /// </summary>
    private void OnClearClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        args.Cancel = true;
        ClearQuestion.IsOpen = true;
    }

    /// <summary>El diálogo se queda abierto, para que se vea que quedó vacío.</summary>
    private void OnConfirmClearClick(object sender, RoutedEventArgs e)
    {
        ClearQuestion.IsOpen = false;
        _clear();
        Fill();
    }
}
