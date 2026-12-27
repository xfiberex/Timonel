using System.ComponentModel;
using System.Runtime.InteropServices;
using Timonel.Core.Services;
using static Timonel.Native.ServiceControlManager;

namespace Timonel.Native;

/// <summary>Lee los servicios con los permisos del usuario. Con los derechos que pide, no podría cambiar nada.</summary>
public sealed unsafe class ServiceReader : IServiceReader
{
    private const uint Win32Services = 0x30;
    private const uint Active = 1, All = 3;

    /// <inheritdoc />
    public IReadOnlyList<ServiceEntry> ReadAll()
    {
        using ServiceHandle manager = Open(Connect | Enumerate);
        byte[] buffer = new byte[128 * 1024];
        while (true)
        {
            // Siempre desde el principio: con un búfer más grande sale todo de una vez.
            uint resume = 0;
            fixed (byte* start = buffer)
            {
                if (EnumServicesStatusEx(manager, 0, Win32Services, All, start, (uint)buffer.Length, out uint needed, out uint count, ref resume, null))
                {
                    var services = new List<ServiceEntry>((int)count);
                    foreach (ref readonly Entry entry in new ReadOnlySpan<Entry>(start, (int)count))
                    {
                        services.Add(new ServiceEntry(
                            new string(entry.Name), new string(entry.DisplayName), Translate(entry.Status.Status.State), (int)entry.Status.ProcessId));
                    }

                    return services;
                }

                if (Marshal.GetLastPInvokeError() != MoreData) throw new Win32Exception();
                buffer = new byte[buffer.Length + needed + 4096];
            }
        }
    }

    /// <inheritdoc />
    public ServiceState? ReadState(string name)
    {
        using ServiceHandle manager = Open(Connect);
        using ServiceHandle service = OpenService(manager, name, QueryStatus);
        return service.IsInvalid ? null : ReadState(service);
    }

    /// <inheritdoc />
    public StartMode ReadStartMode(string name)
    {
        using ServiceHandle manager = Open(Connect);
        using ServiceHandle service = OpenService(manager, name, QueryConfig);
        if (service.IsInvalid) return StartMode.Unknown;

        _ = QueryServiceConfig(service, null, 0, out uint size);
        byte[] buffer = new byte[size];
        fixed (byte* start = buffer)
        {
            if (size == 0 || !QueryServiceConfig(service, start, size, out _)) return StartMode.Unknown;

            // QUERY_SERVICE_CONFIG empieza por el tipo de servicio y, detrás, el de arranque.
            return ((uint*)start)[1] switch
            {
                2 => IsDelayed(service) ? StartMode.AutomaticDelayed : StartMode.Automatic,
                3 => StartMode.Manual,
                4 => StartMode.Disabled,
                _ => StartMode.Unknown,
            };
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> ReadRunningDependents(string name)
    {
        using ServiceHandle manager = Open(Connect);
        using ServiceHandle service = OpenService(manager, name, EnumerateDependents);
        if (service.IsInvalid) return [];

        _ = EnumDependentServices(service, Active, null, 0, out uint size, out _);
        if (size == 0) return [];

        byte[] buffer = new byte[size];
        fixed (byte* start = buffer)
        {
            if (!EnumDependentServices(service, Active, start, size, out _, out uint count)) return [];

            var names = new List<string>((int)count);
            foreach (ref readonly Dependent dependent in new ReadOnlySpan<Dependent>(start, (int)count)) names.Add(new string(dependent.DisplayName));
            return names;
        }
    }

    internal static ServiceState? ReadState(ServiceHandle service)
    {
        StatusProcess status;
        return QueryServiceStatusEx(service, 0, &status, (uint)sizeof(StatusProcess), out _) ? Translate(status.Status.State) : null;
    }

    private static bool IsDelayed(ServiceHandle service)
    {
        int delayed = 0;
        return QueryServiceConfig2(service, DelayedAutoStart, &delayed, sizeof(int), out _) && delayed != 0;
    }

    private static ServiceState Translate(uint state) => state switch
    {
        1 => ServiceState.Stopped,
        4 => ServiceState.Running,
        _ => ServiceState.Changing,
    };
}
