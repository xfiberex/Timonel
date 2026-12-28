using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Timonel.Core.Connections;
using Timonel.Core.Processes;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

public sealed class ConnectionsTests
{
    private const string Mine = "192.168.1.10", Web = "93.184.216.34", Printer = "192.168.1.50";

    private readonly FakeReader _windows = new();
    private readonly FakeProcesses _processes = new();
    private readonly ConnectionsViewModel _viewModel;

    public ConnectionsTests()
    {
        _viewModel = new ConnectionsViewModel(_windows, new ProcessMonitor(_processes, 4), CultureInfo.GetCultureInfo("es-ES"));
        _windows.Connections =
        [
            Link(1, 50001, Web, 443), Link(1, 50002, Printer, 9100), Link(2, 50003, Web, 443),
            Link(2, 5432, Printer, 60000), new(End("127.0.0.1", 50004), End("127.0.0.1", 5432), ConnectionState.Connected, 1),
        ];
        _windows.Ports = [new(ConnectionProtocol.Tcp, End("0.0.0.0", 5432), 2), new(ConnectionProtocol.Tcp, End("::", 5432), 2), new(ConnectionProtocol.Udp, End("127.0.0.1", 53), 1)];
    }

    private IEnumerable<string> Names => _viewModel.Rows.Select(r => r.Name);

    [Theory]
    [InlineData("8.8.8.8", NetworkPlace.Internet)]
    [InlineData("172.15.0.1", NetworkPlace.Internet)]
    [InlineData("2606:4700::1111", NetworkPlace.Internet)]
    [InlineData("::ffff:8.8.8.8", NetworkPlace.Internet)]
    [InlineData("10.1.2.3", NetworkPlace.LocalNetwork)]
    [InlineData("172.31.255.1", NetworkPlace.LocalNetwork)]
    [InlineData("169.254.7.7", NetworkPlace.LocalNetwork)]
    [InlineData("100.100.1.1", NetworkPlace.LocalNetwork)]
    [InlineData("::ffff:192.168.0.2", NetworkPlace.LocalNetwork)]
    [InlineData("fe80::1", NetworkPlace.LocalNetwork)]
    [InlineData("fd12::1", NetworkPlace.LocalNetwork)]
    [InlineData("2001:db8:1:1::9", NetworkPlace.LocalNetwork)]
    [InlineData("127.0.0.9", NetworkPlace.ThisComputer)]
    [InlineData("::1", NetworkPlace.ThisComputer)]
    [InlineData("2001:db8:1:1::5", NetworkPlace.ThisComputer)]
    public void Place_ComesFromTheAddressAlone(string remote, NetworkPlace expected) =>
        Assert.Equal(expected, NetworkPlaces.Of(new Connection(End("2001:db8:1:1::5", 5000), End(remote, 443), ConnectionState.Connected, 1)));

    [Fact]
    public async Task Programs_AreGrouped_AndThisComputerIsLeftOutAtFirst()
    {
        await _viewModel.RefreshAsync();

        Assert.Equal(["navegador (2)", "servidor (2)"], Names);
        Assert.Equal("Internet, Red local", _viewModel.Rows[0].PlaceText);
        Assert.Equal("4 conexiones de 2 programas, 2 con internet", _viewModel.Summary);

        _viewModel.SetExpanded(_viewModel.Rows[0], true);
        Assert.Equal(["navegador (2)", Web, Printer, "servidor (2)"], Names);
        Assert.Equal($"{Web}, puerto 443, Internet, Saliente, Conectada", _viewModel.Rows[1].ToString());
    }

    [Fact]
    public async Task Inbound_IsTheOneThatCameToAnOpenPort()
    {
        await _viewModel.RefreshAsync();
        _viewModel.SetExpanded(_viewModel.Rows[1], true);

        ConnectionRow inbound = _viewModel.Rows.Single(r => r.DirectionText == "Entrante");
        Assert.Equal((Printer, "5432"), (inbound.Address, inbound.PortText));
    }

    [Fact]
    public async Task Filter_ShowsOneKind_AndASingleConnectionNeedsNoExpanding()
    {
        await _viewModel.RefreshAsync();
        _viewModel.FilterIndex = (int)ConnectionFilter.ThisComputer;
        ConnectionRow only = Assert.Single(_viewModel.Rows);
        Assert.Equal(("navegador", "127.0.0.1", false), (only.Name, only.Detail, only.CanExpand));

        _viewModel.FilterIndex = (int)ConnectionFilter.Internet;
        Assert.Equal(["navegador", "servidor"], Names);
        Assert.Equal("2 conexiones de 2 programas", _viewModel.Summary);
    }

    [Theory]
    [InlineData("nave", "navegador (2)")]
    [InlineData("9100", "navegador")]
    [InlineData("5432", "servidor")]
    [InlineData("192.168.1.50", "navegador,servidor")]
    public async Task Search_FindsByProgramAddressOrPort(string search, string expected)
    {
        await _viewModel.RefreshAsync();
        _viewModel.Search = search;

        Assert.Equal(expected.Split(','), Names);
    }

    [Fact]
    public async Task Search_WithoutResults_SaysSo()
    {
        await _viewModel.RefreshAsync();
        _viewModel.Search = "nada";

        Assert.Empty(_viewModel.Rows);
        Assert.Equal("Ninguna conexión coincide con «nada».", _viewModel.EmptyText);
    }

