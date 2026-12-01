using SkiaSharp;

namespace AutoElite.API.DemoData;

/// <summary>
/// The typefaces of the pictures and documents of the demo: Inter of the design system, under the SIL Open Font License
/// (see <c>design/fonts/Inter-OFL.txt</c>), embedded in the assembly so that Cyrillic always renders. They are loaded
/// once and shared; the sized fonts made from them are not shared, since they are not thread-safe.
/// </summary>
internal static class DemoFonts
{
    private static readonly Lazy<SKTypeface> _regular = new(() => Load("Inter-Regular.ttf"));

    private static readonly Lazy<SKTypeface> _semiBold = new(() => Load("Inter-SemiBold.ttf"));

    /// <summary>Makes a font of the regular typeface.</summary>
    /// <param name="size">The size in points.</param>
    /// <returns>The font, which the caller disposes.</returns>
    public static SKFont Regular(float size) => new(_regular.Value, size) { Subpixel = true };

    /// <summary>Makes a font of the semibold typeface.</summary>
    /// <param name="size">The size in points.</param>
    /// <returns>The font, which the caller disposes.</returns>
    public static SKFont SemiBold(float size) => new(_semiBold.Value, size) { Subpixel = true };

    private static SKTypeface Load(string fileName)
    {
        // The typeface owns the stream and closes it.
        var stream = typeof(DemoFonts).Assembly.GetManifestResourceStream("DemoFonts/" + fileName)
            ?? throw new InvalidOperationException($"The font {fileName} is not embedded in the assembly.");

        return SKTypeface.FromStream(stream)
            ?? throw new InvalidOperationException($"The font {fileName} could not be loaded.");
    }
}
