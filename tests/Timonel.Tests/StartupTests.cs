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
    private readonly StartupList _list;

    public StartupTests()
    {
        _user = Registry.CurrentUser.CreateSubKey(_path + @"\user");
        _machine = Registry.CurrentUser.CreateSubKey(_path + @"\machine");
        StartupList list = null!;

        // El «elevado» recibe la línea de comandos, como el de verdad.
        list = _list = new StartupList(_user, _machine, _folder, "", command =>
        {
            _elevated.Add(command);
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
    public void ElevatedSide_RejectsWhatItShould(StartupExit expected, params string[] arguments)
    {
        Assert.Equal(expected, _list.Run([StartupCommand.Switch, .. arguments]));
        Assert.Null(_machine.OpenSubKey(Marks + "Run"));
    }

    [Fact]
    public void ThisComputer_CanBeRead_WithItsStoreApps()
    {
        IReadOnlyList<StartupEntry> entries = StartupList.OfThisComputer(() => 0).Read();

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

    private static void Add(RegistryKey root, string path, string name, string command)
    {
        using RegistryKey key = root.CreateSubKey(path);
        key.SetValue(name, command);
    }
}
