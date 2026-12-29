using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Security.Principal;
using Timonel.Core.Startup;

namespace Timonel.Native;

/// <summary>Las tareas programadas que se ejecutan al iniciar sesión.</summary>
public interface ILogonTasks
{
    /// <summary>Las de esta persona y las de todos, sin las de Windows. Las que Windows no deja ver no salen.</summary>
    IReadOnlyList<StartupEntry> Read();

    /// <summary>Activa o desactiva una, si se ejecuta al iniciar sesión y no es de Windows.</summary>
    /// <exception cref="UnauthorizedAccessException">Hace falta permiso de administrador.</exception>
    StartupExit Set(string path, bool isEnabled);
}

/// <inheritdoc />
public sealed class LogonTasks : ILogonTasks
{
    private const int IncludeHidden = 1;

    /// <inheritdoc />
    public IReadOnlyList<StartupEntry> Read()
    {
        var entries = new List<StartupEntry>();
        try
        {
            using var me = WindowsIdentity.GetCurrent();
            AddFrom(Connect().GetFolder(@"\"), account => IsSomeoneElse(account, me), entries);
        }
        catch (Exception ex) when (IsFailure(ex))
        {
            // Sin el Programador de tareas no hay tareas que se abran.
        }

        return entries;
    }

    /// <inheritdoc />
    public StartupExit Set(string path, bool isEnabled)
    {
        try
        {
            IRegisteredTask task = Connect().GetFolder(@"\").GetTask(path);

            // Se mira la ruta que da Windows, no la que se pidió: una misma tarea se puede escribir de varias formas. Y vale la de
            // cualquier cuenta: el permiso lo puede haber dado otra persona.
            if (LogonTask.IsOfWindows(task.GetPath()) || LogonTask.Parse(task.GetXml(), _ => false, DateTime.Now) is null) return StartupExit.NotFound;

            task.SetEnabled(isEnabled);
            return StartupExit.Done;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return StartupExit.NotFound;
        }
        catch (Exception ex) when (ex is not UnauthorizedAccessException && IsFailure(ex))
        {
            return StartupExit.Refused;
        }
    }

    private static ITaskService Connect()
    {
        ITaskService service = TaskSchedulerClass.Create();
        service.Connect(default, default, default, default);
        return service;
    }

    private static void AddFrom(ITaskFolder folder, Func<string, bool> isSomeoneElse, List<StartupEntry> entries)
    {
        if (LogonTask.IsOfWindows(folder.GetPath())) return;

        IRegisteredTaskCollection tasks = folder.GetTasks(IncludeHidden);
        for (int i = 1; i <= tasks.GetCount(); i++)
        {
            try
            {
                IRegisteredTask task = tasks.GetItem(ComVariant.Create(i));
                if (LogonTask.Parse(task.GetXml(), isSomeoneElse, DateTime.Now) is { } logon) entries.Add(Describe(task, logon));
            }
            catch (Exception ex) when (IsFailure(ex))
            {
                // La han borrado mientras se leía, o está dañada: se queda fuera ella, no las demás.
            }
        }

        ITaskFolderCollection folders = folder.GetFolders(0);
        for (int i = 1; i <= folders.GetCount(); i++)
        {
            try
            {
                AddFrom(folders.GetItem(ComVariant.Create(i)), isSomeoneElse, entries);
            }
            catch (Exception ex) when (IsFailure(ex))
            {
                // Lo mismo, con una carpeta.
            }
        }
    }

    private static StartupEntry Describe(IRegisteredTask task, LogonTask logon)
    {
        string executable = CommandLine.ExecutableOf(Environment.ExpandEnvironmentVariables(logon.Command), File.Exists);
        bool isWhole = Path.IsPathFullyQualified(executable);
        if (isWhole) executable = Path.GetFullPath(executable);

        // Con PowerShell o cmd, el nombre que dice algo es el de la tarea, y las demás ventanas abiertas no son suyas.
        bool isTool = !isWhole || StartupList.IsInside(executable, Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        (string title, string publisher) = isTool ? ("", "") : StartupList.Describe(executable);
        string name = task.GetName();
        return new StartupEntry(StartupSource.Task, task.GetPath(), title.Length > 0 ? title : name, publisher, executable, task.GetEnabled())
        {
            IsMissing = isWhole && !File.Exists(executable),
            IsSharedTool = isTool,
            TaskName = name,
            RunsAtOtherTimes = logon.RunsAtOtherTimes,
        };
    }

    /// <summary>Si una cuenta, por su SID o por su nombre, es de otra persona. Las de Windows, como SYSTEM, no lo son.</summary>
    private static bool IsSomeoneElse(string account, WindowsIdentity me)
    {
        if (account.Length == 0 || account.Equals(me.Name, StringComparison.OrdinalIgnoreCase)) return false;

        try
        {
            SecurityIdentifier sid = account.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase)
                ? new SecurityIdentifier(account)
                : (SecurityIdentifier)new NTAccount(account).Translate(typeof(SecurityIdentifier));
            return sid != me.User && sid.IsAccountSid();
        }
        catch (SystemException)
        {
            // Una cuenta que ya no existe. Translate lanza esta, sin concretar, cuando falla Windows.
            return true;
        }
    }

    private static bool IsFailure(Exception ex) => ex is COMException or IOException or UnauthorizedAccessException or ArgumentException;
}
