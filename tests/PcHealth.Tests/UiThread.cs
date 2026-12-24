using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace PcHealth.Tests;

/// <summary>
/// Runs a test the way the app runs: on one thread that has a dispatcher,
/// as the window's thread does. Progress reports and the code after an
/// await then come back to that thread in order, which the view model
/// relies on. On the test runner's own threads they would arrive on any
/// thread, in any order.
/// </summary>
internal static class UiThread
{
    public static void Run(Func<Task> test)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            var frame = new DispatcherFrame();

            async void Start()
            {
                try
                {
                    await test();
                }
                catch (Exception error)
                {
                    failure = error;
                }
                finally
                {
                    frame.Continue = false;
                }
            }

            dispatcher.BeginInvoke(Start);
            Dispatcher.PushFrame(frame);
            dispatcher.InvokeShutdown();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
