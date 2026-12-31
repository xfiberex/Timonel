using System.Collections.Specialized;
using System.Globalization;
using Timonel.Core.Cleanup;
using Timonel.Core.Programs;
using Timonel.Core.Storage;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>Buscar, instalar, desinstalar y los restos.</summary>
public sealed class CatalogueTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-catalogue").FullName;
    private readonly ProgramFolders _folders;
    private readonly FakeWinget _winget = new();
    private readonly ManualTime _time = new();
    private readonly ProgramWorker _worker = new();
    private readonly InstalledViewModel _installed;
    private readonly CatalogueViewModel _catalogue;

    public CatalogueTests()
    {
        string Create(string name) => Directory.CreateDirectory(Path.Combine(_folder, name)).FullName;
        _folders = new(Create("Roaming"), Create("Local"), Create(@"Local\Programs"), Create("ProgramData"), Create("PF"), Create("PF86"));

        var settings = new AppSettings();
        _installed = new InstalledViewModel(
            _winget, _worker, (removed, remaining) => LeftoverFinder.Find(removed, remaining, [], _folders), settings, _time, CultureInfo.GetCultureInfo("es-ES"));
        _catalogue = new CatalogueViewModel(
            _winget, _worker, new SinglePermission(new FakeElevatedWinget { IsAvailable = false }, settings), _installed, settings);
        _winget.Installed =
        [
            new("VLC media player", "VideoLAN.VLC", "3.0", "winget"),
            new("Aplicación propia", @"ARP\Machine\X64\Mi App", "1.0", ""),
            new("WinAppRuntime", @"MSIX\Microsoft.WinAppRuntime.DDLM.8000_x64", "8000.1", ""),
        ];
        _winget.Catalogue = [new("VLC media player", "VideoLAN.VLC", "3.0.24", "winget"), new("VLC", "XPDM1ZW6815MQM", "Unknown", "msstore")];
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>La columna del motivo aparece solo a veces, y el origen es siempre la última.</summary>
    [Fact]
    public void Search_ReadsTheTableWithAndWithoutTheMatchColumn()
    {
        const string With = """
            Nombre           Id             Versión    Coincidencia Origen
            ----------------------------------------------------------------
            VLC              XPDM1ZW6815MQM Unknown                 msstore
            VLC media player VideoLAN.VLC   3.0.24     Moniker: vlc winget
            """;
        const string Without = """
            Nombre Id      Versión Origen
            -------------------------------
            Git    Git.Git 2.56.1  winget
            """;

        Assert.Equal([new("VLC", "XPDM1ZW6815MQM", "Unknown", "msstore"), new("VLC media player", "VideoLAN.VLC", "3.0.24", "winget")], WingetOutput.ParseSearch(With));
        Assert.Equal([new("Git", "Git.Git", "2.56.1", "winget")], WingetOutput.ParseSearch(Without));
        Assert.Empty(WingetOutput.ParseSearch("No se encontró ningún paquete coincidente con los criterios de busqueda."));
    }

    [Fact]
    public void Installed_AcceptsIdsWithSpaces_AndAnEmptyAvailableColumn()
    {
        IReadOnlyList<InstalledProgram> programs = WingetOutput.ParseInstalled("""
            Nombre       Id                                           Versión Disponible Origen
            -----------------------------------------------------------------------------------
            AMD Software ARP\Machine\X64\AMD Catalyst Install Manager 26.12.1
            Git          Git.Git                                      2.56.0  2.56.1     winget
            """);

        Assert.Equal(["AMD Software", "Git"], programs.Select(p => p.Name));
        Assert.Equal(("Git.Git", "2.56.0", "winget"), (programs[1].Id, programs[1].Version, programs[1].Source));
    }

    /// <summary>Con todo al día, winget no escribe la columna de lo disponible.</summary>
    [Fact]
    public async Task Installed_KeepsTheSource_WhenNothingHasAnUpdate()
    {
        _winget.Installed = WingetOutput.ParseInstalled("""
            Nombre       Id                                           Versión  Origen
            -------------------------------------------------------------------------
            AMD Software ARP\Machine\X64\AMD Catalyst Install Manager 26.12.1
            Git          Git.Git                                      2.56.1.2 winget
            """);
        await _installed.EnsureLoadedAsync();

        Assert.Equal(["", "winget"], _winget.Installed.Select(p => p.Source));
        (IReadOnlyList<InstalledProgram> programs, int left) = _installed.ToExport();
        Assert.Equal(("Git.Git", 1), (Assert.Single(programs).Id, left));
    }

    /// <summary>Sin origen pero con versión nueva, la cuarta columna es la disponible.</summary>
    [Fact]
    public void Installed_DoesNotTakeTheAvailableVersionForTheSource() =>
        Assert.Equal("", Assert.Single(WingetOutput.ParseInstalled("Name Id      Version Available\n-------------------------------\nGit  Git.Git 2.1     2.2\n")).Source);

    /// <summary>Copiada de winget 1.30. Los caracteres chinos ocupan dos puestos, y winget alinea por puestos.</summary>
    [Fact]
    public void Search_ReadsNamesWithWideCharacters()
    {
        IReadOnlyList<CatalogueProgram> programs = WingetOutput.ParseSearch("""
            Error al intentar actualizar el origen: winget
            Nombre          Id                     Versión       Coincidencia    Origen
            ---------------------------------------------------------------------------
            MDX Notes       maqibin.MDXNotes       1.0.3         Tag: 微信       winget
            WeChat          Tencent.WeChat         3.9.12.57     Tag: 微信       winget
            企业微信        Tencent.WeCom          5.0.16.6016   Tag: 微信       winget
            微信开发者工具  Tencent.WeixinDevTools 2.02.2612010  Tag: 微信       winget
            微信输入法      Tencent.WeType         3.0.5.49                      winget
            Quanshi Meeting Quanshi.QuanshiMeeting 6.26.25011003 Tag: 微信邀请   winget
            MarkGo          quietseek.MarkGo       0.7.7         Tag: 微信公众号 winget
            """);

        Assert.Equal(7, programs.Count);
        Assert.All(programs, p => Assert.Equal("winget", p.Source));
        Assert.Contains(new("企业微信", "Tencent.WeCom", "5.0.16.6016", "winget"), programs);
        Assert.Contains(new("WeChat", "Tencent.WeChat", "3.9.12.57", "winget"), programs);
        Assert.Contains(new("微信输入法", "Tencent.WeType", "3.0.5.49", "winget"), programs);
    }

    /// <summary>Un emoji ocupa dos puestos aunque sean varios caracteres, y una tilde suelta ninguno.</summary>
    [Theory]
    [InlineData("Rápido ⚡  ")]
    [InlineData("Casa 👨‍👩‍👧    ")]
    [InlineData("Cafe\u0301       ")]
    [InlineData("한글 앱    ")]
    public void Table_IsCutByWhatIsSeen(string name) =>
        Assert.Equal([name.Trim(), "a.b", "1.0"], Assert.Single(WingetTable.Parse($"Name       Id  Version\n----------------------\n{name}a.b 1.0\n")).Cells);

    [Theory]
    [InlineData(@"MSIX\Microsoft.VCLibs.140.00_14.0_x64__8wekyb3d8bbwe", true)]
    [InlineData("Microsoft.WindowsAppRuntime.1.5", true)]
    [InlineData(@"MSIX\Microsoft.WindowsNotepad_11.2_x64__8wekyb3d8bbwe", false)]
    [InlineData(@"MSIX\Microsoft.Windows.Photos_2026.1_x64__8wekyb3d8bbwe", false)]
    [InlineData(@"MSIX\Microsoft.Windows.ShellExperienceHost_10.0_neutral", true)]
    [InlineData("Microsoft.Edge", false)]
    public void Components_OfWindows_AreRecognised(string id, bool expected) => Assert.Equal(expected, new InstalledProgram("x", id, "1", "").IsComponent);

    [Fact]
    public async Task Search_MarksWhatIsInstalled_AndDoesNotOfferIt()
    {
        await _catalogue.SearchAsync("vlc");

        Assert.Equal([true, false], _catalogue.Rows.Select(r => r.IsInstalled));
        Assert.Equal($"VLC media player, {_catalogue.Rows[0].Program.Id}, versión 3.0.24, de winget, ya instalado", _catalogue.Rows[0].ToString());
        Assert.Equal("", await _catalogue.InstallAsync([_catalogue.Rows[0]]));
        Assert.Empty(_winget.Asked);
    }

    [Fact]
    public async Task Install_ReportsAndMakesTheInstalledListReadAgain()
    {
        await _catalogue.SearchAsync("vlc");
        Assert.Equal("Se instaló 1 programa.", await _catalogue.InstallAsync([.. _catalogue.Rows]));
        Assert.Equal(["XPDM1ZW6815MQM"], _winget.Asked);

        _winget.Installed = [.. _winget.Installed, new("VLC", "XPDM1ZW6815MQM", "3.0", "msstore")];
        await _installed.EnsureLoadedAsync();
        Assert.True(_installed.Contains("XPDM1ZW6815MQM"));
    }

    [Fact]
    public async Task InstalledList_IsReadAgain_AfterAnyWork_AndWhenItIsOld()
    {
        await _installed.EnsureLoadedAsync();
        await _installed.EnsureLoadedAsync();
        Assert.Equal(1, _winget.Listed);

        // Lo que hace la pestaña Actualizaciones.
        var update = new UpdateRow(new("VLC media player", "VideoLAN.VLC", "3.0", "3.1", "winget"));
        await _worker.RunAsync([update], WorkWords.Update, (row, _, _) => Task.FromResult(new WingetResult(0, "")), (_, _) => { });
        _winget.Installed = [new("VLC media player", "VideoLAN.VLC", "3.1", "winget")];
        await _installed.EnsureLoadedAsync();
        Assert.Equal((2, "3.1"), (_winget.Listed, Assert.Single(_installed.Rows).VersionText));

        await _installed.UninstallAsync([.. _installed.Rows]);
        await _installed.EnsureLoadedAsync();
        Assert.Equal(3, _winget.Listed);

        _time.Advance(TimeSpan.FromMinutes(9));
        await _installed.EnsureLoadedAsync();
        Assert.Equal(3, _winget.Listed);
        _time.Advance(TimeSpan.FromMinutes(2));
        await _installed.EnsureLoadedAsync();
        Assert.Equal(4, _winget.Listed);
    }

    /// <summary>Lo que winget contesta puede ser de antes de terminar el trabajo.</summary>
    [Fact]
    public async Task InstalledList_ReadWhileSomethingChanged_IsNotTrusted()
    {
        var answer = new TaskCompletionSource();
        _winget.Listing = answer.Task;
        Task reading = _installed.EnsureLoadedAsync();
        var row = new CatalogueRow(_winget.Catalogue[1]);
        await _worker.RunAsync([row], WorkWords.Install, (_, _, _) => Task.FromResult(new WingetResult(0, "")), (_, _) => { });
        answer.SetResult();
        await reading;

        await _installed.EnsureLoadedAsync();
        Assert.Equal(2, _winget.Listed);
    }

    [Fact]
    public async Task InstalledList_IsNotReadAgain_WhileItsRowsAreWorking()
    {
        await _installed.EnsureLoadedAsync();
        InstalledRow[] rows = [.. _installed.Rows];
        _time.Advance(TimeSpan.FromHours(1));
        _winget.During = () => Assert.True(_installed.EnsureLoadedAsync().IsCompleted);
        await _installed.UninstallAsync(rows);

        Assert.Equal((1, 2), (_winget.Listed, _winget.Asked.Count));
        Assert.Equal(rows, _installed.Rows);
    }

    [Fact]
    public async Task InstalledList_LeavesOutComponents_AndCanBeFiltered()
    {
        await _installed.EnsureLoadedAsync();
        Assert.Equal(["Aplicación propia", "VLC media player"], _installed.Rows.Select(r => r.Name));
        Assert.StartsWith("2 instalados, sin contar 1", _installed.Summary);

        // Lo que sigue en la lista no se toca: conserva su sitio y si está elegido.
        List<NotifyCollectionChangedAction> changes = [];
        _installed.Rows.CollectionChanged += (_, e) => changes.Add(e.Action);
        _installed.Filter = "videolan";
        Assert.Equal("VLC media player", Assert.Single(_installed.Rows).Name);
        _installed.Filter = "";
        Assert.Equal(["Aplicación propia", "VLC media player"], _installed.Rows.Select(r => r.Name));
        Assert.Equal([NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Add], changes);
        _installed.Filter = "nada";
        Assert.Contains("nada", _installed.EmptyText);
    }

    [Fact]
    public async Task Uninstall_NamesTheVersionOnlyWhenTheIdIsRepeated()
    {
        _winget.Installed = [new("SDK", "a.sdk", "1.0", "winget"), new("SDK", "a.sdk", "2.0", "winget"), new("Git", "Git.Git", "2.5", "winget")];
        await _installed.EnsureLoadedAsync();
        await _installed.UninstallAsync([.. _installed.Rows.Where(r => r.Program.Version != "1.0")]);

        Assert.Equal(["Git.Git", "a.sdk 2.0"], _winget.Asked.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Uninstall_OffersTheLeftoversOfWhatWasReallyRemoved()
    {
        string vlc = Leave(@"Roaming\vlc", 2048);
        Leave(@"PF\Aplicación propia", 10);
        _winget.Results[@"ARP\Machine\X64\Mi App"] = new(1, "no quiso");
        await _installed.EnsureLoadedAsync();
        string summary = await _installed.UninstallAsync([.. _installed.Rows]);

        Assert.Equal("Se desinstaló 1 programa. No se pudo con Aplicación propia: el motivo está en su fila.", summary);
        Assert.Equal(new Leftover(vlc, 2048, "VLC media player"), Assert.Single(await _installed.TakeLeftoversAsync()), LeftoverComparer);
        Assert.Empty(await _installed.TakeLeftoversAsync());
    }

    /// <summary>Los restos se ofrecen al volver a la página. Si entretanto se ha instalado otra vez, la carpeta ya no sobra.</summary>
    [Fact]
    public async Task Leftovers_AreNotOffered_IfTheProgramIsBack()
    {
        Leave(@"Roaming\vlc", 1);
        await _installed.EnsureLoadedAsync();
        await _installed.UninstallAsync([_installed.Rows.Single(r => r.Name == "VLC media player")]);
        await _installed.ReloadAsync();

        Assert.Empty(await _installed.TakeLeftoversAsync());
    }

    [Theory]
    [InlineData(@"Roaming\Bruma")]
    [InlineData(@"Local\Programs\Bruma")]
    [InlineData(@"PF86\Editorial\Bruma")]
    [InlineData(@"ProgramData\Bruma Estudio")]
    public void Leftovers_AreFoundByNameByIdAndUnderThePublisher(string path) =>
        Assert.Equal(Leave(path, 1), Assert.Single(Find(new("Bruma Estudio (64-bit)", "Editorial.Bruma", "1", ""))).Path);

    /// <summary>El nombre lo escribe el instalador de cualquiera. Con esto se borran carpetas.</summary>
    [Theory]
    [InlineData(@"..\Secreto", "x")]
    [InlineData(@"C:\Windows", "x")]
    [InlineData("..", "x")]
    [InlineData("...", "x")]
    [InlineData("Secreto/..", "x")]
    [InlineData("x", @"..\..\Secreto.App")]
    [InlineData("x", @"...Secreto")]
    [InlineData("Secreto. ", "x")]
    [InlineData("ab", "a.b")]
    [InlineData("", "")]
    public void Leftovers_NeverLeaveTheirFolders(string name, string id)
    {
        Leave("Secreto", 1);
        Leave(@"Roaming\Secreto", 1);
        Leave(@"Roaming\ab", 1);

        Assert.Empty(Find(new(name, id, "1", "")));
    }

    [Theory]
    [InlineData("Microsoft", "x")]
    [InlineData("Windows Defender", "x")]
    [InlineData("Common Files", "x")]
    [InlineData("x", "Alguien.Packages")]
    public void Leftovers_NeverOfferSharedFolders(string name, string id)
    {
        foreach (string folder in new[] { "Microsoft", "Windows Defender", "Common Files", "Packages" }) Leave($@"PF\{folder}", 1);

        Assert.Empty(Find(new(name, id, "1", "")));
    }

    [Fact]
    public void Leftovers_ThatAnotherProgramMayUse_AreNotOffered()
    {
        string path = Leave(@"Roaming\Bruma", 1);
        InstalledProgram removed = new("Bruma", "Editorial.Bruma", "1", "");

        Assert.Empty(LeftoverFinder.Find([removed], [new("Bruma", "Otra.Bruma", "2", "")], [], _folders));
        Assert.Empty(LeftoverFinder.Find([removed], [], [Path.Combine(path, "bruma.exe")], _folders));
        Assert.Single(LeftoverFinder.Find([removed], [], [path + @"2\otra.exe"], _folders));
    }

    /// <summary>Borrar a través de un enlace borraría lo que hay al otro lado.</summary>
    [Fact]
    public void Leftovers_ThatAreLinks_AreNotOffered()
    {
        string target = Leave("Datos", 1);
        MakeLink(Path.Combine(_folders.Roaming, "Bruma"), target);
        Assert.True(Directory.Exists(Path.Combine(_folders.Roaming, "Bruma")));

        Assert.Empty(Find(new("Bruma", "Editorial.Bruma", "1", "")));
        Directory.Delete(Path.Combine(_folders.Roaming, "Bruma"));
    }

    /// <summary>La carpeta «Contoso» guarda dentro la de «Contoso.Editor», que sigue instalado.</summary>
    [Fact]
    public void Leftovers_WithAnotherProgramInside_AreNotOffered()
    {
        Leave(@"Roaming\Contoso\Editor", 1);
        InstalledProgram removed = new("Contoso", "Contoso.Contoso", "1", "");

        Assert.Single(LeftoverFinder.Find([removed], [], [], _folders));
        Assert.Empty(LeftoverFinder.Find([removed], [new("Contoso Editor", "Contoso.Editor", "2", "")], [], _folders));
    }

    [Theory]
    [InlineData("Microsoft.Windows")]
    [InlineData("Microsoft.Temp")]
    public void Leftovers_UnderThePublisher_NeverOfferSharedFolders(string id)
    {
        Leave($@"Local\{id.Replace('.', '\\')}", 1);

        Assert.Empty(Find(new("x", id, "1", "")));
    }

    /// <summary>La carpeta del programa es normal, pero la de su editor lleva a otra parte.</summary>
    [Fact]
    public void Leftovers_BehindALink_AreNotOffered()
    {
        Leave(@"Datos\Bruma", 1);
        string link = Path.Combine(_folders.Roaming, "Editorial");
        Directory.CreateDirectory(_folders.Roaming);
        MakeLink(link, Path.Combine(_folder, "Datos"));
        Assert.True(Directory.Exists(Path.Combine(link, "Bruma")));

        Assert.Empty(Find(new("Otro nombre", "Editorial.Bruma", "1", "")));
        Directory.Delete(link);
    }

    [Fact]
    public void RecycleBin_KeepsTheFolder()
    {
        string path = Leave("a la papelera", 7);
        var recycleBin = new RecycleBin(() => 0);

        // En la papelera, cada carpeta son dos cosas: $R, que es ella, y $I, que dice de dónde vino. Es la de quien lanza las pruebas: lo que
        // ya había no se mira, y lo de la prueba se quita aunque falle.
        string bin = Path.Combine(Path.GetPathRoot(path)!, "$Recycle.Bin", System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value);
        string[] before = Origins();
        int files = recycleBin.Measure().Files;
        try
        {
            Assert.Equal(RecycleResult.Sent, recycleBin.Send(path));
            Assert.False(Directory.Exists(path));
            Assert.True(recycleBin.Measure().Files > files, "Al medirla no cuenta lo que se acaba de enviar.");
            Assert.Equal(7, new FileInfo(Path.Combine(KeptBy(Assert.Single(Mine())), "datos.bin")).Length);
        }
        finally
        {
            foreach (string origin in Mine())
            {
                if (Directory.Exists(KeptBy(origin))) Directory.Delete(KeptBy(origin), recursive: true);
                File.Delete(origin);
            }
        }

        string[] Origins() => Directory.Exists(bin) ? Directory.GetFiles(bin, "$I*") : [];

        string[] Mine() => [.. Origins().Except(before).Where(f => File.ReadAllText(f, System.Text.Encoding.Unicode).Contains(path, StringComparison.OrdinalIgnoreCase))];

        string KeptBy(string origin) => Path.Combine(bin, "$R" + Path.GetFileName(origin)[2..]);
    }

    private static IEqualityComparer<Leftover> LeftoverComparer { get; } = EqualityComparer<Leftover>.Create(
        (a, b) => a is not null && b is not null && a.Path.Equals(b.Path, StringComparison.OrdinalIgnoreCase) && a.Bytes == b.Bytes && a.Program == b.Program);

    private IReadOnlyList<Leftover> Find(InstalledProgram program) => LeftoverFinder.Find([program], [], [], _folders);

    private static void MakeLink(string path, string target)
    {
        using System.Diagnostics.Process link = System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", path, target]) { CreateNoWindow = true, RedirectStandardOutput = true })!;
        link.WaitForExit();
    }

    private string Leave(string relative, int bytes)
    {
        string path = Directory.CreateDirectory(Path.Combine(_folder, relative)).FullName;
        File.WriteAllBytes(Path.Combine(path, "datos.bin"), new byte[bytes]);
        return path;
    }
}
