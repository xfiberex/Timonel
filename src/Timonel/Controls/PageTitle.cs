using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace Timonel.Controls;

/// <summary>El título de una página, igual en todas. Dentro de un <see cref="FlowPanel"/> tiene su línea, salvo con poca altura.</summary>
public sealed partial class PageTitle : UserControl
{
    private readonly TextBlock _text = new();

    public PageTitle()
    {
        AutomationProperties.SetAutomationId(_text, "PageTitle");
        AutomationProperties.SetHeadingLevel(_text, AutomationHeadingLevel.Level1);
        VerticalAlignment = VerticalAlignment.Center;
        Content = _text;
        Fit();

        // Las páginas no se tiran, así que no hace falta dejar de escuchar.
        PageLayout.Current.PropertyChanged += (_, _) => Fit();
    }

    public string Text
    {
        get => _text.Text;
        set => _text.Text = value;
    }

    private void Fit()
    {
        _text.Style = PageLayout.Current.TitleStyle;
        FlowPanel.SetIsAlone(this, PageLayout.Current.IsTall);
    }
}
