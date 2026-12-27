using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.Programs;
using Timonel.Core.Text;
using Timonel.Native;

namespace Timonel.Dialogs;

/// <summary>Una carpeta que quizá sobra, escrita para leerse.</summary>
public sealed record LeftoverLine(string Path, string Detail)
{
    public override string ToString() => $"{Path}, {Detail}";
}

/// <summary>Lo que pudo dejar un desinstalador. Nada viene marcado, y lo que se quita va a la papelera.</summary>
public sealed partial class LeftoversDialog : ContentDialog
{
    private readonly ObservableCollection<LeftoverLine> _lines;

    public LeftoversDialog(IReadOnlyList<Leftover> leftovers)
    {
        InitializeComponent();
        _lines = [.. leftovers.Select(l => new LeftoverLine(l.Path, $"{Format.Bytes(l.Bytes, CultureInfo.CurrentCulture)}, por {l.Program}"))];
        List.ItemsSource = _lines;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => IsPrimaryButtonEnabled = List.SelectedItems.Count > 0;

    private async void OnRecycleClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        ContentDialogButtonClickDeferral deferral = args.GetDeferral();
        try
        {
            IsPrimaryButtonEnabled = false;
            LeftoverLine[] chosen = [.. List.SelectedItems.OfType<LeftoverLine>()];
            nint window = App.Services.MainWindowHandle;
            bool[] gone = await Task.Run(() => chosen.Select(l => RecycleBin.Send(l.Path, window)).ToArray());
            for (int i = 0; i < chosen.Length; i++)
            {
                if (gone[i]) _lines.Remove(chosen[i]);
            }

            // Se queda abierto mientras haya algo que contar.
            if (gone.All(g => g)) return;
            args.Cancel = true;
            Problem.Visibility = Visibility.Visible;
        }
        finally
        {
            deferral.Complete();
        }
    }
}
