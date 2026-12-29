using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Timonel.Native;

// Las interfaces COM del Programador de tareas (taskschd.h). El orden de los miembros es el de Windows y no se puede cambiar:
// los que no se usan solo ocupan su sitio, y tras el último que hace falta no se declara ninguno más.

/// <summary>El objeto del Programador de tareas, del que salen los demás.</summary>
internal static partial class TaskSchedulerClass
{
    private const uint InProcessServer = 1;

    private static readonly Guid _class = new("0f87369f-a4e5-4cfc-bd3e-73e6154572dd");

    public static ITaskService Create()
    {
        Marshal.ThrowExceptionForHR(CoCreateInstance(_class, 0, InProcessServer, typeof(ITaskService).GUID, out ITaskService service));
        return service;
    }

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid type, nint outer, uint context, in Guid wanted, out ITaskService service);
}

/// <summary>De la que derivan las demás. Aquí no se llama a nada suyo.</summary>
[GeneratedComInterface, Guid("00020400-0000-0000-c000-000000000046")]
internal partial interface IDispatch
{
    void DispatchSlot0();

    void DispatchSlot1();

    void DispatchSlot2();

    void DispatchSlot3();
}

[GeneratedComInterface, Guid("2faba4c7-4da9-4013-9697-20cc3fd40f85")]
internal partial interface ITaskService : IDispatch
{
    ITaskFolder GetFolder([MarshalAs(UnmanagedType.BStr)] string path);

    void Slot1();

    void Slot2();

    void Connect(ComVariant server, ComVariant user, ComVariant domain, ComVariant password);
}

[GeneratedComInterface, Guid("8cfac062-a080-4c15-9a88-aa7c2af80dfc")]
internal partial interface ITaskFolder : IDispatch
{
    void Slot0();

    [return: MarshalAs(UnmanagedType.BStr)]
    string GetPath();

    void Slot2();

    ITaskFolderCollection GetFolders(int flags);

    void Slot4();

    void Slot5();

    IRegisteredTask GetTask([MarshalAs(UnmanagedType.BStr)] string path);

    IRegisteredTaskCollection GetTasks(int flags);
}

[GeneratedComInterface, Guid("79184a66-8664-423f-97f1-637356a5d812")]
internal partial interface ITaskFolderCollection : IDispatch
{
    int GetCount();

    /// <param name="index">Desde 1.</param>
    ITaskFolder GetItem(ComVariant index);
}

[GeneratedComInterface, Guid("86627eb4-42a7-41e4-a4d9-ac33a72f2d52")]
internal partial interface IRegisteredTaskCollection : IDispatch
{
    int GetCount();

    /// <param name="index">Desde 1.</param>
    IRegisteredTask GetItem(ComVariant index);
}

[GeneratedComInterface, Guid("9c86f320-dee3-4dd1-b972-a303f26b061e")]
internal partial interface IRegisteredTask : IDispatch
{
    [return: MarshalAs(UnmanagedType.BStr)]
    string GetName();

    [return: MarshalAs(UnmanagedType.BStr)]
    string GetPath();

    void Slot2();

    [return: MarshalAs(UnmanagedType.VariantBool)]
    bool GetEnabled();

    void SetEnabled([MarshalAs(UnmanagedType.VariantBool)] bool isEnabled);

    void Slot5();

    void Slot6();

    void Slot7();

    void Slot8();

    void Slot9();

    void Slot10();

    void Slot11();

    void Slot12();

    [return: MarshalAs(UnmanagedType.BStr)]
    string GetXml();
}
