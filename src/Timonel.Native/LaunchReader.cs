using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Timonel.Core.Processes;

namespace Timonel.Native;

/// <summary>
/// Lee la línea de comandos y la carpeta de trabajo de otro proceso. Windows solo ofrece la primera; la carpeta hay que
/// leerla de la memoria del proceso, y en los de otro usuario o elevados no se puede.
/// </summary>
public sealed unsafe partial class LaunchReader : ILaunchReader
{
    private const uint QueryLimitedInformation = 0x1000;
    private const uint QueryInformation = 0x0400;
    private const uint ReadMemory = 0x0010;
    private const int BasicInformation = 0;
    private const int CommandLineInformation = 60;

    // Desplazamientos de 64 bits, iguales en x64 y ARM64: PEB.ProcessParameters y, dentro, CurrentDirectory.DosPath.
    private const int ParametersOffset = 0x20;
    private const int FolderOffset = 0x38;

    /// <inheritdoc />
    public LaunchDetails Read(int processId) => new(ReadArguments(processId), ReadFolder(processId));

    private static string[] ReadArguments(int processId)
    {
        using SafeProcessHandle handle = OpenProcess(QueryLimitedInformation, false, processId);
        if (handle.IsInvalid) return [];

        _ = NtQueryInformationProcess(handle, CommandLineInformation, null, 0, out uint size);
        if (size == 0) return [];

        byte[] buffer = new byte[size];
        fixed (byte* start = buffer)
        {
            if (NtQueryInformationProcess(handle, CommandLineInformation, start, size, out _) < 0) return [];

            var line = (UnicodeString*)start;
            return line->Length == 0 ? [] : Split(new string(line->Buffer, 0, line->Length / 2));
        }
    }

    /// <summary>Con las mismas reglas de comillas que usa Windows.</summary>
    private static string[] Split(string line)
    {
        char** arguments = CommandLineToArgv(line, out int count);
        if (arguments is null) return [];

        try
        {
            string[] result = new string[count];
            for (int i = 0; i < count; i++) result[i] = new string(arguments[i]);
            return result;
        }
        finally
        {
            _ = LocalFree(arguments);
        }
    }

    private static string? ReadFolder(int processId)
    {
        using SafeProcessHandle handle = OpenProcess(QueryInformation | ReadMemory, false, processId);
        if (handle.IsInvalid) return null;

        ProcessBasicInformation basic;
        if (NtQueryInformationProcess(handle, BasicInformation, &basic, (uint)sizeof(ProcessBasicInformation), out _) < 0) return null;

        nint parameters;
        UnicodeString folder;
        if (!ReadProcessMemory(handle, basic.PebBaseAddress + ParametersOffset, &parameters, (nuint)sizeof(nint), out _)
            || !ReadProcessMemory(handle, parameters + FolderOffset, &folder, (nuint)sizeof(UnicodeString), out _)
            || folder.Length < sizeof(char))
        {
            return null;
        }

        // Lo que se pide sale del búfer y no de lo que dice el otro proceso: con un número impar se escribiría un byte de más.
        char[] text = new char[folder.Length / sizeof(char)];
        fixed (char* target = text)
        {
            return ReadProcessMemory(handle, (nint)folder.Buffer, target, (nuint)(text.Length * sizeof(char)), out _) ? new string(text) : null;
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial SafeProcessHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int id);

    [LibraryImport("ntdll.dll")]
    private static partial int NtQueryInformationProcess(SafeProcessHandle process, int infoClass, void* buffer, uint length, out uint needed);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ReadProcessMemory(SafeProcessHandle process, nint address, void* buffer, nuint size, out nuint read);

    [LibraryImport("shell32.dll", EntryPoint = "CommandLineToArgvW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial char** CommandLineToArgv(string line, out int count);

    [LibraryImport("kernel32.dll")]
    private static partial nint LocalFree(void* memory);

    [StructLayout(LayoutKind.Sequential)]
    private struct UnicodeString
    {
        public ushort Length;
        public ushort MaximumLength;
        public char* Buffer;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessBasicInformation
    {
        public nint ExitStatus;
        public nint PebBaseAddress;
        public nuint AffinityMask;
        public nint BasePriority;
        public nint UniqueProcessId;
        public nint InheritedFromUniqueProcessId;
    }
}
