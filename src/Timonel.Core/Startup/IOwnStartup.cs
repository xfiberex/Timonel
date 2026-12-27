namespace Timonel.Core.Startup;

/// <summary>Si Timonel se abre con Windows. Lo dice Windows y no los ajustes, porque también se puede cambiar desde fuera.</summary>
public interface IOwnStartup
{
    bool IsOn { get; }

    /// <summary>Lo enciende o lo apaga. Devuelve si se pudo.</summary>
    bool Set(bool isOn);
}
