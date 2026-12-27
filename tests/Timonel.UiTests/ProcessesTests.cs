using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using Interop.UIAutomationClient;

namespace Timonel.UiTests;

/// <summary>Solo cierran un proceso que lanzan ellas mismas.</summary>
public sealed class ProcessesTests : IDisposable
{
    private readonly AppSession _session = new();
    private readonly Process _victim =
        Process.Start(new ProcessStartInfo("ping.exe", "-n 120 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false })!;

    public ProcessesTests() => _session.Open("processes");

    private AutomationElement[] Rows => _session.Find("ProcessList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));

    private AutomationElement CloseButton => _session.Find("CloseProcess");

    public void Dispose()
    {
        _session.Dispose();
        if (!_victim.HasExited) _victim.Kill();
        _victim.Dispose();
    }

    [Fact]
    public void Close_AsksFirst_ThenClosesAndRecordsIt()
    {
        SearchFor($"{_victim.Id}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains($"PID {_victim.Id}"), "No sale el proceso buscado por su PID.");

        Rows[0].Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => CloseButton.IsEnabled, "El botón sigue apagado con una fila elegida.");
        CloseButton.AsButton().Invoke();

        PressInDialog("Cancelar");
        Thread.Sleep(500);
        Assert.False(_victim.HasExited, "Se cerró aunque se canceló.");

        CloseButton.AsButton().Invoke();
        PressInDialog("Finalizar");
        AppSession.Until(() => _victim.HasExited, "No se cerró.");
        AppSession.Until(() => File.Exists(_session.HistoryPath), "No quedó en el historial.");
        AppSession.Until(() => _session.Find("EmptyText").Name.Contains($"{_victim.Id}"), "La lista no dice que ya no está.");

        _session.Find("More").AsButton().Invoke();
        PressNamed("Historial de cierres", ControlType.MenuItem);
        AppSession.Until(() => _session.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Any(t => t.Name.Contains("PING.EXE, 1 proceso", StringComparison.OrdinalIgnoreCase)),
            "El historial no enseña el cierre.");
    }

    [Fact]
    public void ProtectedProgram_CannotBeClosedUntilItIsReleased()
    {
        SearchFor($"{_victim.Id}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains($"PID {_victim.Id}"), "No sale el proceso buscado por su PID.");
        Rows[0].Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => CloseButton.IsEnabled, "El botón sigue apagado con una fila elegida.");

        ShowContextMenu(Rows[0]);
        PressNamed("Proteger PING.EXE", ControlType.MenuItem);
        AppSession.Until(() => !CloseButton.IsEnabled && Rows[0].Name.Contains("protegido"), "No quedó protegido.");

        ShowContextMenu(Rows[0]);
        PressNamed("Quitar la protección a PING.EXE", ControlType.MenuItem);
        AppSession.Until(() => CloseButton.IsEnabled, "Sigue protegido.");
    }

    [Fact]
    public void CriticalProcess_CannotBeClosed()
    {
        SearchFor("svchost");
        AppSession.Until(() => Rows.Length > 0 && Rows[0].Name.Contains("crítico"), "La fila no dice que es crítico.");

        Rows[0].Patterns.SelectionItem.Pattern.Select();
        Thread.Sleep(500);
        Assert.False(CloseButton.IsEnabled);
    }

    [Fact]
    public void Selection_SurvivesRefreshesThatMoveTheRows()
    {
        _session.Find("SortCpu").AsButton().Invoke();
        AppSession.Until(() => Rows.Length > 5, "La lista no se llenó.");

        Rows[3].Patterns.SelectionItem.Pattern.Select();

        // Una lectura puede caer entre elegir y preguntar, así que vale el nombre cuando dos preguntas coinciden.
        string name;
        do name = SelectedName();
        while (name != SelectedName());

        // Tres latidos con la lista ordenada por CPU, que cambia en cada uno.
        Thread.Sleep(TimeSpan.FromSeconds(7));
        AppSession.Until(() => SelectedName() == name, $"La selección ya no está en {name}.");
    }

    /// <summary>Cargar los iconos mientras se colocaban las filas llegó a cerrar la app dentro de WinUI.</summary>
    [Fact]
    public void SortingAndFiltering_WithARowSelected_DoesNotCrash()
    {
        AppSession.Until(() => Rows.Length > 5, "La lista no se llenó.");
        Rows[1].Patterns.SelectionItem.Pattern.Select();

        for (int round = 0; round < 3; round++)
        {
            foreach (string header in new[] { "SortCpu", "SortName", "SortPort", "SortIo", "SortMemory" })
                _session.Find(header).AsButton().Invoke();
            SearchFor("s");
            SearchFor("");
        }

        AppSession.Until(() => Rows.Length > 5, "La app no sigue viva.");
    }

    private string SelectedName() =>
        Assert.Single(_session.Find("ProcessList").Patterns.Selection.Pattern.Selection.Value).Name.Split(['(', ','])[0].Trim();

    private void SearchFor(string text)
    {
        AutomationElement box = _session.Find("Search");
        (box.FindFirstDescendant(cf => cf.ByControlType(ControlType.Edit)) ?? box).AsTextBox().Text = text;
    }

    private void PressInDialog(string button) => PressNamed(button, ControlType.Button);

    private void PressNamed(string name, ControlType type)
    {
        AutomationElement? found = null;
        AppSession.Until(
            () => (found = _session.Window.FindAllDescendants(cf => cf.ByControlType(type))
                .FirstOrDefault(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) is not null,
            $"No aparece «{name}».");
        found!.Patterns.Invoke.Pattern.Invoke();
    }

    /// <summary>El menú contextual por UI Automation, sin ratón ni teclado: no depende de qué ventana esté delante.</summary>
    private static void ShowContextMenu(AutomationElement element)
    {
        var native = (IUIAutomationElement3)((UIA3FrameworkAutomationElement)element.FrameworkAutomationElement).NativeElement;
        native.ShowContextMenu();
    }
}
