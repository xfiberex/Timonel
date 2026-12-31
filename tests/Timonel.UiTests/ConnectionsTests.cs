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
    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-traffic").FullName;
    private readonly AppSession _session;

    public ConnectionsTests()
    {
        _listener.Start();
        _client.Connect((IPEndPoint)_listener.LocalEndpoint);
        _session = new AppSession(traffic: WriteMeter());
        _session.Open("connections");
    }

    private int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    private AutomationElement[] Rows => _session.Find("ConnectionList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));

    public void Dispose()
    {
        _session.Dispose();
        _client.Dispose();
        _listener.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// Un proceso que habla como el que mide, y cuenta 1 MB por segundo de la conexión de la prueba. Deja un archivo mientras vive.
    /// </summary>
    private string WriteMeter()
    {
        string script = Path.Combine(_folder, "medidor.ps1"), launcher = Path.Combine(_folder, "medidor.cmd");
        File.WriteAllText(script, $$"""
            $pipe = New-Object IO.Pipes.NamedPipeClientStream(".", $args[1], "InOut", "Asynchronous")
            $pipe.Connect(10000)
            $writer = New-Object IO.StreamWriter($pipe)
            $writer.AutoFlush = $true
            Set-Content "{{Alive}}" "" -NoNewline
            try {
                $writer.WriteLine('{"Flows":[]}')
                $gone = $pipe.ReadAsync((New-Object byte[] 1), 0, 1)
                while (-not $gone.Wait(1000)) {
                    $writer.WriteLine('{"Flows":[{"Protocol":0,"ProcessId":{{Environment.ProcessId}},"IsSent":true,"Source":"{{_client.Client.LocalEndPoint}}","Destination":"{{_client.Client.RemoteEndPoint}}","Bytes":1048576}]}')
                }
            } catch { } finally { Remove-Item "{{Alive}}" }
            """);
        File.WriteAllText(launcher, $"@powershell -NoProfile -ExecutionPolicy Bypass -File \"{script}\" %*");
        return launcher;
    }

    private string Alive => Path.Combine(_folder, "vivo");

    [Fact]
    public void Measuring_ShowsTheUsage_AndEndsWhenLeaving()
    {
        _session.Find("Filter").AsComboBox().Select(3);
        AppSession.Until(() => Rows.Length > 0, "No sale ninguna conexión.");
        _session.Find("Measure").Focus();
        _session.Find("Measure").AsButton().Invoke();
        AppSession.Until(() => _session.Find("Measure").Name == "Parar", "No empieza a medir.");

        // Al desactivarse mientras arranca, el foco pasaba a la lista, que entonces ya no se ordenaba por consumo.
        Assert.True(_session.Find("Measure").Properties.HasKeyboardFocus.Value, "El botón pierde el foco.");
        AppSession.Until(() => Rows[0].Name.Contains("MB en total"), "No enseña el consumo, o no pone delante a quien más gasta.");
        AppSession.Until(() => _session.Find("Summary").Name.StartsWith("Recibe 0 B/s, envía 1,", StringComparison.Ordinal), "No enseña la suma.");
        Assert.True(File.Exists(Alive));

        _session.Open("home");
        AppSession.Until(() => !File.Exists(Alive), "El que mide sigue vivo al salir de la sección.");
        _session.Open("connections");
        AppSession.Until(() => _session.Find("Measure").Name == "Medir consumo" && !_session.HasText("en total"), "Al volver no empieza de cero.");
    }

    [Fact]
    public void ClosingTheApp_EndsTheMeasuring()
    {
        _session.Find("Measure").AsButton().Invoke();
        AppSession.Until(() => File.Exists(Alive) && _session.Find("Measure").Name == "Parar", "No empieza a medir.");

        // De golpe: el que mide tiene que enterarse aunque la app no se despida.
        _session.Process.Kill();
        AppSession.Until(() => !File.Exists(Alive), "El que mide se queda huérfano.");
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

/// <summary>El proceso que mide de verdad, pero sin permiso: Windows no le deja, y hay que decirlo.</summary>
public sealed class MeterTests : IDisposable
{
    private readonly AppSession _session = new();

    public void Dispose() => _session.Dispose();

    public static bool IsNotAdministrator => !Environment.IsPrivilegedProcess;

    [FactWhen(typeof(MeterTests), nameof(IsNotAdministrator), "Las pruebas corren como administrador, y entonces Windows sí deja medir.")]
    public void WithoutPermission_ItIsExplained()
    {
        _session.Open("connections");
        _session.Find("Measure").AsButton().Invoke();
        AppSession.Until(() => _session.HasText("Windows no dejó medir el consumo"), "No explica por qué no mide.");
        Assert.Equal("Medir consumo", _session.Find("Measure").Name);
    }
}
