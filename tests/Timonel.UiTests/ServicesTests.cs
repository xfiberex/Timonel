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
        AppSession.Until(() => Rows.Length > 0 || _session.HasText("No hay ningún servicio de desarrollo instalado."), "La lista no se llenó.");
        Assert.False(IsEnabled("StopService"));

        AutomationElement stopped = FirstOne("Detenido");
        stopped.Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => IsEnabled("StartService") && !IsEnabled("StopService"), "Un servicio detenido solo se puede arrancar.");

        AutomationElement running = FirstOne("En marcha");
        running.Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => IsEnabled("StopService") && !IsEnabled("StartService"), "Un servicio en marcha solo se puede detener.");

        string name = running.Name;
        _session.Find("StopService").AsButton().Invoke();

        // O pregunta, o explica que otros dependen de él. Nunca pasa directamente a Windows.
        AppSession.Until(() => Buttons.Contains("Cancelar") || _session.HasText("dependen de él"), "Ni pregunta ni explica.");
        if (Buttons.Contains("Cancelar")) _session.Press("Cancelar");
        AppSession.Until(() => Rows.Any(r => r.Name.StartsWith(name.Split(',')[0], StringComparison.Ordinal) && r.Name.Contains("En marcha")), "El servicio cambió.");
    }

    /// <summary>El primero que esté así y se pueda tocar. Si no hay ninguno de desarrollo, vale cualquiera de Windows.</summary>
    private AutomationElement FirstOne(string state)
    {
        AutomationElement? found = Find();
        if (found is null)
        {
            _session.Find("ServicesAll").Patterns.SelectionItem.Pattern.Select();
            AppSession.Until(() => (found = Find()) is not null, $"No hay ningún servicio «{state}».");
        }

        return found!;

        AutomationElement? Find() => Rows.FirstOrDefault(r => r.Name.Contains($", {state},") && !r.Name.Contains("depende de él"));
    }

    [Fact]
    public void AllServices_AreListed_AndThoseWindowsNeedsCannotBeTouched()
    {
        _session.Open("services");
        _session.Find("ServicesAll").Patterns.SelectionItem.Pattern.Select();
        _session.SearchFor("rpcss");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.EndsWith("Windows depende de él", StringComparison.Ordinal), "No enseña un servicio de Windows, o no dice que no se toca.");
        Rows[0].Patterns.SelectionItem.Pattern.Select();
        Thread.Sleep(500);
        Assert.All(["StartService", "StopService", "RestartService", "StartMode"], b => Assert.False(IsEnabled(b), b));

        _session.SearchFor("spooler");
        AppSession.Until(() => Rows.Length == 1 && !Rows[0].Name.Contains("depende de él"), "No encuentra la cola de impresión.");
        Rows[0].Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => IsEnabled("StartMode"), "No deja cambiar un servicio corriente.");
    }

    [Theory]
    [InlineData(ServiceExit.NotAllowed, "Stop", "RpcSs")]
    [InlineData(ServiceExit.BadRequest, "Delete", "MSSQLSERVER")]
    public void ServiceProcess_RejectsAndExitsWithoutAWindow(ServiceExit expected, params string[] arguments)
    {
        using Process process = Process.Start(new ProcessStartInfo(AppSession.AppPath, [ServiceCommand.Switch, .. arguments]) { UseShellExecute = false })!;

        Assert.True(process.WaitForExit(AppSession.Timeout), "El proceso del servicio no termina: quizá abrió la app.");
        Assert.Equal((int)expected, process.ExitCode);
    }

    private AutomationElement[] Rows => _session.Find("ServiceList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));

    private IEnumerable<string> Buttons => _session.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Button)).Select(b => b.Name);

    private bool IsEnabled(string button) => _session.Find(button).IsEnabled;
}
