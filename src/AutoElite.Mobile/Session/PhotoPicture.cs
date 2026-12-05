using SkiaSharp;

namespace AutoElite.Mobile.Session;

/// <summary>
/// A picture chosen for the profile photo, turned as the camera held it and made small enough to move and zoom
/// smoothly, from which the square of the photo is cut. A picture with transparent parts stands on white, as the photo
/// is a JPEG.
/// </summary>
public sealed class PhotoPicture : IDisposable
{
    /// <summary>The longest side, in pixels, of the picture kept to cut the photo from.</summary>
    public const int LongestSide = 2048;

    /// <summary>The side, in pixels, of the photo cut from a picture large enough.</summary>
    public const int PhotoSide = 512;

    private const int JpegQuality = 90;

    private readonly SKBitmap _bitmap;

    private PhotoPicture(SKBitmap bitmap, byte[] preview)
    {
        _bitmap = bitmap;
        Preview = preview;
    }

    /// <summary>Gets the width of the picture, in pixels.</summary>
    public int Width => _bitmap.Width;

    /// <summary>Gets the height of the picture, in pixels.</summary>
    public int Height => _bitmap.Height;

    /// <summary>Gets the picture as a JPEG, turned and made smaller, to show while the square is chosen.</summary>
    public byte[] Preview { get; }

    /// <summary>Reads a picture from its file.</summary>
    /// <param name="content">The file: a JPEG, PNG, WebP, GIF, BMP or HEIF image.</param>
    /// <returns>The picture, or <see langword="null"/> when the file is not an image the device can read.</returns>
    public static PhotoPicture? Read(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data);
        if (codec is null || codec.Info.Width <= 0 || codec.Info.Height <= 0)
            return null;

        // A large JPEG is read at a smaller size at once, which is much faster than reading it whole.
        var largest = Math.Max(codec.Info.Width, codec.Info.Height);
        var size = largest > LongestSide ? codec.GetScaledDimensions((float)LongestSide / largest) : codec.Info.Size;
        using var read = new SKBitmap(new SKImageInfo(size.Width, size.Height, SKImageInfo.PlatformColorType, SKAlphaType.Premul));
        var result = codec.GetPixels(read.Info, read.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
            return null;

        var bitmap = Upright(read, codec.EncodedOrigin);
        using var image = SKImage.FromBitmap(bitmap);
        using var preview = image.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);

        return new PhotoPicture(bitmap, preview.ToArray());
    }

    /// <summary>Cuts the photo, a square of the picture, as a JPEG.</summary>
    /// <param name="left">The left edge of the square, in pixels of the picture.</param>
    /// <param name="top">The top edge of the square, in pixels of the picture.</param>
    /// <param name="side">The side of the square, in pixels of the picture.</param>
    /// <returns>The photo: <see cref="PhotoSide"/> pixels wide, or the square itself when it is smaller.</returns>
    public byte[] Cut(double left, double top, double side)
    {
        side = Math.Clamp(side, 1, Math.Min(Width, Height));
        left = Math.Clamp(left, 0, Width - side);
        top = Math.Clamp(top, 0, Height - side);
        var photoSide = (int)Math.Clamp(Math.Round(side), 1, PhotoSide);

        using var surface = SKSurface.Create(new SKImageInfo(photoSide, photoSide, SKImageInfo.PlatformColorType, SKAlphaType.Premul));
        using var image = SKImage.FromBitmap(_bitmap);
        surface.Canvas.Clear(SKColors.White);
        surface.Canvas.DrawImage(
            image,
            SKRect.Create((float)left, (float)top, (float)side, (float)side),
            SKRect.Create(photoSide, photoSide),
            new SKSamplingOptions(SKCubicResampler.Mitchell));
        using var photo = surface.Snapshot();
        using var jpeg = photo.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);

        return jpeg.ToArray();
    }

    /// <inheritdoc />
    public void Dispose() => _bitmap.Dispose();

    // The picture as it was seen when taken, on white: a camera writes how it was held instead of turning the pixels.
    private static SKBitmap Upright(SKBitmap read, SKEncodedOrigin origin)
    {
        var turned = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;
        var (width, height) = turned ? (read.Height, read.Width) : (read.Width, read.Height);
        var bitmap = new SKBitmap(new SKImageInfo(width, height, SKImageInfo.PlatformColorType, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        canvas.SetMatrix(MatrixOf(origin, read.Width, read.Height));
        using var image = SKImage.FromBitmap(read);
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));

        return bitmap;
    }

    // Maps the pixels as stored onto the picture as seen, for each way the camera may have been held.
    private static SKMatrix MatrixOf(SKEncodedOrigin origin, int width, int height) => origin switch
    {
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, height, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1),
        _ => SKMatrix.Identity
    };
}
