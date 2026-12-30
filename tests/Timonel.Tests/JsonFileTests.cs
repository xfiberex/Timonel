using Timonel.Core.Processes;
using Timonel.Core.Programs;
using Timonel.Core.Services;
using Timonel.Core.Storage;

namespace Timonel.Tests;

public sealed class JsonFileTests : IDisposable
{
    private const string Saved = """["antes"]""";

    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-json").FullName;

    private string FilePath => Path.Combine(_folder, "datos.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void HeldFile_IsReadAsEmpty_AndNeverOverwritten()
    {
        File.WriteAllText(FilePath, Saved);
        TimeSpan waited = TimeSpan.Zero;
        var file = new JsonFile<List<string>>(FilePath, wait => waited += wait);

        using (Hold()) Assert.Empty(file.Load());

        Assert.True(file.IsUnreadable);
        Assert.InRange(waited, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(125));
        Assert.False(file.Save(["después"]));
        Assert.False(file.SaveText("[]"));
        Assert.Equal(Saved, File.ReadAllText(FilePath));
    }

    [Fact]
    public void FileHeldForAMoment_IsReadOnRetry()
    {
        File.WriteAllText(FilePath, Saved);
        FileStream held = Hold();
        var file = new JsonFile<List<string>>(FilePath, _ => held.Dispose());

        Assert.Equal(["antes"], file.Load());

        Assert.False(file.IsUnreadable);
        Assert.True(file.Save(["después"]));
    }

    [Fact]
    public void FileHeldForAMoment_IsSavedOnRetry()
    {
        File.WriteAllText(FilePath, Saved);
        FileStream held = Hold();
        var file = new JsonFile<List<string>>(FilePath, _ => held.Dispose());

        Assert.True(file.SaveText("[]"));

        Assert.Equal("[]", File.ReadAllText(FilePath));
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void HeldFile_IsNotSaved_AndKeepsWhatItHad()
    {
        File.WriteAllText(FilePath, Saved);
        TimeSpan waited = TimeSpan.Zero;
        var file = new JsonFile<List<string>>(FilePath, wait => waited += wait);

        using (Hold()) Assert.False(file.SaveText("[]"));

        Assert.InRange(waited, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(125));
        Assert.Equal(Saved, File.ReadAllText(FilePath));
        Assert.True(file.SaveText("[]"));
    }

    [Fact]
    public void DamagedFile_IsSetAside_AndSavingGoesOn()
    {
        File.WriteAllText(FilePath, "esto no es JSON");
        var file = new JsonFile<List<string>>(FilePath);

        Assert.Empty(file.Load());

        Assert.Equal(FilePath + ".bad", file.DamagedCopy);
        Assert.Equal("esto no es JSON", File.ReadAllText(FilePath + ".bad"));
        Assert.False(file.IsUnreadable);
        Assert.True(file.Save(["después"]));
    }

    /// <summary>Nadie los escribe salvo a mano. Se leían sin queja, y la app fallaba después en cada arranque.</summary>
    [Fact]
    public void NullsInTheSettings_AreLeftOut_WithoutLosingTheRest()
    {
        File.WriteAllText(FilePath, """{ "ProtectedPrograms": null, "DevPrograms": [null, "ruby"], "SkippedUpdates": { "a.b": null, "c.d": "1" }, "DismissedVersion": null, "AutoKill": true }""");
        var file = new JsonFile<AppSettings>(FilePath);
        AppSettings settings = file.Load();

        Assert.Null(file.DamagedCopy);
        Assert.Empty(settings.ProtectedPrograms);
        Assert.Equal(["ruby"], settings.DevPrograms);
        Assert.Equal(("", true), (settings.DismissedVersion, settings.AutoKill));
        Assert.Equal(["c.d"], settings.SkippedUpdates.Keys);
    }

    [Fact]
    public void NullsInAHistory_AreLeftOut_AndARecordWithoutItsDataIsDamage()
    {
        const string Good = """{ "When": "2026-12-29T10:00:00Z", "Name": "node", "ImageName": "node.exe", "Count": 1, "Ports": [null, 3000] }""";
        File.WriteAllText(FilePath, $"[null, {Good}]");
        Assert.Equal([3000], Assert.Single(new JsonFile<List<CloseRecord>>(FilePath).Load()).Ports);

        foreach (string bad in new[] { "[{}]", Good.Replace("[null, 3000]", "null", StringComparison.Ordinal), """[{ "When": "2026-12-29T10:00:00Z", "Name": null }]""" })
        {
            File.WriteAllText(FilePath, bad);
            var file = new JsonFile<List<CloseRecord>>(FilePath);
            Assert.Empty(file.Load());
            Assert.NotNull(file.DamagedCopy);
        }
    }

    /// <summary>Lo que la app escribe se vuelve a leer entero, también lo que puede ir vacío.</summary>
    [Fact]
    public void WhatIsSaved_IsReadBack()
    {
        DateTimeOffset now = new(2026, 12, 29, 10, 0, 0, TimeSpan.Zero);
        UpdateRecord[] updates = [new(now, "Aldaba", "1", "2", null), new(now, "Brújula", "1", "2", "Está abierto")];
        var file = new JsonFile<List<UpdateRecord>>(FilePath);
        Assert.True(file.Save([.. updates]));
        Assert.Equal(updates, file.Load());

        ServiceChange change = new("Spooler", "Cola", StartMode.Automatic, StartMode.Manual, now);
        var services = new JsonFile<List<ServiceChange>>(FilePath);
        Assert.True(services.Save([change]));
        Assert.Equal([change], services.Load());

        var settings = new JsonFile<AppSettings>(FilePath);
        Assert.True(settings.Save(new AppSettings { ProtectedPrograms = ["node"], LastUpdateCheck = now }));
        Assert.Equal(["node"], settings.Load().ProtectedPrograms);
        Assert.Equal(now, settings.Load().LastUpdateCheck);
        Assert.True(settings.Save(new AppSettings()));
        Assert.Null(settings.Load().LastUpdateCheck);
    }

    [Fact]
    public void Report_SaysWhatIsNotBeingSaved_UntilItIs()
    {
        File.WriteAllText(FilePath, "[]");
        var file = new JsonFile<List<string>>(FilePath, _ => { });
        _ = file.Load();
        var report = new DataReport(new DataSource("los ajustes", file, "Y sin protegidos."));
        var changes = new List<bool>();
        report.Changed += changes.Add;
        Assert.Equal("", report.Text);

        using (Hold())
        {
            Assert.False(file.Save(["a"]));
            Assert.False(file.Save(["b"]));
        }

        Assert.StartsWith("No se ha podido guardar: los ajustes.", report.Text);
        Assert.DoesNotContain("protegidos", report.Text);
        Assert.True(file.Save(["c"]));
        Assert.Equal("", report.Text);
        Assert.Equal([true, false], changes);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Report_SaysWhatElseIsLost_WhenAFileCannotBeUsed(bool isHeld)
    {
        File.WriteAllText(FilePath, "esto no es JSON");
        var file = new JsonFile<List<string>>(FilePath, _ => { });
        using (isHeld ? Hold() : null) _ = file.Load();
        var report = new DataReport(new DataSource("los ajustes", file, "Y sin protegidos."), new DataSource("lo demás", new JsonFile<List<string>>(FilePath + "2"), "No sale."));

        Assert.StartsWith(isHeld ? "No se ha podido leer: los ajustes." : "Se ha empezado de cero con los ajustes", report.Text);
        Assert.EndsWith("Y sin protegidos.", report.Text);
    }

    private FileStream Hold() => new(FilePath, FileMode.Open, FileAccess.Read, FileShare.None);
}
