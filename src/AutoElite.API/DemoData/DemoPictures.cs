using SkiaSharp;

namespace AutoElite.API.DemoData;

/// <summary>The pictures of the demo questions: road signs and simple diagrams of the road.</summary>
internal enum DemoPicture
{
    /// <summary>Sign 2.4 «Give way».</summary>
    GiveWay,

    /// <summary>Sign 2.1 «Main road».</summary>
    MainRoad,

    /// <summary>Sign 2.5 «Stop».</summary>
    Stop,

    /// <summary>Sign 3.1 «No entry».</summary>
    NoEntry,

    /// <summary>Sign 3.24 «Maximum speed limit», 40 km/h.</summary>
    SpeedLimit40,

    /// <summary>Sign 3.27 «No stopping».</summary>
    NoStopping,

    /// <summary>Sign 3.28 «No parking».</summary>
    NoParking,

    /// <summary>Sign 5.19.1 «Pedestrian crossing».</summary>
    PedestrianCrossing,

    /// <summary>A crossing of equal roads, a car on the right of ours.</summary>
    EqualCrossing,

    /// <summary>A traffic light showing red, with the green arrow of its extra section to the right.</summary>
    GreenArrow,

    /// <summary>A two-lane road with a solid line between the lanes.</summary>
    SolidLine,

    /// <summary>Sign 3.25 «End of the maximum speed limit», 40 km/h.</summary>
    SpeedLimitEnd40,

    /// <summary>Sign 6.4 «Parking».</summary>
    Parking,

    /// <summary>Sign 6.8.1 «Dead end».</summary>
    DeadEnd
}

/// <summary>
/// Draws the pictures of the demo questions on a light background, in the colours of Russian road signs, as PNG images
/// of the size an illustration of a question usually has.
/// </summary>
internal static class DemoPictures
{
    private const int Width = 640;
    private const int Height = 400;

    private static readonly SKColor _red = SKColor.Parse("#D52B1E");
    private static readonly SKColor _blue = SKColor.Parse("#1F5AA6");
    private static readonly SKColor _yellow = SKColor.Parse("#F9C80E");
    private static readonly SKColor _ink = SKColor.Parse("#1B1B1B");
    private static readonly SKColor _asphalt = SKColor.Parse("#5B5E63");

    /// <summary>Gets the file name of a picture, as a question names it in the demo workbook.</summary>
    /// <param name="picture">The picture.</param>
    /// <returns>The file name, a PNG image.</returns>
    public static string FileName(DemoPicture picture) => $"{picture}.png";

