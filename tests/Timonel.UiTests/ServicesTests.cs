using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Timonel.Core.Services;

namespace Timonel.UiTests;

/// <summary>
/// No cambian ningún servicio: la pregunta se cancela siempre, y al proceso elevado se le llama sin permisos y con
/// encargos que tiene que rechazar.
/// </summary>
public sealed class ServicesTests : IDisposable
{
    private readonly AppSession _session = new();

    public void Dispose() => _session.Dispose();

    [Fact]
    public void Buttons_FollowTheState_AndStoppingAsksFirst()
    {
        _session.Open("services");
        AppSession.Until(() => Rows.Length > 0 || HasText("No hay ningún servicio de desarrollo instalado."), "La lista no se llenó.");
        Assert.False(IsEnabled("StopService"));

        if (Rows.FirstOrDefault(r => r.Name.Contains(", Detenido,")) is { } stopped)
        {
            stopped.Patterns.SelectionItem.Pattern.Select();
            AppSession.Until(() => IsEnabled("StartService") && !IsEnabled("StopService"), "Un servicio detenido solo se puede arrancar.");
        }

        if (Rows.FirstOrDefault(r => r.Name.Contains(", En marcha,")) is { } running)
        {
            running.Patterns.SelectionItem.Pattern.Select();
            AppSession.Until(() => IsEnabled("StopService") && !IsEnabled("StartService"), "Un servicio en marcha solo se puede detener.");

            string name = running.Name;
            _session.Find("StopService").AsButton().Invoke();

            // O pregunta, o explica que otros dependen de él. Nunca pasa directamente a Windows.
            AppSession.Until(() => Buttons.Contains("Cancelar") || HasText("dependen de él"), "Ni pregunta ni explica.");
            if (Buttons.Contains("Cancelar")) _session.Press("Cancelar");
            AppSession.Until(() => Rows.Any(r => r.Name.StartsWith(name.Split(',')[0], StringComparison.Ordinal) && r.Name.Contains("En marcha")), "El servicio cambió.");
        }
    }

    [Theory]
    [InlineData(ServiceExit.NotAllowed, "Stop", "Spooler")]
    [InlineData(ServiceExit.BadRequest, "Delete", "MSSQLSERVER")]
    public void ServiceProcess_RejectsAndExitsWithoutAWindow(ServiceExit expected, params string[] arguments)
    {
        using Process process = Process.Start(new ProcessStartInfo(AppSession.AppPath, [ServiceCommand.Switch, .. arguments]) { UseShellExecute = false })!;

        Assert.True(process.WaitForExit(AppSession.Timeout), "El proceso del servicio no termina: quizá abrió la app.");
        Assert.Equal((int)expected, process.ExitCode);
    }

    private AutomationElement[] Rows => _session.Find("ServiceList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));

    private IEnumerable<string> Buttons => _session.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Button)).Select(b => b.Name);

    private bool HasText(string text) =>
        _session.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Any(t => t.Name.Contains(text, StringComparison.Ordinal));

    private bool IsEnabled(string button) => _session.Find(button).IsEnabled;
}