    [Fact]
    public async Task Rows_StayPutWhileInUse_AndCatchUpLater()
    {
        await _viewModel.RefreshAsync();
        _viewModel.SetExpanded(_viewModel.Rows[0], true);
        ConnectionRow[] before = [.. _viewModel.Rows];

        _viewModel.Hold = true;
        _windows.Connections = [Link(1, 50002, Printer, 9100), Link(1, 50009, "1.1.1.1", 443), Link(2, 50003, Web, 443)];
        await _viewModel.RefreshAsync();
        Assert.Equal(before, _viewModel.Rows);
        Assert.Equal("Cerrada", before[1].StateText);
        Assert.Equal("Conectada", before[2].StateText);

        _viewModel.Hold = false;
        await _viewModel.RefreshAsync();
        Assert.Equal(["navegador (2)", "1.1.1.1", Printer, "servidor"], Names);
        Assert.Same(before[2], _viewModel.Rows[2]);
        Assert.Equal("Conectada", _viewModel.Rows[2].StateText);
    }

    [Fact]
    public async Task OpenPorts_AreOneEach_WithTheirReach()
    {
        await _viewModel.RefreshAsync();
        _viewModel.Show(ConnectionView.Ports);

        Assert.Equal(["navegador, PID 1, puerto 53, UDP, Solo este equipo", "servidor, PID 2, puerto 5432, TCP, Abierto a la red"], _viewModel.Rows.Select(r => r.ToString()));
        Assert.Equal("2 puertos, 1 abierto a la red", _viewModel.Summary);
    }

    [Fact]
    public async Task RemoteDesktop_TellsWhoAndFromWhere()
    {
        await _viewModel.RefreshAsync();
        _viewModel.Show(ConnectionView.RemoteDesktop);
        Assert.StartsWith("Nadie usa este equipo", _viewModel.EmptyText);

        _windows.Sessions = [new(3, "ana", "PORTATIL", IPAddress.Parse(Printer), true), new(4, "luis", "", null, false)];
        await _viewModel.RefreshAsync();
        Assert.Equal(["ana, desde PORTATIL, 192.168.1.50 · Red local, Conectado", "luis, —, Se fue sin cerrar la sesión"], _viewModel.Rows.Select(r => r.ToString()));
    }

    [Fact]
    public void RemoteAddress_IsReadFromTheThirdByte_AndOnlyInIPv4()
    {
        byte[] value = new byte[24];
        value[0] = 2;
        new byte[] { 192, 168, 1, 50 }.CopyTo(value, 6);
        Assert.Equal(IPAddress.Parse(Printer), RemoteSession.ParseAddress(value));

        value[0] = 23;
        Assert.Null(RemoteSession.ParseAddress(value));
        Assert.Null(RemoteSession.ParseAddress([]));
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    public async Task Windows_ShowsAConnectionOfOurs(string address)
    {
        using var listener = new TcpListener(IPAddress.Parse(address), 0);
        listener.Start();
        var end = (IPEndPoint)listener.LocalEndpoint;
        using var client = new TcpClient(end.AddressFamily);
        await client.ConnectAsync(end);
        using TcpClient accepted = await listener.AcceptTcpClientAsync();

        ConnectionReading reading = new ConnectionReader().Read();
        Connection sent = reading.Connections.Single(c => c.Local.Equals(client.Client.LocalEndPoint));
        Assert.Equal((end, ConnectionState.Connected, Environment.ProcessId), (sent.Remote, sent.State, sent.ProcessId));
        Assert.Contains(reading.Connections, c => c.Local.Equals(end) && c.Remote.Equals(client.Client.LocalEndPoint));
        Assert.Contains(reading.Ports, p => p.Protocol == ConnectionProtocol.Tcp && p.Local.Equals(end) && p.ProcessId == Environment.ProcessId);
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    public void Windows_ShowsAnUdpPortOfOurs(string address)
    {
        using var socket = new UdpClient(new IPEndPoint(IPAddress.Parse(address), 0));

        Assert.Contains(new ConnectionReader().Read().Ports, p => p.Protocol == ConnectionProtocol.Udp && p.Local.Equals(socket.Client.LocalEndPoint) && p.ProcessId == Environment.ProcessId);
    }

    [Fact]
    public void RemoteSessions_CanBeAskedFor() => Assert.All(new ConnectionReader().ReadRemoteSessions(), s => Assert.True(s.Id >= 0));

    private static IPEndPoint End(string address, int port) => new(IPAddress.Parse(address), port);

    private static Connection Link(int process, int local, string remote, int port) => new(End(Mine, local), End(remote, port), ConnectionState.Connected, process);

    private sealed class FakeReader : IConnectionReader
    {
        public IReadOnlyList<Connection> Connections { get; set; } = [];

        public IReadOnlyList<OpenPort> Ports { get; set; } = [];

        public IReadOnlyList<RemoteSession> Sessions { get; set; } = [];

        public ConnectionReading Read() => new(Connections, Ports);

        public IReadOnlyList<RemoteSession> ReadRemoteSessions() => Sessions;
    }

    private sealed class FakeProcesses : IProcessReader
    {
        public ProcessReading Read() => new(TimeSpan.Zero, [Of(1, "navegador"), Of(2, "servidor")]);

        private static ProcessSnapshot Of(int id, string name) => new() { Id = id, StartTime = 1, ImageName = $"{name}.exe", DisplayName = name, Path = $@"C:\{name}.exe" };
    }
}
