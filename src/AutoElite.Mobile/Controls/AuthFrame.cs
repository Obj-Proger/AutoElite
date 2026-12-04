using AutoElite.Mobile.Localization;
using Microsoft.Maui.Controls.Shapes;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// The frame of the pages before signing in, the choice of the school and signing in. On a wide window a narrow panel
/// of a fixed width at the left tells what the application is: its mark and name, the tagline, what every role finds in
/// it and that it works offline, while the form stands in the middle of the rest, with its heading beside it, as a
/// split sign-in page keeps the form and the information apart; the panel is narrow so that it is filled, not stretched
/// over half of the window. On a phone the mark and the name stand above the form.
/// </summary>
[ContentProperty(nameof(Body))]
public sealed class AuthFrame : Grid
{
    /// <summary>Identifies the <see cref="Body"/> property.</summary>
    public static readonly BindableProperty BodyProperty = BindableProperty.Create(
        nameof(Body), typeof(View), typeof(AuthFrame), propertyChanged: OnBodyChanged);

    // The width from which the panel stands beside the form, and the width of the panel.
    private const double WideWidth = 900;
    private const double PanelWidth = 440;

    private readonly ContentView _body = new();
    private readonly Grid _panel;
    private readonly HorizontalStackLayout _compactLogo;

    /// <summary>Initializes a new instance of the <see cref="AuthFrame"/> class.</summary>
    public AuthFrame()
    {
        ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0)));
        ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _panel = Panel();

        _compactLogo = new HorizontalStackLayout { Spacing = 12, Margin = new Thickness(0, 0, 0, 12) };
        _compactLogo.Add(Mark(44, 21));
        var compactName = new Label
        {
            Text = "AutoElite",
            FontFamily = "DisplaySemiBold",
            FontSize = 24,
            VerticalTextAlignment = TextAlignment.Center
        };
        compactName.SetDynamicResource(Label.TextColorProperty, "Text");
        _compactLogo.Add(compactName);

        var form = new VerticalStackLayout
        {
            Padding = new Thickness(24, 32),
            MaximumWidthRequest = 440,
            VerticalOptions = LayoutOptions.Center
        };
        form.Add(_compactLogo);
        form.Add(_body);

        this.Add(_panel, 0, 0);
        this.Add(new ScrollView { Content = form }, 1, 0);
        SizeChanged += (_, _) => Adapt(Width >= WideWidth);
    }

    /// <summary>Gets or sets the form.</summary>
    public View? Body
    {
        get => (View?)GetValue(BodyProperty);
        set => SetValue(BodyProperty, value);
    }

    // The panel of a wide window: the mark and the name, the tagline and what the application offers at the top, the
    // note that it works offline at the bottom, and a hairline at its right edge.
    private static Grid Panel()
    {
        var content = new Grid
        {
            Padding = new Thickness(48, 56),
            RowSpacing = 0,
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)]
        };
        var logo = new HorizontalStackLayout { Spacing = 14 };
        logo.Add(Mark(44, 21));
        var name = new Label
        {
            Text = "AutoElite",
            FontFamily = "DisplaySemiBold",
            FontSize = 24,
            VerticalTextAlignment = TextAlignment.Center
        };
        name.SetDynamicResource(Label.TextColorProperty, "Text");
        logo.Add(name);
        content.Add(logo, 0, 0);

        var tagline = new Label { Text = AppTexts.Get("Auth.Tagline"), FontSize = 17, Margin = new Thickness(0, 32, 0, 0) };
        tagline.SetDynamicResource(Label.TextColorProperty, "TextSecondary");
        content.Add(tagline, 0, 1);

        var features = new VerticalStackLayout { Spacing = 22, Margin = new Thickness(0, 34, 0, 0) };
        features.Add(Feature("calendar", AppTexts.Get("Auth.Schedule"), AppTexts.Get("Auth.ScheduleText")));
        features.Add(Feature("car", AppTexts.Get("Auth.Lessons"), AppTexts.Get("Auth.LessonsText")));
        features.Add(Feature("message-circle", AppTexts.Get("Auth.Chats"), AppTexts.Get("Auth.ChatsText")));
        content.Add(features, 0, 2);

        var offline = new Grid
        {
            ColumnSpacing = 12,
            Padding = new Thickness(0, 22, 0, 0),
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)]
        };
        var rule = new BoxView { HeightRequest = 1, VerticalOptions = LayoutOptions.Start };
        rule.SetDynamicResource(BoxView.ColorProperty, "Border");
        var note = new Label { Text = AppTexts.Get("Auth.Offline"), FontSize = 13.5, VerticalTextAlignment = TextAlignment.Center };
        note.SetDynamicResource(Label.TextColorProperty, "TextMuted");
        offline.Add(Tile("wifi"), 0, 0);
        offline.Add(note, 1, 0);
        var footer = new Grid();
        footer.Add(rule);
        footer.Add(offline);
        content.Add(footer, 0, 4);

        var panel = new Grid { IsVisible = false, ColumnDefinitions = [new(GridLength.Star), new(new GridLength(1))] };
        panel.SetDynamicResource(BackgroundColorProperty, "Surface");
        var edge = new BoxView();
        edge.SetDynamicResource(BoxView.ColorProperty, "Border");
        panel.Add(content, 0, 0);
        panel.Add(edge, 1, 0);

        return panel;
    }

    // What the application offers: an icon on a tile, a title and a line about it.
    private static Grid Feature(string icon, string title, string text)
    {
        var row = new Grid { ColumnSpacing = 16, ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        var words = new VerticalStackLayout { Spacing = 3 };
        var heading = new Label { Text = title, FontFamily = "TextSemiBold", FontSize = 17 };
        heading.SetDynamicResource(Label.TextColorProperty, "Text");
        var line = new Label { Text = text, FontSize = 14.5 };
        line.SetDynamicResource(Label.TextColorProperty, "TextMuted");
        words.Add(heading);
        words.Add(line);
        row.Add(Tile(icon), 0, 0);
        row.Add(words, 1, 0);

        return row;
    }

    // An icon in gold on a raised tile with a hairline edge.
    private static Border Tile(string icon)
    {
        var glyph = new AppIcon { Name = icon, Size = 22 };
        glyph.SetDynamicResource(AppIcon.ColorProperty, "AccentText");
        var tile = new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(13) },
            VerticalOptions = LayoutOptions.Start,
            Content = glyph
        };
        tile.SetDynamicResource(BackgroundColorProperty, "SurfaceRaised");
        tile.SetDynamicResource(Border.StrokeProperty, "Border");

        return tile;
    }

    // The mark of the application: its letter on a gold tile.
    private static Border Mark(double size, double fontSize)
    {
        var letter = new Label
        {
            Text = "A",
            FontFamily = "DisplaySemiBold",
            FontSize = fontSize,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        letter.SetDynamicResource(Label.TextColorProperty, "OnAccent");
        var mark = new Border
        {
            WidthRequest = size,
            HeightRequest = size,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(size * 0.28) },
            HorizontalOptions = LayoutOptions.Start,
            Content = letter
        };
        mark.SetDynamicResource(BackgroundColorProperty, "Accent");

        return mark;
    }

    private static void OnBodyChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((AuthFrame)bindable)._body.Content = (View?)newValue;

    private void Adapt(bool isWide)
    {
        ColumnDefinitions[0].Width = new GridLength(isWide ? PanelWidth : 0);
        _panel.IsVisible = isWide;
        _compactLogo.IsVisible = !isWide;
    }
}
