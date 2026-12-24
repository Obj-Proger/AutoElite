using System.Globalization;
using System.Windows.Input;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The lesson that matters most on the page of today: the one going on, or else the next one, in a highlighted card
/// with how long until it starts or ends, one main button and a second one: the only other thing the user can do
/// with it, or the rest of them behind More.
/// </summary>
public sealed class NextLessonCard
{
    /// <summary>Gets what the card shows, such as the next lesson.</summary>
    public required string Caption { get; init; }

    /// <summary>Gets the kind of the lesson, such as Driving.</summary>
    public required string Kind { get; init; }

    /// <summary>Gets how long until the lesson starts, or that it is going on and for how long.</summary>
    public required string Countdown { get; init; }

    /// <summary>Gets the tone of the countdown: success while the lesson goes on, the accent before.</summary>
    public StatusTone CountdownTone { get; init; }

    /// <summary>Gets the times of the lesson, with its day when it is not today.</summary>
    public required string Time { get; init; }

    /// <summary>Gets what the lesson is: the vehicle, the student or the topic.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the icon of the title.</summary>
    public required string TitleIcon { get; init; }

    /// <summary>Gets the instructor, the place or the group.</summary>
    public required string Details { get; init; }

    /// <summary>Gets the state of the lesson when it is not simply ahead, such as waiting to be sent.</summary>
    public string? Status { get; init; }

    /// <summary>Gets a value indicating whether the lesson has a state to show.</summary>
    public bool HasStatus => !string.IsNullOrWhiteSpace(Status);

    /// <summary>Gets the main thing to do with the lesson, if any, such as completing it or the way to it.</summary>
    public EntryAction? Main { get; init; }

    /// <summary>Gets a value indicating whether the lesson has a main thing to do.</summary>
    public bool HasMain => Main is not null;

    /// <summary>
    /// Gets the caption of the second button: the other thing to do with the lesson when there is only one, such as
    /// cancelling the booking, else More, which offers them all.
    /// </summary>
    public string MoreText { get; init; } = string.Empty;

    /// <summary>Gets the command of the second button: the other thing to do, or offering the other things, if any.</summary>
    public ICommand? MoreCommand { get; init; }

    /// <summary>Gets a value indicating whether there are other things to do with the lesson.</summary>
    public bool HasMore => MoreCommand is not null;
}

/// <summary>A lesson after the next one, as a row: tapping it opens the lesson with what the user can do with it.</summary>
public sealed class LessonRow
{
    /// <summary>Gets the icon of the kind of the lesson.</summary>
    public required string Icon { get; init; }

    /// <summary>Gets the tone of the tile of the icon.</summary>
    public StatusTone Tone { get; init; }

    /// <summary>Gets what the lesson is, such as Road signs or the vehicle.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the state of the lesson, or its kind with the instructor, the place or the group.</summary>
    public required string Subtitle { get; init; }

    /// <summary>Gets when the lesson starts.</summary>
    public required string Time { get; init; }

    /// <summary>Gets the day of the lesson under its time: today, tomorrow or a date.</summary>
    public required string Day { get; init; }

    /// <summary>Gets the command that opens the lesson, or <see langword="null"/> when nothing can be done with it.</summary>
    public required Command? Command { get; init; }
}

/// <summary>Makes the cards of the page of today out of the lessons of the user.</summary>
internal static class TodayCards
{
    // The maps on the web, for a device without a maps application.
    private const string WebMaps = "https://www.google.com/maps/search/?api=1&query=";

    /// <summary>Finds the lesson going on or else the next one; free slots and cancelled lessons do not count.</summary>
    /// <param name="lessons">The lessons of the user, the earliest first.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The lesson, or <see langword="null"/> when there is none ahead.</returns>
    public static ScheduleEntry? NextOf(IEnumerable<ScheduleEntry> lessons, DateTimeOffset now) =>
        lessons.FirstOrDefault(lesson => lesson.End > now
            && lesson.Category is ScheduleCategory.Driving or ScheduleCategory.Theory or ScheduleCategory.Exam);

