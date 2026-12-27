using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Timonel.Shell;

namespace Timonel;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        try
        {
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
            CrashLog.Notify();
            return 1;
        }
    }
}
