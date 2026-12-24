namespace AutoElite.Domain.Enums;

/// <summary>What a notification is about (FR-10.1); clients choose an icon and grouping by it.</summary>
public enum NotificationType
{
    /// <summary>A new lead arrived.</summary>
    NewLead = 1,

    /// <summary>A lead was assigned to the recipient.</summary>
    LeadAssigned = 2,

    /// <summary>A student booked a driving lesson.</summary>
    DrivingLessonBooked = 3,

    /// <summary>A driving booking was cancelled.</summary>
    DrivingBookingCancelled = 4,

    /// <summary>The recipient is invited to rate a driving lesson.</summary>
    RateDrivingLesson = 5,

    /// <summary>A driving lesson received a low rating.</summary>
    LowDrivingLessonRating = 6,

    /// <summary>A theory lesson was cancelled or moved.</summary>
    TheoryLessonChanged = 7,

    /// <summary>A reminder of an upcoming lesson.</summary>
    LessonReminder = 8,

    /// <summary>An exam was scheduled, moved or cancelled.</summary>
    ExamChanged = 9,

    /// <summary>An exam result was recorded or corrected.</summary>
    ExamResult = 10,

    /// <summary>A payment was confirmed.</summary>
    PaymentConfirmed = 11,

    /// <summary>A payment was refunded.</summary>
    PaymentRefunded = 12,

    /// <summary>A new chat message.</summary>
    NewMessage = 13,

    /// <summary>A task was assigned to the recipient.</summary>
    TaskAssigned = 14,

    /// <summary>A task of the recipient is overdue.</summary>
    TaskOverdue = 15,

    /// <summary>The recipient joined a study group.</summary>
    EnrolledInGroup = 16,

    /// <summary>A reminder of an upcoming exam.</summary>
    ExamReminder = 17,

    /// <summary>The time has come to contact the person of a lead.</summary>
    LeadContactDue = 18,

    /// <summary>The recipient became the curator of a student.</summary>
    StudentHandedOver = 19,

    /// <summary>The student has a new curator.</summary>
    CuratorChanged = 20,

    /// <summary>A part of the payment schedule of the student's contract is due soon or today, or is left to pay.</summary>
    PaymentDue = 21,

    /// <summary>A part of the payment schedule of a contract the manager curates is overdue.</summary>
    PaymentOverdue = 22,

    /// <summary>The student met the school's conditions and may take the internal exam.</summary>
    AdmittedToExam = 23,

    /// <summary>The student's medical certificate ends soon or has ended.</summary>
    MedicalCertificateExpiring = 24,

    /// <summary>A student the manager curates reported an attempt at the exam in the traffic police.</summary>
    StateExamReported = 25,

    /// <summary>A student got, changed or lost their own driving instructor.</summary>
    OwnInstructorChanged = 26,

    /// <summary>A free driving window is offered to the student from the waiting list.</summary>
    DrivingWindowOffered = 27,

    /// <summary>A booked driving lesson was moved.</summary>
    DrivingLessonMoved = 28,

    /// <summary>A missed driving lesson cost the student something, or the school took it back.</summary>
    DrivingLessonMissed = 29,

    /// <summary>A vehicle cannot be used as planned, and lessons booked on it need to be moved; to the office.</summary>
    DrivingLessonsToMove = 30,

    /// <summary>A paper of a vehicle ends soon.</summary>
    VehiclePaperExpiring = 31,

    /// <summary>A planned service of a vehicle is due soon or overdue.</summary>
    VehicleMaintenanceDue = 32,

    /// <summary>A paper of a member of the staff ends soon.</summary>
    StaffPaperExpiring = 33,

    /// <summary>An absence waits for a decision; to the administrators.</summary>
    AbsenceRequested = 34,

    /// <summary>An absence was approved, declined, entered or called off by someone else; to the staff member.</summary>
    AbsenceDecided = 35,

    /// <summary>The recipient was named the stand-in of an absent colleague.</summary>
    StandInNamed = 36,

    /// <summary>Something happened to a task the recipient set, does or follows: a comment, a check, or its end.</summary>
    TaskChanged = 37,

    /// <summary>Anything else.</summary>
    Other = 99
}
