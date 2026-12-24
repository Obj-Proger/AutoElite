namespace AutoElite.Application.Common;

/// <summary>
/// Catalog of errors that originate in the application layer, as opposed to
/// <see cref="DomainErrors"/>, which are raised by domain rules.
/// </summary>
public static class ApplicationErrors
{
    /// <summary>The code of the error returned when request validation fails.</summary>
    public const string ValidationFailedCode = "Validation.Failed";

    /// <summary>The code assigned to a field error when the validation rule did not specify one.</summary>
    public const string InvalidFieldCode = "Validation.Invalid";

    /// <summary>Creates the error returned when a request fails validation, carrying every failed field.</summary>
    /// <param name="fieldErrors">The failures of the individual fields.</param>
    public static Error ValidationFailed(IReadOnlyList<FieldError> fieldErrors) =>
        Error.Validation(ValidationFailedCode, "One or more validation errors occurred.", fieldErrors);

    /// <summary>
    /// Creates the error returned when an entity does not exist or is outside the caller's data scope,
    /// so that callers cannot learn about records they may not see. The code is <c>{Entity}.NotFound</c>.
    /// </summary>
    /// <typeparam name="TEntity">The type of the missing entity.</typeparam>
    public static Error NotFound<TEntity>()
        where TEntity : BaseEntity =>
        Error.NotFound($"{typeof(TEntity).Name}.NotFound", $"{typeof(TEntity).Name} was not found.");

    /// <summary>Errors of user accounts and invitations.</summary>
    public static class Account
    {
        /// <summary>A manager who curates students is deactivated without naming who takes the students over.</summary>
        public static readonly Error StudentsNotHandedOver = Error.Conflict(
            "Account.StudentsNotHandedOver", "Choose the manager who takes over the students before deactivating this user.");

        /// <summary>The user chosen to take over the students or the leads is the user being deactivated.</summary>
        public static readonly Error HandOverToSelf = Error.Validation(
            "Account.HandOverToSelf", "Students and leads cannot be handed over to the user being deactivated.");

        /// <summary>A new user is given no roles.</summary>
        public static readonly Error RolesEmpty = Error.Validation("Account.RolesEmpty", "At least one role is required.");

        /// <summary>A role is listed more than once.</summary>
        public static readonly Error DuplicateRoles = Error.Validation("Account.DuplicateRoles", "Each role can be listed only once.");

        /// <summary>A manager tries to invite a user with a role other than student.</summary>
        public static readonly Error ManagerInvitesOnlyStudents = Error.Forbidden(
            "Account.ManagerInvitesOnlyStudents", "Managers can invite only students.");

        /// <summary>A manager tries to act on a user who holds a staff role.</summary>
        public static readonly Error ManagerManagesOnlyStudents = Error.Forbidden(
            "Account.ManagerManagesOnlyStudents", "Managers can manage only students.");

        /// <summary>A user tries to deactivate their own account.</summary>
        public static readonly Error CannotDeactivateSelf = Error.Conflict(
            "Account.CannotDeactivateSelf", "You cannot deactivate your own account.");

        /// <summary>Another user already has the email address.</summary>
        public static readonly Error EmailTaken = Error.Conflict(
            "Account.EmailTaken", "A user with this email address already exists.");

        /// <summary>The user has already accepted the invitation and set a password.</summary>
        public static readonly Error AlreadyActivated = Error.Conflict(
            "Account.AlreadyActivated", "The user has already accepted the invitation.");

        /// <summary>The invitation link is wrong, expired or already used, or its user cannot be invited.</summary>
        public static readonly Error InvitationInvalid = Error.Validation(
            "Account.InvitationInvalid", "The invitation link is invalid or has expired. Ask the school for a new one.");

        /// <summary>No user has the email address, or the password is wrong.</summary>
        public static readonly Error InvalidCredentials = Error.Unauthorized(
            "Account.InvalidCredentials", "Email or password is incorrect.");

        /// <summary>Sign-in is blocked for a while after too many wrong passwords.</summary>
        public static readonly Error LockedOut = Error.Forbidden(
            "Account.LockedOut", "Too many failed sign-in attempts. Try again later.");

        /// <summary>The password is correct, but the email address is not confirmed.</summary>
        public static readonly Error EmailNotConfirmed = Error.Forbidden(
            "Account.EmailNotConfirmed", "Confirm your email address before signing in.");

        /// <summary>The password is correct, but the user is deactivated.</summary>
        public static readonly Error UserDeactivated = Error.Forbidden(
            "Account.UserDeactivated", "Your account is deactivated. Contact the school.");

        /// <summary>The sign-in that waits for a code is unknown, expired or already completed.</summary>
        public static readonly Error SignInChallengeInvalid = Error.Unauthorized(
            "Account.SignInChallengeInvalid", "The time to enter the code has run out. Sign in again.");

        /// <summary>The code from the authenticator app or the recovery code is wrong.</summary>
        public static readonly Error CodeInvalid = Error.Unauthorized("Account.CodeInvalid", "The code is incorrect.");

        /// <summary>Neither a code from the app nor a recovery code is given.</summary>
        public static readonly Error CodeEmpty = Error.Validation("Account.CodeEmpty", "Enter the code.");

        /// <summary>The user already signs in with a code.</summary>
        public static readonly Error TwoFactorAlreadyEnabled = Error.Conflict(
            "Account.TwoFactorAlreadyEnabled", "Sign-in with a code is already on.");

        /// <summary>The user does not sign in with a code.</summary>
        public static readonly Error TwoFactorNotEnabled = Error.Conflict(
            "Account.TwoFactorNotEnabled", "Sign-in with a code is off.");

        /// <summary>The school requires a code of one of the user's roles, so the user cannot turn it off.</summary>
        public static readonly Error TwoFactorRequired = Error.Conflict(
            "Account.TwoFactorRequired", "The school requires sign-in with a code for your role.");

