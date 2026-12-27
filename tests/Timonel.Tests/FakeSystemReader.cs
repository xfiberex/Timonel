using Timonel.Core.Monitoring;

namespace Timonel.Tests;

internal sealed class FakeSystemReader : ISystemReader
{
    private const ulong Gb = 1024ul * 1024 * 1024;

    public SystemReading Next { get; set; } = new()
    {
        Timestamp = TimeSpan.Zero,
        Cpu = default,
        Memory = new Capacity(8 * Gb, 2 * Gb),
        SystemDriveName = "C:",
        SystemDrive = new Capacity(100 * Gb, 10 * Gb),
        ProcessCount = 200,
    };

    public Exception? Error { get; set; }

    public SystemReading Read() => Error is null ? Next : throw Error;
}
