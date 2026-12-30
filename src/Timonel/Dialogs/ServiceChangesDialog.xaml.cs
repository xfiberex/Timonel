using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.Services;
using Timonel.Core.ViewModels;
using static Timonel.Core.Text.Texts;

namespace Timonel.Dialogs;

/// <summary>Un cambio de arranque, escrito para leerse.</summary>
public sealed record ServiceChangeLine(ServiceChange Change)
{
    public string Title => Change.DisplayName;

    /// <summary>El nombre interno: es el que se va a cambiar.</summary>
    public string Name => Change.Name;

    public string Detail => $"{Change.When.ToString("g", CultureInfo.CurrentCulture)}: "
        + T(
            $"de «{ServiceMessages.NameOf(Change.Original)}» a «{ServiceMessages.NameOf(Change.Current)}»",
            $"from “{ServiceMessages.NameOf(Change.Original)}” to “{ServiceMessages.NameOf(Change.Current)}”");

    /// <summary>Lo que dice el lector de pantalla en su botón: todos ponen «Deshacer».</summary>
    public string UndoText => T($"Deshacer el cambio de {Title}", $"Undo the change to {Title}");

    public override string ToString() => $"{Title}, {Name}, {Detail}";
}

/// <summary>Los cambios de arranque que se pueden deshacer. Elegir uno cierra el diálogo, y lo hace la página.</summary>
public sealed partial class ServiceChangesDialog : ContentDialog
{
    public ServiceChangesDialog(IReadOnlyList<ServiceChange> changes)
    {
        InitializeComponent();
        List.ItemsSource = changes.Select(c => new ServiceChangeLine(c)).ToList();
    }

    /// <summary>El que se quiere deshacer, o <c>null</c>.</summary>
    public ServiceChange? Chosen { get; private set; }

    private void OnUndoClick(object sender, RoutedEventArgs e)
    {
        Chosen = ((ServiceChangeLine)((FrameworkElement)sender).Tag).Change;
        Hide();
    }
}
