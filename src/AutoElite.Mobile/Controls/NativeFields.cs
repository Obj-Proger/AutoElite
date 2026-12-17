#if ANDROID
using Android.Content.Res;
using Microsoft.Maui.Handlers;
#elif WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using WinAutomation = Microsoft.UI.Xaml.Automation.AutomationProperties;
#endif

namespace AutoElite.Mobile.Controls;

/// <summary>
/// Removes the frames that the platforms draw around entries, editors and pickers of items, dates and times, since the pages draw their own
/// border around a field (the Field style, with <see cref="FieldFocus"/>): the underline of Android here, the frame and
/// background of the text box, the combo box and the date and time pickers of Windows in Platforms/Windows/App.xaml. The title of a picker is the
/// header of the combo box of Windows, which showed it inside the field under the caption that the page puts above it,
/// so the name twice; there it stays what it is on Android, the hint in the muted colour of the title while nothing is
/// chosen and the name that screen readers say.
/// </summary>
internal static class NativeFields
{
    /// <summary>Changes the handlers of the controls; called once, when the application is built.</summary>
    public static void RemoveFrames()
    {
#if ANDROID
        EntryHandler.Mapper.AppendToMapping(nameof(NativeFields), (handler, _) => RemoveUnderline(handler.PlatformView));
        EditorHandler.Mapper.AppendToMapping(nameof(NativeFields), (handler, _) => RemoveUnderline(handler.PlatformView));
        PickerHandler.Mapper.AppendToMapping(nameof(NativeFields), (handler, _) => RemoveUnderline(handler.PlatformView));
        DatePickerHandler.Mapper.AppendToMapping(nameof(NativeFields), (handler, _) => RemoveUnderline(handler.PlatformView));
        TimePickerHandler.Mapper.AppendToMapping(nameof(NativeFields), (handler, _) => RemoveUnderline(handler.PlatformView));
#elif WINDOWS
        // The header comes from a template bound to the picker, which both the title and its colour set again.
        PickerHandler.Mapper.AppendToMapping(nameof(IPicker.Title), (handler, picker) => TitleAsHint(handler, picker));
        PickerHandler.Mapper.AppendToMapping(nameof(IPicker.TitleColor), (handler, picker) => TitleAsHint(handler, picker));
#endif
    }

#if WINDOWS
    private static void TitleAsHint(IPickerHandler handler, IPicker picker)
    {
        var comboBox = handler.PlatformView;
        comboBox.Header = null;
        comboBox.HeaderTemplate = null;
        comboBox.PlaceholderText = picker.Title ?? string.Empty;
        // Without its own colour the hint took the colour of the text, so an empty field read as one already chosen.
        comboBox.PlaceholderForeground = picker.TitleColor?.ToPlatform();
        WinAutomation.SetName(comboBox, picker.Title ?? string.Empty);
    }
#endif

#if ANDROID
    private static void RemoveUnderline(Android.Widget.EditText view) =>
        view.BackgroundTintList = ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif
}
