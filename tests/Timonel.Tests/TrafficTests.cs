using System.Collections.Concurrent;
using System.Diagnostics.Tracing;
using System.IO.Pipes;
using System.Net;
using Timonel.Core.Connections;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>El seguimiento de Windows y el proceso que mide. El proveedor de verdad exige ser administrador, y aquí no se es.</summary>
public sealed class TrafficTests
{
    private const uint AccessDenied = 5;
    private const string CannotTrace = "La cuenta no está en «Usuarios del registro de rendimiento».";

    /// <summary>Con cualquier otro error, la prueba se ejecuta y falla.</summary>
    public static bool CanTrace
    {
        get
        {
            using var source = new FakeKernel();
            (TraceSession? session, uint error) = TraceSession.Start($"Timonel-Prueba-{Guid.NewGuid():N}", source.Guid, 0, (_, _) => { });
            session?.Dispose();
            return error != AccessDenied;
        }
    }

    [Fact]
    public void Notice_IsUnderstood_InIPv4()
    {
        // PID 1234, 1500 bytes, a 93.184.216.34:443 desde 192.168.1.10:50001, y lo que Windows ponga detrás.
        byte[] data = [0xD2, 4, 0, 0, 0xDC, 5, 0, 0, 93, 184, 216, 34, 192, 168, 1, 10, 1, 0xBB, 0xC3, 0x51, 9, 9, 9, 9];

        var expected = new TrafficSample(ConnectionProtocol.Tcp, 1234, true, IPEndPoint.Parse("192.168.1.10:50001"), IPEndPoint.Parse("93.184.216.34:443"), 1500);
        Assert.Equal(expected, NetworkTrace.Parse(10, data));
        Assert.Equal(expected with { IsSent = false }, NetworkTrace.Parse(11, data));
        Assert.Equal(expected with { Protocol = ConnectionProtocol.Udp }, NetworkTrace.Parse(42, data));
        Assert.Equal(expected with { Protocol = ConnectionProtocol.Udp, IsSent = false }, NetworkTrace.Parse(43, data));
    }

    [Fact]
    public void Notice_IsUnderstood_InIPv6()
    {
        byte[] data = [1, 0, 0, 0, 2, 0, 0, 0, .. IPAddress.Parse("2606:4700::1111").GetAddressBytes(), .. IPAddress.Parse("fe80::5").GetAddressBytes(), 1, 0xBB, 0xC3, 0x51];

        TrafficSample sample = NetworkTrace.Parse(27, data)!;
        Assert.Equal(("[fe80::5]:50001", "[2606:4700::1111]:443", 2), (sample.Source.ToString(), sample.Destination.ToString(), sample.Bytes));
        Assert.Equal(ConnectionProtocol.Udp, NetworkTrace.Parse(58, data)!.Protocol);
    }

    [Theory]
    [InlineData(12, 24)]
    [InlineData(10, 19)]
    [InlineData(26, 43)]
    [InlineData(10, 0)]
    public void Notice_OfAnotherKindOrCutShort_IsIgnored(int id, int length) => Assert.Null(NetworkTrace.Parse(id, new byte[length]));

