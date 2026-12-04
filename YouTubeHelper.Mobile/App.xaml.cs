using Microsoft.Maui.Controls;

namespace YouTubeHelper.Mobile
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            MainPage = new AppShell();
        }

        protected override void OnResume()
        {
            base.OnResume();

#if ANDROID
            // Draw any open notifications this device lost, and clear any whose dismissal it missed
            _ = Task.Run(() => Platforms.Android.NotificationRecovery.ReconcileAsync(cancelStale: true));
#endif

#if !DEBUG
            _ = Task.Run(async () =>
            {
                UpdateChecker updateChecker = new UpdateChecker();
                await updateChecker.CheckForUpdatesAsync();
            });
#endif
        }
    }
}