using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Timonel.Controls;
using static Timonel.Core.Text.Texts;

namespace Timonel.Shell;

/// <summary>Un solo diálogo a la vez en toda la app: WinUI lanza si se abre un segundo.</summary>
internal static class DialogGate
{
    /// <summary>Si hay uno abierto.</summary>
    public static bool IsOpen { get; private set; }

    /// <summary>Abre el diálogo, o contesta que se canceló si ya había otro.</summary>
    public static async Task<ContentDialogResult> ShowAsync(ContentDialog dialog, XamlRoot root)
    {
        if (IsOpen) return ContentDialogResult.None;

        IsOpen = true;
        try
        {
            dialog.XamlRoot = root;
            return await dialog.ShowAsync();
        }
        finally
        {
            IsOpen = false;
        }
    }

    /// <summary>Una pregunta con un botón que actúa y otro que no hace nada.</summary>
    /// <param name="root">Dónde se enseña.</param>
    /// <param name="question">La pregunta.</param>
    /// <param name="detail">Lo que hay que saber para contestar.</param>
    /// <param name="action">El botón que actúa.</param>
    /// <param name="cancel">El otro; sin decirlo, «Cancelar».</param>
    /// <param name="isActionDefault">Si Intro actúa.</param>
    public static async Task<bool> AskAsync(
        XamlRoot root, string question, string detail, string action, string? cancel = null, bool isActionDefault = true)
    {
        // Una lista larga no cabe, y hay que poder leerla entera antes de contestar. El panel propio del diálogo no desplaza: la cortaría.
        var content = new ScrollViewer { Content = new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap } };
        AutomationProperties.SetAutomationId(content, "QuestionDetail");
        AutomationProperties.SetName(content, question);
        Accessible.SetScrollsWithKeyboard(content, true);
        var dialog = new ContentDialog
        {
            Title = question,
            Content = content,
            PrimaryButtonText = action,
            CloseButtonText = cancel ?? T("Cancelar", "Cancel"),
            DefaultButton = isActionDefault ? ContentDialogButton.Primary : ContentDialogButton.Close,
        };
        return await ShowAsync(dialog, root) == ContentDialogResult.Primary;
    }
}
