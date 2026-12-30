using System.Runtime.InteropServices;
using Timonel.Core.Cleanup;

namespace Timonel.Native;

/// <summary>La papelera de Windows.</summary>
/// <param name="ownerWindow">La ventana de la app, por si Windows tiene que avisar de que algo no cabe en la papelera.</param>
public sealed unsafe partial class RecycleBin(Func<nint> ownerWindow) : IRecycleBin
{
    private const uint Delete = 3;
    private const ushort AllowUndo = 0x40, NoConfirmation = 0x10, Silent = 0x4, NoErrorUi = 0x400, WarnIfPermanent = 0x4000;
    private const uint EmptyWithoutAsking = 0x1, EmptyWithoutProgress = 0x2, EmptyWithoutSound = 0x4;

    /// <inheritdoc />
    public CleanupAmount Measure()
    {
        var info = new BinInfo { Size = (uint)sizeof(BinInfo) };
        return QueryRecycleBin(null, &info) == 0 ? new CleanupAmount((ulong)info.Bytes, (int)Math.Min(info.Items, int.MaxValue)) : default;
    }

    /// <inheritdoc />
    public bool Empty() => EmptyRecycleBin(ownerWindow(), null, EmptyWithoutAsking | EmptyWithoutProgress | EmptyWithoutSound) == 0;

    /// <inheritdoc />
    public RecycleResult Send(string path)
    {
        // La lista de rutas acaba en dos ceros: el segundo lo pone .NET.
        fixed (char* from = path + '\0')
        {
            var operation = new FileOperation
            {
                Window = ownerWindow(),
                Function = Delete,
                From = from,
                Flags = AllowUndo | NoConfirmation | Silent | NoErrorUi | WarnIfPermanent,
            };
            _ = FileOperationW(&operation);
            return !Path.Exists(path) ? RecycleResult.Sent : operation.AnyAborted != 0 ? RecycleResult.Declined : RecycleResult.Failed;
        }
    }

    [LibraryImport("shell32.dll", EntryPoint = "SHFileOperationW")]
    private static partial int FileOperationW(FileOperation* operation);

    [LibraryImport("shell32.dll", EntryPoint = "SHQueryRecycleBinW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int QueryRecycleBin(string? root, BinInfo* info);

    [LibraryImport("shell32.dll", EntryPoint = "SHEmptyRecycleBinW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int EmptyRecycleBin(nint window, string? root, uint flags);

    /// <summary>SHQUERYRBINFO.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct BinInfo
    {
        public uint Size;
        public long Bytes;
        public long Items;
    }

    /// <summary>SHFILEOPSTRUCTW.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct FileOperation
    {
        public nint Window;
        public uint Function;
        public char* From;
        public char* To;
        public ushort Flags;
        public int AnyAborted;
        public nint NameMappings;
        public char* ProgressTitle;
    }
}
