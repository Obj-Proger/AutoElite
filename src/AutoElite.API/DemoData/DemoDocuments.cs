using SkiaSharp;

namespace AutoElite.API.DemoData;

/// <summary>A demo document: its title and a few lines that fill it.</summary>
/// <param name="Title">The title, at the top of the page.</param>
/// <param name="Lines">The lines of the body.</param>
internal sealed record DemoDocument(string Title, IReadOnlyList<string> Lines);

/// <summary>
/// Makes the files of the demo documents, such as a signed contract or a medical certificate, as a scanned page would
/// look: one A4 page with a title, a few lines and a red «ОБРАЗЕЦ» stamp across it, so that nobody takes it for a
/// real document. A document comes as a PDF file or, as a photo taken with a phone, as a JPEG image.
/// </summary>
internal static class DemoDocuments
{
    // An A4 page in points.
    private const float PageWidth = 595;
    private const float PageHeight = 842;

    /// <summary>Makes a document as a one-page PDF file.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The bytes of the file.</returns>
    public static byte[] Pdf(DemoDocument document)
    {
        using var content = new MemoryStream();
        var metadata = SKDocumentPdfMetadata.Default;
        metadata.Title = document.Title;
        metadata.Producer = "AutoElite demo";
        using (var pdf = SKDocument.CreatePdf(content, metadata)
                   ?? throw new InvalidOperationException("SkiaSharp could not create a PDF document."))
        {
            Draw(pdf.BeginPage(PageWidth, PageHeight), document);
            pdf.EndPage();
            pdf.Close();
        }

        return content.ToArray();
    }

    /// <summary>Makes a document as a JPEG photo of the page, slightly turned on a desk.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The bytes of the image.</returns>
    public static byte[] Jpeg(DemoDocument document)
    {
        const float scale = 1.6f;
        var width = (int)(PageWidth * scale) + 160;
        var height = (int)(PageHeight * scale) + 160;
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        var canvas = surface.Canvas;
        canvas.Clear(SKColor.Parse("#8A7A68"));
        canvas.Translate(80, 80);
        canvas.RotateDegrees(-1.5f, PageWidth * scale / 2, PageHeight * scale / 2);
        canvas.Scale(scale);
        using (var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8))
        using (var shadow = new SKPaint { Color = SKColors.Black.WithAlpha(70), MaskFilter = blur })
        {
            canvas.DrawRect(6, 8, PageWidth, PageHeight, shadow);
        }

        Draw(canvas, document);
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 85);

        return data.ToArray();
    }

    private static void Draw(SKCanvas canvas, DemoDocument document)
    {
        using var paper = new SKPaint { Color = SKColor.Parse("#FBFAF6") };
        canvas.DrawRect(0, 0, PageWidth, PageHeight, paper);
        using var ink = new SKPaint { Color = SKColor.Parse("#1F2329"), IsAntialias = true };
        using var title = DemoFonts.SemiBold(18);
        using var body = DemoFonts.Regular(11);
        using var note = DemoFonts.Regular(9);

        canvas.DrawText("АвтоЭлит (демо) · учебные документы", 56, 52, SKTextAlign.Left, note, ink);
        canvas.DrawText(document.Title, PageWidth / 2, 110, SKTextAlign.Center, title, ink);
        var y = 160f;
        foreach (var line in document.Lines)
        {
            canvas.DrawText(line, 56, y, SKTextAlign.Left, body, ink);
            y += 22;
        }

        // Lines of filler under the text, as the rest of a filled form, and a place for signatures.
        using var filler = new SKPaint { Color = SKColor.Parse("#C9CDD2"), StrokeWidth = 1 };
        for (var line = y + 20; line < PageHeight - 170; line += 22)
            canvas.DrawLine(56, line, PageWidth - 56, line, filler);

        canvas.DrawLine(56, PageHeight - 110, 240, PageHeight - 110, filler);
        canvas.DrawLine(PageWidth - 240, PageHeight - 110, PageWidth - 56, PageHeight - 110, filler);
        canvas.DrawText("Подпись", 56, PageHeight - 94, SKTextAlign.Left, note, ink);
        canvas.DrawText("Подпись", PageWidth - 240, PageHeight - 94, SKTextAlign.Left, note, ink);

        // The stamp across the page.
        canvas.Save();
        canvas.RotateDegrees(-28, PageWidth / 2, PageHeight / 2);
        using var stamp = DemoFonts.SemiBold(76);
        using var red = new SKPaint { Color = SKColor.Parse("#D52B1E").WithAlpha(120), IsAntialias = true };
        canvas.DrawText("ОБРАЗЕЦ", PageWidth / 2, PageHeight / 2, SKTextAlign.Center, stamp, red);
        using var frame = new SKPaint
        {
            Color = SKColor.Parse("#D52B1E").WithAlpha(120),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 4,
            IsAntialias = true
        };
        var frameArea = new SKRect((PageWidth / 2) - 210, (PageHeight / 2) - 80, (PageWidth / 2) + 210, (PageHeight / 2) + 26);
        canvas.DrawRoundRect(frameArea, 12, 12, frame);
        canvas.Restore();
    }
}