        /// <summary>The user has no active session with the identifier: it ended or was never theirs.</summary>
        public static readonly Error SessionNotFound = Error.NotFound(
            "Account.SessionNotFound", "The session was not found or has already ended.");

        /// <summary>The refresh token is unknown, expired, revoked or used, or its user is deactivated.</summary>
        public static readonly Error RefreshTokenInvalid = Error.Unauthorized(
            "Account.RefreshTokenInvalid", "Your session has expired. Sign in again.");

        /// <summary>The password reset link is wrong, expired or already used, or its user is deactivated.</summary>
        public static readonly Error PasswordResetInvalid = Error.Validation(
            "Account.PasswordResetInvalid", "The password reset link is invalid or has expired. Request a new one.");

        /// <summary>The email confirmation link is wrong, expired or used, or its user is deactivated.</summary>
        public static readonly Error EmailChangeInvalid = Error.Validation(
            "Account.EmailChangeInvalid", "The email confirmation link is invalid or has expired. Request the change again.");

        /// <summary>The current password given to change it is wrong.</summary>
        public static readonly Error CurrentPasswordWrong = Error.Validation(
            "Account.CurrentPasswordWrong", "The current password is incorrect.");
    }

    /// <summary>Errors of branches that need more than one branch to check.</summary>
    public static class Branch
    {
        /// <summary>Another branch already has the name.</summary>
        public static readonly Error NameTaken = Error.Conflict("Branch.NameTaken", "A branch with this name already exists.");

        /// <summary>A record would be tied to an inactive branch.</summary>
        public static readonly Error Inactive = Error.Conflict(
            "Branch.Inactive", "The branch is inactive, so nothing new can be tied to it.");
    }

    /// <summary>Errors of contracts that need more than the contract to check.</summary>
    public static class Contract
    {
        /// <summary>Another contract already has the number.</summary>
        public static readonly Error NumberTaken = Error.Conflict("Contract.NumberTaken", "A contract with this number already exists.");

        /// <summary>The user chosen as the student does not hold the student role.</summary>
        public static readonly Error NotAStudent = Error.Validation(
            "Contract.NotAStudent", "A contract can be drawn up only for a user with the student role.");

        /// <summary>The day a contract would be completed or terminated on is in the future.</summary>
        public static readonly Error ClosedInFuture = Error.Validation(
            "Contract.ClosedInFuture", "A contract cannot be closed on a future day.");

        /// <summary>The status filter of the contract list is not a contract status.</summary>
        public static readonly Error StatusNotDefined = Error.Validation("Contract.StatusNotDefined", "Contract status is not valid.");

        /// <summary>The user chosen as the curator is not an active manager.</summary>
        public static readonly Error CuratorNotAManager = Error.Validation(
            "Contract.CuratorNotAManager", "The curator of a student must be an active manager.");

        /// <summary>The manager chosen as the curator works for another branch than the contract.</summary>
        public static readonly Error CuratorOfAnotherBranch = Error.Conflict(
            "Contract.CuratorOfAnotherBranch", "The manager works for another branch than the contract.");

        /// <summary>The student has no curator yet, so there is nobody to write to in the office.</summary>
        public static readonly Error NoCurator = Error.NotFound("Contract.NoCurator", "The student has no curator yet.");

        /// <summary>The caller is not the curator of the student whose office chat they open.</summary>
        public static readonly Error NotTheCurator = Error.Forbidden(
            "Contract.NotTheCurator", "Only the student and their curator take part in the office chat.");

        /// <summary>The student has no date of birth and none was given.</summary>
        public static readonly Error BirthDateRequired = Error.Validation(
            "Contract.BirthDateRequired", "The student's date of birth is required to draw up a contract.");

        /// <summary>The stage is not a defined <see cref="StudentStage"/> value.</summary>
        public static readonly Error StageNotDefined = Error.Validation(
            "Contract.StageNotDefined", "Stage is not valid.");
    }

    /// <summary>Errors of courses that need more than the course to check.</summary>
    public static class Course
    {
        /// <summary>Questions, theory lessons or test templates refer to the topic.</summary>
        public static readonly Error TopicInUse = Error.Conflict(
            "Course.TopicInUse", "The topic is used by questions, lessons or test templates and cannot be removed.");
    }

    /// <summary>Errors of the privacy policy and of the consents given under it.</summary>
    public static class PrivacyPolicy
    {
        /// <summary>The school has published no privacy policy, so the website form cannot ask for consent.</summary>
        public static readonly Error NotPublished = Error.Conflict(
            "PrivacyPolicy.NotPublished",
            "The school has not published its privacy policy yet, so it cannot accept requests from the website.");

        /// <summary>The person did not agree to the processing of their personal data.</summary>
        public static readonly Error ConsentRequired = Error.Validation(
            "PrivacyPolicy.ConsentRequired", "Consent to the processing of personal data is required.");

        /// <summary>The person agreed to a version of the policy that is no longer current.</summary>
        public static readonly Error ConsentOutdated = Error.Conflict(
            "PrivacyPolicy.ConsentOutdated", "The privacy policy has changed. Read the current version and give your consent again.");
    }

    /// <summary>Errors of reports.</summary>
    public static class Report
    {
        /// <summary>The last day of the period is earlier than the first.</summary>
        public static readonly Error PeriodInvalid = Error.Validation(
            "Report.PeriodInvalid", "The last day of the period cannot be earlier than the first.");

        /// <summary>The period is longer than <see cref="Analytics.ReportQueryValidator{TQuery}.MaxPeriodDays"/> days.</summary>
        public static readonly Error PeriodTooLong = Error.Validation(
            "Report.PeriodTooLong", "A report can cover at most three years.");

        /// <summary>The branch filter is an empty GUID.</summary>
        public static readonly Error BranchIdEmpty = Error.Validation("Report.BranchIdEmpty", "Branch ID cannot be an empty GUID.");