    /// <summary>
    /// De punta a punta con Windows: una sesión en directo y un proveedor de la prueba que emite el mismo formato.
    /// </summary>
    [FactWhen(typeof(TrafficTests), nameof(CanTrace), CannotTrace)]
    public void Session_DeliversTheNotices_AndIsGoneWhenItEnds()
    {
        using var source = new FakeKernel();
        var received = new ConcurrentQueue<TrafficSample>();
        string name = $"Timonel-Prueba-{Guid.NewGuid():N}";
        (TraceSession? session, uint error) = TraceSession.Start(name, source.Guid, 0, (id, data) =>
        {
            if (NetworkTrace.Parse(id, data) is { } sample) received.Enqueue(sample);
        });
        Assert.True(session is not null, $"Windows no deja empezar: error {error}.");
        using (session)
        {
            Assert.True(SpinWait.SpinUntil(source.IsEnabled, TimeSpan.FromSeconds(10)), "Windows no enciende el proveedor.");
            for (uint i = 1; i <= 100; i++) source.Sent(77, i, 0x0100007F, 0x0200007F, 0xBB01, 0x51C3);
            Assert.True(SpinWait.SpinUntil(() => received.Count == 100, TimeSpan.FromSeconds(10)), $"Llegan {received.Count} de 100.");
        }

        Assert.Equal(5050, received.Sum(r => r.Bytes));
        Assert.All(received, r => Assert.Equal((77, "127.0.0.2:50001", "127.0.0.1:443"), (r.ProcessId, r.Source.ToString(), r.Destination.ToString())));
        Assert.True(SpinWait.SpinUntil(() => !source.IsEnabled(), TimeSpan.FromSeconds(10)), "La sesión sigue después de parar.");
    }

    /// <summary>La sesión es de todo el equipo: la puede parar una herramienta, u otra cuenta al empezar a medir.</summary>
    [FactWhen(typeof(TrafficTests), nameof(CanTrace), CannotTrace)]
    public async Task Session_StoppedBySomeoneElse_SaysSo_AndLeavesTheirsAlone()
    {
        using var source = new FakeKernel();
        string name = $"Timonel-Prueba-{Guid.NewGuid():N}";
        (TraceSession? mine, uint error) = TraceSession.Start(name, source.Guid, 0, (_, _) => { });
        Assert.True(mine is not null, $"Windows no deja empezar: error {error}.");
        Assert.False(mine.Ended.IsCompleted);
        (TraceSession? theirs, _) = TraceSession.Start(name, source.Guid, 0, (_, _) => { });
        using (theirs)
        {
            await mine.Ended.WaitAsync(TimeSpan.FromSeconds(10));
            mine.Dispose();
            await Task.Delay(1000);
            Assert.False(theirs!.Ended.IsCompleted, "Al soltar la suya, se lleva la del otro.");
        }
    }

    [Theory]
    [InlineData]
    [InlineData("otra")]
    [InlineData("timonel-0123")]
    [InlineData(@"timonel-0123456789abcdef0123456789abcdef\x")]
    [InlineData("timonel-0123456789abcdef0123456789abcdef", "algo")]
    public async Task Worker_RejectsAnythingButAPipe(params string[] arguments)
    {
        Assert.Null(MeterCommand.Parse([MeterCommand.Switch, .. arguments]));
        Assert.Equal(10, await MeterWorker.RunAsync([MeterCommand.Switch, .. arguments]));
    }

    [Fact]
    public void Command_SurvivesTheTrip()
    {
        string pipe = MeterCommand.NewPipe();

        Assert.Equal(pipe, MeterCommand.Parse(MeterCommand.ToArguments(pipe)));
    }

