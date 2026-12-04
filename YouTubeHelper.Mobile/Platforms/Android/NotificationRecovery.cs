using Android.App;
using Android.Content;
using Android.Service.Notification;
using ServerStatusBot.Definitions;
using ServerStatusBot.Definitions.Api;

namespace YouTubeHelper.Mobile.Platforms.Android
{
    /// <summary>
    /// Makes the notifications on this device match the ones the server says are still open
    /// </summary>
    public static class NotificationRecovery
    {
        private static readonly SemaphoreSlim Lock = new(1, 1);

        /// <summary>
        /// Draws (silently) any open notification this device doesn't show, e.g., because a reboot cleared them
        /// </summary>
        /// <param name="cancelStale">Also cancel notifications this device shows that the server no longer lists, e.g., because a dismissal from another device was missed</param>
        /// <param name="attempts">How many times to try reaching the server, 10 seconds apart</param>
        public static async Task ReconcileAsync(bool cancelStale, int attempts = 1)
        {
            // One at a time; a second caller has nothing to add
            if (!await Lock.WaitAsync(0))
            {
                return;
            }

            try
            {
                List<Dictionary<string, string>>? pending = null;
                long fetchedAtMillis = 0;

                for (int attempt = 0; attempt < attempts && pending is null; ++attempt)
                {
                    if (attempt > 0)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(10));
                    }

                    try
                    {
                        fetchedAtMillis = Java.Lang.JavaSystem.CurrentTimeMillis();
                        if (await AppShell.ConnectToServerSilent())
                        {
                            pending = await ServerApiClient.Instance.GetPendingNotifications();
                        }
                    }
                    catch (Exception ex)
                    {
                        global::Android.Util.Log.Warn("YouTubeHelper", $"NotificationRecovery: attempt {attempt + 1} failed: {ex.Message}");
                    }
                }

                if (pending is null)
                {
                    return;
                }

                Context context = global::Android.App.Application.Context;
                NotificationManager? notificationManager = (NotificationManager?)context.GetSystemService(Context.NotificationService);
                StatusBarNotification[] active = notificationManager?.GetActiveNotifications() ?? [];
                HashSet<int> activeIds = active.Select(n => n.Id).ToHashSet();
                HashSet<int> pendingIds = [];
                // The update notification isn't tracked: each device has to update on its own, so it's never synced or redrawn
                int appUpdateId = Utils.SimpleHash("appUpdate");

                foreach (Dictionary<string, string> data in pending)
                {
                    if (!data.TryGetValue("tag", out string? tag) || !int.TryParse(tag, out int notificationId))
                    {
                        continue;
                    }

                    pendingIds.Add(notificationId);

                    if (!activeIds.Contains(notificationId))
                    {
                        global::Android.Util.Log.Info("YouTubeHelper", $"NotificationRecovery: redrawing notification {notificationId}");
                        await MyFirebaseMessagingService.HandleNotificationData(data, redraw: true);
                    }
                }

                if (cancelStale)
                {
                    foreach (StatusBarNotification notification in active)
                    {
                        // Only finished, failed and new-video notifications are tracked (progress and update aren't), and only ones that were
                        // already showing when the list was fetched, since a newer one may not have been in it yet
                        if (notification.Notification?.ChannelId == "completion"
                            && notification.Id != appUpdateId
                            && (notification.Notification.Flags & NotificationFlags.GroupSummary) == 0
                            && notification.PostTime < fetchedAtMillis
                            && !pendingIds.Contains(notification.Id))
                        {
                            global::Android.Util.Log.Info("YouTubeHelper", $"NotificationRecovery: cancelling notification {notification.Id}, which the server no longer lists");
                            _ = AndroidUtils.DismissNotification(context, notification.Id, broadcast: false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("YouTubeHelper", $"NotificationRecovery: unhandled exception: {ex}");
            }
            finally
            {
                Lock.Release();
            }
        }
    }
}
