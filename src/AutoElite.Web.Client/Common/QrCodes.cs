using QRCoder;

namespace AutoElite.Web.Common;

/// <summary>Draws QR codes, such as the one the authenticator app scans to learn the key of the account.</summary>
public static class QrCodes
{
    // The pixels of a module of the code: the picture is drawn at twice the size it is shown, so that it stays sharp.
    private const int PixelsPerModule = 8;

    /// <summary>Draws a text as a QR code, black on white with the quiet zone around it, as a PNG image.</summary>
    /// <param name="text">The text, such as an <c>otpauth://</c> address.</param>
    /// <returns>The image as a <c>data:</c> address, for the source of an <c>img</c>.</returns>
    public static string DataUrl(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data).GetGraphic(PixelsPerModule);

        return "data:image/png;base64," + Convert.ToBase64String(png);
    }
}
