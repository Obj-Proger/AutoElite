using System.Buffers.Binary;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// Reads the size of a picture from the start of its file, without decoding it, for the formats a document of the
/// school may be: PNG, JPEG and WebP. A JPEG photo that its camera turned keeps its stored size and tells how it is to
/// be turned; the size read is then that of the picture as shown, as the platforms turn such a photo when they show it.
/// </summary>
public static class PictureSize
{
    // As much of the start of a file as is read: a JPEG photo may put its size after a long block of camera details.
    private const int HeaderLength = 256 * 1024;

    /// <summary>Reads the size of a picture.</summary>
    /// <param name="bytes">The bytes of the picture, or as many of them from the start as are at hand.</param>
    /// <returns>The width and height in pixels, or <see langword="null"/> when the format is not known or the bytes are broken.</returns>
    public static (int Width, int Height)? Of(ReadOnlySpan<byte> bytes)
    {
        var size = Png(bytes) ?? Jpeg(bytes) ?? WebP(bytes);

        return size is { Width: > 0, Height: > 0 } ? size : null;
    }

    /// <summary>Reads the size of a picture in a file.</summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>
    /// The width and height in pixels, or <see langword="null"/> when the file cannot be read or its format is not known.
    /// </returns>
    public static (int Width, int Height)? OfFile(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            var buffer = new byte[(int)Math.Min(file.Length, HeaderLength)];
            file.ReadExactly(buffer);

            return Of(buffer);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static (int Width, int Height)? Png(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 24 && bytes[..8].SequenceEqual((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
            ? (BinaryPrimitives.ReadInt32BigEndian(bytes[16..]), BinaryPrimitives.ReadInt32BigEndian(bytes[20..]))
            : null;

    // Walks the segments of a JPEG file to the frame header, which holds the size, noting the turn the camera details give.
    private static (int Width, int Height)? Jpeg(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8)
            return null;

        var turned = false;
        var at = 2;
        while (at + 4 <= bytes.Length)
        {
            if (bytes[at] != 0xFF)
                return null;

            var marker = bytes[at + 1];
            if (marker == 0xFF)
            {
                at++;

                continue;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(bytes[(at + 2)..]);
            if (length < 2 || at + 2 + length > bytes.Length)
                return null;

            var segment = bytes.Slice(at + 4, length - 2);
            if (marker == 0xE1)
                turned |= IsTurned(segment);

            // The frame headers: every start-of-frame marker but those of Huffman and arithmetic tables and JPEG extensions.
            if (marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC && segment.Length >= 5)
            {
                int height = BinaryPrimitives.ReadUInt16BigEndian(segment[1..]);
                int width = BinaryPrimitives.ReadUInt16BigEndian(segment[3..]);

                return turned ? (height, width) : (width, height);
            }

            at += 2 + length;
        }

        return null;
    }

    // Whether the camera details say the photo is to be turned a quarter, which swaps its width and height when shown.
    private static bool IsTurned(ReadOnlySpan<byte> exif)
    {
        if (exif.Length < 14 || !exif[..6].SequenceEqual("Exif\0\0"u8))
            return false;

        var tiff = exif[6..];
        var little = tiff[0] == (byte)'I';
        var directory = U32(tiff, 4, little);
        if (directory + 2 > tiff.Length)
            return false;

        var count = U16(tiff, (int)directory, little);
        for (var entry = 0; entry < count; entry++)
        {
            var offset = (int)directory + 2 + (entry * 12);
            if (offset + 12 > tiff.Length)
                return false;

            // The orientation tag: from 5 to 8 the photo is turned a quarter, with or without a mirror.
            if (U16(tiff, offset, little) == 0x0112)
                return U16(tiff, offset + 8, little) is >= 5 and <= 8;
        }

        return false;
    }

    private static ushort U16(ReadOnlySpan<byte> bytes, int offset, bool little) => little
        ? BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..])
        : BinaryPrimitives.ReadUInt16BigEndian(bytes[offset..]);

    private static uint U32(ReadOnlySpan<byte> bytes, int offset, bool little) => little
        ? BinaryPrimitives.ReadUInt32LittleEndian(bytes[offset..])
        : BinaryPrimitives.ReadUInt32BigEndian(bytes[offset..]);

    private static (int Width, int Height)? WebP(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 30 || !bytes[..4].SequenceEqual("RIFF"u8) || !bytes[8..12].SequenceEqual("WEBP"u8))
            return null;

        var chunk = bytes[12..16];
        var data = bytes[20..];
        if (chunk.SequenceEqual("VP8 "u8))
        {
            return (
                BinaryPrimitives.ReadUInt16LittleEndian(data[6..]) & 0x3FFF,
                BinaryPrimitives.ReadUInt16LittleEndian(data[8..]) & 0x3FFF);
        }

        if (chunk.SequenceEqual("VP8L"u8))
        {
            var bits = BinaryPrimitives.ReadUInt32LittleEndian(data[1..]);

            return ((int)(bits & 0x3FFF) + 1, (int)((bits >> 14) & 0x3FFF) + 1);
        }

        if (chunk.SequenceEqual("VP8X"u8))
            return (1 + data[4] + (data[5] << 8) + (data[6] << 16), 1 + data[7] + (data[8] << 8) + (data[9] << 16));

        return null;
    }
}
