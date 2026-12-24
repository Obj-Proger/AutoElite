using System.Globalization;
using System.Resources;

namespace AutoElite.Application.Common.Localization;

/// <summary>
/// The texts of in-app notifications, from the <c>NotificationTexts</c> resources: English by default and a
/// translation for every other supported language. Each notification has a <c>{Name}.Title</c> and a
/// <c>{Name}.Body</c> text; the constants are the names.
/// </summary>
/// <remarks>
/// Bodies format dates in the recipient's language, so each translation chooses its own date format. Values that
/// need translating themselves, such as the kind of an exam, are passed as a <see cref="NotificationTerm"/> and
/// are written in the recipient's language too, as <c>{Type}.{Member}</c> texts.
/// </remarks>
internal static class NotificationTexts
{
    /// <summary>
    /// A lead without a manager arrived: <c>{0}</c> is the contact name, <c>{1}</c> the source, a
    /// <see cref="Lists.ListItemName"/>, which names itself in the recipient's language.
    /// </summary>
    public const string NewLead = "NewLead";

    /// <summary>A lead was assigned to the recipient: <c>{0}</c> is the contact name.</summary>
    public const string LeadAssigned = "LeadAssigned";

    /// <summary>
    /// The time has come to contact the person of a lead: <c>{0}</c> is the contact name, <c>{1}</c> the local time of the
    /// contact.
    /// </summary>
    public const string LeadContactDue = "LeadContactDue";

    /// <summary>
    /// The time has come to contact the person of a lead, as <see cref="LeadContactDue"/>, and <c>{2}</c> is what the
    /// contact is about.
    /// </summary>
    public const string LeadContactDueWithNote = "LeadContactDueWithNote";

    /// <summary>The recipient became the curator of a student: <c>{0}</c> is the student.</summary>
    public const string StudentHandedOver = "StudentHandedOver";

    /// <summary>The student has a new curator: <c>{0}</c> is the curator.</summary>
    public const string CuratorChanged = "CuratorChanged";

    /// <summary>The student is admitted to the internal exam under contract <c>{0}</c>; to the student.</summary>
    public const string AdmittedToExam = "AdmittedToExam";

    /// <summary>The student's medical certificate is valid until <c>{0}</c> (a day); to the student.</summary>
    public const string MedicalCertificateEnds = "MedicalCertificateEnds";

    /// <summary>The medical certificate of student <c>{0}</c> is valid until <c>{1}</c> (a day); to the curator.</summary>
    public const string MedicalCertificateEndsCurator = "MedicalCertificateEndsCurator";

    /// <summary>
    /// Student <c>{0}</c> reported an attempt at the exam in the traffic police: <c>{1}</c> is the part, a
    /// <see cref="Term(ExamKind)"/>, <c>{2}</c> the outcome, a <see cref="Term(StateExamOutcome)"/>, <c>{3}</c> the day;
    /// to the curator.
    /// </summary>
    public const string StateExamReported = "StateExamReported";

    /// <summary>
    /// A part of the schedule of contract <c>{0}</c> for <c>{1}</c> (money) is due on <c>{2}</c> (a day); to the
    /// student.
    /// </summary>
    public const string PaymentDue = "PaymentDue";

    /// <summary>A part of the schedule of contract <c>{0}</c> for <c>{1}</c> (money) is due today; to the student.</summary>
    public const string PaymentDueToday = "PaymentDueToday";

    /// <summary>
    /// A part of the schedule of contract <c>{0}</c> for <c>{1}</c> (money) was due on <c>{2}</c> (a day) and is not
    /// paid; to the student, when the manager reminds them.
    /// </summary>
    public const string PaymentLate = "PaymentLate";

    /// <summary>Contract <c>{0}</c> has <c>{1}</c> (money) left to pay; to the student, when the manager reminds them.</summary>
    public const string PaymentLeft = "PaymentLeft";

    /// <summary>
    /// Student <c>{0}</c> has not paid <c>{2}</c> (money) of contract <c>{1}</c>, which was due on <c>{3}</c> (a day); to
    /// the curator.
    /// </summary>
    public const string PaymentOverdue = "PaymentOverdue";

    /// <summary>
    /// Vehicle <c>{0}</c> cannot be used as planned, and <c>{1}</c> booked lessons need another vehicle or time; to the
    /// office.
    /// </summary>
    public const string DrivingLessonsToMove = "DrivingLessonsToMove";

    /// <summary>
    /// Instructor <c>{0}</c> is not available as planned, and <c>{1}</c> booked lessons need another instructor or time; to
    /// the office.
    /// </summary>
    public const string DrivingLessonsToMoveOfInstructor = "DrivingLessonsToMoveOfInstructor";

