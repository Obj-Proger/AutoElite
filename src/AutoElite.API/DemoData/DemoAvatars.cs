using SkiaSharp;

namespace AutoElite.API.DemoData;

/// <summary>The scenes of the demo avatars: calm landscapes in a flat style, not people.</summary>
internal enum AvatarScene
{
    /// <summary>Mountains at dawn, with the sun over them.</summary>
    MountainsAtDawn,

    /// <summary>Mountains in the fog, layer behind layer.</summary>
    MountainsInFog,

    /// <summary>The sea under a low sun.</summary>
    Sea,

    /// <summary>Rolling green hills.</summary>
    Hills,

    /// <summary>A city in the evening.</summary>
    City,

    /// <summary>Dunes in the desert.</summary>
    Dunes,

    /// <summary>Mountains at night under the moon.</summary>
    Night
}

/// <summary>
/// Draws the avatars of the demo users: square pictures, as a person would choose from their photos, which the
/// applications show in a circle. A scene with its seed always gives the same picture, so that the demo looks the
/// same each time it is created, and other seeds vary the relief and the light.
/// </summary>
internal static class DemoAvatars
{
    /// <summary>The side of an avatar in pixels.</summary>
    public const int Size = 768;

    /// <summary>Draws an avatar as a JPEG image, as a photo is usually kept.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="seed">The seed of the relief and the light.</param>
    /// <returns>The bytes of the image.</returns>
    public static byte[] Jpeg(AvatarScene scene, int seed)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Size, Size));
        var canvas = surface.Canvas;
        var random = new Random(seed);
        switch (scene)
        {
            case AvatarScene.MountainsAtDawn:
                Mountains(canvas, random, "#F3D9C6", "#E9B9A5", ["#9C8FA8", "#6F6584", "#463F5C"], "#FFF2DF");
                break;
            case AvatarScene.MountainsInFog:
                Mountains(canvas, random, "#DCE6EC", "#BFD0DA", ["#9FB3C2", "#7690A3", "#4D6577"], null);
                break;
            case AvatarScene.Sea:
                Sea(canvas, random);
                break;
            case AvatarScene.Hills:
                Hills(canvas, random);
                break;
            case AvatarScene.City:
                City(canvas, random);
                break;
            case AvatarScene.Dunes:
                Dunes(canvas, random);
                break;
            default:
                Mountains(canvas, random, "#1E2438", "#3E4766", ["#4C5578", "#363D5C", "#232840"], "#E9E4D0");
                break;
        }

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);

        return data.ToArray();
    }

    // The sky from the top down to a height, from one colour to another.
    private static void Sky(SKCanvas canvas, string top, string bottom, float height = Size)
    {
        using var shader = SKShader.CreateLinearGradient(
            new SKPoint(0, 0), new SKPoint(0, height), [SKColor.Parse(top), SKColor.Parse(bottom)], SKShaderTileMode.Clamp);
        using var paint = new SKPaint { Shader = shader };
        canvas.DrawRect(0, 0, Size, height, paint);
    }

    private static void Fill(SKCanvas canvas, SKPath path, string color)
    {
        using var paint = new SKPaint { Color = SKColor.Parse(color), IsAntialias = true };
        canvas.DrawPath(path, paint);
    }

    private static void Disc(SKCanvas canvas, float x, float y, float radius, string color)
    {
        using var paint = new SKPaint { Color = SKColor.Parse(color), IsAntialias = true };
        canvas.DrawCircle(x, y, radius, paint);
    }

    // Ridges of mountains, the farthest first, each lower and darker, under the sun or the moon if any.
    private static void Mountains(SKCanvas canvas, Random random, string top, string bottom, string[] ridges, string? light)
    {
        Sky(canvas, top, bottom);
        if (light is not null)
            Disc(canvas, Size * (0.62f + (float)random.NextDouble() * 0.12f), Size * 0.24f, Size * 0.075f, light);

        for (var index = 0; index < ridges.Length; index++)
        {
            using var builder = new SKPathBuilder();
            var baseLine = Size * (0.55f + (0.13f * index));
            var amplitude = Size * (0.2f - (0.04f * index));
            builder.MoveTo(0, Size);
            for (var x = -20f; x <= Size + 120; x += Size * (0.06f + ((float)random.NextDouble() * 0.08f)))
                builder.LineTo(x, baseLine - ((float)random.NextDouble() * amplitude));

            builder.LineTo(Size, Size);
            builder.Close();
            using var path = builder.Detach();
            Fill(canvas, path, ridges[index]);
        }
    }

    // The sea under a low sun, with its reflection on the water.
    private static void Sea(SKCanvas canvas, Random random)
    {
        var horizon = Size * (0.58f + ((float)random.NextDouble() * 0.08f));
        Sky(canvas, "#F6E7D8", "#E8C9B5", horizon);
        Disc(canvas, Size * 0.5f, horizon - (Size * 0.1f), Size * 0.09f, "#FBEBD4");
        using (var shader = SKShader.CreateLinearGradient(
                   new SKPoint(0, horizon), new SKPoint(0, Size), [SKColor.Parse("#9DB7C4"), SKColor.Parse("#5E7F91")],
                   SKShaderTileMode.Clamp))
        using (var water = new SKPaint { Shader = shader })
        {
            canvas.DrawRect(0, horizon, Size, Size - horizon, water);
        }

        using var glint = new SKPaint { Color = SKColor.Parse("#E7D9C9").WithAlpha(170), StrokeWidth = 4, IsAntialias = true };
        for (var line = 0; line < 16; line++)
        {
            var y = horizon + 16 + ((float)random.NextDouble() * (Size - horizon - 24));
            var width = Size * (0.05f + ((float)random.NextDouble() * 0.14f));
            var x = (Size * 0.5f) + (((float)random.NextDouble() - 0.5f) * Size * 0.6f);
            canvas.DrawLine(x - (width / 2), y, x + (width / 2), y, glint);
        }
    }

    // Hills one behind another, as soft waves, the nearest the darkest.
    private static void Hills(SKCanvas canvas, Random random)
    {
        Sky(canvas, "#E8F0F4", "#F4EEDC");
        Disc(canvas, Size * 0.28f, Size * 0.26f, Size * 0.06f, "#FFF6E0");
        string[] greens = ["#B9CFA8", "#95B285", "#6F9163", "#4F6F47"];
        for (var index = 0; index < greens.Length; index++)
            Wave(canvas, random, Size * (0.5f + (0.12f * index)), Size * (0.05f + (0.01f * index)), Size / 3.2f, greens[index]);
    }

    // Dunes as long waves of sand under a pale sky.
    private static void Dunes(SKCanvas canvas, Random random)
    {
        Sky(canvas, "#F7E6CF", "#EFD2B0");
        Disc(canvas, Size * 0.7f, Size * 0.22f, Size * 0.06f, "#FFF5E6");
        string[] sands = ["#E3B98C", "#CF9C6E", "#B07D55"];
        for (var index = 0; index < sands.Length; index++)
            Wave(canvas, random, Size * (0.55f + (0.15f * index)), Size * 0.04f, Size / 4.5f, sands[index]);
    }

    // A band of land whose top follows a sine wave of a random phase.
    private static void Wave(SKCanvas canvas, Random random, float baseLine, float amplitude, float length, string color)
    {
        using var builder = new SKPathBuilder();
        var phase = (float)(random.NextDouble() * Math.PI * 2);
        builder.MoveTo(0, Size);
        for (var x = 0f; x <= Size; x += 8)
            builder.LineTo(x, baseLine + (amplitude * MathF.Sin((x / length) + phase)));

        builder.LineTo(Size, Size);
        builder.Close();
        using var path = builder.Detach();
        Fill(canvas, path, color);
    }

    // The houses of a city against the evening sky, the far ones lighter, with a few lit windows on the near ones.
    private static void City(SKCanvas canvas, Random random)
    {
        Sky(canvas, "#2F3A56", "#C9A6A0");
        string[] rows = ["#4A4F6A", "#2B2E42"];
        using var window = new SKPaint { Color = SKColor.Parse("#F2D9A6") };
        for (var row = 0; row < rows.Length; row++)
        {
            using var paint = new SKPaint { Color = SKColor.Parse(rows[row]) };
            for (var x = -10f; x < Size;)
            {
                var width = Size * (0.06f + ((float)random.NextDouble() * 0.08f));
                var height = Size * (0.18f + ((float)random.NextDouble() * 0.3f)) - (row * Size * 0.06f);
                var top = Size - height - (row == 0 ? Size * 0.1f : 0);
                canvas.DrawRect(x, top, width, Size - top, paint);
                if (row == 1)
                {
                    for (var y = top + 18; y < Size - 30; y += 34)
                    {
                        if (random.NextDouble() < 0.18)
                            canvas.DrawRect(x + (width / 2) - 6, y, 12, 16, window);
                    }
                }

                x += width + ((float)random.NextDouble() * 14);
            }
        }
    }
}
