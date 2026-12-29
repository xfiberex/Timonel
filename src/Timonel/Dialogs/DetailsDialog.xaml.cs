using Microsoft.UI.Xaml.Controls;
using Timonel.Core.Processes;

namespace Timonel.Dialogs;

/// <summary>Los datos de un proceso tal como estaban al abrirlo. Se pueden seleccionar para copiarlos.</summary>
public sealed partial class DetailsDialog : ContentDialog
{
    public DetailsDialog(string name, IReadOnlyList<ProcessDetail> details)
    {
        InitializeComponent();
        Title = name;
        List.ItemsSource = new List<ProcessDetail>(details);
    }
}
