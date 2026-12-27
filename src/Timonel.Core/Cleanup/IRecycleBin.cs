namespace Timonel.Core.Cleanup;

/// <summary>La papelera de Windows.</summary>
public interface IRecycleBin
{
    /// <summary>Cuánto hay en ella.</summary>
    CleanupAmount Measure();

    /// <summary>La vacía. Devuelve si se pudo.</summary>
    bool Empty();

    /// <summary>Envía a ella un archivo o una carpeta. Devuelve si ya no está en su sitio.</summary>
    bool Send(string path);
}