        /// <summary>The course filter is an empty GUID.</summary>
        public static readonly Error CourseIdEmpty = Error.Validation("Report.CourseIdEmpty", "Course ID cannot be an empty GUID.");

        /// <summary>The report to export is not a <see cref="Analytics.ReportKind"/>.</summary>
        public static readonly Error KindNotDefined = Error.Validation("Report.KindNotDefined", "Report kind is not valid.");

        /// <summary>The file format is not a <see cref="Analytics.ReportFormat"/>.</summary>
        public static readonly Error FormatNotDefined = Error.Validation("Report.FormatNotDefined", "Report format is not valid.");
    }

    /// <summary>Errors of the access log to personal data.</summary>
    public static class AccessLog
    {
        /// <summary>The kind filter is not a <see cref="Application.AccessLog.PersonalDataAccessKind"/>.</summary>
        public static readonly Error KindNotDefined = Error.Validation("AccessLog.KindNotDefined", "Action kind is not valid.");

        /// <summary>The last day of the period is earlier than the first.</summary>
        public static readonly Error PeriodInvalid = Error.Validation(
            "AccessLog.PeriodInvalid", "The last day of the period cannot be earlier than the first.");
    }

    /// <summary>Errors of the agreement on the electronic signature.</summary>
    public static class SignatureAgreement
    {
        /// <summary>The school published a new edition while the user read the earlier one.</summary>
        public static readonly Error EditionOutdated = Error.Conflict(
            "SignatureAgreement.EditionOutdated", "The school has published a new edition of the agreement. Read it and accept again.");
    }

    /// <summary>Errors of chats.</summary>
    public static class Chat
    {
        /// <summary>An attachment is not a document the sender attached to this chat.</summary>
        public static readonly Error AttachmentInvalid = Error.Validation(
            "Chat.AttachmentInvalid", "Attachments must be documents you attached to this chat.");

        /// <summary>An attachment was already sent with another message.</summary>
        public static readonly Error AttachmentAlreadySent = Error.Conflict(
            "Chat.AttachmentAlreadySent", "The document was already sent with another message.");
    }

    /// <summary>Errors of documents.</summary>
    public static class Document
    {
        /// <summary>The file content is not as long as declared, or its signature does not match its type.</summary>
        public static readonly Error ContentMismatch = Error.Validation(
            "Document.ContentMismatch", "The file content does not match its type or size.");

        /// <summary>Documents cannot be attached to records of this kind.</summary>
        public static readonly Error OwnerKindNotSupported = Error.Validation(
            "Document.OwnerKindNotSupported", "Documents cannot be attached to records of this kind.");

        /// <summary>The record does not exist or the caller may not see its documents.</summary>
        public static readonly Error OwnerNotFound = Error.NotFound("Document.OwnerNotFound", "The record was not found.");

        /// <summary>The document is an attachment of a chat message, which is deleted together with the message.</summary>
        public static readonly Error SentInMessage = Error.Conflict(
            "Document.SentInMessage", "The document was sent in a message; delete the message instead.");

        /// <summary>A profile photo or an illustration must be a JPEG, PNG or WebP image.</summary>
        public static readonly Error ImageRequired = Error.Validation(
            "Document.ImageRequired", "The document must be a JPEG, PNG or WebP image.");

        /// <summary>No file content was given.</summary>
        public static readonly Error ContentMissing = Error.Validation("Document.ContentMissing", "The file content is missing.");
    }

    /// <summary>Errors of staff tasks.</summary>
    public static class StaffTask
    {
        /// <summary>The assignee is not an active staff member.</summary>
        public static readonly Error AssigneeNotStaff = Error.Validation(
            "StaffTask.AssigneeNotStaff", "Tasks can be given only to active staff members.");

        /// <summary>A watcher is not an active staff member.</summary>
        public static readonly Error WatcherNotStaff = Error.Validation(
            "StaffTask.WatcherNotStaff", "Only active staff members can follow a task.");

        /// <summary>An instructor gives a task to someone else.</summary>
        public static readonly Error OnlyForYourself = Error.Forbidden(
            "StaffTask.OnlyForYourself", "You can set tasks only for yourself.");

        /// <summary>The assignee works for a branch outside the manager's scope.</summary>
        public static readonly Error AssigneeOfAnotherBranch = Error.Conflict(
            "StaffTask.AssigneeOfAnotherBranch", "The staff member works for another branch.");

        /// <summary>Only one of the kind and the identifier of the linked record is given.</summary>
        public static readonly Error SubjectIncomplete = Error.Validation(
            "StaffTask.SubjectIncomplete", "The linked record needs both a kind and an identifier.");

        /// <summary>The linked record does not exist.</summary>
        public static readonly Error SubjectNotFound = Error.Validation(
            "StaffTask.SubjectNotFound", "The linked record does not exist.");

        /// <summary>The status filter of the task list is not a task status.</summary>
        public static readonly Error StatusNotDefined = Error.Validation("StaffTask.StatusNotDefined", "Task status is not valid.");

        /// <summary>The view of the task list is not defined.</summary>
        public static readonly Error ViewNotDefined = Error.Validation("StaffTask.ViewNotDefined", "Task view is not valid.");
    }

    /// <summary>Errors of leads that need more than the lead to check.</summary>
    public static class Lead
    {
        /// <summary>The user chosen as the responsible manager is not an active manager.</summary>
        public static readonly Error NotAManager = Error.Validation(
            "Lead.NotAManager", "The responsible person must be an active manager.");

        /// <summary>The manager works for another branch than the lead's.</summary>
        public static readonly Error ManagerOfAnotherBranch = Error.Conflict(
            "Lead.ManagerOfAnotherBranch", "The manager works for another branch than the lead.");

        /// <summary>The manager already works on as many leads as their limit allows; an administrator may go beyond it.</summary>
        public static readonly Error ManagerAtLimit = Error.Conflict(
            "Lead.ManagerAtLimit", "The manager already works on as many leads as their limit allows.");