    /// <summary>Makes the highlighted card of a lesson.</summary>
    /// <param name="lesson">The lesson.</param>
    /// <param name="now">The current time.</param>
    /// <param name="caption">What the card shows, the next lesson unless told otherwise.</param>
    /// <param name="leavesPage">
    /// Whether the card stands on a page of its own, which an action other than the way to the lesson closes first, so
    /// that the user comes back to the lessons it changed.
    /// </param>
    /// <returns>The card.</returns>
    public static NextLessonCard CardOf(ScheduleEntry lesson, DateTimeOffset now, string? caption = null, bool leavesPage = false)
    {
        var isOver = lesson.End <= now;
        var isGoingOn = !isOver && lesson.Start <= now;
        var route = RouteOf(lesson);
        List<EntryAction> actions = [.. lesson.Actions.Select(action => leavesPage ? Leaving(action) : action)];
        var main = actions.FirstOrDefault(action => action.IsMain) ?? route;
        var others = actions.Where(action => action != main).ToList();
        if (route is not null && route != main)
            others.Insert(0, route);

        var days = (lesson.Start.ToLocalTime().Date - now.ToLocalTime().Date).Days;

        return new NextLessonCard
        {
            Caption = caption ?? AppTexts.Get("Today.Next"),
            Kind = days == 0 ? lesson.Kind : LessonTexts.DetailsOf(DayOf(lesson.Start), lesson.Kind),
            Countdown = isOver
                ? AppTexts.Get("Today.Over")
                : isGoingOn ? AppTexts.Format("Today.Ongoing", DurationOf(lesson.End - now)) : CountdownOf(lesson, now, days),
            CountdownTone = isOver ? StatusTone.Neutral : isGoingOn ? StatusTone.Success : StatusTone.Accent,
            Time = string.Create(CultureInfo.CurrentCulture, $"{lesson.Start.ToLocalTime():t} – {lesson.End.ToLocalTime():t}"),
            Title = lesson.Title,
            TitleIcon = IconOf(lesson.Category),
            Details = lesson.Details,
            Status = lesson.Status,
            Main = main,
            MoreText = others.Count == 1 ? others[0].Text : AppTexts.Get("Today.More"),
            MoreCommand = others.Count switch
            {
                0 => null,
                1 => others[0].Command,
                _ => new Command(async () => await OfferAsync(lesson.Title, others))
            }
        };
    }

    /// <summary>Makes the row of a lesson.</summary>
    /// <param name="lesson">The lesson.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The row.</returns>
    public static LessonRow RowOf(ScheduleEntry lesson, DateTimeOffset now)
    {
        var culture = CultureInfo.CurrentCulture;
        var start = lesson.Start.ToLocalTime();

        return new LessonRow
        {
            Icon = IconOf(lesson.Category),
            Tone = ToneOf(lesson.Category),
            Title = string.IsNullOrWhiteSpace(lesson.Title) ? lesson.Kind : lesson.Title,
            Subtitle = lesson.Status ?? LessonTexts.DetailsOf(lesson.Kind, lesson.Details),
            Time = start.ToString("t", culture),
            Day = DayWordOf(lesson.Start, now),
            Command = new Command(async () => await OpenAsync(lesson))
        };
    }

    /// <summary>The day of a lesson under its time in a row: today, tomorrow or a short date.</summary>
    /// <param name="start">The start of the lesson.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The day.</returns>
    public static string DayWordOf(DateTimeOffset start, DateTimeOffset now)
    {
        var local = start.ToLocalTime();

        return (local.Date - now.ToLocalTime().Date).Days switch
        {
            0 => AppTexts.Get("Today.TodayWord"),
            1 => AppTexts.Get("Today.Tomorrow"),
            _ => local.ToString("ddd, d MMM", CultureInfo.CurrentCulture)
        };
    }

    /// <summary>Opens a lesson on a page of its own, with its card and what the user can do with it.</summary>
    /// <param name="lesson">The lesson.</param>
    /// <returns>A task that completes when the page is open.</returns>
    public static Task OpenAsync(ScheduleEntry lesson) =>
        Routes.OpenAsync(Routes.Lesson, new Dictionary<string, object> { [LessonPage.EntryParameter] = lesson });

    /// <summary>Gets the icon of a kind of lesson.</summary>
    /// <param name="category">The kind of lesson.</param>
    /// <returns>The name of the icon.</returns>
    public static string IconOf(ScheduleCategory category) => category switch
    {
        ScheduleCategory.Driving => "car",
        ScheduleCategory.Theory => "book-open",
        ScheduleCategory.Exam => "clipboard-check",
        ScheduleCategory.Free => "plus",
        _ => "circle-x"
    };

