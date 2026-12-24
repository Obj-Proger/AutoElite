using Microsoft.Maui.Controls.Shapes;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// The icons of Noir Modern by their names: outlines on a grid of 24, drawn after Lucide (design/icons), so that every
/// screen speaks one visual language. <see cref="AppIcon"/> draws them.
/// </summary>
public static class AppIcons
{
    private static readonly PathGeometryConverter _converter = new();

    // An arc (a) shorter than 0.8 of a unit of the grid is drawn as a curve (c) instead: the parser of the framework turns so
    // short an arc into points that are not numbers, and drawing the outline then never ends.
    private static readonly Dictionary<string, string> _paths = new(StringComparer.Ordinal)
    {
        ["align-left"] = "M15 12H3 M17 18H3 M21 6H3",
        ["arrow-right-left"] = "m16 3 4 4-4 4 M20 7H4 m8 21-4-4 4-4 M4 17h16",
        ["bell"] = "M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9 M10.3 21a1.94 1.94 0 0 0 3.4 0",
        ["book-open"] = "M2 5h6a4 4 0 0 1 4 4v11a3 3 0 0 0-3-3H2z M22 5h-6a4 4 0 0 0-4 4v11a3 3 0 0 1 3-3h7z",
        ["calendar"] = "M5 5h14a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-12a2 2 0 0 1 2 -2z M3 10h18 M8 3v4 M16 3v4",
        ["calendar-x"] =
            "M5 5h14a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M3 10h18 M8 3v4 M16 3v4 M10 14l4 4 " +
            "M14 14l-4 4",
        ["camera"] =
            "M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3z M9 13a3 3 0 1 0 6 0a3 3 0 " +
            "1 0 -6 0",
        ["car"] = "M19 17h2v-5l-2.5-5h-13L3 12v5h2 M9 17h6 M5 17a2 2 0 1 0 4 0a2 2 0 1 0 -4 0 M15 17a2 2 0 1 0 4 0a2 2 0 1 0 -4 0",
        ["chart-column"] = "M3 3v18h18 M7 16v-5 M12 16V8 M17 16v-8",
        ["check"] = "M20 6 9 17l-5-5",
        ["chevron-left"] = "M15 18l-6-6 6-6",
        ["chevron-right"] = "M9 18l6-6-6-6",
        ["circle-dot"] = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M9 12a3 3 0 1 0 6 0a3 3 0 1 0 -6 0",
        ["circle-x"] = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M15 9l-6 6 M9 9l6 6",
        ["clipboard-check"] =
            "M9 2h6a1 1 0 0 1 1 1v2a1 1 0 0 1 -1 1h-6a1 1 0 0 1 -1 -1v-2a1 1 0 0 1 1 -1z M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 " +
            "1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2 M9 14l2 2 4-4",
        ["clock"] = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M12 7v5l3 2",
        ["copy"] =
            "M10 8h10a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H10a2 2 0 0 1-2-2V10a2 2 0 0 1 2-2z " +
            "M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2",
        ["door-open"] =
            "M13 4h3a2 2 0 0 1 2 2v14 M2 20h3 M13 20h9 M10 12v.01 M13 4.562v16.157a1 1 0 0 1-1.242.97L5 20V5.562a2 2 0 0 1 " +
            "1.515-1.94l4-1A2 2 0 0 1 13 4.561Z",
        ["download"] = "M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4 M7 10l5 5 5-5 M12 15V3",
        ["ellipsis"] =
            "M4.4 12a0.6 0.6 0 1 0 1.2 0a0.6 0.6 0 1 0 -1.2 0 M11.4 12a0.6 0.6 0 1 0 1.2 0a0.6 0.6 0 1 0 -1.2 0 M18.4 " +
            "12a0.6 0.6 0 1 0 1.2 0a0.6 0.6 0 1 0 -1.2 0",
        ["external-link"] = "M15 3h6v6 M10 14 21 3 M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6",
        ["eye"] =
            "M2.062 12.348c-.083-.224-.083-.472 0-.696a10.75 10.75 0 0 1 19.876 0c.083.224.083.472 0 .696a10.75 10.75 0 0 " +
            "1-19.876 0 M9 12a3 3 0 1 0 6 0a3 3 0 1 0 -6 0",
        ["file-text"] = "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M8 13h8 M8 17h5",
        ["gauge"] = "m12 14 4-4 M3.34 19a10 10 0 1 1 17.32 0",
        ["globe"] =
            "M2 12a10 10 0 1 0 20 0a10 10 0 1 0 -20 0 M2 12h20 M12 2a15 15 0 0 1 4 10 15 15 0 0 1-4 10 15 15 0 0 1-4-10 15 " +
            "15 0 0 1 4-10z",
        ["grip"] =
            "M8.5 6a1 1 0 1 0 2 0a1 1 0 1 0-2 0 M8.5 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0 M8.5 18a1 1 0 1 0 2 0a1 1 0 1 0 -2 0 " +
            "M13.5 6a1 1 0 1 0 2 0a1 1 0 1 0-2 0 M13.5 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0 M13.5 18a1 1 0 1 0 2 0a1 1 0 1 0 -2 0",
        ["hash"] = "M4 9h16 M4 15h16 M10 3 8 21 M16 3l-2 18",
        ["home"] = "M3 10.5 12 3l9 7.5V20a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z",
        ["inbox"] =
            "M22 12h-6l-2 3h-4l-2-3H2 M5.45 5.11 2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 " +
            "4H7.24a2 2 0 0 0-1.79 1.11z",
        ["info"] = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M12 16v-4 M12 8h.01",
        ["link"] =
            "M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71 M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 " +
            "7.07l1.71-1.71",
        ["list-checks"] = "m3 17 2 2 4-4 M3 7l2 2 4-4 M13 6h8 M13 12h8 M13 18h8",
        ["lock"] = "M5 11h14a2 2 0 0 1 2 2v7a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-7a2 2 0 0 1 2 -2z M7 11V7a5 5 0 0 1 10 0v4",
        ["lock-open"] = "M5 11h14a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a2 2 0 0 1 2-2z M7 11V7a5 5 0 0 1 9.9-1",
        ["log-out"] = "M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4 M16 17l5-5-5-5 M21 12H9",
        ["mail"] = "M4 4h16a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-16a2 2 0 0 1 -2 -2v-12a2 2 0 0 1 2 -2z M22 7l-10 6L2 7",
        ["map-pin"] = "M20 10c0 6-8 12-8 12s-8-6-8-12a8 8 0 0 1 16 0z M9 10a3 3 0 1 0 6 0a3 3 0 1 0 -6 0",
        ["message-circle"] = "M21 12a8 8 0 0 1-11.6 7.1L4 20l1-4.6A8 8 0 1 1 21 12z",
        ["minus"] = "M5 12h14",
        ["monitor"] = "M4 3h16a2 2 0 0 1 2 2v10a2 2 0 0 1 -2 2h-16a2 2 0 0 1 -2 -2v-10a2 2 0 0 1 2 -2z M8 21h8 M12 17v4",
        ["navigation"] = "M3 11 22 2l-9 19-2-8z",
        ["paperclip"] = "M21.4 11.1l-9.2 9.2a6 6 0 0 1-8.5-8.5l9.2-9.2a4 4 0 0 1 5.7 5.7l-9.2 9.2a2 2 0 0 1-2.8-2.8l8.5-8.5",
        ["pencil"] = "M12 20h9 M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4z",
        ["phone"] =
            "M22 16.9v3a2 2 0 0 1-2.2 2 19.8 19.8 0 0 1-8.6-3.1 19.5 19.5 0 0 1-6-6A19.8 19.8 0 0 1 2.1 4.2 2 2 0 0 1 4.1 " +
            "2h3a2 2 0 0 1 2 1.7c.1.9.4 1.8.7 2.7a2 2 0 0 1-.5 2.1L8 9.8a16 16 0 0 0 6 6l1.3-1.3a2 2 0 0 1 2.1-.4c.9.3 " +
            "1.8.6 2.7.7a2 2 0 0 1 1.7 2z",
        ["plane"] =
            "M17.8 19.2 16 11l3.5-3.5C21 6 21.5 4 21 3c-1-.5-3 0-4.5 1.5" +
            "L13 8 4.8 6.2c-.5-.1-.9.1-1.1.5l-.3.5c-.2.5-.1 1 .3 1.3L9 12l-2 3H4l-1 1 3 2 2 3 1-1v-3l3-2 3.5 5.3c.3.4.8.5 1.3.3l.5-.2c.4-.3.6-.7.5-1.2z",
        ["play"] = "M6 3l14 9-14 9z",
        ["plus"] = "M12 5v14 M5 12h14",
        ["search"] = "M4 11a7 7 0 1 0 14 0a7 7 0 1 0 -14 0 M21 21l-4.3-4.3",
        ["send"] = "M22 2 11 13 M22 2l-7 20-4-9-9-4z",
        ["shield"] = "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z",
        ["smartphone"] = "M7 2h10a2 2 0 0 1 2 2v16a2 2 0 0 1 -2 2h-10a2 2 0 0 1 -2 -2v-16a2 2 0 0 1 2 -2z M12 18h.01",
        ["star"] = "M12 3l2.8 5.7 6.2.9-4.5 4.4 1.1 6.2-5.6-2.9-5.6 2.9 1.1-6.2L3 9.6l6.2-.9z",
        ["sun"] =
            "M8 12a4 4 0 1 0 8 0a4 4 0 1 0 -8 0 M12 2v2 M12 20v2 M4.9 4.9l1.4 1.4 M17.7 17.7l1.4 1.4 M2 12h2 M20 12h2 M4.9 " +
            "19.1l1.4-1.4 M17.7 6.3l1.4-1.4",
        ["thermometer"] = "M14 4v10.5a4 4 0 1 1-4 0V4a2 2 0 0 1 4 0z",
        ["trash"] = "M3 6h18 M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6 M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2",
        ["triangle-alert"] = "M10.3 3.9 1.8 18a2 2 0 0 0 1.7 3h17a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0z M12 9v4 M12 17h.01",
        ["upload"] = "M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4 M17 8l-5-5-5 5 M12 3v12",
        ["user"] = "M8 8a4 4 0 1 0 8 0a4 4 0 1 0 -8 0 M4 21a8 8 0 0 1 16 0",
        ["users"] = "M5 8a4 4 0 1 0 8 0a4 4 0 1 0 -8 0 M1 21a8 8 0 0 1 16 0 M16 4.1a4 4 0 0 1 0 7.8 M19 14.5a8 8 0 0 1 4 6.5",
        ["video"] =
            "m16 13 5.223 3.482a.5.5 0 0 0 .777-.416V7.87a.5.5 0 0 0-.752-.432L16 10.5 M4 6h10a2 2 0 0 1 2 2v8a2 2 0 0 1-2 " +
            "2H4a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2z",
        ["wallet"] = "M19 7V5a2 2 0 0 0-2-2H5a2 2 0 0 0 0 4h14a1 1 0 0 1 1 1v12a1 1 0 0 1-1 1H5a2 2 0 0 1-2-2V5 M16 14h.01",
        ["wifi"] = "M12 20h.01 M2 8.82a15 15 0 0 1 20 0 M5 12.86a10 10 0 0 1 14 0 M8.5 16.43a5 5 0 0 1 7 0",
        ["wrench"] =
            "M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 " +
            "6 0 0 1 7.94-7.94l-3.76 3.76z",
        ["x"] = "M18 6 6 18 M6 6l12 12"
    };

    /// <summary>Gets the names of the icons.</summary>
    public static IReadOnlyCollection<string> Names => _paths.Keys;

    /// <summary>Makes the outline of an icon, a new one for each shape that draws it.</summary>
    /// <param name="name">The name of the icon, such as calendar.</param>
    /// <returns>The outline, or <see langword="null"/> for an unknown name.</returns>
    public static Geometry? GeometryOf(string? name) =>
        name is not null && _paths.TryGetValue(name, out var data) ? (Geometry?)_converter.ConvertFromInvariantString(data) : null;
}
