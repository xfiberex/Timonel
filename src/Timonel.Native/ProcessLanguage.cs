using System.Runtime.InteropServices;

namespace Timonel.Native;

/// <summary>El idioma de lo que Windows escribe dentro de la app, como los nombres de las barras de desplazamiento.</summary>
public static partial class ProcessLanguage
{
    private const uint ByName = 0x8;

    /// <summary>Lo fija para este proceso. Si Windows no lo admite, se queda el suyo.</summary>
    /// <param name="name">Como <c>es-ES</c>.</param>
    public static void Use(string name) => _ = SetProcessPreferredUILanguages(ByName, name + "\0", out _);

    /// <param name="flags">Cómo se nombran los idiomas.</param>
    /// <param name="languages">Una lista que acaba en dos nulos: uno lo pone quien llama, y el otro va con la cadena.</param>
    /// <param name="count">Cuántos se admitieron.</param>
    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetProcessPreferredUILanguages(uint flags, string languages, out uint count);
}