        /// <summary>The status filter of the lead list is not a lead status.</summary>
        public static readonly Error StatusNotDefined = Error.Validation("Lead.StatusNotDefined", "Lead status is not valid.");
    }

    /// <summary>Errors of study groups that need more than the group to check.</summary>
    public static class StudyGroup
    {
        /// <summary>The user chosen as the responsible instructor is not an active theory instructor.</summary>
        public static readonly Error NotATheoryInstructor = Error.Validation(
            "StudyGroup.NotATheoryInstructor", "The responsible instructor must be an active theory instructor.");

        /// <summary>The instructor works for another branch than the group's.</summary>
        public static readonly Error InstructorOfAnotherBranch = Error.Conflict(
            "StudyGroup.InstructorOfAnotherBranch", "The instructor works for another branch than the group.");

        /// <summary>The contract and the group are tied to different branches.</summary>
        public static readonly Error ContractOfAnotherBranch = Error.Conflict(
            "StudyGroup.ContractOfAnotherBranch", "The contract belongs to another branch than the group.");
    }

    /// <summary>Errors of the permission settings of roles.</summary>
    public static class Permissions
    {
        /// <summary>The request lists no changes.</summary>
        public static readonly Error ChangesRequired = Error.Validation(
            "Permissions.ChangesRequired", "List at least one change of a permission.");

        /// <summary>The request changes the same permission of the same role twice.</summary>
        public static readonly Error DuplicateChange = Error.Validation(
            "Permissions.DuplicateChange", "Each permission of a role can be changed only once per request.");
    }

    /// <summary>Errors of the school's lists.</summary>
    public static class Lists
    {
        /// <summary>Another item of the list already has the name, in one of the supported languages.</summary>
        public static readonly Error NameTaken = Error.Conflict("Lists.NameTaken", "The list already has an item with this name.");

        /// <summary>Records refer to the item, so it can only be hidden.</summary>
        public static readonly Error ItemInUse = Error.Conflict(
            "Lists.ItemInUse", "Records refer to this item, so it can be hidden but not deleted.");

        /// <summary>The new order does not name every item of the list exactly once.</summary>
        public static readonly Error OrderMismatch = Error.Validation(
            "Lists.OrderMismatch", "The new order must name every item of the list exactly once.");
    }

    /// <summary>Errors of payment queries.</summary>
    public static class Payment
    {
        /// <summary>The end of the report period is before its start.</summary>
        public static readonly Error PeriodInvalid = Error.Validation(
            "Payment.PeriodInvalid", "The end of the period cannot be before its start.");

        /// <summary>The status filter of the payment report is not a payment status.</summary>
        public static readonly Error StatusNotDefined = Error.Validation("Payment.StatusNotDefined", "Payment status is not valid.");

        /// <summary>The school does not take money the way the payment was made, as its settings say.</summary>
        public static readonly Error MethodNotAccepted = Error.Validation(
            "Payment.MethodNotAccepted", "The school does not accept payments made this way.");

        /// <summary>Online payment is switched off or not set up.</summary>
        public static readonly Error OnlineUnavailable = Error.Conflict(
            "Payment.OnlineUnavailable", "Online payment is not available now.");

        /// <summary>The payment service a payment went through is no longer set up.</summary>
        public static readonly Error ServiceNotSetUp = Error.Conflict(
            "Payment.ServiceNotSetUp", "The payment service of this payment is no longer set up.");

        /// <summary>The amount in the payment service differs from the recorded one.</summary>
        public static readonly Error ServiceAmountMismatch = Error.Conflict(
            "Payment.ServiceAmountMismatch", "The payment service reports another amount for this payment.");

        /// <summary>The contract is not active or has no debt.</summary>
        public static readonly Error NothingToPay = Error.Conflict(
            "Payment.NothingToPay", "The contract has nothing left to pay.");

        /// <summary>The amount of an online payment is not positive or exceeds the debt.</summary>
        public static readonly Error AmountOverDebt = Error.Validation(
            "Payment.AmountOverDebt", "The amount must be greater than zero and at most the debt.");

        /// <summary>A payment with the identifier the client chose is already recorded for another contract.</summary>
        public static readonly Error IdTaken = Error.Conflict(
            "Payment.IdTaken", "Another payment already has this identifier.");
    }

    /// <summary>Errors of theory lessons that need more than the lesson to check.</summary>
    public static class TheoryLesson
    {
        /// <summary>The group or the instructor already has a lesson at that time.</summary>
        public static readonly Error TimeConflict = Error.Conflict(
            "TheoryLesson.TimeConflict", "The group or the instructor already has a lesson at this time.");

        /// <summary>An attendance command carries no marks.</summary>
        public static readonly Error MarksEmpty = Error.Validation("TheoryLesson.MarksEmpty", "At least one attendance mark is required.");

        /// <summary>A contract is marked more than once in one command.</summary>
        public static readonly Error DuplicateMark = Error.Validation(
            "TheoryLesson.DuplicateMark", "Each student can appear only once among the marks.");

        /// <summary>The status filter of the schedule is not a lesson status.</summary>
        public static readonly Error StatusNotDefined = Error.Validation(
            "TheoryLesson.StatusNotDefined", "Lesson status is not valid.");
    }

    /// <summary>Errors of the staff that need more than the staff member to check.</summary>
    public static class Staff
    {
        /// <summary>The instructor is away on the day.</summary>
        public static readonly Error InstructorAway = Error.Conflict("Staff.InstructorAway", "The instructor is away on this day.");

        /// <summary>The driving licence of the instructor ends before the day.</summary>
        public static readonly Error LicenceExpired = Error.Conflict(
            "Staff.LicenceExpired", "The driving licence of the instructor ends before this day.");

