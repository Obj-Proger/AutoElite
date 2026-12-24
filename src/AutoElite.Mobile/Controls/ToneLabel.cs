namespace AutoElite.Mobile.Controls;

/// <summary>A line of text in the color of its tone, such as a term that has passed; hidden without a text.</summary>
public sealed class ToneLabel : Label
{
    /// <summary>What the text says about the state of things.</summary>
    public static readonly BindableProperty ToneProperty = BindableProperty.Create(
        nameof(Tone), typeof(StatusTone), typeof(ToneLabel), StatusTone.Neutral, propertyChanged: OnToneChanged);

    /// <summary>Initializes a new instance of the <see cref="ToneLabel"/> class.</summary>
    public ToneLabel()
    {
        FontSize = 13;
        IsVisible = false;
        Paint();
    }

    /// <summary>Gets or sets what the text says about the state of things.</summary>
    public StatusTone Tone
    {
        get => (StatusTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(Text))
            IsVisible = !string.IsNullOrWhiteSpace(Text);
    }

    private static void OnToneChanged(BindableObject bindable, object oldValue, object newValue) => ((ToneLabel)bindable).Paint();

    private void Paint() =>
        SetDynamicResource(TextColorProperty, Tone == StatusTone.Neutral ? "TextMuted" : ToneColors.ForegroundOf(Tone));
}
