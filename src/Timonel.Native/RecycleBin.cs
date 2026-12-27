using System.Runtime.InteropServices;

namespace Timonel.Native;

/// <summary>La papelera de Windows.</summary>
public static unsafe partial class RecycleBin
{
    private const uint Delete = 3;
    private const ushort AllowUndo = 0x40, NoConfirmation = 0x10, Silent = 0x4, NoErrorUi = 0x400, WarnIfPermanent = 0x4000;

    /// <summary>Envía una carpeta a la papelera. Devuelve si ya no está en su sitio.</summary>
    /// <param name="path">La carpeta.</param>
    /// <param name="ownerWindow">La ventana de la app, por si Windows tiene que avisar de que no cabe en la papelera.</param>
    public static bool Send(string path, nint ownerWindow)
    {
        // La lista de rutas acaba en dos ceros: el segundo lo pone .NET.
        fixed (char* from = path + '\0')
        {
            var operation = new FileOperation
            {
                Window = ownerWindow,
                Function = Delete,
                From = from,
                Flags = AllowUndo | NoConfirmation | Silent | NoErrorUi | WarnIfPermanent,
            };
            _ = FileOperationW(&operation);
        }

        return !Directory.Exists(path);
    }

    [LibraryImport("shell32.dll", EntryPoint = "SHFileOperationW")]
    private static partial int FileOperationW(FileOperation* operation);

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
