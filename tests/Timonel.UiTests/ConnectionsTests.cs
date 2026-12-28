using System.Net;
using System.Net.Sockets;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace Timonel.UiTests;

/// <summary>Contra una conexión de la propia prueba, que no sale de este equipo.</summary>
public sealed class ConnectionsTests : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly TcpClient _client = new();
    private readonly AppSession _session;

    public ConnectionsTests()
    {
        _listener.Start();
        _client.Connect((IPEndPoint)_listener.LocalEndpoint);
        _session = new AppSession();
        _session.Open("connections");
    }

    private int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    private AutomationElement[] Rows => _session.Find("ConnectionList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));

    public void Dispose()
    {
        _session.Dispose();
        _client.Dispose();
        _listener.Dispose();
    }

    [Fact]
    public void ConnectionInThisComputer_IsFound_AndGoesAwayWhenClosed()
    {
        _session.SearchFor($"{Port}");
        AppSession.Until(() => _session.Find("EmptyText").Name.Contains($"{Port}"), "Enseña de entrada las de este equipo.");

        _session.Find("Filter").AsComboBox().Select(3);
        AppSession.Until(() => Rows.Any(r => r.Name.Contains("127.0.0.1") && r.Name.Contains("Saliente") && r.Name.Contains("Conectada")), "No sale la conexión.");
        Assert.Contains(Rows, r => r.Name.Contains($"puerto {Port}") && r.Name.Contains("Este equipo"));

        // Con reinicio, para que no se quede cerrándose un rato.
        _client.Client.Close(0);
        AppSession.Until(() => !Rows.Any(r => r.Name.Contains("Saliente") && r.Name.Contains("Conectada")), "Sigue ahí después de cerrarla.");
    }

    [Fact]
    public void OpenPort_TellsItOnlyServesThisComputer()
    {
        _session.Find("ViewPorts").Patterns.SelectionItem.Pattern.Select();
        _session.SearchFor($"{Port}");
        AppSession.Until(() => Rows.Length == 1 && Rows[0].Name.EndsWith($"puerto {Port}, TCP, Solo este equipo", StringComparison.Ordinal), "No sale el puerto.");
    }

    [Fact]
    public void RemoteDesktop_ShowsSomeoneOrSaysNobody()
    {
        _session.Find("ViewRemote").Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => Rows.Length > 0 || _session.Find("EmptyText").Name.StartsWith("Nadie usa", StringComparison.Ordinal), "No dice nada.");
    }
}
