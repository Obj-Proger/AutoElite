using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;

namespace AutoElite.Mobile.Pages;

/// <summary>A booked lesson that needs another car, instructor or time, with what was found for it.</summary>
public sealed class LessonToMoveEntry : ViewModel
{
    /// <summary>Gets the lesson and what it lacks.</summary>
    public required LessonToMoveItem Item { get; init; }

    /// <summary>Gets when the lesson is.</summary>
    public required string When { get; init; }

    /// <summary>Gets the student and why the lesson cannot take place as planned.</summary>
    public required string Details { get; init; }

    /// <summary>Gets the lesson as the page that moves it shows it.</summary>
    public required MoveLessonRequest? Request { get; init; }

    /// <summary>Gets a value indicating whether the user may change the lesson.</summary>
    public required bool CanManage { get; init; }

    /// <summary>Gets the car found, if the lesson lacks one.</summary>
    public VehicleItem? Vehicle { get; private set; }

    /// <summary>Gets the instructor found, if the lesson lacks one.</summary>
    public PersonItem? Instructor { get; private set; }

    /// <summary>Gets what suits the lesson, that nothing does, or that it is being looked for.</summary>
    public string? Fit
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the tone of <see cref="Fit"/>.</summary>
    public StatusTone FitTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether everything the lesson lacks was found.</summary>
    public bool CanReplace
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the lesson can be moved to another time.</summary>
    public bool CanMove => CanManage && Request is not null;

    /// <summary>Gets the command that gives the lesson what was found.</summary>
    public required Command ReplaceCommand { get; init; }

    /// <summary>Gets the command that offers another time.</summary>
    public required Command MoveCommand { get; init; }

    /// <summary>Tells that a replacement is being looked for.</summary>
    /// <param name="text">What to show.</param>
    internal void ShowSearch(string text) => (Fit, FitTone) = (text, StatusTone.Neutral);

    /// <summary>Shows what was found.</summary>
    /// <param name="vehicle">The car, if any.</param>
    /// <param name="instructor">The instructor, if any.</param>
    /// <param name="fit">What was found in words.</param>
    /// <param name="isComplete">Whether it is everything the lesson lacks.</param>
    internal void ShowFit(VehicleItem? vehicle, PersonItem? instructor, string fit, bool isComplete)
    {
        (Vehicle, Instructor) = (vehicle, instructor);
        (Fit, FitTone) = (fit, isComplete ? StatusTone.Success : StatusTone.Danger);
        CanReplace = isComplete && CanManage;
    }
}
