# Que el equipo no se suspenda mientras trabaja un script largo. Con dot-sourcing, desde verify.ps1 y release.ps1:
#     $awake = Set-KeepAwake
#     try { ... } finally { $null = Set-KeepAwake $awake }
# Una portátil con batería se duerme a los pocos minutos sin tocarla, y al despertar fallan las pruebas que esperaban algo.
# No puede con cerrar la tapa ni con el botón de apagado.

# Cambia lo que se le pide a Windows y devuelve lo que había, para dejarlo igual: release.ps1 llama a verify.ps1, y el segundo no puede
# quitárselo al primero. La pantalla también: en un equipo con espera moderna, apagarla es suspenderlo.
# Con int y no uint: PowerShell 5.1 lee 0x80000003 como un número negativo.
function Set-KeepAwake([int]$state = 0x80000003) {
    if (-not ("Timonel.Awake" -as [type])) {
        Add-Type -Namespace Timonel -Name Awake -MemberDefinition '[DllImport("kernel32.dll")] public static extern int SetThreadExecutionState(int state);'
    }
    [Timonel.Awake]::SetThreadExecutionState($state -bor 0x80000000)
}