        /// <summary>The user is not an active member of the staff.</summary>
        public static readonly Error NotStaff = Error.Validation("Staff.NotStaff", "Choose an active member of the staff.");

        /// <summary>The staff member is away on some of the days already.</summary>
        public static readonly Error AbsenceOverlaps = Error.Conflict(
            "Staff.AbsenceOverlaps", "Another absence is already entered for some of these days.");
    }

    /// <summary>Errors of the hours and the pay that need more than one record to check.</summary>
    public static class Pay
    {
        /// <summary>This month is closed.</summary>
        public static readonly Error MonthClosed = Error.Conflict("Pay.MonthClosed", "This month is closed.");

        /// <summary>Close the months one after another.</summary>
        public static readonly Error NotNextMonth = Error.Conflict("Pay.NotNextMonth", "Close the months one after another.");

        /// <summary>The school counts only the hours.</summary>
        public static readonly Error PayNotCounted = Error.Conflict("Pay.PayNotCounted", "The school counts only the hours.");

        /// <summary>Some lessons of the month are not marked yet.</summary>
        public static readonly Error UnmarkedLessons = Error.Conflict("Pay.UnmarkedLessons", "Some lessons of the month are not marked yet.");

        /// <summary>The school does not show this to the staff.</summary>
        public static readonly Error Hidden = Error.Forbidden("Pay.Hidden", "The school does not show this to the staff.");
    }

    /// <summary>Errors of the fleet that need more than the vehicle to check.</summary>
    public static class Vehicle
    {
        /// <summary>Another vehicle already has the licence plate.</summary>
        public static readonly Error PlateTaken = Error.Conflict("Vehicle.PlateTaken", "Another vehicle already has this licence plate.");

        /// <summary>An entry of the journal of another vehicle already has the identifier.</summary>
        public static readonly Error EventIdTaken = Error.Conflict(
            "Vehicle.EventIdTaken", "An entry of another vehicle already has this identifier.");
    }

    /// <summary>Errors of the driving practice of students and instructors.</summary>
    public static class DrivingPractice
    {
        /// <summary>The user is not an active driving instructor.</summary>
        public static readonly Error NotADrivingInstructor = Error.Validation(
            "DrivingPractice.NotADrivingInstructor", "Choose an active driving instructor.");

        /// <summary>The instructor works in another branch.</summary>
        public static readonly Error InstructorOfAnotherBranch = Error.Conflict(
            "DrivingPractice.InstructorOfAnotherBranch", "This instructor works in another branch.");

        /// <summary>Only the office changes the own instructor in this school.</summary>
        public static readonly Error InstructorChangeOff = Error.Conflict(
            "DrivingPractice.InstructorChangeOff", "The school changes instructors itself. Contact your manager.");

        /// <summary>An instructor tried to give a lesson to another one.</summary>
        public static readonly Error OnlyOfficeChangesInstructor = Error.Conflict(
            "DrivingPractice.OnlyOfficeChangesInstructor", "Only the office can give a lesson to another instructor.");

        /// <summary>The student is not the own student of the calling instructor.</summary>
        public static readonly Error NotYourStudent = Error.Conflict(
            "DrivingPractice.NotYourStudent", "This is not your student.");

        /// <summary>The student already has an own instructor.</summary>
        public static readonly Error StudentHasInstructor = Error.Conflict(
            "DrivingPractice.StudentHasInstructor", "The student already has an instructor.");

        /// <summary>The student has another driving lesson at the new time.</summary>
        public static readonly Error StudentBusy = Error.Conflict(
            "DrivingPractice.StudentBusy", "The student already has a driving lesson at this time.");

        /// <summary>The school does not keep the waiting list.</summary>
        public static readonly Error WaitingListOff = Error.Conflict(
            "DrivingPractice.WaitingListOff", "The school does not keep the waiting list.");

        /// <summary>The service chosen for missed lessons is hidden.</summary>
        public static readonly Error MissedLessonServiceHidden = Error.Conflict(
            "DrivingPractice.MissedLessonServiceHidden", "This service is hidden. Choose another one.");

        /// <summary>The service chosen for missed lessons is sold by the hour, which adds driving hours to the contract.</summary>
        public static readonly Error MissedLessonServicePerHour = Error.Validation(
            "DrivingPractice.MissedLessonServicePerHour", "A service sold by the hour adds driving hours. Choose another one.");
    }

    /// <summary>Errors of driving slots that need more than the slot to check.</summary>
    public static class DrivingSlot
    {
        /// <summary>The school asks for the mileage when a lesson is completed, and none was given.</summary>
        public static readonly Error OdometerRequired = Error.Validation(
            "DrivingSlot.OdometerRequired", "Enter the mileage of the vehicle after the lesson.");

        /// <summary>The instructor or the vehicle already has a slot at that time.</summary>
        public static readonly Error TimeConflict = Error.Conflict(
            "DrivingSlot.TimeConflict", "The instructor or the vehicle already has a slot at this time.");

        /// <summary>The student already has a driving lesson at that time.</summary>
        public static readonly Error StudentBusy = Error.Conflict(
            "DrivingSlot.StudentBusy", "You already have a driving lesson at this time.");

        /// <summary>The status filter of the driving schedule is not a slot status.</summary>
        public static readonly Error StatusNotDefined = Error.Validation("DrivingSlot.StatusNotDefined", "Slot status is not valid.");
    }

    /// <summary>Errors of the question bank that need more than the question to check.</summary>
    public static class Question
    {
        /// <summary>Another question already has the external code.</summary>
        public static readonly Error ExternalCodeTaken = Error.Conflict(
            "Question.ExternalCodeTaken", "Another question already has this external code.");

        /// <summary>Someone other than an administrator writes an official question.</summary>
        public static readonly Error OfficialAdministratorOnly = Error.Forbidden(
            "Question.OfficialAdministratorOnly", "Only an administrator can add or change official questions.");

