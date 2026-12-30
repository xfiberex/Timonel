using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace Timonel.UiTests;

/// <summary>Limpian y buscan solo dentro de la carpeta de datos de la prueba, y con una papelera de mentira.</summary>
public sealed class CleanupTests : IDisposable
{
    private readonly AppSession _session = new();

    public void Dispose() => _session.Dispose();

    [Fact]
    public void Temporary_ComesChosen_AsksAndIsDeleted()
    {
        string old = Create(@"temp\viejo.tmp", 5);
        File.SetCreationTimeUtc(old, DateTime.UtcNow.AddDays(-30));
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-30));
        string npm = Create(@"local\npm-cache\paquete", 2);
        _session.Open("cleanup");
        AppSession.Until(() => Rows("CleanupList").Length == 2, "No analiza sola, o no encuentra lo que hay.");
        AppSession.Until(() => _session.Find("CleanSelected").Name.StartsWith("Limpiar 5", StringComparison.Ordinal), "Lo inofensivo no viene marcado, o viene marcado algo más.");

        _session.Find("CleanSelected").AsButton().Invoke();
        AppSession.Until(() => _session.HasText("no se podrá recuperar"), "No avisa de que es para siempre.");
        Assert.Contains(_session.Texts, t => t.Contains("no se podrá recuperar", StringComparison.Ordinal) && t.Contains(Path.GetDirectoryName(old)!, StringComparison.OrdinalIgnoreCase));
        _session.Press("Cancelar");
        Thread.Sleep(500);
        Assert.True(File.Exists(old));

        _session.Find("CleanSelected").AsButton().Invoke();
        _session.Press("Borrar");
        AppSession.Until(() => _session.HasText("Se liberaron 5"), "No cuenta el resultado.");
        Assert.False(File.Exists(old));
        Assert.True(File.Exists(npm));
    }

    [Fact]
    public void Analysis_CanBeCancelled_AndStartedAgain()
    {
        Create(@"local\npm-cache\paquete", 2);
        string brake = Path.Combine(_session.DataFolder, "papelera.espera");
        File.WriteAllText(brake, "");
        _session.Open("cleanup");
        _session.Find("CancelCleanup").AsButton().Invoke();
        Thread.Sleep(500);
        File.Delete(brake);
        AppSession.Until(() => _session.HasText("Análisis cancelado.") && !Shown("CancelCleanup"), "No se cancela, o no lo dice.");
        Assert.Empty(Rows("CleanupList"));

        // Cancelado queda: al volver no empieza solo.
        _session.Open("settings");
        AppSession.Until(() => !Shown("Analyze"), "No cambia de sección.");
        _session.Open("cleanup");
        AppSession.Until(() => _session.HasText("Análisis cancelado."), "Vuelve a analizar sin que nadie lo pida.");

        _session.Find("Analyze").AsButton().Invoke();
        AppSession.Until(() => Rows("CleanupList").Length == 1, "No se puede volver a analizar.");
    }

    [Fact]
    public void Temporary_WhatIsUnchosen_StaysSoWhenComingBack()
    {
        string old = Create(@"temp\viejo.tmp", 5);
        File.SetCreationTimeUtc(old, DateTime.UtcNow.AddDays(-30));
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-30));
        string npm = Create(@"local\npm-cache\paquete", 2);
        _session.Open("cleanup");
        AppSession.Until(() => _session.Find("CleanSelected").Name.StartsWith("Limpiar 5", StringComparison.Ordinal), "Lo inofensivo no viene marcado.");
        Rows("CleanupList")[0].Patterns.SelectionItem.Pattern.RemoveFromSelection();
        Rows("CleanupList")[1].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("CleanSelected").Name.StartsWith("Limpiar 2", StringComparison.Ordinal), "No sigue lo que se elige.");

        _session.Find("TabLarge").Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => Shown("FindLarge"), "No cambia de pestaña.");
        _session.Find("TabTemporary").Patterns.SelectionItem.Pattern.Select();
        AssertOnlyNpmIsChosen("al cambiar de pestaña");

        _session.Open("settings");
        AppSession.Until(() => !Shown("CleanSelected"), "No cambia de sección.");
        _session.Open("cleanup");
        AssertOnlyNpmIsChosen("al cambiar de sección");

        _session.Find("CleanSelected").AsButton().Invoke();
        _session.Press("Borrar");
        AppSession.Until(() => _session.HasText("Se liberaron 2"), "No cuenta el resultado.");
        Assert.True(File.Exists(old));
        Assert.False(File.Exists(npm));

        void AssertOnlyNpmIsChosen(string when)
        {
            AppSession.Until(() => _session.Find("CleanSelected").Name.StartsWith("Limpiar 2", StringComparison.Ordinal), $"No conserva lo elegido {when}.");
            Assert.Equal([false, true], Rows("CleanupList").Select(r => r.Patterns.SelectionItem.Pattern.IsSelected.Value));
        }
    }

    [Fact]
    public void LargeFile_GoesToTheBin()
    {
        string file = Create(@"videos\boda.mp4", 120);
        _session.Open("cleanup");
        _session.Find("TabLarge").Patterns.SelectionItem.Pattern.Select();
        _session.Find("FindLarge").AsButton().Invoke();
        AppSession.Until(() => Rows("LargeList").Length == 1 && Rows("LargeList")[0].Name.StartsWith("boda.mp4, 120", StringComparison.Ordinal), "No encuentra el archivo.");
        _session.AssertHeaderIsAligned(Rows("LargeList")[0], "boda.mp4", "Tamaño");
        Assert.True(_session.HasText("Modificado"));
        Rows("LargeList")[0].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("Recycle").IsEnabled && _session.Find("OpenFolder").IsEnabled, "No deja hacer nada con él.");

        int place = _session.PlaceOf("Recycle").Y;
        _session.Find("Recycle").Focus();
        _session.Find("Recycle").AsButton().Invoke();
        AppSession.Until(() => _session.HasText("¿Enviar boda.mp4 a la papelera?"), "No pregunta.");
        _session.Press("Enviar a la papelera");
        AppSession.Until(() => _session.HasText("está en la papelera"), "No cuenta el resultado.");
        Assert.Equal(place, _session.PlaceOf("Recycle").Y);
        Assert.False(File.Exists(file));
        Assert.True(File.Exists(Path.Combine(_session.DataFolder, "papelera", "boda.mp4")));

        // Entre medias se ha abierto una pregunta, que se lleva el foco y lo devuelve.
        AutomationElement used = _session.Find("Recycle");
        Assert.True(!used.IsEnabled && used.Properties.HasKeyboardFocus.Value, "El botón pierde el foco al desactivarse.");
    }

    private bool Shown(string automationId) => _session.Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)) is not null;

    private AutomationElement[] Rows(string list) => _session.Find(list).FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));

    private string Create(string relative, int megabytes)
    {
        string path = Path.Combine(_session.DataFolder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using FileStream file = File.Create(path);
        file.SetLength(megabytes * 1024L * 1024);
        return path;
    }
}
