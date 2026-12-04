using Android.App;
using Android.Content;

namespace YouTubeHelper.Mobile.Platforms.Android
{
    /// <summary>
    /// Android doesn't restore notifications after a reboot, so draw the ones that are still open again
    /// </summary>
    [BroadcastReceiver(Enabled = true, Exported = true)]
    [IntentFilter(new[] { Intent.ActionBootCompleted })]
    public class BootReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (intent?.Action != Intent.ActionBootCompleted)
            {
                return;
            }

            // The network may not be up yet, so allow a few tries, finishing well inside the time Android gives a receiver
            PendingResult? pendingResult = GoAsync();

            _ = Task.Run(async () =>
            {
                try
                {
                    await NotificationRecovery.ReconcileAsync(cancelStale: false, attempts: 4);
                }
                finally
                {
                    pendingResult?.Finish();
                }
            });
        }
    }
}