        /// <summary>Some rows of an imported file are invalid; their errors are listed by row and nothing is imported.</summary>
        public static readonly Error ImportInvalid = Error.Validation(
            "Question.ImportInvalid", "Some questions in the file are invalid, so nothing was imported.");

        /// <summary>The imported file has no questions.</summary>
        public static readonly Error ImportEmpty = Error.Validation("Question.ImportEmpty", "The file has no questions.");

        /// <summary>The imported file has more questions than one import takes.</summary>
        public static readonly Error ImportTooManyRows = Error.Validation(
            "Question.ImportTooManyRows", "A file can have at most 2000 questions.");

        /// <summary>The file is not in a format the import reads.</summary>
        public static readonly Error ImportFormatNotSupported = Error.Validation(
            "Question.ImportFormatNotSupported", "The file format is not supported.");

        /// <summary>The file could not be read, for example because it is damaged or its columns are wrong.</summary>
        public static readonly Error ImportUnreadable = Error.Validation(
            "Question.ImportUnreadable", "The file could not be read.");

        /// <summary>No file content was given.</summary>
        public static readonly Error ImportContentMissing = Error.Validation(
            "Question.ImportContentMissing", "The file content is missing.");

        /// <summary>A licence category in a row is not one the school knows.</summary>
        public static readonly Error ImportCategoryUnknown = Error.Validation(
            "Question.ImportCategoryUnknown", "The licence category is not known.");

        /// <summary>The same external code appears in more than one row.</summary>
        public static readonly Error ImportExternalCodeRepeated = Error.Validation(
            "Question.ImportExternalCodeRepeated", "The external code appears in more than one row.");

        /// <summary>The external code belongs to a question of the other source.</summary>
        public static readonly Error ImportSourceMismatch = Error.Conflict(
            "Question.ImportSourceMismatch", "A question with this external code comes from another source.");

        /// <summary>A row names an illustration the file does not have.</summary>
        public static readonly Error ImportImageMissing = Error.Validation(
            "Question.ImportImageMissing", "The image of the question is not in the file.");
    }

    /// <summary>Errors of test attempts that need more than the attempt to check.</summary>
    public static class TestSession
    {
        /// <summary>The contract already has an attempt in progress.</summary>
        public static readonly Error AlreadyInProgress = Error.Conflict(
            "TestSession.AlreadyInProgress", "Finish the test in progress before starting a new one.");

        /// <summary>The bank does not have enough active questions for a block or for the questions added for a mistake.</summary>
        public static readonly Error NotEnoughQuestions = Error.Conflict(
            "TestSession.NotEnoughQuestions", "The question bank does not have enough active questions for this test.");
    }

    /// <summary>Errors of the practice of the questions outside tests.</summary>
    public static class Practice
    {
        /// <summary>The mode is not a <see cref="Application.Practice.PracticeMode"/>.</summary>
        public static readonly Error ModeNotDefined = Error.Validation("Practice.ModeNotDefined", "Practice mode is not valid.");

        /// <summary>The practice of a topic was asked for without the topic.</summary>
        public static readonly Error TopicRequired = Error.Validation("Practice.TopicRequired", "Choose the topic to practise.");

        /// <summary>The position of the part in the practice is negative.</summary>
        public static readonly Error OffsetNegative = Error.Validation(
            "Practice.OffsetNegative", "The position in the practice cannot be negative.");

        /// <summary>The part asks for no questions or for more than can be read at a time.</summary>
        public static readonly Error CountOutOfRange = Error.Validation(
            "Practice.CountOutOfRange", "From 1 to 50 questions can be read at a time.");

        /// <summary>The chosen option is not one of the question.</summary>
        public static readonly Error OptionNotInQuestion = Error.Validation(
            "Practice.OptionNotInQuestion", "The chosen answer is not an option of the question.");
    }

    /// <summary>Errors of exams that need more than the exam to check.</summary>
    public static class Exam
    {
        /// <summary>The contract already has an attempt at the theory exam.</summary>
        public static readonly Error AttemptAlreadyTaken = Error.Conflict(
            "Exam.AttemptAlreadyTaken", "The exam has already been taken on this contract.");

        /// <summary>The user cannot conduct an exam of this kind in the branch of the group.</summary>
        public static readonly Error ExaminerNotSuitable = Error.Validation(
            "Exam.ExaminerNotSuitable",
            "Choose an active instructor of the branch: a driving instructor for practice, a theory instructor for theory.");

        /// <summary>The student is not admitted and the school does not let such students take the exam.</summary>
        public static readonly Error NotAdmitted = Error.Conflict(
            "Exam.NotAdmitted", "The student is not admitted to the internal exam; a manager can admit them by hand.");
    }

    /// <summary>Errors of the rules in <see cref="Users.PasswordPolicy"/>.</summary>
    public static class Password
    {
        /// <summary>The password is empty.</summary>
        public static readonly Error Empty = Error.Validation("Password.Empty", "Password cannot be empty.");

        /// <summary>The password is shorter than the minimum length.</summary>
        public static readonly Error TooShort = Error.Validation("Password.TooShort", "Password must be at least 8 characters long.");

        /// <summary>The password is longer than the maximum length.</summary>
        public static readonly Error TooLong = Error.Validation("Password.TooLong", "Password must be at most 128 characters long.");

        /// <summary>The password has no letter.</summary>
        public static readonly Error LetterRequired = Error.Validation("Password.LetterRequired", "Password must contain a letter.");

        /// <summary>The password has no digit.</summary>
        public static readonly Error DigitRequired = Error.Validation("Password.DigitRequired", "Password must contain a digit.");

        /// <summary>The new password is the same as the current one.</summary>
        public static readonly Error SameAsCurrent = Error.Validation(
            "Password.SameAsCurrent", "The new password must be different from the current one.");
    }

