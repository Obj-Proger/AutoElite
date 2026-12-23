#if ANDROID
using Android.Content.Res;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
#endif

namespace AutoElite.Mobile.Controls;

/// <summary>
/// Draws the background colour of a progress bar as its track. Android fills the whole height of the control with it,
/// which left a wide band behind the thin line of the bar; Windows draws the track with it by itself.
/// </summary>
internal static class NativeProgress
{
    /// <summary>Changes the handler of the progress bar; called once, when the application is built.</summary>
    public static void ColorTracks()
    {
#if ANDROID
        ProgressBarHandler.Mapper.AppendToMapping(nameof(IView.Background), (handler, bar) =>
        {
            if (bar is not VisualElement { BackgroundColor: { } color }) return;

            handler.PlatformView.Background = null;
            handler.PlatformView.ProgressBackgroundTintList = ColorStateList.ValueOf(color.ToPlatform());
        });
#endif
    }
}
