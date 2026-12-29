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

    private FileStream Hold() => new(FilePath, FileMode.Open, FileAccess.Read, FileShare.None);
}
