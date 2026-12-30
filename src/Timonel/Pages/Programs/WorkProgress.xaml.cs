using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.ViewModels;

namespace Timonel.Pages.Programs;

/// <summary>El trabajo de winget en marcha, con su botón de cancelar. Es uno en toda la app y sale en las tres pestañas de Programas.</summary>
public sealed partial class WorkProgress : UserControl
{
    public WorkProgress() => InitializeComponent();

    public ProgramWorker Worker { get; } = App.Services.ProgramWorker;

    public static bool Not(bool value) => !value;

    private void OnCancelClick(object sender, RoutedEventArgs e) => Worker.Cancel();
}
