using System.Runtime.InteropServices;
using Timonel.Core.Connections;

namespace Timonel.Native;

/// <summary>Las sesiones de Escritorio remoto de este equipo. De las de otros usuarios, Windows puede callarse parte.</summary>
internal static unsafe partial class RemoteSessions
{
    private const int UserName = 5, ClientName = 10, ClientAddress = 14, ClientProtocol = 16;
    private const int Active = 0;
    private const ushort RemoteDesktop = 2;

    internal static IReadOnlyList<RemoteSession> Read()
    {
        var sessions = new List<RemoteSession>();
        if (!WTSEnumerateSessions(0, 0, 1, out SessionInformation* information, out int count)) return sessions;

        try
        {
            foreach (ref readonly SessionInformation session in new ReadOnlySpan<SessionInformation>(information, count))
            {
                if (Query(session.Id, ClientProtocol) is not { Length: >= 2 } protocol || MemoryMarshal.Read<ushort>(protocol) != RemoteDesktop) continue;

                sessions.Add(new RemoteSession(
                    session.Id, Text(session.Id, UserName), Text(session.Id, ClientName), RemoteSession.ParseAddress(Query(session.Id, ClientAddress)), session.State == Active));
            }
        }
        finally
        {
            WTSFreeMemory(information);
        }

        return sessions;
    }

    private static string Text(int session, int kind) =>
        Query(session, kind) is { } bytes ? new string(MemoryMarshal.Cast<byte, char>(bytes)).TrimEnd('\0') : "";

    private static byte[]? Query(int session, int kind)
    {
        if (!WTSQuerySessionInformation(0, session, kind, out byte* buffer, out int length)) return null;

        byte[] copy = new ReadOnlySpan<byte>(buffer, length).ToArray();
        WTSFreeMemory(buffer);
        return copy;
    }

    [LibraryImport("wtsapi32.dll", EntryPoint = "WTSEnumerateSessionsW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WTSEnumerateSessions(nint server, uint reserved, uint version, out SessionInformation* sessions, out int count);

    [LibraryImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WTSQuerySessionInformation(nint server, int session, int kind, out byte* buffer, out int length);

    [LibraryImport("wtsapi32.dll")]
    private static partial void WTSFreeMemory(void* memory);

    [StructLayout(LayoutKind.Sequential)]
    private struct SessionInformation
    {
        public int Id;
        public char* Name;
        public int State;
    }
}