    /// <summary>Errors of the period of schedule queries.</summary>
    public static class Schedule
    {
        /// <summary>A schedule query asks for a period longer than <see cref="SchedulePeriod.MaxLength"/>.</summary>
        public static readonly Error PeriodTooLong = Error.Validation(
            "Schedule.PeriodTooLong", "The schedule period can be at most 92 days long.");
    }

    /// <summary>Errors of the page number and size of paged queries.</summary>
    public static class Paging
    {
        /// <summary>The page number is below 1 or above <see cref="Pagination.PageRequest.MaxPage"/>.</summary>
        public static readonly Error PageOutOfRange = Error.Validation(
            "Paging.PageOutOfRange", "Page must be between 1 and 100000.");

        /// <summary>The page size is below 1 or above <see cref="Pagination.PageRequest.MaxPageSize"/>.</summary>
        public static readonly Error PageSizeOutOfRange = Error.Validation(
            "Paging.PageSizeOutOfRange", "Page size must be between 1 and 100.");

        /// <summary>The search text of a list is longer than <see cref="Pagination.PageRequest.MaxSearchLength"/>.</summary>
        public static readonly Error SearchTooLong = Error.Validation(
            "Paging.SearchTooLong", "Search text must be at most 200 characters long.");
    }

    /// <summary>Errors of saving changes.</summary>
    public static class Concurrency
    {
        /// <summary>Another request changed a record after this request loaded it.</summary>
        public static readonly Error Conflict = Error.Conflict(
            "Concurrency.Conflict", "The data was changed by someone else. Reload it and try again.");
    }

    /// <summary>Errors of reading a request, before it reaches a command or a query.</summary>
    public static class Request
    {
        /// <summary>
        /// A value of the request could not be read, such as malformed JSON, text where a number is expected or an
        /// unknown name of an enumeration; reported per field within <see cref="ValidationFailed"/>.
        /// </summary>
        public static readonly Error UnreadableValue = Error.Validation("Request.UnreadableValue", "The value could not be read.");

        /// <summary>The client sent more requests than the host allows in a while; the host answers it with 429.</summary>
        public static readonly Error TooManyRequests = Error.Failure(
            "Request.TooManyRequests", "Too many requests. Try again a little later.");
    }

    /// <summary>Errors of authentication and authorization.</summary>
    public static class Auth
    {
        /// <summary>The request requires a signed-in user, but the caller is anonymous.</summary>
        public static readonly Error Unauthenticated = Error.Unauthorized("Auth.Unauthenticated", "You need to sign in.");

        /// <summary>The signed-in user does not have a role that the request requires.</summary>
        public static readonly Error Forbidden = Error.Forbidden("Auth.Forbidden", "You do not have permission to perform this action.");

        /// <summary>The user's role may perform the action only if the school allows it, and the school does not.</summary>
        public static readonly Error PermissionNotGranted = Error.Forbidden(
            "Auth.PermissionNotGranted", "The school does not allow this action for your role.");

        /// <summary>The user must connect an authenticator app before doing anything else.</summary>
        public static readonly Error TwoFactorSetupRequired = Error.Forbidden(
            "Auth.TwoFactorSetupRequired", "Set up sign-in with a code before you continue.");
    }

    /// <summary>Errors related to the catalogs of discounts, services and payment schedules.</summary>
    public static class Pricing
    {
        /// <summary>The default schedule template would be hidden.</summary>
        public static readonly Error DefaultTemplateHidden = Error.Conflict(
            "Pricing.DefaultTemplateHidden", "The template new contracts start with must be offered; choose another default first.");
    }

    /// <summary>Errors related to returning money of contracts.</summary>
    public static class Refund
    {
        /// <summary>The refund exceeds what is left of the contract's confirmed payments.</summary>
        public static readonly Error ExceedsRefundable = Error.Validation(
            "Refund.ExceedsRefundable", "The amount is more than can be returned from the payments of the contract.");

        /// <summary>The payment has nothing left that can be returned.</summary>
        public static readonly Error NothingToRefund = Error.Conflict(
            "Refund.NothingToRefund", "Nothing is left to return from this payment.");

        /// <summary>An online payment to return through its service has no identifier there.</summary>
        public static readonly Error PaymentNotInService = Error.Conflict(
            "Refund.PaymentNotInService", "The online payment has no number in the payment service.");

        /// <summary>The way of the refund is not defined.</summary>
        public static readonly Error WayNotDefined = Error.Validation(
            "Refund.WayNotDefined", "Choose how the money goes back.");

        /// <summary>The contract is to be terminated, but the day is not given.</summary>
        public static readonly Error TerminationDateRequired = Error.Validation(
            "Refund.TerminationDateRequired", "Enter the day of termination.");
    }

    /// <summary>Errors the payment service port reports; adapters map the answers of the services to them.</summary>
    public static class PaymentService
    {
        /// <summary>The payment service could not be reached or failed; nothing is known about the operation.</summary>
        public static readonly Error Unreachable = Error.Failure(
            "PaymentService.Unreachable", "The payment service did not answer. Try again later.");

        /// <summary>The payment service refused the operation; the message carries its reason.</summary>
        public static readonly Error Rejected = Error.Validation(
            "PaymentService.Rejected", "The payment service refused the operation.");

        /// <summary>The payment service rejected the account or the key.</summary>
        public static readonly Error InvalidCredentials = Error.Validation(
            "PaymentService.InvalidCredentials", "The payment service did not accept the shop identifier or the key.");

        /// <summary>A notification is not signed by the service or cannot be read.</summary>
        public static readonly Error InvalidNotification = Error.Validation(
            "PaymentService.InvalidNotification", "The notification is not from the payment service.");

        /// <summary>The payment service does not support the currency.</summary>
        public static readonly Error CurrencyNotSupported = Error.Validation(
            "PaymentService.CurrencyNotSupported", "The payment service does not take payments in the contract currency.");

