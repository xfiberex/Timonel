using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Timonel.Core.Navigation;

namespace Timonel.Pages;

/// <summary>Lo que se muestra en una sección que aún no se ha construido.</summary>
public sealed partial class PendingPage : Page
{
    public PendingPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        var section = (Section)e.Parameter;
        Heading.Text = section.Title;
        Description.Text = section.Description;
        Status.Message = $"Llega en la fase {section.Phase} de la hoja de ruta.";
    }
}
