using System.Globalization;
using Timonel.Core.Cleanup;
using Timonel.Core.Processes;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>Todo en carpetas de prueba y con una papelera de mentira.</summary>
public sealed class CleanupTests : IDisposable
{
    private static readonly DateTimeOffset _now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);
    private static readonly CultureInfo _culture = CultureInfo.GetCultureInfo("es-ES");

    private readonly string _root = Directory.CreateTempSubdirectory("timonel-cleanup").FullName;
    private readonly CleanupFolders _folders;
    private readonly FakeBin _bin = new();
    private readonly FakeProcesses _processes = new();

    public CleanupTests() => _folders = new CleanupFolders(Path.Combine(_root, "temp"), Path.Combine(_root, "local"));

    public void Dispose()
    {
        foreach (string file in Directory.GetFiles(_root, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(_root, recursive: true);
    }

    // ── Temporales ─────────────────────────────────────────────────────────
    [Fact]
    public void Temp_OnlyLosesWhatHasBeenAloneForAWeek()
    {
        string old = Leave(@"temp\viejo.tmp", 10, days: 30);
        string recent = Leave(@"temp\nuevo.tmp", 10, days: 2);
        string almost = Leave(@"temp\seis días.tmp", 10, days: 6), barely = Leave(@"temp\ocho días.tmp", 10, days: 8);
        string oldFolder = Leave(@"temp\instalador\sub\a.bin", 20, days: 30);
        string mixed = Leave(@"temp\a medias\viejo.bin", 40, days: 30);
        Leave(@"temp\a medias\sub\nuevo.bin", 40, days: 1);

        // Salió ahora de un .zip: su fecha de cambio es antigua, pero acaba de llegar.
        string unzipped = Leave(@"temp\del zip.bin", 80, days: 30);
        File.SetCreationTimeUtc(unzipped, _now.UtcDateTime);

        CleanupCategory temp = Category("Archivos temporales");
        Assert.Equal(TimeSpan.FromDays(7), temp.MinimumAge);
        Assert.Equal(new CleanupAmount(40, 3), Cleaner().Measure(temp));
        Assert.Equal(new CleanupAmount(40, 3), Cleaner().Clean(temp));
        Assert.All([old, barely], p => Assert.False(File.Exists(p), p));
        Assert.False(Directory.Exists(Path.Combine(_folders.Temp, "instalador")), oldFolder);
        Assert.All([recent, almost, mixed, unzipped], p => Assert.True(File.Exists(p), p));
    }

    [Fact]
    public void Temp_KeepsWhatIsRunning_AndThePiecesOfDotNet()
    {
        string running = Leave(@"temp\programa\programa.exe", 10, days: 30);
        string dotnet = Leave(@"temp\.net\app\pieza.dll", 10, days: 30);

        Assert.Equal(default, Cleaner(running).Clean(Category("Archivos temporales")));
        Assert.True(File.Exists(running));
        Assert.True(File.Exists(dotnet));
    }

    /// <summary>Se lee una vez, y lo que se ve que no se puede quitar se deja de leer.</summary>
    [Fact]
    public void Temp_IsReadOnce_AndNoFurtherThanNeeded()
    {
        for (int i = 0; i < 20; i++)
        {
            Leave($@"temp\viejo\{i:00}.bin", 10, days: 30);
            Leave($@"temp\en uso\{i:00}.bin", 10, days: 30);
        }

        Leave(@"temp\en uso\00.bin", 10, days: 1);
        foreach (string folder in new[] { "viejo", "en uso" }) Age(Path.Combine(_folders.Temp, folder), days: 30);
        var read = new List<string>();

        Assert.Equal(new CleanupAmount(200, 20), Cleaner(read.Add).Measure(Category("Archivos temporales")));
        Assert.Equal(20, read.Count(f => f.Contains(@"\viejo\", StringComparison.Ordinal)));
        Assert.Equal(1, read.Count(f => f.Contains(@"\en uso\", StringComparison.Ordinal)));
    }

    /// <summary>Una caché se puede dejar a medias. Lo temporal, no: lo empezado se acaba, y lo siguiente no se toca.</summary>
    [Fact]
    public void Cleaning_CanBeCancelled_AndSaysWhatItDeleted()
    {
        for (int i = 0; i < 5; i++)
        {
            Leave($@"local\npm-cache\_cacache\{i}", 10, days: 0);
            Leave($@"temp\a\{i}", 10, days: 30);
            Leave($@"temp\b\{i}", 10, days: 30);
        }

        using var npm = new CancellationTokenSource();
        Assert.Equal(new CleanupAmount(20, 2), Cleaner(StopAt(npm, 3)).Clean(Category("Caché de npm"), npm.Token));
        Assert.Equal(3, Directory.GetFiles(Path.Combine(_folders.Local, @"npm-cache\_cacache")).Length);
        Assert.Throws<OperationCanceledException>(() => Cleaner().Measure(Category("Caché de npm"), npm.Token));

        // Cinco para ver si se puede, y al segundo de los que ya se borran.
        using var temp = new CancellationTokenSource();
        Assert.Equal(new CleanupAmount(50, 5), Cleaner(StopAt(temp, 7)).Clean(Category("Archivos temporales"), temp.Token));
        Assert.Equal(["b"], Directory.GetDirectories(_folders.Temp).Select(Path.GetFileName));
        Assert.Equal(5, Directory.GetFiles(Path.Combine(_folders.Temp, "b")).Length);

        static Action<string> StopAt(CancellationTokenSource cancellation, int file) => _ =>
        {
            if (--file == 0) cancellation.Cancel();
        };
    }

    /// <summary>Al otro lado de un enlace puede estar cualquier cosa.</summary>
    [Fact]
    public void Links_AreNeverFollowed()
    {
        string outside = Leave(@"fuera\mis datos.txt", 10, days: 30);
        Leave(@"local\npm-cache\_cacache\a", 10, days: 0);
        Link(@"local\npm-cache\enlace", "fuera");
        Link(@"local\npm-cache\_cacache\enlace", "fuera");
        Link(@"local\pnpm-cache", "fuera");

        Assert.Equal(new CleanupAmount(10, 1), Cleaner().Clean(Category("Caché de npm")));
        Assert.Equal(default, Cleaner().Clean(Category("Caché de pnpm")));
        Assert.True(File.Exists(outside));

        // La papelera de Windows no, pero Directory.Delete sí sabe quitar un enlace sin entrar en él.
        foreach (string link in new[] { @"local\npm-cache\enlace", @"local\npm-cache\_cacache\enlace", @"local\pnpm-cache" }) Directory.Delete(Path.Combine(_root, link));
    }

    [Fact]
    public void FilesInUse_AreCounted_AndReadOnlyOnesAreDeleted()
    {
        string busy = Leave(@"local\npm-cache\en uso", 10, days: 0);
        string readOnly = Leave(@"local\npm-cache\solo lectura", 5, days: 0);
        File.SetAttributes(readOnly, FileAttributes.ReadOnly);
        using (File.Open(busy, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.Equal(new CleanupAmount(5, 1, 1), Cleaner().Clean(Category("Caché de npm")));

        Assert.True(File.Exists(busy));
        Assert.True(Directory.Exists(Path.Combine(_folders.Local, "npm-cache")));
    }

    /// <summary>En la misma carpeta que la caché, Edge guarda las contraseñas y los marcadores.</summary>
    [Fact]
    public void Browsers_LoseOnlyTheirCaches()
    {
        const string Data = @"local\Microsoft\Edge\User Data\";
        string[] kept =
        [
            Leave(Data + @"Default\Login Data", 10, 0), Leave(Data + @"Default\Bookmarks", 10, 0), Leave(Data + @"Default\Network\Cookies", 10, 0),
            Leave(Data + @"Default\Service Worker\CacheStorage\x", 10, 0), Leave(Data + "Local State", 10, 0),
        ];
        Leave(Data + @"Default\Cache\Cache_Data\f_1", 3, 0);
        Leave(Data + @"Profile 1\Code Cache\js\x", 4, 0);

        Assert.Equal(new CleanupAmount(7, 2), Cleaner().Clean(Category("Caché de Microsoft Edge")));
        Assert.All(kept, p => Assert.True(File.Exists(p), p));
    }

    [Fact]
    public async Task ViewModel_ShowsWhatIsWorthIt_AndCleansWhatIsChosen()
    {
        Leave(@"temp\grande.tmp", 3 * 1024 * 1024, days: 30);
        Leave(@"local\pip\Cache\poco", 1024, days: 30);
        _bin.Amount = new CleanupAmount(5 * 1024 * 1024, 4);
        CleanupViewModel viewModel = Create();
        await viewModel.AnalyzeAsync();

        Assert.Equal(["Archivos temporales", "Papelera de reciclaje"], viewModel.Rows.Select(r => r.Name));
        Assert.Equal([true, false], viewModel.Rows.Select(r => r.Category.IsSuggested));
        Assert.Equal("8,0 MB", viewModel.Total(viewModel.Rows));

        (string message, bool isFine) = await viewModel.CleanAsync([viewModel.Rows[0]]);
        Assert.Equal(("Se liberaron 3,0 MB.", true), (message, isFine));
        Assert.Equal("Papelera de reciclaje", Assert.Single(viewModel.Rows).Name);
        Assert.Equal(5 * 1024 * 1024UL, _bin.Amount.Bytes);

        Assert.Equal(("Se liberaron 5,0 MB.", true), await viewModel.CleanAsync([viewModel.Rows[0]]));
        Assert.NotEqual("", viewModel.EmptyText);
    }

    [Fact]
    public async Task ViewModel_KeepsWhatIsChosen_UntilItAnalyzesAgain()
    {
        Leave(@"temp\grande.tmp", 3 * 1024 * 1024, days: 30);
        Leave(@"local\Google\Chrome\User Data\Default\Cache\Cache_Data\f_1", 2 * 1024 * 1024, 0);
        Leave(@"local\npm-cache\paquete", 2 * 1024 * 1024, days: 0);
        _processes.Names = ["chrome.exe"];
        CleanupViewModel viewModel = Create();
        await viewModel.AnalyzeAsync();
        CleanupRow temp = viewModel.Rows[0], chrome = viewModel.Rows[1], npm = viewModel.Rows[2];
        Assert.Equal([temp], viewModel.Chosen);

        viewModel.Choose([npm, chrome], []);
        Assert.True(chrome.IsBlocked);
        Assert.Equal([temp, npm], viewModel.Chosen);

        viewModel.Choose([], [temp]);
        Assert.Equal([npm], viewModel.Chosen);

        await viewModel.AnalyzeAsync();
        Assert.Equal(["Archivos temporales"], viewModel.Chosen.Select(r => r.Name));

        // Después de limpiar no queda nada marcado, ni lo sugerido que siga ahí.
        await viewModel.CleanAsync([viewModel.Rows[2]]);
        Assert.Contains(viewModel.Rows, r => r.Category.IsSuggested);
        Assert.Empty(viewModel.Chosen);
    }

    [Fact]
    public async Task Analysis_ThatIsCancelled_KeepsThePreviousOne()
    {
        Leave(@"temp\grande.tmp", 3 * 1024 * 1024, days: 30);
        CleanupViewModel viewModel = Create();
        _processes.OnRead = viewModel.Cancel;
        await viewModel.AnalyzeAsync();
        Assert.Equal(("", "Análisis cancelado.", true), (viewModel.Working, viewModel.EmptyText, viewModel.HasAnalyzed));
        Assert.Empty(viewModel.Rows);

        _processes.OnRead = null;
        await viewModel.AnalyzeAsync();
        CleanupRow row = Assert.Single(viewModel.Rows);

        _processes.OnRead = viewModel.Cancel;
        await viewModel.AnalyzeAsync();
        Assert.Same(row, Assert.Single(viewModel.Rows));
        Assert.Equal([row], viewModel.Chosen);
        Assert.Equal("", viewModel.EmptyText);
    }

    [Fact]
    public async Task Cleaning_ThatIsCancelled_DoesNotLeaveAStaleList()
    {
        string old = Leave(@"temp\grande.tmp", 3 * 1024 * 1024, days: 30);
        _bin.Amount = new CleanupAmount(5 * 1024 * 1024, 4);
        CleanupViewModel viewModel = Create();
        await viewModel.AnalyzeAsync();

        _processes.OnRead = viewModel.Cancel;
        Assert.Equal(("Limpieza cancelada. No se liberó nada.", true), await viewModel.CleanAsync([.. viewModel.Rows]));
        Assert.True(File.Exists(old));
        Assert.Equal(4, _bin.Amount.Files);
        Assert.Empty(viewModel.Rows);
        Assert.Empty(viewModel.Chosen);
        Assert.Equal(("", "Vuelve a analizar para ver lo que queda."), (viewModel.Working, viewModel.EmptyText));

        _processes.OnRead = null;
        await viewModel.AnalyzeAsync();
        Assert.Equal(2, viewModel.Rows.Count);
    }

    /// <summary>También si se abrió después de analizar.</summary>
    [Theory]
    [InlineData(@"Google\Chrome", "chrome.exe", "Google Chrome")]
    [InlineData(@"Microsoft\Edge", "msedge.exe", "Microsoft Edge")]
    [InlineData(@"BraveSoftware\Brave-Browser", "brave.exe", "Brave")]
    public async Task OpenBrowsers_AreNotCleaned(string folder, string imageName, string name)
    {
        string cache = Leave($@"local\{folder}\User Data\Default\Cache\Cache_Data\f_1", 2 * 1024 * 1024, 0);
        CleanupViewModel viewModel = Create();
        await viewModel.AnalyzeAsync();
        Assert.False(viewModel.Rows[0].IsBlocked);

        _processes.Names = [imageName];
        (string message, bool isFine) = await viewModel.CleanAsync([viewModel.Rows[0]]);
        Assert.Equal(($"No se liberó nada. No se pudo limpiar: Caché de {name}. Cierra lo que lo esté usando y vuelve a intentarlo.", false), (message, isFine));
        Assert.True(File.Exists(cache));
        Assert.True(viewModel.Rows[0].IsBlocked);
        Assert.StartsWith("Está abierto", viewModel.Rows[0].Detail);
    }

    [Theory]
    [InlineData(@"C:\Users\Ana")]
    [InlineData(@"c:\users\ANA\")]
    [InlineData(@"C:\Users")]
    [InlineData(@"C:\")]
    [InlineData(@"D:\")]
    [InlineData(@"\\servidor\recurso")]
    [InlineData(@"\\?\C:\Users\Ana")]
    [InlineData(@"Temp")]
    [InlineData(@"\Temp")]
    [InlineData("")]
    [InlineData(@"C:\Users\Ana\AppData")]
    [InlineData(@"C:\Users\Ana\AppData\Local")]
    [InlineData(@"C:\Users\Ana\AppData\Roaming")]
    [InlineData(@"C:\Windows")]
    [InlineData(@"C:\Users\Ana\Documents")]
    [InlineData(@"C:\Users\Ana\documents\facturas")]
    [InlineData(@"C:\Users\Ana\Downloads\x\..")]
    [InlineData(@"C:\Users\Ana\.ssh")]
    [InlineData(@"C:\Users\Ana\proyectos\web")]
    [InlineData(@"C:\Users\Ana\AppData\Local\Temporal")]
    [InlineData(@"C:\Users\Anabel")]
    [InlineData(@"E:\Fotos\2025")]
    [InlineData(@"E:\")]
    public void Temp_ThatIsNotTemporary_IsSwappedForTheUsualOne(string path)
    {
        Assert.False(CleanupFolders.IsTemporary(path, Known));
        Assert.Equal(@"C:\Users\Ana\AppData\Local\Temp", CleanupFolders.Choose(path, Known).Temp);
    }

    [Theory]
    [InlineData(@"C:\Users\Ana\AppData\Local\Temp\", @"C:\Users\Ana\AppData\Local\Temp")]
    [InlineData(@"D:\Temp", @"D:\Temp")]
    [InlineData(@"C:\Users\Ana\AppData\Local\Temp\2", @"C:\Users\Ana\AppData\Local\Temp\2")]
    [InlineData(@"E:\Fotos temporales", @"E:\Fotos temporales")]
    [InlineData(@"C:\Windows\Temp", @"C:\Windows\Temp")]
    public void Temp_ThatIsTemporary_IsKept(string path, string expected)
    {
        Assert.True(CleanupFolders.IsTemporary(path, Known));
        Assert.Equal(expected, CleanupFolders.Choose(path, Known).Temp);
    }

    [Fact]
    public void WithoutTheProfile_NoTempCanBeJudged() =>
        Assert.False(CleanupFolders.IsTemporary(@"D:\Temp", Known with { Profile = "" }));

    [Fact]
    public void WithoutLocalAppData_NothingIsOfferedByARelativePath()
    {
        KnownFolders known = Known with { Local = "" };

        CleanupCategory temp = Assert.Single(CleanupCategory.All(CleanupFolders.Choose(@"D:\Temp", known)));
        Assert.Equal([@"D:\Temp"], temp.Folders);
        Assert.Equal(@"D:\Temp", temp.ShownFolder);
        Assert.EndsWith(@"Carpeta: D:\Temp", temp.Description);
        Assert.Empty(CleanupCategory.All(CleanupFolders.Choose(@"C:\Users\Ana", known)));
    }

    [Fact]
    public void RealFolders_StayInsideThisUsersOwn()
    {
        CleanupFolders real = CleanupFolders.OfThisUser;

        Assert.All(CleanupCategory.All(real).SelectMany(c => c.Folders), f =>
        {
            Assert.True(Path.IsPathFullyQualified(f));
            Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + '\\', Path.GetFullPath(f), StringComparison.OrdinalIgnoreCase);
            Assert.NotEqual(real.Local, f, StringComparer.OrdinalIgnoreCase);
        });
    }

    // ── Archivos grandes ───────────────────────────────────────────────────
    [Fact]
    public void LargeFiles_AreFoundBySize_AndThoseOfProgramsAreMarked()
    {
        Big(@"usuario\Videos\boda.mp4", 300);
        Big(@"usuario\AppData\Local\app\datos.vhdx", 200);
        Big(@"usuario\.android\imagen.img", 150);
        Big(@"windows\pieza.dll", 120);
        Big(@"usuario\código\web\node_modules\x\nativo.node", 115);
        Big(@"usuario\código\ml\.venv\tensor.pyd", 110);
        Big(@"usuario\.suelto.iso", 105);
        Big(@"otro disco\web\node_modules\y\nativo2.node", 104);
        Big(@"otro disco\repositorio\.git\objects\pack\todo.pack", 103);
        Big(@"otro disco\repositorio\modelo.bin", 102);
        Big(@"usuario\pequeño.bin", 99);
        Link(@"usuario\enlace", "windows");
        IReadOnlyList<LargeFile> files = Finder().Find(_root, null, CancellationToken.None);

        Assert.Equal(["boda.mp4", "datos.vhdx", "imagen.img", "pieza.dll", "nativo.node", "tensor.pyd", ".suelto.iso", "nativo2.node", "todo.pack", "modelo.bin"], files.Select(f => Path.GetFileName(f.Path)));
        Assert.Equal([false, true, true, true, true, true, false, true, true, false], files.Select(f => f.IsFromProgram));
        Directory.Delete(Path.Combine(_root, @"usuario\enlace"));
    }

    [Fact]
    public void Search_CanBeCancelled()
    {
        Directory.CreateDirectory(Path.Combine(_root, "a"));

        Assert.Throws<OperationCanceledException>(() => Finder().Find(_root, null, new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task LargeFiles_GoToTheBin_ButNeverThoseOfPrograms()
    {
        Big(@"usuario\boda.mp4", 300);
        Big(@"usuario\atascado.iso", 200);
        Big(@"usuario\AppData\disco.vhdx", 150);
        _bin.Stuck = "atascado.iso";
        var viewModel = new LargeFilesViewModel(Finder(), _bin, _culture);
        await viewModel.FindAsync(viewModel.UserFolder);
        Assert.StartsWith("3 archivos en ", viewModel.Summary);

        (string message, bool isFine) = await viewModel.RecycleAsync([.. viewModel.Rows]);
        Assert.Equal("1 archivo está en la papelera. Vacíala para liberar 300,0 MB. 1 no se pudo mover: está en uso o hace falta ser administrador.", message);
        Assert.False(isFine);
        Assert.Equal(["boda.mp4", "atascado.iso"], _bin.Sent);
        Assert.Equal(["atascado.iso", "disco.vhdx"], viewModel.Rows.Select(r => r.Name));
        Assert.Equal($"2 archivos en {viewModel.UserFolder}: 350,0 MB", viewModel.Summary);

        await viewModel.FindAsync(Path.Combine(_root, "no existe"));
        Assert.StartsWith("No se puede leer", viewModel.EmptyText);
    }

    [Fact]
    public async Task LargeFiles_CanBeCancelled_OnlyWhileSearching()
    {
        Big(@"usuario\boda.mp4", 300);
        var viewModel = new LargeFilesViewModel(Finder(), _bin, _culture);
        List<bool> offered = [];
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(viewModel.Working) && viewModel.Working.Length > 0) offered.Add(viewModel.IsSearching);
        };

        await viewModel.FindAsync(viewModel.UserFolder);
        Assert.False(viewModel.IsSearching);
        await viewModel.RecycleAsync([.. viewModel.Rows]);

        Assert.Equal([true, false], offered);
        Assert.False(viewModel.IsSearching);
    }

    [Fact]
    public async Task LargeFiles_ThatTheUserKeeps_AreNotAFailure_AndTheLastOneLeavesNoSummary()
    {
        Big(@"usuario\boda.mp4", 300);
        (_bin.Stuck, _bin.Declines) = ("boda.mp4", true);
        var viewModel = new LargeFilesViewModel(Finder(), _bin, _culture);
        await viewModel.FindAsync(viewModel.UserFolder);

        (string message, bool isFine) = await viewModel.RecycleAsync([.. viewModel.Rows]);
        Assert.Equal("1 se queda donde estaba: no cabía en la papelera y no quisiste borrarlo del todo.", message);
        Assert.True(isFine);
        Assert.Equal($"1 archivo en {viewModel.UserFolder}: 300,0 MB", viewModel.Summary);

        _bin.Stuck = "otro";
        await viewModel.RecycleAsync([.. viewModel.Rows]);
        Assert.Equal(("", "Ya no queda ninguno de los que se encontraron."), (viewModel.Summary, viewModel.EmptyText));
    }

    /// <summary>Entrar en la papelera o en los puntos de restauración, o descargar lo que solo está en la nube, no sirve para liberar sitio.</summary>
    [Fact]
    public void LargeFiles_SkipWhatWindowsKeepsForItself_AndWhatIsOnlyInTheCloud()
    {
        Big(@"usuario\$Recycle.Bin\S-1-5\$RBORRADO.mp4", 300);
        Big(@"usuario\system volume information\punto", 300);
        Big(@"usuario\nube.mp4", 300);
        Big(@"usuario\de Windows.sys", 300);
        File.SetAttributes(Path.Combine(_root, @"usuario\nube.mp4"), FileAttributes.Offline);
        File.SetAttributes(Path.Combine(_root, @"usuario\de Windows.sys"), FileAttributes.System);

        LargeFile file = Assert.Single(Finder().Find(_root, null, CancellationToken.None));
        Assert.Equal(("de Windows.sys", true), (Path.GetFileName(file.Path), file.IsFromProgram));
    }

    /// <summary>Inventadas, con las imágenes en otra unidad: no se toca nada del equipo.</summary>
    private static KnownFolders Known => new(
        @"C:\Users\Ana", @"C:\Users\Ana\AppData\Local", @"C:\Users\Ana\AppData\Roaming", @"C:\Windows",
        [@"C:\Users\Ana\Documents", @"C:\Users\Ana\Downloads", @"E:\Fotos", ""]);

    private LargeFileFinder Finder() => new(Path.Combine(_root, "usuario"), [Path.Combine(_root, "windows")]);

    private CleanupCategory Category(string name) => CleanupCategory.All(_folders).Single(c => c.Name == name);

    private static Cleaner Cleaner(params string[] running) => new(_now, running);

    /// <summary>Uno que avisa de cada archivo que lee, por orden de nombre.</summary>
    private static Cleaner Cleaner(Action<string> onRead) => new(_now, [], folder => folder.EnumerateFiles().OrderBy(f => f.Name).Select(f =>
    {
        onRead(f.FullName);
        return f;
    }));

    private CleanupViewModel Create() => new(() => CleanupCategory.All(_folders), _bin, _processes, new FixedTime(), _culture);

    private string Leave(string relative, int bytes, int days)
    {
        string path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
        for (string item = path; item.Length > _root.Length; item = Path.GetDirectoryName(item)!) Age(item, days);
        return path;
    }

    private static void Age(string item, int days)
    {
        DateTime when = _now.UtcDateTime.AddDays(-days);
        Directory.SetCreationTimeUtc(item, when);
        Directory.SetLastWriteTimeUtc(item, when);
    }

    /// <summary>Con el tamaño puesto pero sin escribir nada: no tarda.</summary>
    private void Big(string relative, int megabytes)
    {
        string path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using FileStream file = File.Create(path);
        file.SetLength(megabytes * 1024L * 1024);
    }

    private void Link(string relative, string target)
    {
        Directory.CreateDirectory(Path.Combine(_root, target));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_root, relative))!);
        using var link = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
            "cmd.exe", ["/c", "mklink", "/J", Path.Combine(_root, relative), Path.Combine(_root, target)])
        { CreateNoWindow = true, RedirectStandardOutput = true })!;
        link.WaitForExit();
        Assert.True(Directory.Exists(Path.Combine(_root, relative)));
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private sealed class FakeProcesses : IProcessReader
    {
        public string[] Names { get; set; } = [];

        /// <summary>Lo que pasa mientras se lee.</summary>
        public Action? OnRead { get; set; }

        public ProcessReading Read()
        {
            OnRead?.Invoke();
            return new(TimeSpan.Zero, [.. Names.Select((n, i) => new ProcessSnapshot { Id = i + 10, StartTime = 1, ImageName = n, DisplayName = n })]);
        }
    }

    private sealed class FakeBin : IRecycleBin
    {
        public CleanupAmount Amount { get; set; }

        public string Stuck { get; set; } = "";

        /// <summary>Si con el atascado es el usuario quien dice que no.</summary>
        public bool Declines { get; set; }

        public List<string> Sent { get; } = [];

        public CleanupAmount Measure() => Amount;

        public bool Empty()
        {
            Amount = default;
            return true;
        }

        public RecycleResult Send(string path)
        {
            Sent.Add(Path.GetFileName(path));
            return !path.EndsWith(Stuck, StringComparison.Ordinal) ? RecycleResult.Sent : Declines ? RecycleResult.Declined : RecycleResult.Failed;
        }
    }
}
