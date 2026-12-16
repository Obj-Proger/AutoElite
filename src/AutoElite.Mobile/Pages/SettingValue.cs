using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A rule of the settings while it is edited: the value being chosen, the value as saved, whether they differ and
/// what it was, so that the page marks a changed rule and counts the changes.
/// </summary>
/// <typeparam name="T">The type of the value, such as the position of a choice or a flag.</typeparam>
public sealed class SettingValue<T> : ViewModel
{
    private readonly Func<T, string> _describe;
    private readonly Action _changed;

    // Whether the value has been set once, so that the page is not told of the first value.
    private readonly bool _isReady;

    /// <summary>Initializes a new instance of the <see cref="SettingValue{T}"/> class.</summary>
    /// <param name="saved">The value as saved.</param>
    /// <param name="describe">Tells a value in words, for what the rule was.</param>
    /// <param name="changed">Told whenever the value changes, so that the page counts the changes again.</param>
    public SettingValue(T saved, Func<T, string> describe, Action changed)
    {
        _describe = describe;
        _changed = changed;
        Saved = saved;
        Value = saved;
        _isReady = true;
    }

    /// <summary>Gets or sets the value being chosen.</summary>
    public T Value
    {
        get;
        set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(IsChanged));
            if (_isReady)
                _changed();
        }
    }

    /// <summary>Gets the value as saved.</summary>
    public T Saved { get; private set; }

    /// <summary>Gets a value indicating whether the value differs from the saved one.</summary>
    public bool IsChanged => !EqualityComparer<T>.Default.Equals(Value, Saved);

    /// <summary>Gets what the rule was, such as «Изменено, было: 3».</summary>
    public string Was => AppTexts.Format("Settings.Was", _describe(Saved));

    /// <summary>Takes a value as saved, and shows it.</summary>
    /// <param name="saved">The value as saved.</param>
    public void Reset(T saved)
    {
        Saved = saved;
        Value = saved;
        OnPropertyChanged(nameof(IsChanged));
        OnPropertyChanged(nameof(Was));
    }

    /// <summary>Puts the saved value back.</summary>
    public void Cancel() => Value = Saved;
}
