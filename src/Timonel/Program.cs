using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Timonel.Native;
using Timonel.Shell;

namespace Timonel;

internal static class Program
{
    [STAThread]
    private static int Main(string[] arguments)
    {
        try
        {
            // Lo primero, y sin tocar WinUI: este proceso es el elevado, y solo vive para un encargo.
            if (ServiceWorker.IsRequested(arguments)) return (int)ServiceWorker.Run(arguments);

            if (StartupList.IsRequested(arguments)) return (int)StartupList.OfThisComputer(() => 0).Run(arguments);
            if (WingetWorker.IsRequested(arguments)) return WingetWorker.RunAsync(arguments, AppServices.ElevatedWingetPath).GetAwaiter().GetResult();

            WinRT.ComWrappersSupport.InitializeComWrappers();
            Application.Start(p =>
            {
                var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
                SynchronizationContext.SetSynchronizationContext(context);
                _ = new App();
            });
            return 0;
        }
        catch (Exception ex)
        {
            CrashLog.Write("Program.Main", ex);
            if (arguments.Length == 0) CrashLog.Notify();
            return 1;
        }
    }
}
