using System.Globalization;
using System.Text;
using Timonel.Core.Programs;
using Timonel.Core.Storage;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>El lote con un solo permiso, las listas en un archivo y el aviso de novedades.</summary>
public sealed class BatchTests : IDisposable
{
    private const string Pipe = "timonel-0123456789abcdef0123456789abcdef";

    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-batch").FullName;
    private readonly FakeWinget _winget = new();
    private readonly FakeElevatedWinget _elevated = new();
    private readonly AppSettings _settings = new() { SinglePermission = true };
    private readonly ManualTime _time = new();
    private readonly UpdatesViewModel _updates;
    private readonly InstalledViewModel _installed;
    private readonly CatalogueViewModel _catalogue;
    private bool _isAsking;

    public BatchTests()
    {
        var worker = new ProgramWorker();
        var permission = new SinglePermission(_elevated, _settings);
        CultureInfo culture = CultureInfo.GetCultureInfo("es-ES");
        var history = new UpdateHistory(new JsonFile<List<UpdateRecord>>(Path.Combine(_folder, "updates.json")));
        _updates = new UpdatesViewModel(_winget, worker, permission, history, _settings, () => { }, _time, culture);
        _installed = new InstalledViewModel(_winget, worker, (_, _) => [], _settings, _time, culture);
        _catalogue = new CatalogueViewModel(_winget, worker, permission, _installed, _settings);
        _winget.Updates = [new("Alfa", "a.alfa", "1", "2", "winget"), new("Beta", "a.beta", "1", "2", "winget"), new("Gama", "XP8K0J757HHRDW", "1", "2", "msstore")];
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // ── Un solo permiso ────────────────────────────────────────────────────
    [Fact]
    public async Task SinglePermission_TakesTheWingetOnes_AndLeavesTheStoreToTheNormalWay()
    {
        await _updates.CheckAsync();
        string summary = await _updates.UpdateAsync([.. _updates.Rows]);

        Assert.Equal("Se actualizaron 3 programas.", summary);
        Assert.Equal(["Update a.alfa a.beta"], _elevated.Opened);
        Assert.Equal(["a.alfa", "a.beta"], _elevated.Asked);
        Assert.Equal(["XP8K0J757HHRDW"], _winget.Asked);
        Assert.Equal(1, _elevated.Released);
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 1)]
    public async Task SinglePermission_IsNotUsed_WhenItIsOffOrThereIsOnlyOne(bool isOn, int count)
    {
        _settings.SinglePermission = isOn;
        await _updates.CheckAsync();
        UpdateRow[] rows = [.. _updates.Rows.Take(count)];
        Assert.Contains("con cada uno", _updates.DescribePermission(rows));
        await _updates.UpdateAsync(rows);

        Assert.Empty(_elevated.Opened);
        Assert.Equal(count, _winget.Asked.Count);
    }

    [Fact]
    public async Task PermissionDenied_StopsEverything_AndSaysWhy()
    {
        _elevated.IsDenied = true;
        await _updates.CheckAsync();

        Assert.Equal("No diste permiso de administrador. Quedan 3 sin actualizar.", await _updates.UpdateAsync([.. _updates.Rows]));
        Assert.All(_updates.Rows, r => Assert.Equal(ProgramStatus.None, r.Status));
        Assert.Empty(_winget.Asked);
    }

    [Fact]
    public async Task InstallersThatRefuseAdministrator_GoTheNormalWay()
    {
        _elevated.Results["a.beta"] = new(unchecked((int)0x8A150056), "");
        await _updates.CheckAsync();
        await _updates.UpdateAsync([.. _updates.Rows.Take(2)]);

        Assert.Equal(["a.beta"], _winget.Asked);
        Assert.Equal(ProgramStatus.Done, _updates.Rows[1].Status);
    }

