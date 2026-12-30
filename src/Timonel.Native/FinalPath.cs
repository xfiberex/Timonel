using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Timonel.Native;

/// <summary>Dónde está de verdad un archivo ya abierto, sin los enlaces por los que se llegó a él.</summary>
public static unsafe partial class FinalPath
{
    private const string Prefix = @"\\?\", UncPrefix = @"\\?\UNC\";

    /// <summary>La ruta, o <c>null</c> si Windows no la sabe. Mientras el archivo siga abierto, ninguna de sus carpetas se puede renombrar.</summary>
    public static string? Of(SafeFileHandle file)
    {
        char[] buffer = new char[short.MaxValue];
        fixed (char* start = buffer)
        {
            uint length = GetFinalPathNameByHandle(file, start, (uint)buffer.Length, 0);
            if (length == 0 || length >= buffer.Length) return null;

            // Al abrir un programa, Windows no entiende la forma larga.
            string path = new(start, 0, (int)length);
            return path.StartsWith(UncPrefix, StringComparison.Ordinal) ? string.Concat(@"\\", path.AsSpan(UncPrefix.Length))
                : path.StartsWith(Prefix, StringComparison.Ordinal) ? path[Prefix.Length..]
                : path;
        }
    }

    [LibraryImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", SetLastError = true)]
    private static partial uint GetFinalPathNameByHandle(SafeFileHandle file, char* path, uint size, uint flags);
}