    /// <summary>Paper <c>{0}</c> of the recipient ends on <c>{1}</c> (a day).</summary>
    public const string OwnPaperExpiring = "OwnPaperExpiring";

    /// <summary>Paper <c>{1}</c> of staff member <c>{0}</c> ends on <c>{2}</c> (a day); to the administrators.</summary>
    public const string StaffPaperExpiring = "StaffPaperExpiring";

    /// <summary>
    /// Staff member <c>{0}</c> asks for an absence from <c>{1}</c> to <c>{2}</c> (days); to the administrators.
    /// </summary>
    public const string AbsenceRequested = "AbsenceRequested";

    /// <summary>
    /// Staff member <c>{0}</c> entered an absence from <c>{1}</c> to <c>{2}</c> (days) that is in force; to the
    /// administrators.
    /// </summary>
    public const string AbsenceReported = "AbsenceReported";

    /// <summary>
    /// Staff member <c>{0}</c> called off an absence from <c>{1}</c> to <c>{2}</c> (days); to the administrators.
    /// </summary>
    public const string AbsenceCancelledByStaff = "AbsenceCancelledByStaff";

    /// <summary>The absence of the recipient from <c>{0}</c> to <c>{1}</c> (days) is in force.</summary>
    public const string AbsenceInForce = "AbsenceInForce";

    /// <summary>The absence of the recipient from <c>{0}</c> to <c>{1}</c> (days) was declined.</summary>
    public const string AbsenceDeclined = "AbsenceDeclined";

    /// <summary>The absence of the recipient from <c>{0}</c> to <c>{1}</c> (days) was called off.</summary>
    public const string AbsenceCancelled = "AbsenceCancelled";

    /// <summary>The recipient stands in for staff member <c>{0}</c> from <c>{1}</c> to <c>{2}</c> (days).</summary>
    public const string StandInNamed = "StandInNamed";

    /// <summary>
    /// A paper of vehicle <c>{0}</c> ends: <c>{1}</c> is its kind, <c>{2}</c> the last day; to the administrators and the
    /// instructor of the vehicle.
    /// </summary>
    public const string VehiclePaperExpiring = "VehiclePaperExpiring";

    /// <summary>Vehicle <c>{0}</c> needs service <c>{1}</c> soon; to the administrators and the instructor of the vehicle.</summary>
    public const string VehicleMaintenanceSoon = "VehicleMaintenanceSoon";

    /// <summary>Service <c>{1}</c> of vehicle <c>{0}</c> is overdue; to the administrators and the instructor of the vehicle.</summary>
    public const string VehicleMaintenanceOverdue = "VehicleMaintenanceOverdue";

    /// <summary>
    /// A student booked a driving lesson of the instructor: <c>{0}</c> is the student, <c>{1}</c> the local start.
    /// </summary>
    public const string DrivingLessonBooked = "DrivingLessonBooked";

    /// <summary>
    /// A manager booked a driving lesson for the student: <c>{0}</c> is the local start, <c>{1}</c> the instructor.
    /// </summary>
    public const string DrivingLessonBookedForStudent = "DrivingLessonBookedForStudent";

    /// <summary>A driving booking was cancelled: <c>{0}</c> is the local start, <c>{1}</c> the reason.</summary>
    public const string DrivingBookingCancelled = "DrivingBookingCancelled";

    /// <summary>The student is invited to rate a completed driving lesson: <c>{0}</c> is the local start.</summary>
    public const string RateDrivingLesson = "RateDrivingLesson";

    /// <summary>
    /// A driving lesson got a low rating: <c>{0}</c> is the student, <c>{1}</c> the instructor, <c>{2}</c> the local
    /// start, <c>{3}</c> the rating.
    /// </summary>
    public const string LowDrivingLessonRating = "LowDrivingLessonRating";

    /// <summary>
    /// A theory lesson of the group was cancelled: <c>{0}</c> is the group, <c>{1}</c> the local start, <c>{2}</c> the
    /// reason.
    /// </summary>
    public const string TheoryLessonCancelled = "TheoryLessonCancelled";

    /// <summary>A theory lesson of the group was moved: <c>{0}</c> is the group, <c>{1}</c> the new local start.</summary>
    public const string TheoryLessonRescheduled = "TheoryLessonRescheduled";

    /// <summary>
    /// An exam of the group was scheduled: <c>{0}</c> is the kind, a <see cref="Term(ExamKind)"/>, <c>{1}</c> the
    /// group, <c>{2}</c> the local time.
    /// </summary>
    public const string ExamScheduled = "ExamScheduled";

