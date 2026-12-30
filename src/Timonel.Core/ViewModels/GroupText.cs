using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Lo que un lector de pantalla necesita oír de una fila que se despliega, o que cuelga de otra.</summary>
public static class GroupText
{
    /// <summary>Cómo está, para decirlo al cambiarlo.</summary>
    public static string StateOf(bool isExpanded) => isExpanded ? T("desplegado", "expanded") : T("plegado", "collapsed");

    /// <summary>Lo que se añade detrás del nombre; vacío si es una fila suelta.</summary>
    internal static string Of(bool canExpand, bool isExpanded, string parentName) =>
        canExpand ? $", {StateOf(isExpanded)}" : parentName.Length > 0 ? T($", dentro de {parentName}", $", inside {parentName}") : "";
}