    // ── El encargo ─────────────────────────────────────────────────────────
    [Fact]
    public void Order_SurvivesTheCommandLine()
    {
        ProgramOrder order = ProgramOrder.Create(ProgramVerb.Install, true, Pipe, ["Git.Git", "Notepad++.Notepad++", "7zip.7zip"])!;
        ProgramOrder read = ProgramOrder.Parse(order.ToArguments())!;

        Assert.Equal((order.Verb, order.IsSilent, order.Pipe), (read.Verb, read.IsSilent, read.Pipe));
        Assert.Equal(order.Ids, read.Ids);
    }

    [Theory]
    [InlineData("Git")]
    [InlineData("--source.x")]
    [InlineData("-e.x")]
    [InlineData("a b.c")]
    [InlineData("a\".b")]
    [InlineData(@"ARP\Machine.X64")]
    [InlineData("a..b")]
    [InlineData("a.b\n")]
    [InlineData("a.*")]
    [InlineData("")]
    public void Order_RejectsWhatIsNotACatalogueId(string id)
    {
        Assert.Null(ProgramOrder.Create(ProgramVerb.Update, true, Pipe, ["Git.Git", id]));
        Assert.Null(ProgramOrder.Parse([ProgramOrder.Switch, "Update", "silent", Pipe, "Git.Git", id]));
    }

