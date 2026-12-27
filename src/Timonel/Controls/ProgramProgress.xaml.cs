using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.ViewModels;

namespace Timonel.Controls;

/// <summary>Cómo va el trabajo sobre un programa, debajo de su fila. Sin trabajo no ocupa nada.</summary>
public sealed partial class ProgramProgress : UserControl
{
    public static readonly DependencyProperty RowProperty = DependencyProperty.Register(
        nameof(Row), typeof(ProgramRow), typeof(ProgramProgress), new PropertyMetadata(null, (d, _) => ((ProgramProgress)d).Bindings.Update()));

    public ProgramProgress() => InitializeComponent();

    public ProgramRow? Row
    {
        get => (ProgramRow?)GetValue(RowProperty);
        set => SetValue(RowProperty, value);
    }

    public static Visibility HasStatus(ProgramStatus status) => ToVisibility(status != ProgramStatus.None);

    public static Visibility IsFine(ProgramStatus status) => ToVisibility(status is ProgramStatus.Waiting or ProgramStatus.Working or ProgramStatus.Done);

    public static Visibility HasFailed(ProgramStatus status) => ToVisibility(status == ProgramStatus.Failed);

    public static Visibility IsWorking(ProgramStatus status) => ToVisibility(status == ProgramStatus.Working);

    private static Visibility ToVisibility(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
}
