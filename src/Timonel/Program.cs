using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Timonel.Core.Text;
using Timonel.Native;
using Timonel.Shell;

namespace Timonel;

internal static class Program
{
    [STAThread]
    private static int Main(string[] arguments)
    {
        // Hasta leer los ajustes, el de Windows: el proceso elevado no los lee, y un fallo temprano también se cuenta.
        Texts.Use(LanguageChoice.System, CultureInfo.CurrentUICulture);
        bool hasWindow = arguments is [] or [OwnStartup.Argument];
        CrashLog.WatchOtherThreads(notifies: hasWindow);
        try
        {
            // Lo primero, y sin tocar WinUI: este proceso es el elevado, y solo vive para un encargo.
            if (ServiceWorker.IsRequested(arguments)) return (int)ServiceWorker.Run(arguments);

            if (StartupList.IsRequested(arguments)) return (int)StartupList.OfThisComputer(() => 0).Run(arguments);
            if (CloseWorker.IsRequested(arguments)) return (int)CloseWorker.Run(arguments);
            if (MeterWorker.IsRequested(arguments)) return MeterWorker.RunAsync(arguments).GetAwaiter().GetResult();
            if (WingetWorker.IsRequested(arguments)) return WingetWorker.RunAsync(arguments, AppServices.ElevatedWingetPath).GetAwaiter().GetResult();

            bool isBackground = arguments is [OwnStartup.Argument];
            if (!SingleInstance.TryClaim(showsOther: !isBackground)) return 0;

            WinRT.ComWrappersSupport.InitializeComWrappers();
            Application.Start(p =>
            {
                var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
                SynchronizationContext.SetSynchronizationContext(context);
                _ = new App(isBackground);
            });
            return 0;
        }
        catch (Exception ex)
        {
            CrashLog.Write("Program.Main", ex);
            if (hasWindow) CrashLog.Notify();
            return 1;
        }
    }
}
