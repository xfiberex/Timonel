using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace Timonel.Pages;

/// <summary>Una pestaña con sitio, debajo de sus botones, para contar cómo acabó lo último que se hizo.</summary>
internal interface ITab
{
    InfoBar Notice { get; }
}

/// <summary>
/// Las pestañas de una página y el aviso de lo último que se hizo. Sale en la que se esté viendo, y si no es la suya dice de cuál es: puede
/// hablar de filas que ahí no están. Al cambiar de pestaña se cierra, porque ya se contó.
/// </summary>
internal sealed class TabHost(SelectorBar tabs, Frame frame)
{
    private readonly Dictionary<Type, string> _names = [];

    /// <param name="page">La página de la pestaña elegida.</param>
    /// <param name="host">La página que las contiene, que recibe la de la pestaña.</param>
    public void Open(Type page, Page host)
    {
        Close();
        _names[page] = tabs.SelectedItem.Text;
        frame.Navigate(page, host, new SuppressNavigationTransitionInfo());
        frame.BackStack.Clear();
    }

    /// <summary>Cuenta cómo acabó algo.</summary>
    /// <param name="source">La pestaña donde se empezó.</param>
    /// <param name="message">El texto; vacío para quitar lo que hubiera.</param>
    /// <param name="isFine">Si salió todo bien.</param>
    public void Show(ITab source, string message, bool isFine)
    {
        Close();
        if (message.Length == 0 || frame.Content is not ITab { Notice: { } notice } shown) return;

        notice.Title = shown == source ? "" : _names[source.GetType()];
        notice.Message = message;
        notice.Severity = isFine ? InfoBarSeverity.Success : InfoBarSeverity.Warning;
        notice.IsOpen = true;
    }

    public void Close()
    {
        if (frame.Content is ITab tab) tab.Notice.IsOpen = false;
    }
}
