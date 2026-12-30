using System.Diagnostics;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using Interop.UIAutomationClient;
using Timonel.Core.Processes;

namespace Timonel.UiTests;

/// <summary>Solo cierran un proceso que lanzan ellas mismas.</summary>
public sealed partial class ProcessesTests : IDisposable
{
    private readonly AppSession _session = new();
    private readonly Process _victim =
        Process.Start(new ProcessStartInfo("ping.exe", "-n 120 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false })!;

    public ProcessesTests() => _session.Open("processes");

    private AutomationElement[] Rows => _session.Rows;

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
        _session.SearchFor($"{_victim.Id}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains($"PID {_victim.Id}"), "No sale el proceso buscado por su PID.");

        Rows[0].Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => CloseButton.IsEnabled, "El botón sigue apagado con una fila elegida.");
        CloseButton.AsButton().Invoke();

        _session.Press("Cancelar");
        Thread.Sleep(500);
        Assert.False(_victim.HasExited, "Se cerró aunque se canceló.");

        CloseButton.AsButton().Invoke();
        _session.Press("Cerrar 1 proceso");
        AppSession.Until(() => _victim.HasExited, "No se cerró.");
        AppSession.Until(() => File.Exists(_session.HistoryPath), "No quedó en el historial.");
        AppSession.Until(() => _session.Find("EmptyText").Name.Contains($"{_victim.Id}"), "La lista no dice que ya no está.");

        _session.Find("More").AsButton().Invoke();
        _session.Press("Historial de cierres", ControlType.MenuItem);
        AppSession.Until(() => _session.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Any(t => t.Name.Contains("PING.EXE, 1 proceso", StringComparison.OrdinalIgnoreCase)),
            "El historial no enseña el cierre.");

        _session.Press("Vaciar");
        _session.Press("Vaciar");
        AppSession.Until(() => _session.HasText("no se podrá recuperar"), "No pregunta antes de vaciar.");
        Assert.Contains("PING.EXE", File.ReadAllText(_session.HistoryPath), StringComparison.OrdinalIgnoreCase);
        _session.Press("Vaciar todo");
        AppSession.Until(() => _session.HasText("Todavía no has cerrado"), "No se vacía.");
        AppSession.Until(() => !File.ReadAllText(_session.HistoryPath).Contains("PING.EXE", StringComparison.OrdinalIgnoreCase), "Sigue en el archivo.");
    }

    /// <summary>
    /// Uno que Windows no deja cerrar llega al otro proceso, que en las pruebas tampoco tiene permiso, y se cuenta lo que pasó.
    /// </summary>
    [Fact]
    public void DeniedProcess_GoesThroughTheOtherProcess()
    {
        DenyClosing(_victim);
        _session.SearchFor($"{_victim.Id}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains($"PID {_victim.Id}"), "No sale el proceso buscado por su PID.");
        Rows[0].Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => CloseButton.IsEnabled, "El botón sigue apagado con una fila elegida.");
        CloseButton.AsButton().Invoke();
        _session.Press("Cerrar 1 proceso");

        AppSession.Until(() => _session.HasText("ni con permiso de administrador"), "No dice que tampoco con permiso.");
        Assert.False(_victim.HasExited);
    }

    [Theory]
    [InlineData(CloseExit.BadRequest, "notepad.exe")]
    [InlineData(CloseExit.Done, "4:1")]
    public void CloseWorker_ExitsWithoutAWindow(CloseExit expected, string argument)
    {
        using Process process = Process.Start(new ProcessStartInfo(AppSession.AppPath, [CloseCommand.Switch, argument]) { UseShellExecute = false })!;

        Assert.True(process.WaitForExit(AppSession.Timeout), "El proceso no termina: quizá abrió la app.");
        Assert.Equal((int)expected, process.ExitCode);
    }

    [Fact]
    public void ProtectedProgram_CannotBeClosedUntilItIsReleased()
    {
        _session.SearchFor($"{_victim.Id}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains($"PID {_victim.Id}"), "No sale el proceso buscado por su PID.");
        Rows[0].Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => CloseButton.IsEnabled, "El botón sigue apagado con una fila elegida.");

        ShowContextMenu(Rows[0]);
        _session.Press("Proteger PING.EXE", ControlType.MenuItem);
        AppSession.Until(() => !CloseButton.IsEnabled && Rows[0].Name.Contains("protegido"), "No quedó protegido.");

        // Y sigue protegido al volver a abrir Timonel.
        AppSession.Until(() => File.ReadAllText(_session.SettingsPath).Contains("\"PING\"", StringComparison.OrdinalIgnoreCase), "No se guardó.");
        _session.Restart();
        _session.Open("processes");
        _session.SearchFor($"{_victim.Id}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains("protegido"), "Al reabrir ya no está protegido.");
        Rows[0].Patterns.SelectionItem.Pattern.Select();
        Thread.Sleep(500);
        Assert.False(CloseButton.IsEnabled);

        ShowContextMenu(Rows[0]);
        _session.Press("Quitar la protección a PING", ControlType.MenuItem);
        AppSession.Until(() => CloseButton.IsEnabled, "Sigue protegido.");
    }

    /// <summary>Las páginas se reutilizan: al volver, la lista sigue viva y no queda elegido lo de la otra vez.</summary>
    [Fact]
    public void ComingBack_KeepsReading_AndForgetsTheSelection()
    {
        _session.SearchFor($"{_victim.Id}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains($"PID {_victim.Id}"), "No sale el proceso buscado por su PID.");
        Rows[0].Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => CloseButton.IsEnabled, "El botón sigue apagado con una fila elegida.");

        for (int i = 0; i < 5; i++)
        {
            _session.Open("home");
            _session.Open("processes");
        }

        AppSession.Until(() => Rows.Length == 1, "Al volver no está la fila.");
        Assert.False(Rows[0].Patterns.SelectionItem.Pattern.IsSelected.Value, "Sigue elegido lo de antes.");
        Assert.False(CloseButton.IsEnabled);

        _victim.Kill();
        AppSession.Until(() => Rows.Length == 0, "Al volver ya no se pone al día.");
    }

    [Fact]
    public void CriticalProcess_CannotBeClosed()
    {
        _session.SearchFor("svchost");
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
        string name = "";
        AppSession.Until(() => (name = SelectedName()) == SelectedName(), "La selección no se está quieta.");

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
            _session.SearchFor("s");
            _session.SearchFor("");
        }

        AppSession.Until(() => Rows.Length > 5, "La app no sigue viva.");
    }

    [Fact]
    public void Details_TellWhoseItIsAndWhoOpenedIt()
    {
        _session.Find("ViewDetails").Patterns.SelectionItem.Pattern.Select();
        _session.SearchFor($"{_victim.Id}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase), "No dice de quién es el proceso.");
        ShowContextMenu(Rows[0]);
        _session.Press("Ver detalles", ControlType.MenuItem);
        AppSession.Until(() => _session.HasText($"PID {Environment.ProcessId}"), "No dice qué proceso lo abrió.");
        _session.Press("Cerrar");
    }

    [Fact]
    public void User_CannotBeClosed_ButItsProcessesCan()
    {
        _session.Find("ViewUsers").Patterns.SelectionItem.Pattern.Select();
        _session.SearchFor($"{_victim.Id}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains("(1)"), "No agrupa por usuario.");
        Rows[0].Patterns.SelectionItem.Pattern.Select();
        Thread.Sleep(500);
        Assert.False(CloseButton.IsEnabled);

        Rows[0].FindFirstDescendant(cf => cf.ByControlType(ControlType.Button).And(cf.ByName("Desplegar")))!.AsButton().Invoke();
        AppSession.Until(() => Rows.Length == 2, "No se despliega.");
        Rows[1].Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => CloseButton.IsEnabled, "No deja cerrar un proceso del usuario.");
    }

    /// <summary>Le quita a todos el derecho a cerrarlo, también a la app. El objeto que lo lanzó conserva el suyo.</summary>
    private static void DenyClosing(Process process)
    {
        const string OnlyReading = "D:(A;;0x101000;;;WD)";
        const uint OfTheObject = 4;
        Assert.True(ConvertStringSecurityDescriptorToSecurityDescriptor(OnlyReading, 1, out nint descriptor, 0));
        Assert.True(SetKernelObjectSecurity(process.Handle, OfTheObject, descriptor));
        _ = LocalFree(descriptor);
    }

    [LibraryImport("advapi32.dll", EntryPoint = "ConvertStringSecurityDescriptorToSecurityDescriptorW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ConvertStringSecurityDescriptorToSecurityDescriptor(string text, uint revision, out nint descriptor, nint size);

    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetKernelObjectSecurity(nint handle, uint information, nint descriptor);

    [LibraryImport("kernel32.dll")]
    private static partial nint LocalFree(nint memory);

    private string SelectedName() =>
        Assert.Single(_session.Find("ProcessList").Patterns.Selection.Pattern.Selection.Value).Name.Split(['(', ','])[0].Trim();

    /// <summary>El menú contextual por UI Automation, sin ratón ni teclado: no depende de qué ventana esté delante.</summary>
    private static void ShowContextMenu(AutomationElement element)
    {
        var native = (IUIAutomationElement3)((UIA3FrameworkAutomationElement)element.FrameworkAutomationElement).NativeElement;
        native.ShowContextMenu();
    }
}
