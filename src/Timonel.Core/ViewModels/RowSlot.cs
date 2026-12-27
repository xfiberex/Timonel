using CommunityToolkit.Mvvm.ComponentModel;

namespace Timonel.Core.ViewModels;

/// <summary>Un hueco de la tabla y la fila que lo ocupa ahora.</summary>
public sealed partial class RowSlot(ProcessRow row) : ObservableObject
{
    [ObservableProperty]
    public partial ProcessRow Row { get; internal set; } = row;

    /// <summary>Lo que dice el lector de pantalla.</summary>
    public override string ToString() => Row.ToString();
}
