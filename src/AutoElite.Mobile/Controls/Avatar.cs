using AutoElite.Mobile.Pages;
using AutoElite.Mobile.Session;
using Microsoft.Maui.Controls.Shapes;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// A person as a circle: their photo, or the initials of their name in its place; in gold for the user themselves and
/// grey for others. The photo is given, or named by its document and downloaded once for every avatar; a tap can open
/// it whole.
/// </summary>
public sealed class Avatar : Border
{
    /// <summary>Identifies the <see cref="Name"/> property.</summary>
    public static readonly BindableProperty NameProperty = BindableProperty.Create(
        nameof(Name), typeof(string), typeof(Avatar), propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="Source"/> property.</summary>
    public static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source), typeof(ImageSource), typeof(Avatar), propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="PhotoId"/> property.</summary>
    public static readonly BindableProperty PhotoIdProperty = BindableProperty.Create(
        nameof(PhotoId), typeof(Guid?), typeof(Avatar), propertyChanged: async (bindable, _, _) => await ((Avatar)bindable).ReadPhotoAsync());

    /// <summary>Identifies the <see cref="OpensPhoto"/> property.</summary>
    public static readonly BindableProperty OpensPhotoProperty = BindableProperty.Create(
        nameof(OpensPhoto), typeof(bool), typeof(Avatar), false, propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="Size"/> property.</summary>
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(Avatar), 40d, propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="IsAccent"/> property.</summary>
    public static readonly BindableProperty IsAccentProperty = BindableProperty.Create(
        nameof(IsAccent), typeof(bool), typeof(Avatar), false, propertyChanged: OnChanged);

    private readonly Label _initials = new()
    {
        FontFamily = "TextSemiBold",
        HorizontalTextAlignment = TextAlignment.Center,
        VerticalTextAlignment = TextAlignment.Center
    };

    private readonly Image _photo = new() { Aspect = Aspect.AspectFill, IsVisible = false };
    private readonly TapGestureRecognizer _tap = new();

    // The photo downloaded for the document named, which stands in for the given one.
    private ImageSource? _downloaded;

    /// <summary>Initializes a new instance of the <see cref="Avatar"/> class.</summary>
    public Avatar()
    {
        StrokeThickness = 0;
        StrokeShape = new Ellipse();
        Padding = 0;
        HorizontalOptions = LayoutOptions.Start;
        VerticalOptions = LayoutOptions.Center;
        Content = new Grid { _initials, _photo };
        _tap.Tapped += async (_, _) => await OpenPhotoAsync();
        Update();
    }

    /// <summary>Gets or sets the name of the person, whose initials stand in for a photo.</summary>
    public string? Name
    {
        get => (string?)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <summary>Gets or sets the photo, if any.</summary>
    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>
    /// Gets or sets the document of the photo, if any, which the avatar downloads and shows in place of
    /// <see cref="Source"/>.
    /// </summary>
    public Guid? PhotoId
    {
        get => (Guid?)GetValue(PhotoIdProperty);
        set => SetValue(PhotoIdProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether a tap opens the photo named by <see cref="PhotoId"/> whole.</summary>
    public bool OpensPhoto
    {
        get => (bool)GetValue(OpensPhotoProperty);
        set => SetValue(OpensPhotoProperty, value);
    }

    /// <summary>Gets or sets the width and the height of the circle.</summary>
    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the circle is gold, as for the user themselves.</summary>
    public bool IsAccent
    {
        get => (bool)GetValue(IsAccentProperty);
        set => SetValue(IsAccentProperty, value);
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((Avatar)bindable).Update();

    private void Update()
    {
        var photo = _downloaded ?? Source;
        WidthRequest = Size;
        HeightRequest = Size;
        _initials.FontSize = Math.Round(Size * 0.36);
        _initials.Text = PhoneCalls.InitialsOf(Name ?? string.Empty);
        _photo.Source = photo;
        _photo.IsVisible = photo is not null;
        _initials.IsVisible = photo is null;
        var opens = OpensPhoto && _downloaded is not null;
        if (opens && !GestureRecognizers.Contains(_tap))
            GestureRecognizers.Add(_tap);
        else if (!opens)
            GestureRecognizers.Remove(_tap);

        SetDynamicResource(BackgroundColorProperty, IsAccent ? "Accent" : "SurfaceRaised");
        _initials.SetDynamicResource(Label.TextColorProperty, IsAccent ? "OnAccent" : "Text");
        SemanticProperties.SetDescription(this, Name);
    }

    // The photo of the document named, from the cache of photos; the initials stay while it downloads or without one.
    private async Task ReadPhotoAsync()
    {
        var photoId = PhotoId;
        _downloaded = null;
        Update();
        if (photoId is not { } id
            || Application.Current?.Handler?.MauiContext?.Services.GetService<PhotoCache>() is not { } photos
            || await photos.ReadAsync(id) is not { } bytes
            || PhotoId != photoId)
        {
            return;
        }

        _downloaded = ImageSource.FromStream(() => new MemoryStream(bytes));
        Update();
    }

    private Task OpenPhotoAsync() => PhotoId is { } photoId
        ? Routes.OpenAsync(Routes.PhotoViewer, new Dictionary<string, object>
        {
            [PhotoViewerViewModel.PhotoParameter] = new PhotoViewerRequest(photoId, Name ?? string.Empty)
        })
        : Task.CompletedTask;
}