    [Theory]
    [InlineData("Uninstall", "silent", Pipe)]
    [InlineData("0", "silent", Pipe)]
    [InlineData("update", "silent", Pipe)]
    [InlineData("Update", "otro", Pipe)]
    [InlineData("Update", "silent", "otra-tuberia")]
    [InlineData("Update", "silent", @"timonel-0123456789abcdef0123456789abcde\")]
    public void Order_RejectsWhatItDoesNotKnow(string verb, string mode, string pipe) =>
        Assert.Null(ProgramOrder.Parse([ProgramOrder.Switch, verb, mode, pipe, "Git.Git"]));

    // ── El proceso elevado, con su tubería de verdad y sin permisos ────────
    [Fact]
    public async Task Worker_ReportsProgressAndResults_AndEndsWhenItIsReleased()
    {
        string winget = Script("""
            Write-Host 'Descargando https://example.test/a.exe'
            [Console]::Write("`r  2.0 MB / 4.0 MB`r`n")
            Write-Host 'Instalando el programa'
            Write-Host ($args -join ' ')
            if ($args -contains 'a.beta') { exit 5 }
            """);
        Task<int> exit = null!;
        var elevated = new ElevatedWinget(arguments => exit = WingetWorker.RunAsync(arguments, winget), true);
        var seen = new List<UpdateProgress>();
        await using (IElevatedBatch batch = await elevated.OpenAsync(ProgramVerb.Update, true, ["a.alfa", "a.beta"]))
        {
            WingetResult second = await batch.RunAsync("a.beta", new Recorder(seen.Add), CancellationToken.None);
            Assert.Equal(5, second.ExitCode);
            Assert.Contains("--id a.beta --exact", second.Output);
            Assert.Contains("--source winget", second.Output);
            Assert.Contains(new UpdateProgress(UpdatePhase.Downloading, 50), seen);
            Assert.Equal(UpdatePhase.Installing, seen[^1].Phase);

            Assert.True((await batch.RunAsync("A.ALFA", new Recorder(seen.Add), CancellationToken.None)).Succeeded);
            Assert.False(exit.IsCompleted);

            // Repetir uno no estaba en lo aprobado.
            Assert.Contains("se cerró", (await batch.RunAsync("a.alfa", new Recorder(seen.Add), CancellationToken.None)).Output);
        }

        Assert.Equal(0, await exit.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    /// <summary>
    /// El siguiente se pide en cuanto llega el final del anterior, y el otro lado puede no haberse dado aún por libre. Con pocos programas
    /// casi nunca coincidía: por eso son tantos, y no hacen nada.
    /// </summary>
    [Fact]
    public async Task Worker_TakesTheNextOne_AsSoonAsItAnswers()
    {
        string winget = Path.Combine(_folder, "nada.cmd");
        File.WriteAllText(winget, "@exit /b 0");
        string[] ids = [.. Enumerable.Range(0, 60).Select(i => $"a.programa{i}")];
        await using IElevatedBatch batch = await new ElevatedWinget(arguments => WingetWorker.RunAsync(arguments, winget), true).OpenAsync(ProgramVerb.Update, true, ids);

        foreach (string id in ids)
        {
            WingetResult result = await batch.RunAsync(id, new Recorder(_ => { }), CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(20));
            Assert.True(result.Succeeded, $"{id}: {result.Output}");
        }
    }

    [Theory]
    [InlineData("'Descargando https://example.test/a.exe'", true)]
    [InlineData("'Descargando https://example.test/a.exe', 'Hash verificado'", false)]
    public async Task Worker_OnlyCutsADownload(string lines, bool isCut)
    {
        string done = Path.Combine(_folder, "terminado.txt");
        string winget = Script($"{lines} | ForEach-Object {{ Write-Host $_ }}\nStart-Sleep -Seconds 2\nSet-Content '{done}' 'ok'");
        var elevated = new ElevatedWinget(arguments => WingetWorker.RunAsync(arguments, winget), true);
        await using IElevatedBatch batch = await elevated.OpenAsync(ProgramVerb.Install, true, ["a.alfa"]);
        using var cancellation = new CancellationTokenSource();
        UpdatePhase wanted = isCut ? UpdatePhase.Downloading : UpdatePhase.Installing;
        Task<WingetResult> work = batch.RunAsync("a.alfa", new Recorder(p => { if (p.Phase == wanted) cancellation.Cancel(); }), cancellation.Token);

        if (isCut) await Assert.ThrowsAnyAsync<OperationCanceledException>(() => work);
        else Assert.True((await work).Succeeded);
        Assert.Equal(!isCut, File.Exists(done));
    }

    /// <summary>Si Timonel se cierra, el instalador en marcha termina y el proceso con permisos no se queda vivo.</summary>
    [Fact]
    public async Task Worker_FinishesTheInstaller_WhenTimonelGoesAway()
    {
        string done = Path.Combine(_folder, "terminado.txt");
        string winget = Script($"Write-Host 'Descargando https://example.test/a.exe'\nWrite-Host 'Instalando'\nStart-Sleep -Seconds 2\nWrite-Host 'Listo'\nSet-Content '{done}' 'ok'");
        Task<int> exit = null!;
        var installing = new TaskCompletionSource();
        IElevatedBatch batch = await new ElevatedWinget(arguments => exit = WingetWorker.RunAsync(arguments, winget), true).OpenAsync(ProgramVerb.Update, true, ["a.alfa"]);
        Task<WingetResult> work = batch.RunAsync("a.alfa", new Recorder(p => { if (p.Phase == UpdatePhase.Installing) installing.TrySetResult(); }), CancellationToken.None);
        await installing.Task.WaitAsync(TimeSpan.FromSeconds(20));
        await batch.DisposeAsync();

        Assert.False((await work).Succeeded);
        Assert.Equal(0, await exit.WaitAsync(TimeSpan.FromSeconds(20)));
        Assert.True(File.Exists(done));
    }

    /// <summary>Si el proceso con permisos muere mientras escribe, su última línea llega a medias.</summary>
    [Theory]
    [InlineData("{\"ExitCo")]
    [InlineData("null\n")]
    public async Task Worker_ThatDiesWhileTalking_IsAFailure(string last)
    {
        var elevated = new ElevatedWinget(arguments => DieAsync(ProgramOrder.Parse(arguments)!.Pipe, last), true);
        await using IElevatedBatch batch = await elevated.OpenAsync(ProgramVerb.Update, true, ["a.alfa", "a.beta"]);

        foreach (string id in new[] { "a.alfa", "a.beta" })
        {
            WingetResult result = await batch.RunAsync(id, new Recorder(_ => { }), CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.False(result.Succeeded);
            Assert.Contains("se cerró", result.Output);
        }
    }

    private static async Task DieAsync(string name, string last)
    {
        await using var pipe = new System.IO.Pipes.NamedPipeClientStream(".", name, System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
        await pipe.ConnectAsync(5000);
        _ = await pipe.ReadAsync(new byte[16]);
        await pipe.WriteAsync(System.Text.Encoding.UTF8.GetBytes(last));
    }

    /// <summary>Un ejecutable vacío falla de una forma que nadie había previsto. Sin un final, Timonel se quedaría esperando.</summary>
    [Fact]
    public async Task Worker_ThatFailsUnexpectedly_StillAnswers()
    {
        var elevated = new ElevatedWinget(arguments => WingetWorker.RunAsync(arguments, ""), true);
        await using IElevatedBatch batch = await elevated.OpenAsync(ProgramVerb.Update, true, ["a.alfa"]);

        Assert.Equal(-1, (await batch.RunAsync("a.alfa", new Recorder(_ => { }), CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10))).ExitCode);
    }

    [Fact]
    public async Task Worker_ThatNeverConnects_IsExplained()
    {
        var elevated = new ElevatedWinget(_ => Task.CompletedTask, true);

        WingetException error = await Assert.ThrowsAsync<WingetException>(() => elevated.OpenAsync(ProgramVerb.Update, true, ["a.alfa"]));
        Assert.Contains("no contesta", error.Message);
        Assert.NotEqual(0, await WingetWorker.RunAsync([ProgramOrder.Switch, "Update"], "x"));
    }

    /// <summary>Windows marca así a un administrador que corre sin sus permisos: el grupo está, pero solo sirve para denegar.</summary>
    [Fact]
    public void Elevation_IsOfferedOnlyToAdministratorsWithoutTheirPermissions()
    {
        using System.Security.Principal.WindowsIdentity me = System.Security.Principal.WindowsIdentity.GetCurrent();
        bool isLimited = me.Claims.Any(c => c.Type == System.Security.Claims.ClaimTypes.DenyOnlySid && c.Value == "S-1-5-32-544");

        Assert.Equal(isLimited, ElevatedWinget.AsAdministrator(() => 0).IsAvailable);
    }

    [Fact]
    public void PackagedWinget_IsTheOneOnlyWindowsCanWrite() =>
        Assert.StartsWith(@"C:\Program Files\WindowsApps\Microsoft.DesktopAppInstaller_", PackagedWinget.Find(), StringComparison.OrdinalIgnoreCase);

    // ── Listas ─────────────────────────────────────────────────────────────
    [Fact]
    public void List_KeepsWhatCanBeInstalledElsewhere()
    {
        InstalledProgram[] programs = [new("Git", "Git.Git", "2.5", "winget"), new("Audacity", "XP8K0J757HHRDW", "3.7", "msstore"), new("Mi app", @"ARP\Machine\X64\Mi app", "1", "")];
        string json = ProgramList.Write(programs, DateTimeOffset.UnixEpoch);
        (IReadOnlyList<CatalogueProgram> read, int skipped) = ProgramList.Read(json);

        Assert.Equal([new("Git", "Git.Git", "", "winget"), new("Audacity", "XP8K0J757HHRDW", "", "msstore")], read);
        Assert.Equal(0, skipped);
        Assert.DoesNotContain("Mi app", json);
    }

    /// <summary>La lista que escribe winget no lleva nombres. Y el archivo lo puede haber escrito cualquiera.</summary>
    [Fact]
    public void List_FromElsewhere_IsNotTrusted()
    {
        const string Json = """
            {"Sources":[
              {"Packages":[{"PackageIdentifier":"Git.Git"},{"PackageIdentifier":"git.git"},{"PackageIdentifier":"--override"},{"PackageIdentifier":"a b.c"}],"SourceDetails":{"Name":"winget","Argument":"https://mal.test"}},
              {"Packages":[{"PackageIdentifier":"Malo.Programa"}],"SourceDetails":{"Name":"otro","Argument":"https://mal.test"}}]}
            """;
        (IReadOnlyList<CatalogueProgram> read, int skipped) = ProgramList.Read(Json);

        Assert.Equal([new("Git.Git", "Git.Git", "", "winget")], read);
        Assert.Equal(3, skipped);
    }

    /// <summary>El nombre sale en la pregunta de instalar: no puede esconder ni imitar lo que va detrás.</summary>
    [Theory]
    [InlineData(@"7-Zip\n\n\r\nOtra", "7-Zip Otra")]
    [InlineData(@" 7-Zip\u2028\u2029, de winget\t ", "7-Zip , de winget")]
    [InlineData(@"7\u202E-Zip\u200B\u0007", "7-Zip")]
    [InlineData(@"\n\u202E", "A.B")]
    public void ImportedName_IsASingleCleanLine(string written, string expected)
    {
        CatalogueProgram program = Assert.Single(ProgramList.Read(ListOf(written)).Programs);

        Assert.Equal(("A.B", expected), (program.Id, program.Name));
    }

    [Fact]
    public void ImportedName_HasALimit() => Assert.Equal(120, Assert.Single(ProgramList.Read(ListOf(new string('a', 5000))).Programs).Name.Length);

    private static string ListOf(string name) =>
        $$"""{ "Sources": [{ "SourceDetails": { "Name": "winget" }, "Packages": [{ "PackageIdentifier": "A.B", "Name": "{{name}}" }] }] }""";

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"Sources":3}""")]
    [InlineData("""{"Sources":[{"Packages":[{"PackageIdentifier":7}],"SourceDetails":{"Name":"winget"}}]}""")]
    public void List_ThatIsNotOne_IsRejected(string json) => Assert.Throws<FormatException>(() => ProgramList.Read(json));

    [Fact]
    public async Task Import_ShowsWhatIsMissing_AndInstallsItWithOnePermission()
    {
        _winget.Installed = [new("Git", "Git.Git", "2.5", "winget"), new("VCLibs", "Microsoft.VCLibs.14", "14", "winget")];
        InstalledProgram[] list = [.. _winget.Installed, new("VLC", "VideoLAN.VLC", "3", "winget"), new("7-Zip", "7zip.7zip", "26", "winget")];
        IReadOnlyList<CatalogueRow> missing = await _catalogue.ImportAsync("mia.json", () => Task.FromResult(ProgramList.Write(list, DateTimeOffset.UnixEpoch)));

        Assert.Equal(["7-Zip", "VLC"], missing.Select(r => r.Name));
        Assert.Equal("De «mia.json»: 4 programas, 2 ya instalados", _catalogue.Summary);
        Assert.Contains("una sola vez", _catalogue.DescribePermission(missing));
        Assert.Equal("Se instalaron 2 programas.", await _catalogue.InstallAsync(missing));
        Assert.Equal(["Install 7zip.7zip VideoLAN.VLC"], _elevated.Opened);

        await _catalogue.SearchAsync("vlc");
        Assert.Equal("", _catalogue.Summary);
    }

    [Fact]
    public async Task Import_ThatFails_SaysWhy()
    {
        Assert.Empty(await _catalogue.ImportAsync("mal.json", () => Task.FromResult("hola")));
        Assert.Contains("no es una lista", _catalogue.EmptyText);
        Assert.Empty(await _catalogue.ImportAsync("mal.json", () => throw new IOException()));
        Assert.Contains("No se pudo leer", _catalogue.EmptyText);
        Assert.False(_catalogue.IsSearching);
    }

    [Fact]
    public async Task Export_LeavesOutWhatIsInNoCatalogue()
    {
        _winget.Installed = [new("Git", "Git.Git", "2.5", "winget"), new("Mi app", @"ARP\Machine\X64\Mi app", "1", ""), new("VCLibs", "Microsoft.VCLibs.14", "14", "winget")];
        await _installed.EnsureLoadedAsync();
        (IReadOnlyList<InstalledProgram> programs, int left) = _installed.ToExport();

        Assert.Equal("Git", Assert.Single(programs).Name);
        Assert.Equal(1, left);
    }

    // ── Avisos ─────────────────────────────────────────────────────────────
    [Fact]
    public async Task Watch_TellsOnlyWhatIsNew_OnceADay()
    {
        _settings.NotifyUpdates = true;
        var notices = new List<string>();
        var watch = new UpdateWatch(_updates, _settings, _time, () => _isAsking);
        watch.Found += (title, text) => notices.Add($"{title}: {text}");

        await watch.CheckAsync();
        Assert.Equal(["Hay 3 actualizaciones nuevas: Alfa, Beta y Gama. Están en Programas."], notices);
        Assert.Equal(3, _updates.PendingCount);

        // Ni el mismo día, ni al siguiente si no hay nada que no se haya contado ya.
        _winget.Updates = [.. _winget.Updates.Take(2), new("Gama", "XP8K0J757HHRDW", "1", "3", "msstore")];
        await watch.CheckAsync();
        Assert.Single(notices);
        _time.Now += UpdateWatch.Interval;
        await watch.CheckAsync();
        Assert.Equal("Hay 1 actualización nueva: Gama 3. Está en Programas.", notices[^1]);
        _time.Now += UpdateWatch.Interval;
        await watch.CheckAsync();
        Assert.Equal(2, notices.Count);
    }

    [Fact]
    public async Task Watch_KeepsQuiet_WhenItIsOff_AndTriesAgainAfterAFailure()
    {
        int notices = 0;
        var watch = new UpdateWatch(_updates, _settings, _time, () => _isAsking);
        watch.Found += (_, _) => notices++;
        await watch.CheckAsync();
        Assert.False(_updates.HasChecked);

        // La lista no cambia debajo de una pregunta, que puede ser sobre ella.
        _settings.NotifyUpdates = true;
        _isAsking = true;
        await watch.CheckAsync();
        Assert.False(_updates.HasChecked);

        _isAsking = false;
        _winget.Problem = "sin conexión";
        await watch.CheckAsync();
        _winget.Problem = null;
        await watch.CheckAsync();
        Assert.Equal(1, notices);
    }

    [Fact]
    public async Task Watch_DoesNotRepeatWhatTheUserAlreadySaw_NorTellWhatIsHidden()
    {
        _settings.NotifyUpdates = true;
        _settings.ExcludedUpdates = ["b.oculto"];
        var watch = new UpdateWatch(_updates, _settings, _time, () => _isAsking);
        watch.Found += (_, _) => Assert.Fail("No había nada nuevo.");
        await _updates.CheckAsync();

        _time.Now += UpdateWatch.Interval;
        _winget.Updates = [.. _winget.Updates, new("Oculto", "b.oculto", "1", "2", "winget")];
        await watch.CheckAsync();
        Assert.Equal(_time.Now, _settings.LastUpdateCheck);
    }

    private string Script(string body)
    {
        File.WriteAllText(Path.Combine(_folder, "winget.ps1"), body, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        string launcher = Path.Combine(_folder, "winget.cmd");
        File.WriteAllText(launcher, "@powershell -NoProfile -ExecutionPolicy Bypass -File \"%~dp0winget.ps1\" %*\r\n@exit /b %ERRORLEVEL%\r\n");
        return launcher;
    }

    private sealed class Recorder(Action<UpdateProgress> report) : IProgress<UpdateProgress>
    {
        public void Report(UpdateProgress value) => report(value);
    }

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
