using Android.Webkit;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using WebView = Android.Webkit.WebView;

namespace YouTubeHelper.Mobile.Platforms.Android
{
    /// <summary>
    /// Keeps the app alive when Android kills a WebView's renderer process, e.g., to reclaim memory while the app is in the background.
    /// Unless the client says it handled that, Android kills the whole app.
    /// </summary>
    public class RendererLossWebViewClient(WebViewHandler handler) : MauiWebViewClient(handler)
    {
        public override bool OnRenderProcessGone(WebView? view, RenderProcessGoneDetail? detail)
        {
            // A WebView whose renderer is gone can't be used again, so close the page showing it.
            // The only WebView is the YouTube login page, which is shown modally.
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                if (Shell.Current?.Navigation.ModalStack.Count > 0)
                {
                    _ = await Shell.Current.Navigation.PopModalAsync();
                }

                await Toast.Make(Resources.Resources.WebPageStoppedWorking, ToastDuration.Long).Show();
            });

            return true;
        }
    }
}