    /// <summary>
    /// A staff member conducts an exam: <c>{0}</c> is the kind, a <see cref="Term(ExamKind)"/>, <c>{1}</c> the group and
    /// <c>{2}</c> the local time.
    /// </summary>
    public const string ExaminerAssigned = "ExaminerAssigned";

    /// <summary>
    /// An exam of the group was moved: <c>{0}</c> is the kind, a <see cref="Term(ExamKind)"/>, <c>{1}</c> the group,
    /// <c>{2}</c> the new local time.
    /// </summary>
    public const string ExamRescheduled = "ExamRescheduled";

    /// <summary>
    /// An exam of the group was cancelled: <c>{0}</c> is the kind, a <see cref="Term(ExamKind)"/>, <c>{1}</c> the
    /// group, <c>{2}</c> the local time, <c>{3}</c> the reason.
    /// </summary>
    public const string ExamCancelled = "ExamCancelled";

    /// <summary>The student passed an exam: <c>{0}</c> is the kind, a <see cref="Term(ExamKind)"/>.</summary>
    public const string ExamPassed = "ExamPassed";

    /// <summary>The student did not pass an exam: <c>{0}</c> is the kind, a <see cref="Term(ExamKind)"/>.</summary>
    public const string ExamFailed = "ExamFailed";

    /// <summary>The student joined a study group: <c>{0}</c> is the group, <c>{1}</c> the start date.</summary>
    public const string EnrolledInGroup = "EnrolledInGroup";

    /// <summary>A reminder of the recipient's driving lesson: <c>{0}</c> is the local start.</summary>
    public const string DrivingLessonReminder = "DrivingLessonReminder";

    /// <summary>A reminder of a theory lesson: <c>{0}</c> is the group, <c>{1}</c> the local start.</summary>
    public const string TheoryLessonReminder = "TheoryLessonReminder";

    /// <summary>
    /// A reminder of an exam: <c>{0}</c> is the kind, a <see cref="Term(ExamKind)"/>, <c>{1}</c> the group, <c>{2}</c>
    /// the local time.
    /// </summary>
    public const string ExamReminder = "ExamReminder";

    /// <summary>
    /// New messages arrived in a direct chat: <c>{0}</c> is the sender. One unread notification stands for all new
    /// messages of the chat.
    /// </summary>
    public const string NewDirectMessages = "NewDirectMessages";

    /// <summary>
    /// New messages arrived in a group chat: <c>{0}</c> is the chat title. One unread notification stands for all new
    /// messages of the chat.
    /// </summary>
    public const string NewGroupMessages = "NewGroupMessages";

    /// <summary>A staff member was given a task: <c>{0}</c> is the title, <c>{1}</c> the local deadline.</summary>
    public const string TaskAssigned = "TaskAssigned";

    /// <summary>A task of the staff member is past its deadline: <c>{0}</c> is the title, <c>{1}</c> the local deadline.</summary>
    public const string TaskOverdue = "TaskOverdue";

    /// <summary>Someone commented on a task: <c>{0}</c> is the title, <c>{1}</c> the author, <c>{2}</c> the comment.</summary>
    public const string TaskCommented = "TaskCommented";

    /// <summary>A finished task is to be checked: <c>{0}</c> is the title, <c>{1}</c> who finished it.</summary>
    public const string TaskSentToReview = "TaskSentToReview";

    /// <summary>A checked task went back to work: <c>{0}</c> is the title, <c>{1}</c> who checked it.</summary>
    public const string TaskReturned = "TaskReturned";

    /// <summary>The same with what to redo: <c>{0}</c> is the title, <c>{1}</c> who checked it, <c>{2}</c> the reason.</summary>
    public const string TaskReturnedWithReason = "TaskReturnedWithReason";

    /// <summary>A task is done: <c>{0}</c> is the title, <c>{1}</c> who closed it.</summary>
    public const string TaskCompleted = "TaskCompleted";

    /// <summary>The recipient follows a task from now on: <c>{0}</c> is the title, <c>{1}</c> the local deadline.</summary>
    public const string TaskWatched = "TaskWatched";

    /// <summary>
    /// A payment of the student is confirmed: <c>{0}</c> is the amount with its currency (see <see cref="Money"/>),
    /// <c>{1}</c> the contract number.
    /// </summary>
    public const string PaymentConfirmed = "PaymentConfirmed";

    /// <summary>
    /// A payment of the student is refunded: <c>{0}</c> is the amount with its currency (see <see cref="Money"/>),
    /// <c>{1}</c> the contract number.
    /// </summary>
    public const string PaymentRefunded = "PaymentRefunded";

