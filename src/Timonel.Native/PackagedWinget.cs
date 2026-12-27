using System.Runtime.InteropServices;

namespace Timonel.Native;

/// <summary>
/// El winget de Windows en su carpeta de verdad, donde solo escribe el sistema. El proceso elevado no puede usar el de la
/// carpeta del usuario: cualquier programa sin permisos podría cambiarlo y acabar corriendo como administrador.
/// </summary>
public static unsafe partial class PackagedWinget
{
    private const string Family = "Microsoft.DesktopAppInstaller_8wekyb3d8bbwe";
    private const int InsufficientBuffer = 122, MaxPath = 1024;

    /// <summary>Su ruta, o <c>null</c> si no está instalado para este usuario.</summary>
    public static string? Find()
    {
        uint count = 0, length = 0;
        if (GetPackagesByPackageFamily(Family, &count, null, &length, null) != InsufficientBuffer || count == 0) return null;

        char*[] names = new char*[count];
        char[] text = new char[length];
        fixed (char** name = names)
        fixed (char* buffer = text)
        {
            if (GetPackagesByPackageFamily(Family, &count, name, &length, buffer) != 0) return null;

            string allowed = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps") + @"\";
            char* folder = stackalloc char[MaxPath];
            for (int i = 0; i < count; i++)
            {
                uint size = MaxPath;
                if (GetPackagePathByFullName(name[i], &size, folder) != 0) continue;

                string path = Path.Combine(new string(folder), "winget.exe");
                if (path.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) && File.Exists(path)) return path;
            }
        }

        return null;
    }

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetPackagesByPackageFamily(string family, uint* count, char** fullNames, uint* bufferLength, char* buffer);

    [LibraryImport("kernel32.dll")]
    private static partial int GetPackagePathByFullName(char* fullName, uint* pathLength, char* path);
}
