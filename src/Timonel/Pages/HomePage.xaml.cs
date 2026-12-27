using Microsoft.UI.Xaml.Controls;
using Timonel.Core.ViewModels;

namespace Timonel.Pages;

public sealed partial class HomePage : Page
{
    public HomePage() => InitializeComponent();

    public HomeViewModel ViewModel { get; } = App.Services.Home;
}
