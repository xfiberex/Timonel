using System.Runtime.InteropServices;

namespace Timonel.Native;

// Las interfaces COM del Programador de tareas (taskschd.h). El orden de los miembros es el de Windows y no se puede cambiar:
// los que no se usan solo ocupan su sitio, y tras el último que hace falta no se declara ninguno más.

[ComImport, Guid("0f87369f-a4e5-4cfc-bd3e-73e6154572dd")]
internal class TaskSchedulerClass;

[ComImport, Guid("2faba4c7-4da9-4013-9697-20cc3fd40f85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
internal interface ITaskService
{
    ITaskFolder GetFolder([MarshalAs(UnmanagedType.BStr)] string path);

    void Slot1();

    void Slot2();

    void Connect(
        [MarshalAs(UnmanagedType.Struct)] object? server, [MarshalAs(UnmanagedType.Struct)] object? user,
        [MarshalAs(UnmanagedType.Struct)] object? domain, [MarshalAs(UnmanagedType.Struct)] object? password);
}

[ComImport, Guid("8cfac062-a080-4c15-9a88-aa7c2af80dfc"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
internal interface ITaskFolder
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

[ComImport, Guid("79184a66-8664-423f-97f1-637356a5d812"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
internal interface ITaskFolderCollection
{
    int GetCount();

    /// <param name="index">Desde 1.</param>
    ITaskFolder GetItem([MarshalAs(UnmanagedType.Struct)] object index);
}

[ComImport, Guid("86627eb4-42a7-41e4-a4d9-ac33a72f2d52"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
internal interface IRegisteredTaskCollection
{
    int GetCount();

    /// <param name="index">Desde 1.</param>
    IRegisteredTask GetItem([MarshalAs(UnmanagedType.Struct)] object index);
}

[ComImport, Guid("9c86f320-dee3-4dd1-b972-a303f26b061e"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
internal interface IRegisteredTask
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
