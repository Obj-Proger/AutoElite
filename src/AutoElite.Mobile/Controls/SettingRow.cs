using Microsoft.Maui.Controls.Shapes;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// A rule of the settings of the school: its name, with a gold dot while it is changed and not yet saved, a hint under
/// it, what the rule was before the change, and then its control, such as a list to choose from or a switch.
/// </summary>
[ContentProperty(nameof(Control))]
public sealed class SettingRow : Grid
{
    /// <summary>Identifies the <see cref="Title"/> property.</summary>
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(SettingRow), propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="Hint"/> property.</summary>
    public static readonly BindableProperty HintProperty = BindableProperty.Create(
        nameof(Hint), typeof(string), typeof(SettingRow), propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="IsChanged"/> property.</summary>
    public static readonly BindableProperty IsChangedProperty = BindableProperty.Create(
        nameof(IsChanged), typeof(bool), typeof(SettingRow), propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="Was"/> property.</summary>
    public static readonly BindableProperty WasProperty = BindableProperty.Create(
        nameof(Was), typeof(string), typeof(SettingRow), propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="IsInline"/> property.</summary>
    public static readonly BindableProperty IsInlineProperty = BindableProperty.Create(
        nameof(IsInline), typeof(bool), typeof(SettingRow), propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="Control"/> property.</summary>
    public static readonly BindableProperty ControlProperty = BindableProperty.Create(
        nameof(Control), typeof(View), typeof(SettingRow), propertyChanged: OnLayoutChanged);

    private readonly Label _title = new() { FontFamily = "TextSemiBold", FontSize = 15, VerticalOptions = LayoutOptions.Center };
    private readonly Ellipse _dot = new() { WidthRequest = 7, HeightRequest = 7, VerticalOptions = LayoutOptions.Center };
    private readonly Label _hint = new() { FontSize = 13 };
    private readonly Label _was = new() { FontSize = 13 };
    private readonly VerticalStackLayout _text = new() { Spacing = 3, VerticalOptions = LayoutOptions.Center };

    /// <summary>Initializes a new instance of the <see cref="SettingRow"/> class.</summary>
    public SettingRow()
    {
        Padding = new Thickness(0, 12);
        RowSpacing = 10;
        ColumnSpacing = 12;
        _title.SetDynamicResource(Label.TextColorProperty, "Text");
        _dot.SetDynamicResource(Shape.FillProperty, "Accent");
        _hint.SetDynamicResource(Label.TextColorProperty, "TextMuted");
        _was.SetDynamicResource(Label.TextColorProperty, "AccentText");
        var name = new HorizontalStackLayout { Spacing = 8, Children = { _title, _dot } };
        _text.Children.Add(name);
        _text.Children.Add(_hint);
        _text.Children.Add(_was);
        Arrange();
        OnChanged(this, null!, null!);
    }

    /// <summary>Gets or sets the name of the rule.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets what the rule does, if it needs saying.</summary>
    public string? Hint
    {
        get => (string?)GetValue(HintProperty);
        set => SetValue(HintProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the rule is changed and not yet saved.</summary>
    public bool IsChanged
    {
        get => (bool)GetValue(IsChangedProperty);
        set => SetValue(IsChangedProperty, value);
    }

    /// <summary>Gets or sets what the rule was before the change, such as «Изменено, было: 3».</summary>
    public string? Was
    {
        get => (string?)GetValue(WasProperty);
        set => SetValue(WasProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the control stands at the right of the name, as a switch does, rather
    /// than under it.
    /// </summary>
    public bool IsInline
    {
        get => (bool)GetValue(IsInlineProperty);
        set => SetValue(IsInlineProperty, value);
    }

    /// <summary>Gets or sets the control of the rule.</summary>
    public View? Control
    {
        get => (View?)GetValue(ControlProperty);
        set => SetValue(ControlProperty, value);
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var row = (SettingRow)bindable;
        row._title.Text = row.Title;
        row._hint.Text = row.Hint;
        row._hint.IsVisible = !string.IsNullOrWhiteSpace(row.Hint);
        row._dot.IsVisible = row.IsChanged;
        row._was.Text = row.Was;
        row._was.IsVisible = row.IsChanged && !string.IsNullOrWhiteSpace(row.Was);
        SemanticProperties.SetDescription(row._title, row.IsChanged ? $"{row.Title}, {row.Was}" : row.Title);
    }

    private static void OnLayoutChanged(BindableObject bindable, object oldValue, object newValue) => ((SettingRow)bindable).Arrange();

    // The control at the right of the name, or under the name and the hint across the whole row.
    private void Arrange()
    {
        Children.Clear();
        RowDefinitions.Clear();
        ColumnDefinitions.Clear();
        ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        this.Add(_text, 0, 0);
        if (Control is not { } control)
            return;

        if (IsInline)
        {
            control.VerticalOptions = LayoutOptions.Center;
            this.Add(control, 1, 0);
        }
        else
        {
            this.Add(control, 0, 1);
            Grid.SetColumnSpan((BindableObject)control, 2);
        }
    }
}
