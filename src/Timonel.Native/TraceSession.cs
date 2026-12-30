using System.Runtime.InteropServices;

namespace Timonel.Native;

/// <summary>Recibe un aviso. Tiene que ser rápida: con mucha red son miles por segundo, todos desde un mismo hilo.</summary>
/// <param name="id">El número del tipo de aviso.</param>
/// <param name="data">Su contenido.</param>
public delegate void TraceHandler(int id, ReadOnlySpan<byte> data);

/// <summary>Un seguimiento de eventos de Windows en directo, de un solo proveedor.</summary>
/// <remarks>
/// La sesión es de Windows y no de este proceso: si nadie la para, sigue después de que termine. Por eso lleva un nombre fijo, y
/// lo primero al empezar es parar la que pudiera quedar.
/// </remarks>
public sealed unsafe partial class TraceSession : IDisposable
{
    private const uint TracedGuid = 0x20000, RealTime = 0x100, AsRecords = 0x10000000;
    private const uint StopIt = 1, EnableIt = 1;
    private const byte Informational = 4;
    private const ulong InvalidTrace = ulong.MaxValue;

    /// <summary>La función nativa que recibe los avisos es estática, y solo hay un seguimiento.</summary>
    private static TraceHandler? _received;

    private static Guid _provider;

    private readonly string _name;
    private readonly ulong _trace;
    private readonly Thread _thread;
    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private TraceSession(string name, ulong trace)
    {
        _name = name;
        _trace = trace;
        _thread = new Thread(() =>
        {
            ulong handle = trace;
            _ = ProcessTrace(&handle, 1, 0, 0);
            _ended.SetResult();
        })
        { IsBackground = true };
        _thread.Start();
    }

    /// <summary>
    /// Cuándo se deja de seguir. También puede pararla otro: una herramienta de Windows, o el Timonel de otra cuenta al empezar a medir,
    /// porque la sesión es una para todo el equipo.
    /// </summary>
    public Task Ended => _ended.Task;

    /// <summary>Empieza a seguir.</summary>
    /// <param name="name">El nombre de la sesión.</param>
    /// <param name="provider">Quién da los avisos.</param>
    /// <param name="keywords">De qué clases, o cero para todas.</param>
    /// <param name="received">Los recibe.</param>
    /// <returns>El seguimiento, o el código de Windows si no se pudo.</returns>
    public static (TraceSession? Session, uint Error) Start(string name, Guid provider, ulong keywords, TraceHandler received)
    {
        Stop(name);
        (_provider, _received) = (provider, received);
        byte* properties = stackalloc byte[PropertiesSize];
        uint error = StartTrace(out ulong session, name, Describe(properties));
        if (error != 0) return (null, error);

        error = EnableTraceEx2(session, &provider, EnableIt, Informational, keywords, 0, 0, 0);
        if (error == 0)
        {
            fixed (char* text = name)
            {
                var source = new TraceSource { SessionName = text, Mode = RealTime | AsRecords, OnRecord = &OnRecord };
                ulong trace = OpenTrace(&source);
                if (trace != InvalidTrace) return (new TraceSession(name, trace), 0);
                error = (uint)Marshal.GetLastPInvokeError();
            }
        }

        Stop(name);
        return (null, error);
    }

    /// <summary>Para la sesión, sea de quien sea. Si no hay ninguna, no pasa nada.</summary>
    public static void Stop(string name)
    {
        byte* properties = stackalloc byte[PropertiesSize];
        _ = ControlTrace(0, name, Describe(properties), StopIt);
    }

    public void Dispose()
    {
        // Si ya la paró otro, la que hay ahora con ese nombre puede ser la suya.
        if (!Ended.IsCompleted) Stop(_name);
        _ = CloseTrace(_trace);
        _thread.Join(TimeSpan.FromSeconds(5));
        _received = null;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvStdcall)])]
    private static void OnRecord(TraceRecord* record)
    {
        if (record->Provider == _provider) _received?.Invoke(record->Id, new ReadOnlySpan<byte>(record->Data, record->DataLength));
    }

    private const int PropertiesSize = 120 + (64 * sizeof(char));

    /// <summary>EVENT_TRACE_PROPERTIES, con sitio detrás para que Windows copie el nombre.</summary>
    private static byte* Describe(byte* memory)
    {
        new Span<byte>(memory, PropertiesSize).Clear();
        var properties = (TraceProperties*)memory;
        properties->TotalSize = PropertiesSize;
        properties->Clock = 1;
        properties->Flags = TracedGuid;
        properties->BufferKilobytes = 64;
        properties->Mode = RealTime;
        properties->FlushSeconds = 1;
        properties->NameOffset = 120;
        return memory;
    }

    [LibraryImport("advapi32.dll", EntryPoint = "StartTraceW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint StartTrace(out ulong session, string name, byte* properties);

    [LibraryImport("advapi32.dll", EntryPoint = "ControlTraceW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint ControlTrace(ulong session, string name, byte* properties, uint control);

    [LibraryImport("advapi32.dll")]
    private static partial uint EnableTraceEx2(ulong session, Guid* provider, uint control, byte level, ulong anyKeyword, ulong allKeywords, uint timeout, nint parameters);

    [LibraryImport("advapi32.dll", EntryPoint = "OpenTraceW", SetLastError = true)]
    private static partial ulong OpenTrace(TraceSource* source);

    [LibraryImport("advapi32.dll")]
    private static partial uint ProcessTrace(ulong* traces, uint count, nint start, nint end);

    [LibraryImport("advapi32.dll")]
    private static partial uint CloseTrace(ulong trace);

    /// <summary>EVENT_TRACE_PROPERTIES en 64 bits.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 120)]
    private struct TraceProperties
    {
        [FieldOffset(0)] public uint TotalSize;
        [FieldOffset(40)] public uint Clock;
        [FieldOffset(44)] public uint Flags;
        [FieldOffset(48)] public uint BufferKilobytes;
        [FieldOffset(64)] public uint Mode;
        [FieldOffset(68)] public uint FlushSeconds;
        [FieldOffset(116)] public uint NameOffset;
    }

    /// <summary>EVENT_TRACE_LOGFILEW en 64 bits, solo con lo que se usa.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 448)]
    private struct TraceSource
    {
        [FieldOffset(8)] public char* SessionName;
        [FieldOffset(28)] public uint Mode;
        [FieldOffset(424)] public delegate* unmanaged[Stdcall]<TraceRecord*, void> OnRecord;
    }

    /// <summary>EVENT_RECORD en 64 bits, solo con lo que se usa.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 112)]
    private struct TraceRecord
    {
        [FieldOffset(24)] public Guid Provider;
        [FieldOffset(40)] public ushort Id;
        [FieldOffset(86)] public ushort DataLength;
        [FieldOffset(96)] public byte* Data;
    }
}
