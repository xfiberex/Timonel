using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Pages;

public sealed partial class HomePage : Page
{
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(2);

    private readonly DispatcherQueueTimer _timer;

    public HomePage()
    {
        InitializeComponent();

        _timer = DispatcherQueue.CreateTimer();
        _timer.Interval = _interval;
        _timer.Tick += async (_, _) => await ViewModel.RefreshAsync();

        Loaded += OnLoaded;
        Unloaded += (_, _) => Stop();
    }

    public HomeViewModel ViewModel { get; } = new(new SystemReader(), CultureInfo.CurrentCulture);

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Minimizada no se lee nada: nadie lo ve, y la app no debe gastar por estar abierta.
        XamlRoot.Changed += OnXamlRootChanged;
        await StartAsync();
    }

    private async void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        if (!sender.IsHostVisible)
            Stop();
        else if (IsLoaded && !_timer.IsRunning)
            await StartAsync();
    }

    private async Task StartAsync()
    {
        _timer.Start();
        await ViewModel.RefreshAsync();

        // Segunda lectura enseguida, para no dejar la CPU sin valor los dos primeros segundos.
        await Task.Delay(500);
        if (_timer.IsRunning) await ViewModel.RefreshAsync();
    }

    private void Stop()
    {
        _timer.Stop();
        ViewModel.Pause();
    }
}
