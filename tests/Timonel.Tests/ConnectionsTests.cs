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
    private readonly FakeMeter _meter = new();
    private readonly ManualTime _time = new();
    private readonly ConnectionsViewModel _viewModel;

    public ConnectionsTests()
    {
        _viewModel = new ConnectionsViewModel(_windows, new ProcessMonitor(_processes, 4), _meter, _time, CultureInfo.GetCultureInfo("es-ES"));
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
        Assert.Equal($"{Web}, dentro de navegador, puerto 443, Internet, Saliente, Conectada", _viewModel.Rows[1].ToString());
        Assert.Equal(["navegador (2), desplegado, Internet, Red local", "servidor (2), plegado, Internet, Red local"], [_viewModel.Rows[0].ToString(), _viewModel.Rows[3].ToString()]);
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

    // ── Consumo ────────────────────────────────────────────────────────────
    [Fact]
    public async Task Measuring_CountsEachConnectionAndProgram_BusiestFirst()
    {
        await StartAsync();
        Sample(1, false, 50001, Web, 443, 2_000_000);
        Sample(2, true, 50003, Web, 443, 6_000_000);
        Sample(2, false, 50003, Web, 443, 1_000_000);
        await PassAsync(2);

        Assert.Equal(["servidor (2)", "navegador (2)"], Names);
        Assert.Equal(("488 KB/s", "2,9 MB/s", "6,7 MB"), Usage(0));
        Assert.StartsWith("Recibe 1,4 MB/s, envía 2,9 MB/s; 8,6 MB desde las ", _viewModel.Summary);

        // Sin más tráfico, la velocidad baja a cero y el total se queda.
        await PassAsync(2);
        Assert.Equal(("0 B/s", "0 B/s", "6,7 MB"), Usage(0));

        _viewModel.SetExpanded(_viewModel.Rows[0], true);
        Assert.Equal([Web, Printer], [.. Names.Skip(1).Take(2)]);
        Assert.EndsWith("recibe 0 B/s, envía 0 B/s, 6,7 MB en total", _viewModel.Rows[1].ToString());
    }

    /// <summary>En lo recibido, Windows puede llamar origen a cualquiera de los dos lados.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Received_GoesToItsConnection_WhicheverSideIsCalledSource(bool isReversed)
    {
        await StartAsync();
        (IPEndPoint here, IPEndPoint there) = (End(Mine, 50001), End(Web, 443));
        _meter.Samples.Add(new TrafficSample(ConnectionProtocol.Tcp, 1, false, isReversed ? here : there, isReversed ? there : here, 1024));
        await PassAsync(1);
        _viewModel.Search = Web;

        Assert.Equal(("1 KB/s", "0 B/s", "1 KB"), Usage(0));
        Assert.Equal(["navegador", "servidor"], [.. _viewModel.Rows.Where(r => !r.IsChild).Select(r => r.Name)]);
    }

    [Fact]
    public async Task Received_WithoutAProcess_BelongsToWhoeverHasTheConnection()
    {
        await StartAsync();
        _meter.Samples.Add(new TrafficSample(ConnectionProtocol.Tcp, -1, false, End(Web, 443), End(Mine, 50003), 1024));
        await PassAsync(1);

        Assert.Equal("servidor (2)", _viewModel.Rows[0].Name);
    }

    [Fact]
    public async Task ClosedConnections_StillCountForTheirProgram()
    {
        await StartAsync();
        Sample(1, false, 50001, Web, 443, 1024 * 1024);
        await PassAsync(1);
        _windows.Connections = [];
        for (int i = 0; i < 3; i++) await PassAsync(40);

        ConnectionRow row = Assert.Single(_viewModel.Rows);
        Assert.Equal(("navegador", "1,0 MB", false), (row.Name, row.TotalText, row.CanExpand));
    }

    /// <summary>Minimizada, la lista no se toca, pero lo medido se recoge mientras aún se sabe de quién es.</summary>
    [Fact]
    public async Task Minimised_WhatIsMeasuredIsCollected_AndKeepsItsProgram()
    {
        await StartAsync();
        ConnectionRow[] rows = [.. _viewModel.Rows];
        for (int i = 0; i < 100; i++)
        {
            Sample(2, true, 50003, Web, 443, 1024);
            _time.Advance(TimeSpan.FromSeconds(10));
            await _viewModel.CollectAsync();
            Assert.Empty(_meter.Samples);
        }

        // Lo último que envió, y se cerró antes de la siguiente lectura. Después, su número es de otro.
        Sample(2, true, 50003, Web, 443, 1024);
        _processes.Processes = [FakeProcesses.Of(1, "navegador")];
        await _viewModel.CollectAsync();
        _processes.Processes = [FakeProcesses.Of(1, "navegador"), FakeProcesses.Of(2, "otro")];
        await _viewModel.CollectAsync();
        Assert.Equal(rows, _viewModel.Rows);

        _windows.Connections = [];
        await PassAsync(1);
        Assert.Equal(("servidor", "101 KB"), (_viewModel.Rows[0].Name, _viewModel.Rows[0].TotalText));
        Assert.DoesNotContain(_viewModel.Rows, r => r.Name.StartsWith("PID", StringComparison.Ordinal) || r.Name == "otro");
    }

    [Fact]
    public async Task NotMeasuring_ThereIsNothingToCollect()
    {
        int before = _processes.Reads;
        await _viewModel.CollectAsync();
        Assert.Equal(before, _processes.Reads);
    }

    [Fact]
    public async Task Udp_AppearsOnlyWhileMeasuring()
    {
        await StartAsync();
        _windows.Ports = [new(ConnectionProtocol.Udp, End("0.0.0.0", 61000), 1)];
        _meter.Samples.Add(new TrafficSample(ConnectionProtocol.Udp, 1, true, End(Mine, 61000), End("1.1.1.1", 443), 1500));
        _meter.Samples.Add(new TrafficSample(ConnectionProtocol.Udp, 1, false, End("1.1.1.1", 443), End(Mine, 61000), 3000));
        await PassAsync(1);
        _viewModel.Search = "1.1.1.1";

        ConnectionRow row = Assert.Single(_viewModel.Rows);
        Assert.Equal(("navegador", "1.1.1.1 · UDP", "443"), (row.Name, row.Detail, row.PortText));
        Assert.Equal(("3 KB/s", "1 KB/s", "4 KB"), Usage(0));
    }

    [Fact]
    public async Task Filter_AlsoAppliesToTheUsage()
    {
        await StartAsync();
        Sample(1, false, 50001, Web, 443, 1024);
        Sample(1, true, 50002, Printer, 9100, 4096);
        await PassAsync(1);
        Assert.Equal("5 KB", _viewModel.Rows[0].TotalText);

        _viewModel.FilterIndex = (int)ConnectionFilter.LocalNetwork;
        Assert.Equal("4 KB", _viewModel.Rows[0].TotalText);
    }

    [Fact]
    public async Task Rows_ThatMoveWithTheUsage_AreStillTheSame()
    {
        await StartAsync();
        ConnectionRow browser = _viewModel.Rows[0];
        Sample(2, false, 50003, Web, 443, 5000);
        await PassAsync(1);

        Assert.Equal("servidor (2)", _viewModel.Rows[0].Name);
        Assert.Same(browser, _viewModel.Rows[1]);
    }

    [Theory]
    [InlineData(MeterStart.Denied, "No diste permiso")]
    [InlineData(MeterStart.NotAdministrator, "tiene que ser de administrador")]
    [InlineData(MeterStart.Failed, "Windows no dejó medir")]
    public async Task WithoutPermission_ItSaysWhy_AndNothingChanges(MeterStart start, string expected)
    {
        _meter.Start = start;
        await StartAsync();

        Assert.Contains(expected, _viewModel.MeterError);
        Assert.False(_viewModel.IsMeasuring);
        Assert.Equal((0, ""), (_viewModel.Columns.Rate, _viewModel.Rows[0].TotalText));
    }

    [Fact]
    public async Task Stopping_KeepsTheTotals_AndLeavingForgetsThem()
    {
        await StartAsync();
        Sample(1, false, 50001, Web, 443, 1024);
        await PassAsync(1);
        _viewModel.StopMeasuring();
        Assert.False(_meter.IsRunning);
        Assert.Equal(("0 B/s", "0 B/s", "1 KB"), Usage(0));
        Assert.EndsWith("sin medir ya", _viewModel.Summary);

        _viewModel.Leave();
        await _viewModel.RefreshAsync();
        Assert.Equal((0, ""), (_viewModel.Columns.Rate, _viewModel.Rows[0].TotalText));
    }

    [Fact]
    public async Task Leaving_WhileWindowsAsks_DoesNotLeaveItMeasuring()
    {
        await _viewModel.RefreshAsync();
        _meter.Answer = new TaskCompletionSource();
        Task starting = _viewModel.StartMeasuringAsync();
        Assert.True(_viewModel.IsStarting);
        _viewModel.Leave();
        _meter.Answer.SetResult();
        await starting;

        Assert.False(_meter.IsRunning);
        Assert.False(_viewModel.IsMeasuring);
    }

    [Fact]
    public async Task WhenItIsCutOff_ItSaysSo_AndKeepsWhatItHad()
    {
        await StartAsync();
        Sample(1, false, 50001, Web, 443, 1024);
        _meter.IsRunning = false;
        await PassAsync(1);

        Assert.StartsWith("La medición se ha cortado", _viewModel.MeterError);
        Assert.False(_viewModel.IsMeasuring);
        Assert.Equal("1 KB", _viewModel.Rows[0].TotalText);
    }

    /// <summary>La lista mide 412 en la ventana más estrecha. De ahí, 92 son márgenes, icono y separaciones, y diez letras piden unos 76.</summary>
    [Theory]
    [InlineData(ConnectionView.Connections, false, 1)]
    [InlineData(ConnectionView.Connections, true, 1)]
    [InlineData(ConnectionView.Ports, false, 1)]
    [InlineData(ConnectionView.RemoteDesktop, false, 1)]
    [InlineData(ConnectionView.Connections, false, 2)]
    [InlineData(ConnectionView.Connections, true, 2)]
    [InlineData(ConnectionView.Ports, false, 2)]
    [InlineData(ConnectionView.RemoteDesktop, false, 2)]
    public async Task Name_KeepsItsRoom_WhateverTheWidth(ConnectionView view, bool isMeasuring, double scale)
    {
        if (isMeasuring) await StartAsync();
        _viewModel.Show(view);
        ConnectionColumns columns = _viewModel.Columns;
        columns.Scale = scale;
        for (double width = 412 * scale; width <= 1600 * scale; width++)
        {
            columns.Fit(width);
            double name = width - 92 - columns.Detail - columns.Port - columns.Protocol - columns.Place - columns.Direction - columns.State - (2 * columns.Rate) - columns.Total;
            Assert.True(name >= 76 * scale, $"Con {width} al nombre le quedan {name}.");
        }
    }

    private async Task StartAsync()
    {
        await _viewModel.RefreshAsync();
        await _viewModel.StartMeasuringAsync();
    }

    private Task PassAsync(int seconds)
    {
        _time.Advance(TimeSpan.FromSeconds(seconds));
        return _viewModel.RefreshAsync();
    }

    private void Sample(int process, bool isSent, int local, string remote, int port, long bytes)
    {
        (IPEndPoint here, IPEndPoint there) = (End(Mine, local), End(remote, port));
        _meter.Samples.Add(new TrafficSample(ConnectionProtocol.Tcp, process, isSent, isSent ? here : there, isSent ? there : here, bytes));
    }

    private (string, string, string) Usage(int row) => (_viewModel.Rows[row].ReceivedText, _viewModel.Rows[row].SentText, _viewModel.Rows[row].TotalText);

    private sealed class FakeMeter : ITrafficMeter
    {
        public MeterStart Start { get; set; } = MeterStart.Started;

        public TaskCompletionSource? Answer { get; set; }

        public List<TrafficSample> Samples { get; } = [];

        public bool IsRunning { get; set; }

        public async Task<MeterStart> StartAsync()
        {
            if (Answer is not null) await Answer.Task;
            IsRunning = Start == MeterStart.Started;
            return Start;
        }

        public void Stop() => IsRunning = false;

        public IReadOnlyList<TrafficSample> Take()
        {
            TrafficSample[] taken = [.. Samples];
            Samples.Clear();
            return taken;
        }
    }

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
        public IReadOnlyList<ProcessSnapshot> Processes { get; set; } = [Of(1, "navegador"), Of(2, "servidor")];

        public int Reads { get; private set; }

        public ProcessReading Read()
        {
            Reads++;
            return new(TimeSpan.Zero, Processes);
        }

        public static ProcessSnapshot Of(int id, string name) => new() { Id = id, StartTime = 1, ImageName = $"{name}.exe", DisplayName = name, Path = $@"C:\{name}.exe" };
    }

    private sealed class ManualTime : TimeProvider
    {
        private long _now;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override long GetTimestamp() => _now;

        public override DateTimeOffset GetUtcNow() => new DateTimeOffset(2026, 12, 27, 12, 0, 0, TimeSpan.Zero).AddTicks(_now);

        public void Advance(TimeSpan time) => _now += time.Ticks;
    }
}