    /// <summary>The student learns who their own instructor is: {0} the instructor.</summary>
    public const string OwnInstructorChosen = "OwnInstructorChosen";

    /// <summary>The student is left without an own instructor: {0} the reason.</summary>
    public const string OwnInstructorReleased = "OwnInstructorReleased";

    /// <summary>An instructor gets a student of their own: {0} the student.</summary>
    public const string OwnStudentAssigned = "OwnStudentAssigned";

    /// <summary>A student is no longer the own student of an instructor: {0} the student.</summary>
    public const string OwnStudentLeft = "OwnStudentLeft";

    /// <summary>The same with a reason: {0} the student, {1} the reason.</summary>
    public const string OwnStudentLeftWithReason = "OwnStudentLeftWithReason";

    /// <summary>The curator learns of a new own instructor: {0} the student, {1} the instructor.</summary>
    public const string StudentInstructorChanged = "StudentInstructorChanged";

    /// <summary>The curator learns that a student has no own instructor: {0} the student, {1} the reason.</summary>
    public const string StudentInstructorReleased = "StudentInstructorReleased";

    /// <summary>A window is held for a student of the waiting list: {0} the start, {1} the instructor, {2} until when.</summary>
    public const string DrivingWindowHeld = "DrivingWindowHeld";

    /// <summary>A window that starts soon is shown to the waiting list: {0} the start, {1} the instructor.</summary>
    public const string DrivingWindowForAll = "DrivingWindowForAll";

    /// <summary>The student learns that a lesson moved: {0} the old start, {1} the new one, {2} the instructor.</summary>
    public const string DrivingLessonMoved = "DrivingLessonMoved";

    /// <summary>An instructor learns that a lesson moved: {0} the student, {1} the old start, {2} the new one, {3} the instructor.</summary>
    public const string DrivingLessonMovedInstructor = "DrivingLessonMovedInstructor";

    /// <summary>Hours were written off for a missed lesson: {0} the start, {1} the hours.</summary>
    public const string MissedLessonBurned = "MissedLessonBurned";

    /// <summary>A service was charged for a missed lesson: {0} the start, {1} the service.</summary>
    public const string MissedLessonCharged = "MissedLessonCharged";

    /// <summary>The school returned the hours: {0} the start, {1} the hours.</summary>
    public const string MissedHoursReturned = "MissedHoursReturned";

    /// <summary>The school took the charge back: {0} the start.</summary>
    public const string MissedChargeReturned = "MissedChargeReturned";

    /// <summary>Gets the notification text resources.</summary>
    internal static ResourceManager Resources { get; } =
        new("AutoElite.Application.Common.Localization.NotificationTexts", typeof(NotificationTexts).Assembly);

    /// <summary>Gets the title of a notification in the culture. Titles have no placeholders.</summary>
    /// <param name="name">The name of the notification, one of the constants of this class.</param>
    /// <param name="culture">The culture of the recipient.</param>
    public static string Title(string name, CultureInfo culture) => Get($"{name}.Title", culture);

    /// <summary>Gets the body of a notification in the culture and fills in its placeholders.</summary>
    /// <param name="name">The name of the notification, one of the constants of this class.</param>
    /// <param name="culture">The culture of the recipient.</param>
    /// <param name="arguments">The values of the placeholders, in order.</param>
    public static string Body(string name, CultureInfo culture, params object?[] arguments) =>
        string.Format(
            culture,
            Get($"{name}.Body", culture),
            [.. arguments.Select(argument => argument is NotificationTerm term ? Get(term.Key, culture) : argument)]);

    /// <summary>Gets an amount as a body value, written in the culture of the recipient with the sign of its currency.</summary>
    /// <param name="amount">The amount.</param>
    /// <param name="currency">The ISO 4217 code of the currency.</param>
    public static NotificationMoney Money(decimal amount, string currency) => new(amount, currency);

    /// <summary>Gets a body value that is written in the recipient's language.</summary>
    /// <param name="kind">The kind of an exam.</param>
    public static NotificationTerm Term(ExamKind kind) => new($"{nameof(ExamKind)}.{kind}");

    /// <summary>Gets a body value that is written in the recipient's language.</summary>
    /// <param name="outcome">The outcome of an attempt at the exam in the traffic police.</param>
    public static NotificationTerm Term(StateExamOutcome outcome) => new($"{nameof(StateExamOutcome)}.{outcome}");

    private static string Get(string key, CultureInfo culture) =>
        Resources.GetString(key, culture) ?? throw new InvalidOperationException($"The notification text '{key}' is missing.");
}
