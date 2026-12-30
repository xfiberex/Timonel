using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;

namespace Timonel.Controls;

/// <summary>Lo que WinUI no hace solo para quien usa un lector de pantalla o el teclado.</summary>
public sealed partial class Accessible : DependencyObject
{
    /// <summary>
    /// Que el lector de pantalla diga un texto cuando cambia, sin mover el foco. <c>LiveSetting</c> solo lo marca: hay que avisar. No es
    /// para textos que cambian en cada lectura, que hablarían sin parar.
    /// </summary>
    public static readonly DependencyProperty AnnouncesProperty = DependencyProperty.RegisterAttached(
        "Announces", typeof(bool), typeof(Accessible), new PropertyMetadata(false, OnAnnouncesChanged));

    /// <summary>
    /// Que se pueda llegar con el tabulador a algo que se desplaza y no tiene dentro nada que coja el foco. Solo mientras haya algo que
    /// desplazar, para no añadir una parada inútil.
    /// </summary>
    public static readonly DependencyProperty ScrollsWithKeyboardProperty = DependencyProperty.RegisterAttached(
        "ScrollsWithKeyboard", typeof(bool), typeof(Accessible), new PropertyMetadata(false, OnScrollsChanged));

    /// <summary>
    /// Que un botón de dentro no pierda el foco al desactivarse mientras trabaja: WinUI lo manda a otro sitio, y quien usa el teclado se
    /// queda perdido. Solo vale para el que tiene el foco: los demás desactivados no se convierten en paradas del tabulador.
    /// </summary>
    public static readonly DependencyProperty KeepsFocusProperty = DependencyProperty.RegisterAttached(
        "KeepsFocus", typeof(bool), typeof(Accessible), new PropertyMetadata(false, OnKeepsFocusChanged));

    /// <summary>Sobre qué actúa un botón que se repite en cada fila: se añade a lo que pone, porque «Quitar» a secas no dice nada.</summary>
    public static readonly DependencyProperty ActsOnProperty = DependencyProperty.RegisterAttached(
        "ActsOn", typeof(string), typeof(Accessible), new PropertyMetadata("", OnActsOnChanged));

    public static bool GetAnnounces(DependencyObject element) => (bool)element.GetValue(AnnouncesProperty);

    public static void SetAnnounces(DependencyObject element, bool value) => element.SetValue(AnnouncesProperty, value);

    public static bool GetScrollsWithKeyboard(DependencyObject element) => (bool)element.GetValue(ScrollsWithKeyboardProperty);

    public static void SetScrollsWithKeyboard(DependencyObject element, bool value) => element.SetValue(ScrollsWithKeyboardProperty, value);

    public static bool GetKeepsFocus(DependencyObject element) => (bool)element.GetValue(KeepsFocusProperty);

    public static void SetKeepsFocus(DependencyObject element, bool value) => element.SetValue(KeepsFocusProperty, value);

    public static string GetActsOn(DependencyObject element) => (string)element.GetValue(ActsOnProperty);

    public static void SetActsOn(DependencyObject element, string value) => element.SetValue(ActsOnProperty, value);

    /// <summary>Dice algo que acaba de pasar y que no está escrito en ningún sitio. Lo nuevo calla a lo anterior.</summary>
    public static void Say(FrameworkElement source, string text) =>
        PeerOf(source)?.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.ImportantMostRecent, text, "Timonel");

    private static AutomationPeer? PeerOf(FrameworkElement element) =>
        FrameworkElementAutomationPeer.FromElement(element) ?? FrameworkElementAutomationPeer.CreatePeerForElement(element);

    private static void OnAnnouncesChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not TextBlock text || e.NewValue is not true) return;

        AutomationProperties.SetLiveSetting(text, AutomationLiveSetting.Polite);
        string last = "";
        text.RegisterPropertyChangedCallback(TextBlock.TextProperty, OnChanged);
        text.RegisterPropertyChangedCallback(UIElement.VisibilityProperty, OnChanged);

        // El texto y su visibilidad cambian por separado, así que se mira cuando ya han cambiado los dos. Lo que está escrito al abrir la
        // página no se dice: no acaba de pasar.
        void OnChanged(DependencyObject changed, DependencyProperty property)
        {
            bool isNew = text.IsLoaded;
            text.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
            {
                string now = text.Visibility == Visibility.Visible ? text.Text : "";
                if (now == last) return;

                last = now;
                if (isNew && now.Length > 0) PeerOf(text)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            });
        }
    }

    private static void OnKeepsFocusChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not UIElement container || e.NewValue is not true) return;

        // GettingFocus llega antes de que el foco cambie, y GotFocus después: al cerrarse una pregunta, el botón se desactiva enseguida.
        container.GettingFocus += (_, args) =>
        {
            if (args.NewFocusedElement is ButtonBase button) button.AllowFocusWhenDisabled = true;
        };
        container.LostFocus += (_, args) =>
        {
            if (args.OriginalSource is ButtonBase { XamlRoot: { } root } button && !ReferenceEquals(FocusManager.GetFocusedElement(root), button))
                button.AllowFocusWhenDisabled = false;
        };
    }

    private static void OnActsOnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is ButtonBase button) AutomationProperties.SetName(button, $"{button.Content} {e.NewValue}");
    }

    private static void OnScrollsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not ScrollViewer viewer || e.NewValue is not true) return;

        viewer.UseSystemFocusVisuals = true;
        viewer.IsTabStop = viewer.ScrollableHeight > 0;
        viewer.RegisterPropertyChangedCallback(ScrollViewer.ScrollableHeightProperty, (_, _) => viewer.IsTabStop = viewer.ScrollableHeight > 0);
    }
}