        /// <summary>A receipt is needed, but the tax system or VAT rate is missing.</summary>
        public static readonly Error ReceiptsNotSetUp = Error.Conflict(
            "PaymentService.ReceiptsNotSetUp", "Receipts are not set up: choose the tax system and the VAT rate.");
    }

    /// <summary>Errors of StudentPath.</summary>
    public static class StudentPath
    {
        /// <summary>Another contract has a certificate with the number.</summary>
        public static readonly Error CertificateNumberTaken = Error.Conflict(
            "StudentPath.CertificateNumberTaken", "Another contract has a certificate with this number.");

        /// <summary>Students may not report attempts at the exam in the traffic police.</summary>
        public static readonly Error ReportsOff = Error.Forbidden(
            "StudentPath.ReportsOff", "The school records the results of the traffic police exam itself.");

        /// <summary>A student changes or removes an attempt the staff confirmed.</summary>
        public static readonly Error ReportConfirmed = Error.Conflict(
            "StudentPath.ReportConfirmed", "The attempt is confirmed; ask your manager to change it.");

        /// <summary>An attempt of another contract already has the identifier the client chose.</summary>
        public static readonly Error AttemptIdTaken = Error.Conflict(
            "StudentPath.AttemptIdTaken", "Another attempt already has this identifier.");

        /// <summary>The service chosen for paid retakes is hidden.</summary>
        public static readonly Error ExamRetakeServiceHidden = Error.Conflict(
            "StudentPath.ExamRetakeServiceHidden", "The retake service is hidden; choose an offered one.");
    }

    /// <summary>Errors of theory that need more than one record to check.</summary>
    public static class Theory
    {
        /// <summary>Another classroom of the branch has this name.</summary>
        public static readonly Error ClassroomNameTaken = Error.Conflict(
            "Theory.ClassroomNameTaken", "Another classroom of the branch has this name.");

        /// <summary>The classroom already has a lesson at this time.</summary>
        public static readonly Error ClassroomBusy = Error.Conflict(
            "Theory.ClassroomBusy", "The classroom already has a lesson at this time.");

        /// <summary>The classroom is in another branch than the group.</summary>
        public static readonly Error ClassroomOfAnotherBranch = Error.Conflict(
            "Theory.ClassroomOfAnotherBranch", "The classroom is in another branch than the group.");

        /// <summary>The classroom is not in use.</summary>
        public static readonly Error ClassroomInactive = Error.Conflict(
            "Theory.ClassroomInactive", "The classroom is not in use.");

        /// <summary>Some lessons of the plan overlap other lessons.</summary>
        public static readonly Error PlanHasConflicts = Error.Conflict(
            "Theory.PlanHasConflicts", "Some lessons of the plan overlap other lessons.");

        /// <summary>Every topic of the course is already covered from this topic on.</summary>
        public static readonly Error NothingToPlan = Error.Conflict(
            "Theory.NothingToPlan", "Every topic of the course is already covered from this topic on.");

        /// <summary>The topics of the course have no academic hours yet.</summary>
        public static readonly Error TopicsNotPlanned = Error.Conflict(
            "Theory.TopicsNotPlanned", "The topics of the course have no academic hours yet.");

        /// <summary>The school does not allow this way of making up a topic.</summary>
        public static readonly Error MakeUpNotAllowed = Error.Conflict(
            "Theory.MakeUpNotAllowed", "The school does not allow this way of making up a topic.");

        /// <summary>The topic has questions: pass its test instead.</summary>
        public static readonly Error TopicHasQuestions = Error.Conflict(
            "Theory.TopicHasQuestions", "The topic has questions: pass its test instead.");

        /// <summary>The topic has no questions to test.</summary>
        public static readonly Error TopicHasNoQuestions = Error.Conflict(
            "Theory.TopicHasNoQuestions", "The topic has no questions to test.");

        /// <summary>The topic is not missed.</summary>
        public static readonly Error TopicNotMissed = Error.Conflict(
            "Theory.TopicNotMissed", "The topic is not missed.");

        /// <summary>The topic is already counted.</summary>
        public static readonly Error TopicAlreadyCounted = Error.Conflict(
            "Theory.TopicAlreadyCounted", "The topic is already counted.");

        /// <summary>The student is in no group of the course.</summary>
        public static readonly Error NoCurrentGroup = Error.Conflict(
            "Theory.NoCurrentGroup", "The student is in no group of the course.");

        /// <summary>The student is already in this group.</summary>
        public static readonly Error TransferToSameGroup = Error.Validation(
            "Theory.TransferToSameGroup", "The student is already in this group.");

        /// <summary>The lesson is of the student's own group.</summary>
        public static readonly Error OwnGroupLesson = Error.Conflict(
            "Theory.OwnGroupLesson", "The lesson is of the student's own group.");

        /// <summary>The lesson has already started.</summary>
        public static readonly Error LessonStarted = Error.Conflict(
            "Theory.LessonStarted", "The lesson has already started.");

        /// <summary>The lesson has no free seats.</summary>
        public static readonly Error LessonFull = Error.Conflict(
            "Theory.LessonFull", "The lesson has no free seats.");

        /// <summary>The materials of the topic are not open yet.</summary>
        public static readonly Error TopicNotOpen = Error.Forbidden(
            "Theory.TopicNotOpen", "The materials of the topic are not open yet.");

        /// <summary>The file is not attached to the topic.</summary>
        public static readonly Error DocumentNotOfTopic = Error.Validation(
            "Theory.DocumentNotOfTopic", "The file is not attached to the topic.");

        /// <summary>The test is of another student.</summary>
        public static readonly Error CheckNotOfStudent = Error.NotFound(
            "Theory.CheckNotOfStudent", "The test is of another student.");

        /// <summary>Only lessons that have not started can be moved with their topics.</summary>
        public static readonly Error NotLaterLessons = Error.Conflict(
            "Theory.NotLaterLessons", "Only lessons that have not started can be moved with their topics.");
    }
}
