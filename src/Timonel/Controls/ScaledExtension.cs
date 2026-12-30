using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Timonel.Shell;

namespace Timonel.Controls;

/// <summary>Un ancho de columna que crece con el tamaño de texto de Windows: <c>{controls:Scaled Width=88}</c>.</summary>
[MarkupExtensionReturnType(ReturnType = typeof(GridLength))]
public sealed partial class ScaledExtension : MarkupExtension
{
    public double Width { get; set; }

    protected override object ProvideValue() => new GridLength(Width * TextScale.Factor);
}
