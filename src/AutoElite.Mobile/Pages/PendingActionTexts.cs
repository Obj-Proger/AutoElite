using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>Tells the user which action the school did not accept, and why.</summary>
internal static class PendingActionTexts
{
    /// <summary>Describes an action the API refused.</summary>
    /// <param name="action">The refused action.</param>
    /// <returns>The action and the reason, in the language of the device.</returns>
    public static string DescribeRefusal(PendingAction action)
    {
        var what = action.Action switch
        {
            BookDrivingSlot => AppTexts.Get("Action.Book"),
            CancelDrivingBooking => AppTexts.Get("Action.Cancel"),
            MarkDrivingNoShow => AppTexts.Get("Action.NoShow"),
            CompleteDrivingLesson => AppTexts.Get("Action.Complete"),
            MarkTheoryAttendance => AppTexts.Get("Action.Attendance"),
            SendChatMessage => AppTexts.Get("Action.Message"),
            RateDrivingLesson => AppTexts.Get("Action.Rating"),
            ScheduleLeadContact => AppTexts.Get("Action.LeadContact"),
            MarkLeadContacted => AppTexts.Get("Action.LeadContacted"),
            RemoveLeadContact => AppTexts.Get("Action.LeadContactRemoved"),
            RegisterContractPayment => AppTexts.Get("Action.Payment"),
            RecordStateExamAttempt => AppTexts.Get("Action.StateExam"),
            RecordVehicleOdometer => AppTexts.Get("Action.Odometer"),
            RecordVehicleEvent => AppTexts.Get("Action.VehicleEvent"),
            CompleteStaffTask => AppTexts.Get("Action.StaffTask"),
            _ => AppTexts.Get("Action.Other")
        };
        var why = action.RejectedWithStatusCode switch
        {
            404 when action.Action is CompleteStaffTask => AppTexts.Get("Refusal.NoTask"),
            404 when action.Action is RecordVehicleOdometer or RecordVehicleEvent => AppTexts.Get("Refusal.NoVehicle"),
            404 => AppTexts.Get("Refusal.NotFound"),
            400 when action.Action is RecordVehicleOdometer => AppTexts.Get("Refusal.OdometerBelow"),
            409 when action.Action is CompleteStaffTask => AppTexts.Get("Refusal.TaskChanged"),
            409 when action.Action is CancelDrivingBooking => AppTexts.Get("Refusal.TooLateToCancel"),
            409 => AppTexts.Get("Refusal.Conflict"),
            403 => AppTexts.Get("Refusal.Forbidden"),
            _ => AppTexts.Get("Refusal.Other")
        };

        return AppTexts.Format("Home.RefusedItem", what, why);
    }
}