    /// <summary>Draws a picture as a PNG image.</summary>
    /// <param name="picture">The picture.</param>
    /// <returns>The bytes of the image.</returns>
    public static byte[] Png(DemoPicture picture)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        var canvas = surface.Canvas;
        canvas.Clear(SKColor.Parse("#EEF1F4"));
        var center = new SKPoint(Width / 2f, Height / 2f);
        switch (picture)
        {
            case DemoPicture.GiveWay:
                Triangle(canvas, center, 150, pointDown: true);
                break;
            case DemoPicture.MainRoad:
                MainRoad(canvas, center);
                break;
            case DemoPicture.Stop:
                Stop(canvas, center);
                break;
            case DemoPicture.NoEntry:
                Round(canvas, center, _red, null);
                using (var bar = new SKPaint { Color = SKColors.White })
                    canvas.DrawRect(center.X - 95, center.Y - 22, 190, 44, bar);
                break;
            case DemoPicture.SpeedLimit40:
                Round(canvas, center, SKColors.White, _red);
                Text(canvas, "40", center, 120, _ink);
                break;
            case DemoPicture.SpeedLimitEnd40:
                Round(canvas, center, SKColors.White, SKColor.Parse("#9AA0A6"));
                Text(canvas, "40", center, 120, SKColor.Parse("#9AA0A6"));
                Hatch(canvas, center);
                break;
            case DemoPicture.NoStopping:
                Round(canvas, center, _blue, _red);
                Slash(canvas, center, 1);
                Slash(canvas, center, -1);
                break;
            case DemoPicture.NoParking:
                Round(canvas, center, _blue, _red);
                Slash(canvas, center, 1);
                break;
            case DemoPicture.PedestrianCrossing:
                PedestrianCrossing(canvas, center);
                break;
            case DemoPicture.Parking:
                Square(canvas, center, _blue);
                Text(canvas, "P", center, 170, SKColors.White);
                break;
            case DemoPicture.DeadEnd:
                DeadEnd(canvas, center);
                break;
            case DemoPicture.EqualCrossing:
                EqualCrossing(canvas);
                break;
            case DemoPicture.GreenArrow:
                GreenArrow(canvas, center);
                break;
            default:
                SolidLine(canvas);
                break;
        }

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }

    private static SKPaint Brush(SKColor color) => new() { Color = color, IsAntialias = true };

    private static void Text(SKCanvas canvas, string text, SKPoint center, float size, SKColor color)
    {
        using var font = DemoFonts.SemiBold(size);
        using var paint = Brush(color);
        font.MeasureText(text, out var bounds);
        canvas.DrawText(text, center.X, center.Y - bounds.MidY, SKTextAlign.Center, font, paint);
    }

    // A round sign: a white rim, then the border colour, then the field.
    private static void Round(SKCanvas canvas, SKPoint center, SKColor field, SKColor? border)
    {
        using var white = Brush(SKColors.White);
        canvas.DrawCircle(center, 160, white);
        using var rim = Brush(border ?? field);
        canvas.DrawCircle(center, 152, rim);
        using var inside = Brush(field);
        canvas.DrawCircle(center, border is null ? 152 : 122, inside);
    }

    private static void Slash(SKCanvas canvas, SKPoint center, int direction)
    {
        using var paint = new SKPaint { Color = _red, StrokeWidth = 30, IsAntialias = true };
        canvas.DrawLine(center.X - 86, center.Y - (86 * direction), center.X + 86, center.Y + (86 * direction), paint);
    }

    // The black lines across a sign that ends a restriction.
    // The stripes that end a limit, which stay within the white field of the sign, as on the sign itself.
    private static void Hatch(SKCanvas canvas, SKPoint center)
    {
        canvas.Save();
        using var field = new SKRoundRect(new SKRect(center.X - 122, center.Y - 122, center.X + 122, center.Y + 122), 122);
        canvas.ClipRoundRect(field, antialias: true);
        using var paint = new SKPaint { Color = _ink, StrokeWidth = 5, IsAntialias = true };
        for (var offset = -24; offset <= 24; offset += 12)
            canvas.DrawLine(center.X - 130 + offset, center.Y + 130 + offset, center.X + 130 + offset, center.Y - 130 + offset, paint);

        canvas.Restore();
    }

    private static void Square(SKCanvas canvas, SKPoint center, SKColor field)
    {
        using var white = Brush(SKColors.White);
        canvas.DrawRoundRect(new SKRect(center.X - 150, center.Y - 150, center.X + 150, center.Y + 150), 18, 18, white);
        using var inside = Brush(field);
        canvas.DrawRoundRect(new SKRect(center.X - 140, center.Y - 140, center.X + 140, center.Y + 140), 12, 12, inside);
    }

    private static SKPath Polygon(params SKPoint[] points)
    {
        using var builder = new SKPathBuilder();
        builder.AddPoly(points, close: true);

        return builder.Detach();
    }

    // A triangular sign: red border, white field; the «Give way» sign points down.
    private static void Triangle(SKCanvas canvas, SKPoint center, float half, bool pointDown)
    {
        var direction = pointDown ? 1 : -1;
        SKPoint[] Corners(float size) =>
        [
            new(center.X - size, center.Y - (direction * size * 0.75f)),
            new(center.X + size, center.Y - (direction * size * 0.75f)),
            new(center.X, center.Y + (direction * size * 0.95f))
        ];

        using var outer = Polygon(Corners(half));
        using var red = Brush(_red);
        canvas.DrawPath(outer, red);
        using var inner = Polygon(Corners(half * 0.68f));
        using var white = Brush(SKColors.White);
        canvas.DrawPath(inner, white);
    }

    private static void MainRoad(SKCanvas canvas, SKPoint center)
    {
        SKPath Diamond(float size) => Polygon(
            new(center.X, center.Y - size), new(center.X + size, center.Y), new(center.X, center.Y + size), new(center.X - size, center.Y));

        using var outer = Diamond(170);
        using var white = Brush(SKColors.White);
        canvas.DrawPath(outer, white);
        using var rim = new SKPaint { Color = SKColor.Parse("#B0B4B8"), Style = SKPaintStyle.Stroke, StrokeWidth = 3, IsAntialias = true };
        canvas.DrawPath(outer, rim);
        using var inner = Diamond(110);
        using var yellow = Brush(_yellow);
        canvas.DrawPath(inner, yellow);
    }

    private static void Stop(SKCanvas canvas, SKPoint center)
    {
        SKPath Octagon(float radius) => Polygon(
            [.. Enumerable.Range(0, 8).Select(index =>
            {
                var angle = (Math.PI / 8) + (index * Math.PI / 4);
                return new SKPoint(center.X + (radius * (float)Math.Cos(angle)), center.Y + (radius * (float)Math.Sin(angle)));
            })]);

        using var outer = Octagon(165);
        using var white = Brush(SKColors.White);
        canvas.DrawPath(outer, white);
        using var inner = Octagon(155);
        using var red = Brush(_red);
        canvas.DrawPath(inner, red);
        Text(canvas, "STOP", center, 84, SKColors.White);
    }

    // A walker in a white triangle on a blue square, drawn with simple strokes.
    private static void PedestrianCrossing(SKCanvas canvas, SKPoint center)
    {
        Square(canvas, center, _blue);
        using (var triangle = Polygon(
                   new(center.X, center.Y - 112), new(center.X + 118, center.Y + 98), new(center.X - 118, center.Y + 98)))
        using (var white = Brush(SKColors.White))
        {
            canvas.DrawPath(triangle, white);
        }

        using var stripes = Brush(_ink);
        for (var x = -84; x <= 64; x += 34)
            canvas.DrawRect(center.X + x, center.Y + 78, 20, 12, stripes);

        using var body = new SKPaint
        {
            Color = _ink,
            StrokeWidth = 11,
            StrokeCap = SKStrokeCap.Round,
            Style = SKPaintStyle.Stroke,
            IsAntialias = true
        };
        canvas.DrawCircle(center.X + 4, center.Y - 46, 13, stripes);
        canvas.DrawLine(center.X + 2, center.Y - 28, center.X - 6, center.Y + 18, body);
        canvas.DrawLine(center.X - 6, center.Y + 18, center.X - 26, center.Y + 62, body);
        canvas.DrawLine(center.X - 6, center.Y + 18, center.X + 20, center.Y + 60, body);
        canvas.DrawLine(center.X, center.Y - 18, center.X - 28, center.Y + 4, body);
        canvas.DrawLine(center.X, center.Y - 18, center.X + 28, center.Y + 2, body);
    }

    private static void DeadEnd(SKCanvas canvas, SKPoint center)
    {
        Square(canvas, center, _blue);
        using var white = Brush(SKColors.White);
        canvas.DrawRect(center.X - 22, center.Y - 40, 44, 150, white);
        using var red = Brush(_red);
        canvas.DrawRect(center.X - 80, center.Y - 92, 160, 44, red);
    }

    // A car seen from above, its front towards the given angle in degrees.
    private static void Car(SKCanvas canvas, float x, float y, float degrees, SKColor color)
    {
        canvas.Save();
        canvas.Translate(x, y);
        canvas.RotateDegrees(degrees);
        using var paint = Brush(color);
        canvas.DrawRoundRect(new SKRect(-22, -38, 22, 38), 10, 10, paint);
        using var glass = Brush(SKColor.Parse("#CFE3F2"));
        canvas.DrawRoundRect(new SKRect(-16, -26, 16, -12), 4, 4, glass);
        canvas.Restore();
    }

    private static void EqualCrossing(SKCanvas canvas)
    {
        canvas.Clear(SKColor.Parse("#A9C49A"));
        using var road = Brush(_asphalt);
        canvas.DrawRect(Width / 2f - 70, 0, 140, Height, road);
        canvas.DrawRect(0, Height / 2f - 70, Width, 140, road);
        using var line = new SKPaint { Color = SKColors.White, StrokeWidth = 4, PathEffect = SKPathEffect.CreateDash([18, 14], 0) };
        canvas.DrawLine(Width / 2f, 0, Width / 2f, Height / 2f - 70, line);
        canvas.DrawLine(Width / 2f, Height / 2f + 70, Width / 2f, Height, line);
        canvas.DrawLine(0, Height / 2f, Width / 2f - 70, Height / 2f, line);
        canvas.DrawLine(Width / 2f + 70, Height / 2f, Width, Height / 2f, line);
        Car(canvas, Width / 2f + 35, Height - 70, 0, _red);
        Car(canvas, Width - 110, Height / 2f - 35, -90, _blue);
        Text(canvas, "А", new SKPoint(Width / 2f + 95, Height - 70), 36, SKColors.White);
        Text(canvas, "Б", new SKPoint(Width - 110, Height / 2f - 105), 36, SKColors.White);
    }

    private static void GreenArrow(SKCanvas canvas, SKPoint center)
    {
        using var housing = Brush(_ink);
        canvas.DrawRoundRect(new SKRect(center.X - 120, center.Y - 175, center.X - 10, center.Y + 175), 24, 24, housing);
        canvas.DrawRoundRect(new SKRect(center.X - 10, center.Y + 65, center.X + 100, center.Y + 175), 20, 20, housing);
        using var red = Brush(_red);
        canvas.DrawCircle(center.X - 65, center.Y - 118, 40, red);
        using var dark = Brush(SKColor.Parse("#3A3A3A"));
        canvas.DrawCircle(center.X - 65, center.Y, 40, dark);
        canvas.DrawCircle(center.X - 65, center.Y + 118, 40, dark);
        using var green = Brush(SKColor.Parse("#2ECC71"));
        canvas.DrawCircle(center.X + 45, center.Y + 120, 40, green);
        using var arrow = new SKPaint
        {
            Color = _ink,
            StrokeWidth = 10,
            StrokeCap = SKStrokeCap.Round,
            Style = SKPaintStyle.Stroke,
            IsAntialias = true
        };
        canvas.DrawLine(center.X + 22, center.Y + 120, center.X + 66, center.Y + 120, arrow);
        canvas.DrawLine(center.X + 50, center.Y + 104, center.X + 66, center.Y + 120, arrow);
        canvas.DrawLine(center.X + 50, center.Y + 136, center.X + 66, center.Y + 120, arrow);
    }

    private static void SolidLine(SKCanvas canvas)
    {
        canvas.Clear(SKColor.Parse("#A9C49A"));
        using var road = Brush(_asphalt);
        canvas.DrawRect(0, Height / 2f - 110, Width, 220, road);
        using var line = new SKPaint { Color = SKColors.White, StrokeWidth = 8 };
        canvas.DrawLine(0, Height / 2f, Width, Height / 2f, line);
        using var edge = new SKPaint { Color = SKColors.White, StrokeWidth = 4 };
        canvas.DrawLine(0, Height / 2f - 104, Width, Height / 2f - 104, edge);
        canvas.DrawLine(0, Height / 2f + 104, Width, Height / 2f + 104, edge);
        Car(canvas, 200, Height / 2f + 55, 90, _red);
        Car(canvas, 420, Height / 2f + 55, 90, SKColor.Parse("#7F8C8D"));
    }
}