    /// <summary>Writes how long something lasts: in minutes, or in hours and minutes.</summary>
    /// <param name="duration">The duration.</param>
    /// <returns>The text.</returns>
    public static string DurationOf(TimeSpan duration)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling(duration.TotalMinutes));

        return minutes switch
        {
            < 60 => AppTexts.Format("Today.Minutes", minutes),
            _ when minutes % 60 == 0 => AppTexts.Format("Today.Hours", minutes / 60),
            _ => AppTexts.Format("Today.HoursMinutes", minutes / 60, minutes % 60)
        };
    }

    private static StatusTone ToneOf(ScheduleCategory category) => category switch
    {
        ScheduleCategory.Driving => StatusTone.Accent,
        ScheduleCategory.Exam => StatusTone.Warning,
        ScheduleCategory.Inactive => StatusTone.Danger,
        _ => StatusTone.Neutral
    };

    // How long until a lesson of today starts, or in how many days a later one is.
    private static string CountdownOf(ScheduleEntry lesson, DateTimeOffset now, int days) => days switch
    {
        0 => AppTexts.Format("Today.In", DurationOf(lesson.Start - now)),
        1 => AppTexts.Get("Today.Tomorrow"),
        _ => AppTexts.Format("Today.InDays", days)
    };

    private static string DayOf(DateTimeOffset moment) =>
        moment.ToLocalTime().ToString("ddd, d MMMM", CultureInfo.CurrentCulture);

    // The way to the place of a driving lesson: the link of the school, else the address in the maps of the device.
    private static EntryAction? RouteOf(ScheduleEntry lesson) =>
        string.IsNullOrWhiteSpace(lesson.Address) && string.IsNullOrWhiteSpace(lesson.MapLink)
            ? null
            : new EntryAction(AppTexts.Get("Today.Route"), new Command(async () => await OpenPlaceAsync(lesson.MapLink, lesson.Address)));

    /// <summary>Shows a place on a map: by the link of the school or, without one, by its address.</summary>
    /// <param name="link">The link, if any.</param>
    /// <param name="address">The address, if any.</param>
    /// <returns>A task that completes when the map is open.</returns>
    public static async Task OpenPlaceAsync(string? link, string? address)
    {
        if (Uri.TryCreate(link, UriKind.Absolute, out var map) && map.Scheme is "https" or "http" && await Launcher.Default.TryOpenAsync(map!))
            return;

        if (!string.IsNullOrWhiteSpace(address))
            await OpenMapAsync(address);
    }

    // The address in the first maps that open: an application of the device, else the maps of the web; when nothing
    // opens, the address is copied, so that it can be pasted elsewhere.
    private static async Task OpenMapAsync(string address)
    {
        foreach (var maps in MapsOf(Uri.EscapeDataString(address)))
        {
            if (await Launcher.Default.TryOpenAsync(maps))
                return;
        }

        await Clipboard.Default.SetTextAsync(address);
        await Shell.Current.DisplayAlertAsync(
            AppTexts.Get("Today.Route"), AppTexts.Format("Today.AddressCopied", address), AppTexts.Get("Home.Dismiss"));
    }

    // Where to show an address, best first. On Android a place (geo:) goes to the maps application the user prefers:
    // the only one installed, or the one they choose, and may keep, among several. On Windows its Maps open it when
    // they are installed. Google Maps on the web need no application.
    private static IEnumerable<Uri> MapsOf(string address)
    {
        if (DeviceInfo.Current.Platform == DevicePlatform.Android)
            yield return new Uri("geo:0,0?q=" + address);
        else if (DeviceInfo.Current.Platform == DevicePlatform.WinUI)
            yield return new Uri("bingmaps:?where=" + address);

        yield return new Uri(WebMaps + address);
    }

    // An action that closes the page of the lesson before it is done.
    private static EntryAction Leaving(EntryAction action) =>
        action with
        {
            Command = new Command(async () =>
            {
                await Shell.Current.GoToAsync("..");
                if (action.Command.CanExecute(null))
                    action.Command.Execute(null);
            })
        };

    // Offers what the user can do with a lesson and does what they choose.
    private static async Task OfferAsync(string title, IReadOnlyList<EntryAction> actions)
    {
        var choice = await Shell.Current.DisplayActionSheetAsync(
            title, AppTexts.Get("Common.Cancel"), null, [.. actions.Select(action => action.Text)]);
        if (actions.FirstOrDefault(action => action.Text == choice) is { } chosen && chosen.Command.CanExecute(null))
            chosen.Command.Execute(null);
    }
}
