using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Timonel.Core.Startup;

namespace Timonel.UiTests;

/// <summary>Con una clave del registro de prueba: no cambian el arranque de quien los lanza.</summary>
public sealed class StartupTests : IDisposable
{
    private readonly AppSession _session = new();

    public void Dispose() => _session.Dispose();

    [Fact]
    public void Program_CanBeTurnedOffAndOnAgain()
    {
        _session.Open("startup");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.Contains(", Activado"), "La lista no se llena.");
        Rows[0].Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => _session.Find("DisableStartup").IsEnabled && !_session.Find("EnableStartup").IsEnabled, "No deja desactivar.");

        _session.Find("DisableStartup").Focus();
        _session.Find("DisableStartup").AsButton().Invoke();
        AppSession.Until(() => Rows[0].Name.Contains(", Desactivado") && _session.HasText("Sigue instalado"), "No se desactiva.");
        AppSession.Until(() => _session.Find("EnableStartup").IsEnabled, "No deja volver a activar.");
        AutomationElement used = _session.Find("DisableStartup");
        Assert.True(!used.IsEnabled && used.Properties.HasKeyboardFocus.Value, "El botón pierde el foco al desactivarse.");
        _session.Find("EnableStartup").AsButton().Invoke();
        AppSession.Until(() => Rows[0].Name.Contains(", Activado"), "No se vuelve a activar.");
    }

    [Theory]
    [InlineData(StartupExit.NotFound, "disable", "MachineRun", "Timonel.NoExiste")]
    [InlineData(StartupExit.BadRequest, "delete", "MachineRun", "Timonel.NoExiste")]
    [InlineData(StartupExit.NotFound, "disable", "Task", @"\Timonel.NoExiste")]
    [InlineData(StartupExit.BadRequest, "disable", "Task", @"\Microsoft\Windows\Timonel.NoExiste")]
    public void StartupProcess_RejectsAndExitsWithoutAWindow(StartupExit expected, params string[] arguments)
    {
        using Process process = Process.Start(new ProcessStartInfo(AppSession.AppPath, [StartupCommand.Switch, .. arguments]) { UseShellExecute = false })!;

        Assert.True(process.WaitForExit(AppSession.Timeout), "El proceso no termina: quizá abrió la app.");
        Assert.Equal((int)expected, process.ExitCode);
    }

    private AutomationElement[] Rows => _session.Find("StartupList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));
}
