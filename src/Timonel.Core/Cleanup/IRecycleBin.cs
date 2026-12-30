namespace Timonel.Core.Cleanup;

/// <summary>En qué quedó un envío a la papelera.</summary>
public enum RecycleResult
{
    /// <summary>Ya no está en su sitio.</summary>
    Sent,

    /// <summary>No cabía en la papelera, Windows avisó de que se borraría del todo, y el usuario dijo que no.</summary>
    Declined,

    /// <summary>Windows no pudo: está en uso o hacen falta permisos.</summary>
    Failed,
}

/// <summary>La papelera de Windows.</summary>
public interface IRecycleBin
{
    /// <summary>Cuánto hay en ella.</summary>
    CleanupAmount Measure();

    /// <summary>La vacía. Devuelve si se pudo.</summary>
    bool Empty();

    /// <summary>Envía a ella un archivo o una carpeta.</summary>
    RecycleResult Send(string path);
}
