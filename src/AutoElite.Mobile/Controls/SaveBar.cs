using System.Windows.Input;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// The bar under a section of the settings while some of its rules are changed: how many, and the buttons that cancel
/// the changes or save them. It is hidden while nothing is changed.
/// </summary>
public sealed class SaveBar : Border
{
    /// <summary>Identifies the <see cref="Changes"/> property.</summary>
    public static readonly BindableProperty ChangesProperty = BindableProperty.Create(
        nameof(Changes), typeof(int), typeof(SaveBar), propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="CancelCommand"/> property.</summary>
    public static readonly BindableProperty CancelCommandProperty = BindableProperty.Create(
        nameof(CancelCommand), typeof(ICommand), typeof(SaveBar), propertyChanged: OnChanged);

    /// <summary>Identifies the <see cref="SaveCommand"/> property.</summary>
    public static readonly BindableProperty SaveCommandProperty = BindableProperty.Create(
        nameof(SaveCommand), typeof(ICommand), typeof(SaveBar), propertyChanged: OnChanged);

    private readonly Label _count = new() { FontSize = 13, HorizontalOptions = LayoutOptions.Center };
    private readonly Button _cancel = new() { Text = AppTexts.Get("Settings.Cancel") };
    private readonly Button _save = new() { Text = AppTexts.Get("Settings.Save") };

    /// <summary>Initializes a new instance of the <see cref="SaveBar"/> class.</summary>
    public SaveBar()
    {
        Padding = new Thickness(12);
        Margin = new Thickness(16, 0, 16, 12);
        StrokeThickness = 1;
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 };
        SetDynamicResource(BackgroundColorProperty, "SurfaceRaised");
        SetDynamicResource(StrokeProperty, "Border");
        _count.SetDynamicResource(Label.TextColorProperty, "TextSecondary");
        _cancel.SetDynamicResource(StyleProperty, "SecondaryButton");
        var buttons = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) } };
        buttons.Add(_cancel, 0, 0);
        buttons.Add(_save, 1, 0);
        Content = new VerticalStackLayout { Spacing = 8, Children = { _count, buttons } };
        IsVisible = false;
    }

    /// <summary>Gets or sets how many rules are changed and not yet saved.</summary>
    public int Changes
    {
        get => (int)GetValue(ChangesProperty);
        set => SetValue(ChangesProperty, value);
    }

    /// <summary>Gets or sets the command that puts the rules back as they were saved.</summary>
    public ICommand? CancelCommand
    {
        get => (ICommand?)GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }

    /// <summary>Gets or sets the command that saves the changes.</summary>
    public ICommand? SaveCommand
    {
        get => (ICommand?)GetValue(SaveCommandProperty);
        set => SetValue(SaveCommandProperty, value);
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var bar = (SaveBar)bindable;
        bar.IsVisible = bar.Changes > 0;
        bar._count.Text = AppTexts.Format("Settings.Changed", bar.Changes);
        bar._cancel.Command = bar.CancelCommand;
        bar._save.Command = bar.SaveCommand;
    }
}
