using System.Globalization;
using Microsoft.Win32;
using Timonel.Core.Processes;
using Timonel.Core.Startup;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>Contra una clave del registro propia, que se borra al acabar.</summary>
public sealed class StartupTests : IDisposable
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Marks = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
    private const string Exe = @"C:\Windows\System32\notepad.exe";

    private readonly string _path = $@"Software\Timonel.Tests\{Guid.NewGuid():N}";
    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-startup").FullName;
    private readonly RegistryKey _user;
    private readonly RegistryKey _machine;
    private readonly List<StartupCommand> _elevated = [];
    private readonly FakeTasks _tasks = new();
    private readonly StartupList _list;

    public StartupTests()
    {
        _user = Registry.CurrentUser.CreateSubKey(_path + @"\user");
        _machine = Registry.CurrentUser.CreateSubKey(_path + @"\machine");
        StartupList list = null!;

        // El «elevado» recibe la línea de comandos, como el de verdad.
        list = _list = new StartupList(_user, _machine, _folder, "", _tasks, command =>
        {
            _elevated.Add(command);
            _tasks.IsAdministrator = true;
            return list.Run(command.ToArguments());
        });
        Add(_user, Run, "Bloc", $"\"{Exe}\" /algo");
        Add(_machine, Run, "Común", Exe);
        Add(_machine, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Viejo", @"C:\No está\viejo.exe -x");
        File.WriteAllText(Path.Combine(_folder, "Atajo.lnk"), "");
        File.WriteAllText(Path.Combine(_folder, "desktop.ini"), "");
    }

    public void Dispose()
    {
        _user.Dispose();
        _machine.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(_path);
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void OwnEntry_IsOffUntilAsked_AndAgreesWithTheTaskManager()
    {
        var own = new OwnStartup(_user, Exe);
        Assert.False(own.IsOn);

        Assert.True(own.Set(true));
        Assert.True(own.IsOn);
        StartupEntry entry = _list.Read().Single(e => e.Key == "Timonel");
        Assert.Equal((Exe, true, false), (entry.Path, entry.IsEnabled, entry.IsMissing));

        // Desactivado desde el Administrador de tareas o desde Arranque, y vuelto a encender en Ajustes.
        Assert.Equal(StartupExit.Done, _list.Set(entry, false));
        Assert.False(own.IsOn);
        Assert.True(own.Set(true));
        Assert.True(own.IsOn);

        // La entrada de otra copia no es de esta.
        Assert.False(new OwnStartup(_user, @"C:\Otra\Timonel.exe").IsOn);

        Assert.True(own.Set(false));
        Assert.False(own.IsOn);
        Assert.DoesNotContain(_list.Read(), e => e.Key == "Timonel");
    }

    [Theory]
    [InlineData(@"""C:\Con espacios\a.exe"" /fondo", @"C:\Con espacios\a.exe")]
    [InlineData(@"C:\Con espacios\a.exe /fondo", @"C:\Con espacios\a.exe")]
    [InlineData(@"C:\Con espacios\a.exe", @"C:\Con espacios\a.exe")]
    [InlineData(@"C:\No está\b.exe /fondo", @"C:\No está\b.exe")]
    [InlineData(@"rundll32 algo.dll", "rundll32 algo.dll")]
    [InlineData(@"""C:\a.exe", @"C:\a.exe")]
    public void Executable_IsFoundWithAndWithoutQuotes(string command, string expected) =>
        Assert.Equal(expected, CommandLine.ExecutableOf(command, path => path == @"C:\Con espacios\a.exe"));

    [Fact]
    public void Read_ListsEveryPlace_AndSaysWhatIsMissing()
    {
        IReadOnlyList<StartupEntry> entries = _list.Read();

        Assert.Equal(["Bloc", "Común", "Viejo", "Atajo.lnk"], entries.Select(e => e.Key));
        Assert.All(entries, e => Assert.True(e.IsEnabled));
        Assert.Equal((Exe, "Microsoft Corporation"), (entries[0].Path, entries[0].Publisher));
        Assert.Equal([false, false, true, false], entries.Select(e => e.IsMissing));
        Assert.Equal([false, true, true, false], entries.Select(e => e.NeedsAdministrator));
        Assert.Equal("Atajo", entries[3].Name);
    }

    [Theory]
    [InlineData(0x02, true)]
    [InlineData(0x06, true)]
    [InlineData(0x03, false)]
    [InlineData(0x07, false)]
    public void Mark_IsReadLikeTheTaskManager(byte first, bool isEnabled)
    {
        using RegistryKey marks = _user.CreateSubKey(Marks + "Run");
        marks.SetValue("Bloc", new byte[] { first, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });

        Assert.Equal(isEnabled, _list.Read()[0].IsEnabled);
    }

    [Theory]
    [InlineData(0, "user", "Run", false)]
    [InlineData(1, "machine", "Run", true)]
    [InlineData(2, "machine", "Run32", true)]
    [InlineData(3, "user", "StartupFolder", false)]
    public void Set_OnlyWritesTheMark_AndAsksForPermissionWhenItIsForEveryone(int index, string root, string marks, bool elevates)
    {
        Assert.Equal(StartupExit.Done, _list.Set(_list.Read()[index], false));

        StartupEntry entry = _list.Read()[index];
        Assert.False(entry.IsEnabled);
        Assert.Equal(elevates ? 1 : 0, _elevated.Count);
        using RegistryKey written = (root == "user" ? _user : _machine).OpenSubKey(Marks + marks)!;
        byte[] mark = (byte[])written.GetValue(entry.Key)!;
        Assert.Equal((12, 3), (mark.Length, mark[0]));
        Assert.Equal(DateTime.UtcNow, DateTime.FromFileTimeUtc(BitConverter.ToInt64(mark, 4)), TimeSpan.FromMinutes(1));

        Assert.Equal(StartupExit.Done, _list.Set(entry, true));
        Assert.True(_list.Read()[index].IsEnabled);
        Assert.Equal(4, _list.Read().Count);
    }

    /// <summary>El proceso elevado no puede escribir nada que no esté ya en la lista de todos los usuarios.</summary>
    [Theory]
    [InlineData(StartupExit.NotFound, "disable", "MachineRun", "Inventado")]
    [InlineData(StartupExit.NotFound, "disable", "MachineRun32", "Común")]
    [InlineData(StartupExit.BadRequest, "disable", "UserRun", "Bloc")]
    [InlineData(StartupExit.BadRequest, "disable", "StoreApp", "Bloc")]
    [InlineData(StartupExit.BadRequest, "disable", "1", "Común")]
    [InlineData(StartupExit.BadRequest, "delete", "MachineRun", "Común")]
    [InlineData(StartupExit.BadRequest, "disable", "MachineRun", "Com\"ún")]
    [InlineData(StartupExit.BadRequest, "disable", "MachineRun", "")]
    [InlineData(StartupExit.NotFound, "disable", "Task", @"\Inventada")]
    [InlineData(StartupExit.BadRequest, "disable", "Task", @"\Microsoft\Windows\Defrag\ScheduledDefrag")]
    [InlineData(StartupExit.BadRequest, "disable", "Task", @"\microsoft\WINDOWS\Defrag\ScheduledDefrag")]
    [InlineData(StartupExit.BadRequest, "disable", "Task", "Suelta")]
    public void ElevatedSide_RejectsWhatItShould(StartupExit expected, params string[] arguments)
    {
        Assert.Equal(expected, _list.Run([StartupCommand.Switch, .. arguments]));
        Assert.Null(_machine.OpenSubKey(Marks + "Run"));
    }

    public static bool HasEntries => StartupList.OfThisComputer(() => 0).Read().Count > 0;

    [FactWhen(typeof(StartupTests), nameof(HasEntries), "En este equipo no se abre nada con Windows, o no se puede leer.")]
    public void ThisComputer_CanBeRead_WithItsStoreApps()
    {
        IReadOnlyList<StartupEntry> entries = StartupList.OfThisComputer(() => 0).Read();

        Assert.NotEmpty(entries);
        Assert.All(entries, e => Assert.NotEqual("", e.Name));
        Assert.All(entries.Where(e => e.Source == StartupSource.StoreApp), e => Assert.True(Directory.Exists(e.Folder)));
    }

    [Fact]
    public async Task ViewModel_PutsTheEnabledFirst_AndKeepsTheRowInPlaceWhenItChanges()
    {
        _list.Set(_list.Read()[0], false);
        var viewModel = new StartupViewModel(_list, new ProcessMonitor(new ProcessReader(), 1), CultureInfo.GetCultureInfo("es-ES"));
        await viewModel.LoadAsync();
        Assert.Equal("Atajo", viewModel.Rows[0].Name);
        Assert.False(viewModel.Rows[^1].IsEnabled);
        Assert.Equal("3 programas se abren con Windows y 1 está desactivado", viewModel.Summary);
        Assert.Contains(viewModel.Rows, r => r.ToString().Contains("Activado, El archivo ya no existe · Para todos los usuarios"));

        (string message, bool isFine) = await viewModel.SetAsync(viewModel.Rows[0], false);
        Assert.True(isFine);
        Assert.Contains("Sigue instalado", message);
        Assert.Equal(("Atajo", false), (viewModel.Rows[0].Name, viewModel.Rows[0].IsEnabled));

        // De lo que ya no está no se dice que siga instalado ni que se vaya a abrir.
        StartupRow missing = viewModel.Rows.Single(r => r.Entry.Key == "Viejo");
        Assert.Equal(("Windows ya no intentará abrirlo. Su archivo ya no existe.", true), await viewModel.SetAsync(missing, false));
        Assert.Equal(("Está activado, pero no se abrirá: su archivo ya no existe.", true), await viewModel.SetAsync(missing, true));

        // Lo que se desinstaló entretanto no se da por cambiado.
        _machine.DeleteSubKeyTree(Run);
        (message, isFine) = await viewModel.SetAsync(viewModel.Rows.Single(r => r.Entry.Key == "Común"), false);
        Assert.False(isFine);
        Assert.Contains("Ya no está", message);
    }

    [Fact]
    public void Owns_ComparesTheFile_OrTheWholeFolderOfAStoreApp()
    {
        var program = new StartupEntry(StartupSource.UserRun, "a", "a", "", @"C:\A\a.exe", true);
        Assert.True(program.Owns(@"c:\a\A.EXE"));
        Assert.False(program.Owns(@"C:\A\b.exe"));

        StartupEntry app = program with { Folder = @"C:\Apps\Uno" };
        Assert.True(app.Owns(@"C:\Apps\Uno\otro.exe"));
        Assert.False(app.Owns(@"C:\Apps\Uno2\otro.exe"));
        Assert.False(app.Owns(null));
    }

    [Theory]
    [InlineData(@"\Mía", false)]
    [InlineData(@"\De todos", true)]
    public void Task_AsksForPermissionOnlyWhenWindowsRefuses(string path, bool elevates)
    {
        _tasks.Entries.Add(new StartupEntry(StartupSource.Task, path, "Uno", "", Exe, true));

        Assert.Equal(StartupExit.Done, _list.Set(_list.Read()[^1], false));

        Assert.False(_list.Read()[^1].IsEnabled);
        Assert.Equal(elevates ? [path] : [], _elevated.Select(c => c.Key));
    }

    [Theory]
    [InlineData("<LogonTrigger/>", true, false)]
    [InlineData("<LogonTrigger><Enabled>true</Enabled><UserId>yo</UserId></LogonTrigger>", true, false)]
    [InlineData("<LogonTrigger/><CalendarTrigger/>", true, true)]
    [InlineData("<LogonTrigger/><RegistrationTrigger/>", true, false)]
    [InlineData("<LogonTrigger/><TimeTrigger><Enabled>false</Enabled></TimeTrigger>", true, false)]
    [InlineData("<LogonTrigger><EndBoundary>2027-01-01T00:00:00</EndBoundary></LogonTrigger>", true, false)]
    [InlineData("<LogonTrigger><EndBoundary>2026-01-01T00:00:00</EndBoundary></LogonTrigger>", false, false)]
    [InlineData("<LogonTrigger><Enabled>false</Enabled></LogonTrigger>", false, false)]
    [InlineData("<LogonTrigger><UserId>otro</UserId></LogonTrigger>", false, false)]
    [InlineData("<BootTrigger/><CalendarTrigger/>", false, false)]
    [InlineData("", false, false)]
    public void Task_CountsOnlyIfItRunsWhenThisPersonSignsIn(string triggers, bool counts, bool runsAtOtherTimes)
    {
        LogonTask? task = Parse(triggers, "<UserId>yo</UserId><LogonType>InteractiveToken</LogonType>");

        Assert.Equal(counts ? new LogonTask("a.exe", runsAtOtherTimes) : null, task);
    }

    [Fact]
    public void Task_OfAnotherAccount_CountsOnlyIfItRunsWithoutItsSession()
    {
        Assert.Null(Parse("<LogonTrigger/>", "<UserId>otro</UserId><LogonType>InteractiveToken</LogonType>"));
        Assert.NotNull(Parse("<LogonTrigger/>", "<UserId>otro</UserId><LogonType>Password</LogonType>"));
        Assert.NotNull(Parse("<LogonTrigger/>", "<GroupId>S-1-5-32-545</GroupId>"));
        Assert.Null(LogonTask.Parse("esto no es una tarea", _ => false, DateTime.Now));
    }

    [Theory]
    [InlineData(@"\Microsoft\Windows", true)]
    [InlineData(@"\Microsoft\Windows\Defrag\ScheduledDefrag", true)]
    [InlineData(@"\Microsoft\Office\Office Startup Maintenance", false)]
    [InlineData(@"\Microsoft\WindowsOtra\Tarea", false)]
    [InlineData(@"\Tarea", false)]
    public void Task_IsOfWindows_ByItsFolder(string path, bool expected) => Assert.Equal(expected, LogonTask.IsOfWindows(path));

    /// <summary>Con el Programador de verdad, y una tarea propia que nunca llega a ejecutarse.</summary>
    [Fact]
    public void RealTask_IsListedAndSwitched_WithoutPermission()
    {
        string folder = $"Timonel.Tests.{Guid.NewGuid():N}";
        string me = System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value;
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")!)!;
        service.Connect();
        dynamic root = service.GetFolder(@"\"), tests = root.CreateFolder(folder, null);
        try
        {
            tests.RegisterTask("Prueba", Definition($"<LogonTrigger><UserId>{me}</UserId></LogonTrigger>", $"<UserId>{me}</UserId><LogonType>InteractiveToken</LogonType>", "%windir%/System32/cmd.exe"), 2, null, null, 3, null);
            tests.RegisterTask("Diaria", Definition("<TimeTrigger><StartBoundary>2020-01-01T00:00:00</StartBoundary></TimeTrigger>", $"<UserId>{me}</UserId><LogonType>InteractiveToken</LogonType>", "cmd.exe"), 2, null, null, 3, null);
            var tasks = new LogonTasks();

            StartupEntry entry = Assert.Single(tasks.Read(), e => e.Key.StartsWith($@"\{folder}\", StringComparison.Ordinal));
            Assert.Equal(($@"\{folder}\Prueba", "Prueba", true, true), (entry.Key, entry.Name, entry.IsEnabled, entry.IsSharedTool));
            Assert.Equal(Path.Combine(Environment.SystemDirectory, "cmd.exe"), entry.Path, ignoreCase: true);
            Assert.False(entry.IsMissing);

            Assert.Equal(StartupExit.Done, tasks.Set(entry.Key, false));
            Assert.False(tasks.Read().Single(e => e.Key == entry.Key).IsEnabled);
            Assert.Equal(StartupExit.Done, tasks.Set(entry.Key, true));
            Assert.True(tasks.Read().Single(e => e.Key == entry.Key).IsEnabled);

            // Lo que no se ejecuta al iniciar sesión no se toca, aunque exista.
            Assert.Equal(StartupExit.NotFound, tasks.Set($@"\{folder}\Diaria", false));
            Assert.True((bool)tests.GetTask("Diaria").Enabled);
            Assert.Equal(StartupExit.NotFound, tasks.Set($@"\{folder}\No está", false));
        }
        finally
        {
            foreach (string name in new[] { "Prueba", "Diaria" })
            {
                try { tests.DeleteTask(name, 0); }
                catch (FileNotFoundException) { }
            }

            root.DeleteFolder(folder, 0);
        }
    }

    [Theory]
    [InlineData("OneDrive Startup Task-S-1-5-21-1-2-3-1000", false, "Uno, Activado, Tarea programada: OneDrive Startup Task")]
    [InlineData("Copia", true, "Uno, Activado, Tarea programada, también en otros momentos: Copia")]
    [InlineData("Uno", false, "Uno, Activado, Tarea programada")]
    public void Row_NamesTheTask(string task, bool runsAtOtherTimes, string expected)
    {
        var entry = new StartupEntry(StartupSource.Task, @"\" + task, "Uno", "", Exe, true) { TaskName = task, RunsAtOtherTimes = runsAtOtherTimes };

        var row = new StartupRow(entry, "", new StartupColumns());
        Assert.Equal(expected, row.ToString());
        Assert.Equal(runsAtOtherTimes, row.DisableWarning.Contains("también en otros momentos", StringComparison.Ordinal));
        Assert.Equal(runsAtOtherTimes, row.DisableWarning.Length > 0);
    }

    private static LogonTask? Parse(string triggers, string principal) =>
        LogonTask.Parse(Definition(triggers, principal, "a.exe"), account => account == "otro", new DateTime(2026, 12, 28));

    private static string Definition(string triggers, string principal, string command) => $"""
        <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <Triggers>{triggers}</Triggers>
          <Principals><Principal id="A">{principal}</Principal></Principals>
          <Actions Context="A"><Exec><Command>{command}</Command><Arguments>/c exit</Arguments></Exec></Actions>
        </Task>
        """;

    /// <summary>Un Programador de tareas donde solo se puede cambiar «Mía» sin permiso.</summary>
    private sealed class FakeTasks : ILogonTasks
    {
        public List<StartupEntry> Entries { get; } = [];

        public bool IsAdministrator { get; set; }

        public IReadOnlyList<StartupEntry> Read() => [.. Entries];

        public StartupExit Set(string path, bool isEnabled)
        {
            int index = Entries.FindIndex(e => e.Key == path);
            if (index < 0) return StartupExit.NotFound;
            if (path != @"\Mía" && !IsAdministrator) throw new UnauthorizedAccessException();

            Entries[index] = Entries[index] with { IsEnabled = isEnabled };
            return StartupExit.Done;
        }
    }

    private static void Add(RegistryKey root, string path, string name, string command)
    {
        using RegistryKey key = root.CreateSubKey(path);
        key.SetValue(name, command);
    }
}
