using System.Globalization;
using System.Windows.Input;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Pages;
using AutoElite.Mobile.Theming;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// The schedule as a list, which reads well at any width: the times of a lesson at the left and its card beside them,
/// with who it is with and where or its state; a lesson that waits to be recorded and a free window offer their main
/// action on the card. A line marks the present moment on today. Several days, such as a week, are sections under the
/// names of the days that have lessons. Tapping a lesson runs <see cref="EntryCommand"/> with it, and tapping the name of
/// a day runs <see cref="DayCommand"/> with the day.
/// </summary>
public sealed class ScheduleAgenda : ContentView
{
    /// <summary>Identifies the <see cref="Entries"/> property.</summary>
    public static readonly BindableProperty EntriesProperty = BindableProperty.Create(
        nameof(Entries), typeof(IReadOnlyList<ScheduleEntry>), typeof(ScheduleAgenda), propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="FirstDay"/> property.</summary>
    public static readonly BindableProperty FirstDayProperty = BindableProperty.Create(
        nameof(FirstDay), typeof(DateOnly), typeof(ScheduleAgenda), DateOnly.MinValue, propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="DayCount"/> property.</summary>
    public static readonly BindableProperty DayCountProperty = BindableProperty.Create(
        nameof(DayCount), typeof(int), typeof(ScheduleAgenda), 1, propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="EntryCommand"/> property.</summary>
    public static readonly BindableProperty EntryCommandProperty = BindableProperty.Create(
        nameof(EntryCommand), typeof(ICommand), typeof(ScheduleAgenda), propertyChanged: OnLayoutChanged);

    /// <summary>Identifies the <see cref="DayCommand"/> property.</summary>
    public static readonly BindableProperty DayCommandProperty = BindableProperty.Create(
        nameof(DayCommand), typeof(ICommand), typeof(ScheduleAgenda), propertyChanged: OnLayoutChanged);

    private const double TimesWidth = 52;

    /// <summary>Initializes a new instance of the <see cref="ScheduleAgenda"/> class.</summary>
    public ScheduleAgenda()
    {
        Loaded += (_, _) => AppPalette.Changed += OnPaletteChanged;
        Unloaded += (_, _) => AppPalette.Changed -= OnPaletteChanged;
    }

    /// <summary>Gets or sets the lessons; those outside the days shown are left out.</summary>
    public IReadOnlyList<ScheduleEntry>? Entries
    {
        get => (IReadOnlyList<ScheduleEntry>?)GetValue(EntriesProperty);
        set => SetValue(EntriesProperty, value);
    }

    /// <summary>Gets or sets the first day shown.</summary>
    public DateOnly FirstDay
    {
        get => (DateOnly)GetValue(FirstDayProperty);
        set => SetValue(FirstDayProperty, value);
    }

    /// <summary>Gets or sets the number of days shown: 1 for a day, 7 for a week.</summary>
    public int DayCount
    {
        get => (int)GetValue(DayCountProperty);
        set => SetValue(DayCountProperty, value);
    }

    /// <summary>Gets or sets the command that a tapped lesson runs, with the lesson as its parameter.</summary>
    public ICommand? EntryCommand
    {
        get => (ICommand?)GetValue(EntryCommandProperty);
        set => SetValue(EntryCommandProperty, value);
    }

    /// <summary>Gets or sets the command that the tapped name of a day runs, with the day as a <see cref="DateOnly"/>.</summary>
    public ICommand? DayCommand
    {
        get => (ICommand?)GetValue(DayCommandProperty);
        set => SetValue(DayCommandProperty, value);
    }

    private static void OnLayoutChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((ScheduleAgenda)bindable).Rebuild();

    private static Color ColorOf(string key) => AppPalette.ColorOf(key);

    private static DateOnly DayOf(DateTimeOffset moment) => DateOnly.FromDateTime(moment.DateTime);

    private static string TimeOf(DateTimeOffset moment) => moment.ToString("t", CultureInfo.CurrentCulture);

    // What a lesson is: the name of the student, or its kind and its title, such as "Driving · Lada Vesta", or the title
    // alone when it names the kind already, such as "Practice exam".
    private static string TitleOf(ScheduleEntry entry)
    {
        if (!string.IsNullOrWhiteSpace(entry.Heading))
            return entry.Heading;

        if (string.IsNullOrWhiteSpace(entry.Title))
            return entry.Kind;

        return entry.Title.Contains(entry.Kind, StringComparison.CurrentCultureIgnoreCase)
            ? entry.Title
            : string.Create(CultureInfo.CurrentCulture, $"{entry.Kind} · {entry.Title}");
    }

    private static Label Text(string text, double size, Color color, string font = "TextRegular", int maxLines = 1) => new()
    {
        Text = text,
        FontFamily = font,
        FontSize = size,
        TextColor = color,
        MaxLines = maxLines,
        LineBreakMode = LineBreakMode.TailTruncation
    };

    // A grid of one row with columns of the given widths.
    private static Grid GridOf(double spacing, params GridLength[] widths)
    {
        var grid = new Grid { ColumnSpacing = spacing };
        foreach (var width in widths)
            grid.ColumnDefinitions.Add(new ColumnDefinition(width));

        return grid;
    }

    // The line of the present moment, with its time.
    private static Grid NowLine(DateTimeOffset now)
    {
        var danger = ColorOf("Danger");
        var line = GridOf(8, GridLength.Auto, GridLength.Star);
        line.Add(Text(AppTexts.Format("Schedule.Now", TimeOf(now)), 12, danger, "TextMedium"), 0, 0);
        line.Add(new BoxView { Color = danger, HeightRequest = 2, VerticalOptions = LayoutOptions.Center }, 1, 0);

        return line;
    }

    // The name of a day over its lessons, such as WEDNESDAY, 19 NOVEMBER, with a pill on today.
    private static HorizontalStackLayout HeaderOf(DateOnly day, bool isToday)
    {
        var header = new HorizontalStackLayout { Spacing = 10, Margin = new Thickness(0, 10, 0, 0) };
        header.Add(new Label
        {
            Text = day.ToString("dddd, d MMMM", CultureInfo.CurrentCulture),
            FontFamily = "TextSemiBold",
            FontSize = 12,
            CharacterSpacing = 1.5,
            TextTransform = TextTransform.Uppercase,
            TextColor = isToday ? ColorOf("AccentText") : ColorOf("TextMuted"),
            VerticalOptions = LayoutOptions.Center
        });
        if (isToday)
            header.Add(new StatusPill { Text = AppTexts.Get("Schedule.Today"), Tone = StatusTone.Accent });

        return header;
    }

    // The colours are taken when the views are made, so a new theme makes them again.
    private void OnPaletteChanged(object? sender, EventArgs args) => Dispatcher.Dispatch(Rebuild);

    private void Rebuild()
    {
        var days = Math.Max(1, DayCount);
        var lastDay = FirstDay.AddDays(days);
        List<Placed> lessons =
        [
            .. (Entries ?? []).Select(entry => new Placed(entry, entry.Start.ToLocalTime(), entry.End.ToLocalTime()))
                .Where(lesson => DayOf(lesson.Start) >= FirstDay && DayOf(lesson.Start) < lastDay)
                .OrderBy(lesson => lesson.Start)
        ];
        var now = DateTimeOffset.Now;
        var list = new PageColumn { Spacing = 10 };
        if (days == 1)
        {
            if (lessons.Count == 0)
                list.Add(new EmptyState { Icon = "calendar", Text = AppTexts.Get("Schedule.Empty") });

            AddRows(list, lessons, DayOf(now) == FirstDay ? now : null);
        }
        else if (lessons.Count == 0)
        {
            list.Add(new EmptyState { Icon = "calendar", Text = AppTexts.Get("Schedule.Empty") });
        }
        else
        {
            for (var index = 0; index < days; index++)
            {
                var day = FirstDay.AddDays(index);
                var dayLessons = lessons.Where(lesson => DayOf(lesson.Start) == day).ToList();
                if (dayLessons.Count == 0)
                    continue;

                list.Add(Tappable(HeaderOf(day, DayOf(now) == day), DayCommand, day, day.ToString("D", CultureInfo.CurrentCulture)));
                AddRows(list, dayLessons, DayOf(now) == day ? now : null);
            }
        }

        Content = list;
    }

    // The lessons of a day in the order of time and, on today, the line of now.
    private void AddRows(VerticalStackLayout list, List<Placed> lessons, DateTimeOffset? now)
    {
        var rows = lessons.Select(lesson => (At: lesson.Start, Row: (View)RowOf(lesson))).ToList();
        if (now is { } moment && lessons.Count > 0)
            rows.Add((moment, NowLine(moment)));

        foreach (var (_, row) in rows.OrderBy(row => row.At))
            list.Add(row);
    }

    // A lesson: its start over its end at the left, then its card with who or what it is over the place or the state and,
    // when it waits for something to be done, the main action.
    private Grid RowOf(Placed lesson)
    {
        var entry = lesson.Entry;
        var row = GridOf(10, new GridLength(TimesWidth), GridLength.Star);
        var times = new VerticalStackLayout { Spacing = 2, Padding = new Thickness(0, 12, 0, 0), Opacity = entry.IsDone ? 0.7 : 1 };
        times.Add(Text(TimeOf(lesson.Start), 15, ColorOf("Text"), "TextSemiBold"));
        times.Add(Text(TimeOf(lesson.End), 14, ColorOf("TextMuted")));
        row.Add(times, 0, 0);

        var lines = new VerticalStackLayout { Spacing = 3 };
        lines.Add(Text(TitleOf(entry), 15, LessonBlock.TitleColorOf(entry), "TextSemiBold", 2));
        if (LessonTexts.DetailsOf(entry.Status, entry.Line ?? entry.Details) is { Length: > 0 } line)
            lines.Add(Text(line, 13, ColorOf("TextMuted"), maxLines: 2));

        if (entry.Actions.FirstOrDefault(action => action.IsMain) is { } main)
        {
            if (entry.AwaitsRecord)
                lines.Add(ActionButtonOf(main));
            else if (entry.Category == ScheduleCategory.Free)
                lines.Add(ActionLinkOf(main));
        }

        var card = LessonBlock.Of(entry, lines, new Thickness(14, 12), 14);
        row.Add(
            Tappable(card, EntryCommand, entry, LessonTexts.DetailsOf(entry.Kind, entry.Time, entry.Title, entry.Status)), 1, 0);

        return row;
    }

    private static Button ActionButtonOf(EntryAction action) => new()
    {
        Text = action.Text,
        Command = action.Command,
        FontSize = 14,
        Padding = new Thickness(16, 0),
        MinimumHeightRequest = 40,
        HeightRequest = 40,
        CornerRadius = 12,
        HorizontalOptions = LayoutOptions.Start,
        Margin = new Thickness(0, 6, 0, 0)
    };

    private static Label ActionLinkOf(EntryAction action)
    {
        var link = Text(action.Text, 14, ColorOf("AccentText"), "TextSemiBold");
        link.Padding = new Thickness(0, 8, 12, 4);
        link.HorizontalOptions = LayoutOptions.Start;
        link.GestureRecognizers.Add(new TapGestureRecognizer { Command = action.Command });

        return link;
    }

    private static T Tappable<T>(T view, ICommand? command, object parameter, string description)
        where T : View
    {
        SemanticProperties.SetDescription(view, description);
        if (command is not null)
            view.GestureRecognizers.Add(new TapGestureRecognizer { Command = command, CommandParameter = parameter });

        return view;
    }

    // A lesson with its times on the device.
    private readonly record struct Placed(ScheduleEntry Entry, DateTimeOffset Start, DateTimeOffset End);
}
