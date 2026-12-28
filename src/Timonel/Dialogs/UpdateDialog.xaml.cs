using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.Updating;
using Timonel.Core.ViewModels;
using static Timonel.Core.Text.Texts;

namespace Timonel.Dialogs;

/// <summary>Qué trae la versión nueva, y el botón que la instala.</summary>
public sealed partial class UpdateDialog : ContentDialog
{
    private readonly AppUpdateViewModel _viewModel;
    private CancellationTokenSource? _cancellation;

    public UpdateDialog(AppUpdateViewModel viewModel, AppRelease release)
    {
        InitializeComponent();
        _viewModel = viewModel;
        Title = $"Timonel {release.Version}";
        Notes.Text = release.Notes.Length > 0 ? release.Notes : T("Esta versión no dice qué cambia.", "This version doesn’t say what’s new.");
    }

    /// <summary>Si el instalador está en marcha y Timonel tiene que cerrarse.</summary>
    public bool HasStarted { get; private set; }

    private async void OnUpdateClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        ContentDialogButtonClickDeferral deferral = args.GetDeferral();
        using var cancellation = _cancellation = new CancellationTokenSource();
        IsPrimaryButtonEnabled = false;
        CloseButtonText = T("Cancelar", "Cancel");
        Problem.Visibility = Visibility.Collapsed;
        Progress.Value = 0;
        Progress.Visibility = Visibility.Visible;
        try
        {
            string problem = await _viewModel.UpdateAsync(new Progress<double>(p => Progress.Value = p), cancellation.Token);
            HasStarted = problem.Length == 0;
            args.Cancel = !HasStarted;
            Problem.Text = problem;
            Problem.Visibility = HasStarted ? Visibility.Collapsed : Visibility.Visible;
        }
        catch (OperationCanceledException)
        {
            // Lo canceló con el otro botón, que ya cierra.
        }
        finally
        {
            _cancellation = null;
            Progress.Visibility = Visibility.Collapsed;
            IsPrimaryButtonEnabled = true;
            CloseButtonText = T("Ahora no", "Not now");
            deferral.Complete();
        }
    }

    private void OnCloseClick(ContentDialog sender, ContentDialogButtonClickEventArgs args) => _cancellation?.Cancel();
}
