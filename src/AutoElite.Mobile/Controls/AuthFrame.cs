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

    // The width from which the panel stands beside the form, and the share of the window the panel takes, within its
    // narrowest and widest width, so that on a window just wide enough the form keeps its room.
    private const double WideWidth = 900;
    private const double PanelShare = 0.4;
    private const double PanelMinWidth = 360;
    private const double PanelMaxWidth = 440;

    private readonly ContentView _body = new();
    private readonly Grid _panel;
    private readonly HorizontalStackLayout _compactLogo;

    // The parts of the panel its density shows or hides: the lines under the offers and the note at the bottom.
    private readonly List<Label> _descriptions = [];
    private Grid _panelContent = null!;
    private View _footer = null!;

    // How much the panel shows, the richest first: everything; the offers without their lines; and, with smaller
    // margins, the mark, the tagline and the offers only.
    private enum PanelDensity
    {
        Full,
        Brief,
        Compact
    }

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
        SizeChanged += (_, _) => Adapt();
    }

    /// <summary>Gets or sets the form.</summary>
    public View? Body
    {
        get => (View?)GetValue(BodyProperty);
        set => SetValue(BodyProperty, value);
    }

    // The panel of a wide window: the mark and the name, the tagline and what the application offers at the top, the
    // note that it works offline at the bottom, and a hairline at its right edge. It scrolls only when even its most
    // compact density is taller than the window.
    private Grid Panel()
    {
        var content = _panelContent = new Grid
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
        _footer = footer;

        var panel = new Grid { IsVisible = false, ColumnDefinitions = [new(GridLength.Star), new(new GridLength(1))] };
        panel.SetDynamicResource(BackgroundColorProperty, "Surface");
        var edge = new BoxView();
        edge.SetDynamicResource(BoxView.ColorProperty, "Border");
        panel.Add(new ScrollView { Content = content }, 0, 0);
        panel.Add(edge, 1, 0);

        return panel;
    }

    // What the application offers: an icon on a tile, a title and a line about it, which a short window hides.
    private Grid Feature(string icon, string title, string text)
    {
        var row = new Grid { ColumnSpacing = 16, ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        var words = new VerticalStackLayout { Spacing = 3 };
        var heading = new Label { Text = title, FontFamily = "TextSemiBold", FontSize = 17 };
        heading.SetDynamicResource(Label.TextColorProperty, "Text");
        var line = new Label { Text = text, FontSize = 14.5 };
        line.SetDynamicResource(Label.TextColorProperty, "TextMuted");
        _descriptions.Add(line);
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

    // Shows the panel beside the form on a wide window, at the density its height allows, or the mark above the form.
    private void Adapt()
    {
        var isWide = Width >= WideWidth;
        var panelWidth = Math.Clamp(Width * PanelShare, PanelMinWidth, PanelMaxWidth);
        ColumnDefinitions[0].Width = new GridLength(isWide ? panelWidth : 0);
        _panel.IsVisible = isWide;
        _compactLogo.IsVisible = !isWide;
        if (isWide && Height > 0)
            Fit(panelWidth, Height);
    }

    // Gives the panel the richest density whose content fits the height, measured rather than guessed, so that every
    // window, a short one between the sizes of a phone and a desktop among them, shows the panel whole; the content
    // then fills the height, which keeps the note at the bottom. Content taller even at the compact density scrolls.
    private void Fit(double width, double height)
    {
        foreach (var density in Enum.GetValues<PanelDensity>())
        {
            Show(density);
            _panelContent.MinimumHeightRequest = -1;
            var needed = _panelContent.Measure(width - 1, double.PositiveInfinity).Height;
            if (needed <= height)
            {
                _panelContent.MinimumHeightRequest = height;

                return;
            }
        }
    }

    private void Show(PanelDensity density)
    {
        foreach (var description in _descriptions)
            description.IsVisible = density == PanelDensity.Full;

        _footer.IsVisible = density != PanelDensity.Compact;
        _panelContent.Padding = density switch
        {
            PanelDensity.Full => new Thickness(48, 56),
            PanelDensity.Brief => new Thickness(48, 40),
            _ => new Thickness(40, 28)
        };
    }
}
