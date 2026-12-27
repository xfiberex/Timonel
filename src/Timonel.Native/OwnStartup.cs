using System.Security;
using Microsoft.Win32;
using Timonel.Core.Startup;

namespace Timonel.Native;

/// <summary>La entrada de Timonel en lo que se abre con Windows, en el registro de este usuario.</summary>
/// <param name="user">La raíz del registro del usuario.</param>
/// <param name="executable">Este ejecutable. Si la entrada es de otra copia, cuenta como apagado.</param>
public sealed class OwnStartup(RegistryKey user, string executable) : IOwnStartup
{
    /// <summary>El argumento con el que lo abre Windows.</summary>
    public const string Argument = "--background";

    private const string Name = "Timonel";

    private string Command => $"\"{executable}\" {Argument}";

    /// <inheritdoc />
    public bool IsOn
    {
        get
        {
            using RegistryKey? run = user.OpenSubKey(StartupList.UserRun);
            using RegistryKey? marks = user.OpenSubKey(StartupList.UserMarks);
            return Command.Equals(run?.GetValue(Name) as string, StringComparison.OrdinalIgnoreCase) && StartupList.IsEnabled(marks, Name);
        }
    }

    /// <inheritdoc />
    public bool Set(bool isOn)
    {
        try
        {
            using RegistryKey run = user.CreateSubKey(StartupList.UserRun);
            if (isOn) run.SetValue(Name, Command);
            else run.DeleteValue(Name, throwOnMissingValue: false);

            // Sin marca está activado: la que dejara el Administrador de tareas ya no vale.
            using RegistryKey marks = user.CreateSubKey(StartupList.UserMarks);
            marks.DeleteValue(Name, throwOnMissingValue: false);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
        {
            return false;
        }
    }
}
