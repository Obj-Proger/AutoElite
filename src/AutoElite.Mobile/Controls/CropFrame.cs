namespace AutoElite.Mobile.Controls;

/// <summary>
/// Where a picture stands behind the round frame of a photo: how far it is zoomed and moved. The picture always covers
/// the frame, so the photo has no empty corner; at the least zoom its shorter side fits the frame.
/// </summary>
public sealed class CropFrame
{
    /// <summary>The most a picture is zoomed beyond fitting the frame.</summary>
    public const double MostZoom = 4;

    // A picture is not zoomed further than leaves this many of its pixels across the photo, which would blur it.
    private const double FewestPixels = 160;

    /// <summary>Initializes a new instance of the <see cref="CropFrame"/> class.</summary>
    /// <param name="pixelWidth">The width of the picture, in pixels.</param>
    /// <param name="pixelHeight">The height of the picture, in pixels.</param>
    public CropFrame(int pixelWidth, int pixelHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        MaximumZoom = Math.Clamp(Math.Min(pixelWidth, pixelHeight) / FewestPixels, 1, MostZoom);
    }

    /// <summary>Gets the width of the picture, in pixels.</summary>
    public int PixelWidth { get; }

    /// <summary>Gets the height of the picture, in pixels.</summary>
    public int PixelHeight { get; }

    /// <summary>Gets the most the picture can be zoomed: less than <see cref="MostZoom"/> for a small picture.</summary>
    public double MaximumZoom { get; }

    /// <summary>Gets the side of the frame on the screen.</summary>
    public double Side { get; private set; }

    /// <summary>Gets how far the picture is zoomed: 1 when its shorter side fits the frame.</summary>
    public double Zoom { get; private set; } = 1;

    /// <summary>Gets how far the middle of the picture stands to the right of the middle of the frame, on the screen.</summary>
    public double OffsetX { get; private set; }

    /// <summary>Gets how far the middle of the picture stands below the middle of the frame, on the screen.</summary>
    public double OffsetY { get; private set; }

    /// <summary>Gets the size on the screen of a pixel of the picture.</summary>
    public double Scale => Side / Math.Min(PixelWidth, PixelHeight) * Zoom;

    /// <summary>Gets the width of the picture on the screen.</summary>
    public double Width => PixelWidth * Scale;

    /// <summary>Gets the height of the picture on the screen.</summary>
    public double Height => PixelHeight * Scale;

    /// <summary>Gets the left edge, in pixels of the picture, of the square that the frame shows.</summary>
    public double Left => Side > 0 ? (PixelWidth - SquareSide) / 2 - (OffsetX / Scale) : 0;

    /// <summary>Gets the top edge, in pixels of the picture, of the square that the frame shows.</summary>
    public double Top => Side > 0 ? (PixelHeight - SquareSide) / 2 - (OffsetY / Scale) : 0;

    /// <summary>Gets the side, in pixels of the picture, of the square that the frame shows.</summary>
    public double SquareSide => Math.Min(PixelWidth, PixelHeight) / Zoom;

    /// <summary>Gives the frame a new side, as when the window changes size; the picture keeps what the frame shows.</summary>
    /// <param name="side">The side of the frame on the screen.</param>
    public void Resize(double side)
    {
        if (side <= 0)
            return;

        var ratio = Side > 0 ? side / Side : 0;
        Side = side;
        Place(OffsetX * ratio, OffsetY * ratio);
    }

    /// <summary>Moves the picture behind the frame, as far as it still covers the frame.</summary>
    /// <param name="x">How far to the right, on the screen.</param>
    /// <param name="y">How far down, on the screen.</param>
    public void Move(double x, double y) => Place(OffsetX + x, OffsetY + y);

    /// <summary>Zooms the picture about the middle of the frame, within the zoom it allows.</summary>
    /// <param name="zoom">The new zoom.</param>
    public void ZoomTo(double zoom)
    {
        zoom = Math.Clamp(zoom, 1, MaximumZoom);
        var ratio = zoom / Zoom;
        Zoom = zoom;
        Place(OffsetX * ratio, OffsetY * ratio);
    }

    // The picture stays over the whole frame: it moves no further than its edges reach those of the frame.
    private void Place(double x, double y)
    {
        var freeX = Math.Max(0, (Width - Side) / 2);
        var freeY = Math.Max(0, (Height - Side) / 2);
        OffsetX = Math.Clamp(x, -freeX, freeX);
        OffsetY = Math.Clamp(y, -freeY, freeY);
    }
}