    [Fact]
    public async Task Meter_CollectsWhatItIsTold_UntilStopped()
    {
        var gone = new TaskCompletionSource();
        var meter = new TrafficMeter(arguments =>
        {
            _ = TellAsync(arguments[1], gone,
                """{"Flows":[]}""",
                """{"Flows":[{"Protocol":0,"ProcessId":7,"IsSent":true,"Source":"10.0.0.1:5","Destination":"[::1]:80","Bytes":10},{"Protocol":1,"ProcessId":7,"IsSent":false,"Source":"no","Destination":"","Bytes":1}]}""",
                """{"Flows":[{"Protocol":0,"ProcessId":7,"IsSent":true,"Source":"10.0.0.1:5","Destination":"[::1]:80","Bytes":32}]}""");
            return Task.Delay(Timeout.Infinite);
        });

        Assert.Equal(MeterStart.Started, await meter.StartAsync());
        long bytes = 0;
        Assert.True(SpinWait.SpinUntil(() => (bytes += meter.Take().Sum(s => s.Bytes)) == 42, TimeSpan.FromSeconds(5)), $"Llegan {bytes}.");
        Assert.True(meter.IsRunning);

        // Al parar, el otro lado se entera: es lo que lo hace terminar.
        meter.Stop();
        Assert.False(meter.IsRunning);
        await gone.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    /// <summary>Con la interfaz ocupada, lo medido sigue llegando: no se lee en su hilo.</summary>
    [Fact]
    public async Task Meter_ListensOutsideTheThreadThatStartsIt()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var meter = new TrafficMeter(async arguments =>
        {
            await using var pipe = new NamedPipeClientStream(".", arguments[1], PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(5000);
            await pipe.WriteAsync("""{"Flows":[]}"""u8.ToArray().Append((byte)'\n').ToArray());
            await started.Task;
            await pipe.WriteAsync("""{"Flows":[{"Protocol":0,"ProcessId":7,"IsSent":true,"Source":"10.0.0.1:5","Destination":"[::1]:80","Bytes":42}]}"""u8.ToArray().Append((byte)'\n').ToArray());
            _ = await pipe.ReadAsync(new byte[1]);
        });
        SynchronizationContext? before = SynchronizationContext.Current;
        var thread = new BusyThread();
        SynchronizationContext.SetSynchronizationContext(thread);
        try
        {
            Task<MeterStart> starting = meter.StartAsync();
            Assert.True(SpinWait.SpinUntil(() => thread.RunPending() && starting.IsCompleted, TimeSpan.FromSeconds(10)), "No empieza.");
            Assert.Equal(MeterStart.Started, await starting);

            // Desde aquí, nadie atiende lo que se le pida a ese hilo.
            started.SetResult();
            Assert.True(SpinWait.SpinUntil(() => meter.Take().Sum(s => s.Bytes) == 42, TimeSpan.FromSeconds(5)), "Espera al hilo que lo empezó.");
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
            meter.Stop();
        }
    }

    [Fact]
    public async Task Meter_ThatEndsWithoutTelling_HasFailed()
    {
        Assert.Equal(MeterStart.Failed, await new TrafficMeter(_ => Task.CompletedTask).StartAsync());
        Assert.Equal(MeterStart.NotAdministrator, await new TrafficMeter(_ => throw new InvalidOperationException(), isAvailable: false).StartAsync());
        Assert.Equal(MeterStart.Denied, await new TrafficMeter(_ => throw new System.ComponentModel.Win32Exception(1223)).StartAsync());
    }

    /// <summary>Un hilo como el de la interfaz: lo que se le pide espera a que lo atienda.</summary>
    private sealed class BusyThread : SynchronizationContext
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<Action> _pending = [];

        public override void Post(SendOrPostCallback callback, object? state) => _pending.Enqueue(() => callback(state));

        public bool RunPending()
        {
            while (_pending.TryDequeue(out Action? action)) action();
            return true;
        }
    }

    /// <summary>El proceso que mide, visto desde fuera: cuenta los segundos hasta que le cierran la tubería.</summary>
    private static async Task TellAsync(string name, TaskCompletionSource gone, params string[] lines)
    {
        await using var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(5000);
        foreach (string line in lines) await pipe.WriteAsync(System.Text.Encoding.UTF8.GetBytes(line + "\n"));
        _ = await pipe.ReadAsync(new byte[1]);
        gone.SetResult();
    }

    [EventSource(Name = "Timonel-Prueba-Red")]
    private sealed class FakeKernel : EventSource
    {
        /// <summary>Con el número y los campos del aviso de verdad, y los puertos ya en orden de red.</summary>
        [Event(10, Level = EventLevel.Informational)]
        public void Sent(int processId, uint size, uint destination, uint source, ushort destinationPort, ushort sourcePort) =>
            WriteEvent(10, processId, size, destination, source, destinationPort, sourcePort);
    }
}
