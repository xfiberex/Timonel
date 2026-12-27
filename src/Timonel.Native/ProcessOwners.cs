using System.Runtime.InteropServices;
using System.Security.Principal;

namespace Timonel.Native;

/// <summary>De quién es cada proceso, hasta donde se puede saber sin ser administrador.</summary>
internal sealed unsafe partial class ProcessOwners
{
    private const uint QueryLimitedInformation = 0x1000;
    private const uint QueryToken = 0x8;
    private const int UserName = 5, TokenUser = 1;

    private readonly uint _mySession = (uint)System.Diagnostics.Process.GetCurrentProcess().SessionId;
    private readonly Dictionary<string, string> _names = [];

    /// <summary>
    /// El nombre del usuario, o vacío si es de Windows o corre como administrador. De los procesos de otra sesión solo se
    /// sabe quién la abrió, y se le atribuyen todos.
    /// </summary>
    public string Of(int processId, uint session)
    {
        if (session == 0) return "";
        if (session != _mySession) return NameOfSession(session);

        nint process = OpenProcess(QueryLimitedInformation, false, (uint)processId);
        if (process == 0) return "";
        try
        {
            if (!OpenProcessToken(process, QueryToken, out nint token)) return "";
            try
            {
                byte* buffer = stackalloc byte[256];
                return GetTokenInformation(token, TokenUser, buffer, 256, out _) ? NameOf(new SecurityIdentifier(*(nint*)buffer)) : "";
            }
            finally
            {
                CloseHandle(token);
            }
        }
        finally
        {
            CloseHandle(process);
        }
    }

    private string NameOf(SecurityIdentifier user)
    {
        // Los de las cuentas de verdad empiezan así; los demás son piezas de Windows, como el que dibuja las ventanas.
        if (!user.Value.StartsWith("S-1-5-21-", StringComparison.Ordinal) && !user.Value.StartsWith("S-1-12-1-", StringComparison.Ordinal)) return "";
        if (_names.TryGetValue(user.Value, out string? name)) return name;

        try
        {
            string account = user.Translate(typeof(NTAccount)).Value;
            name = account[(account.IndexOf('\\') + 1)..];
        }
        catch (SystemException)
        {
            // Una cuenta borrada, o de un dominio al que no se llega.
            name = user.Value;
        }

        return _names[user.Value] = name;
    }

    private static string NameOfSession(uint session)
    {
        if (!QuerySessionInformation(0, session, UserName, out char* text, out _)) return "";
        try
        {
            return new string(text);
        }
        finally
        {
            FreeMemory(text);
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint processId);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenProcessToken(nint process, uint access, out nint token);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetTokenInformation(nint token, int kind, byte* information, int length, out int returned);

    [LibraryImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QuerySessionInformation(nint server, uint session, int kind, out char* text, out uint bytes);

    [LibraryImport("wtsapi32.dll", EntryPoint = "WTSFreeMemory")]
    private static partial void FreeMemory(char* memory);
}
