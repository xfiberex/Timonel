using Microsoft.UI.Xaml.Markup;
using Timonel.Core.Text;

namespace Timonel.Controls;

/// <summary>
/// Un texto de la interfaz con sus dos versiones: <c>{controls:T Es='Cerrar', En='Close'}</c>. Dentro de una versión no
/// puede haber comillas rectas: se usan «», “” y ’.
/// </summary>
[MarkupExtensionReturnType(ReturnType = typeof(string))]
public sealed partial class TExtension : MarkupExtension
{
    public string Es { get; set; } = "";

    public string En { get; set; } = "";

    protected override object ProvideValue() => Texts.T(Es, En);
}
