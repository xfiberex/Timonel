namespace Timonel.Core.Services;

/// <summary>A qué motor pertenece un servicio. El orden es el de la lista.</summary>
public enum ServiceFamily
{
    SqlServer,
    PostgreSql,
    MySql,
    MongoDb,
    Redis,
    Docker,
    Iis,
}

/// <summary>
/// Qué servicios de Windows son de desarrollo. El catálogo viene de ProcessDevKill e incluye los que acompañan a cada
/// motor, que son los que nadie sabe que tiene encendidos.
/// </summary>
/// <remarks>
/// Nunca se compara por una parte del nombre: <c>GameInputRedistService</c>, de los mandos de juego, contiene «Redis».
/// </remarks>
public static class DevServices
{
    /// <summary>El motor de un servicio, por su nombre interno, o <c>null</c> si no es de desarrollo.</summary>
    public static ServiceFamily? Classify(string name)
    {
        string n = name.ToUpperInvariant();
        return n switch
        {
            "MSSQLSERVER" or "SQLSERVERAGENT" or "SQLBROWSER" or "SQLWRITER" or "MSSQLFDLAUNCHER" or "SQLTELEMETRY" => ServiceFamily.SqlServer,
            "POSTGRESQL" => ServiceFamily.PostgreSql,
            "MYSQL" or "MARIADB" => ServiceFamily.MySql,
            "MONGODB" => ServiceFamily.MongoDb,
            "REDIS" or "REDIS-SERVER" => ServiceFamily.Redis,
            "COM.DOCKER.SERVICE" or "DOCKERDESKTOPVM" => ServiceFamily.Docker,
            "W3SVC" or "WAS" or "IISADMIN" => ServiceFamily.Iis,

            // Instancias con nombre: MSSQL$SQLEXPRESS.
            _ when HasTail(n, "MSSQL$") || HasTail(n, "SQLAGENT$") || HasTail(n, "MSSQLFDLAUNCHER$")
                || HasTail(n, "SQLTELEMETRY$") || HasTail(n, "MSSQLLAUNCHPAD$") => ServiceFamily.SqlServer,

            // postgresql-x64-17
            _ when HasTail(n, "POSTGRESQL-") => ServiceFamily.PostgreSql,

            // MySQL80 sí; MySQLRouter no.
            _ when HasNumber(n, "MYSQL") || HasNumber(n, "MARIADB") => ServiceFamily.MySql,
            _ when HasNumber(n, "MONGODB") => ServiceFamily.MongoDb,
            _ => null,
        };
    }

    private static bool HasTail(string name, string prefix) =>
        name.Length > prefix.Length && name.StartsWith(prefix, StringComparison.Ordinal);

    private static bool HasNumber(string name, string prefix) => HasTail(name, prefix) && name[prefix.Length..].All(char.IsAsciiDigit);
}
