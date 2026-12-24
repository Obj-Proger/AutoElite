namespace AutoElite.Domain.Common;

/// <summary>
/// Central catalog of domain-specific <see cref="Error"/> instances, grouped by concept in alphabetical order.
/// Every code is <c>Group.Name</c>, matching the nested class and the field, which a test checks.
/// </summary>
public static class DomainErrors
{
    /// <summary>Errors related to the <see cref="Entities.AdditionalService"/> aggregate.</summary>
    public static class AdditionalService
    {
        /// <summary>The name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new("AdditionalService.NameEmpty", "Service name cannot be empty.", ErrorType.Validation);

        /// <summary>The name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new(
            "AdditionalService.NameTooLong", "Service name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The description exceeds the maximum allowed length.</summary>
        public static readonly Error DescriptionTooLong = new(
            "AdditionalService.DescriptionTooLong", "Service description exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The unit is not a defined <see cref="Enums.ServiceUnit"/> value.</summary>
        public static readonly Error UnitNotDefined = new(
            "AdditionalService.UnitNotDefined", "Service unit is not valid.", ErrorType.Validation);

        /// <summary>The price is zero or negative.</summary>
        public static readonly Error PriceNotPositive = new(
            "AdditionalService.PriceNotPositive", "Service price must be greater than zero.", ErrorType.Validation);

        /// <summary>The service is hidden.</summary>
        public static readonly Error Hidden = new(
            "AdditionalService.Hidden", "The service is hidden and cannot be added to a contract.", ErrorType.Conflict);
    }

    /// <summary>Errors related to <see cref="ValueObjects.Address"/> validation.</summary>
    public static class Address
    {
        /// <summary>The city is null, empty, or whitespace.</summary>
        public static readonly Error CityEmpty = new("Address.CityEmpty", "City cannot be empty.", ErrorType.Validation);

        /// <summary>The city exceeds the maximum allowed length.</summary>
        public static readonly Error CityTooLong = new("Address.CityTooLong", "City exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The street part of the address is null, empty, or whitespace.</summary>
        public static readonly Error StreetEmpty = new("Address.StreetEmpty", "Street address cannot be empty.", ErrorType.Validation);

        /// <summary>The street part of the address exceeds the maximum allowed length.</summary>
        public static readonly Error StreetTooLong = new("Address.StreetTooLong", "Street address exceeds the maximum allowed length.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Branch"/> entity.</summary>
    public static class Branch
    {
        /// <summary>The branch name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new("Branch.NameEmpty", "Branch name cannot be empty.", ErrorType.Validation);

        /// <summary>The branch name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new("Branch.NameTooLong", "Branch name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The time zone identifier is null, empty, or whitespace.</summary>
        public static readonly Error TimeZoneEmpty = new("Branch.TimeZoneEmpty", "Time zone cannot be empty.", ErrorType.Validation);

        /// <summary>The time zone identifier is not a known IANA identifier.</summary>
        public static readonly Error TimeZoneUnknown = new("Branch.TimeZoneUnknown", "Time zone must be a known IANA identifier, e.g. Europe/Moscow.", ErrorType.Validation);

        /// <summary>The branch is already active, so activating it again is not a valid transition.</summary>
        public static readonly Error AlreadyActive = new("Branch.AlreadyActive", "Branch is already active.", ErrorType.Conflict);

        /// <summary>The branch is already inactive, so deactivating it again is not a valid transition.</summary>
        public static readonly Error AlreadyInactive = new("Branch.AlreadyInactive", "Branch is already inactive.", ErrorType.Conflict);

        /// <summary>The operation modifies an inactive branch, which is not allowed.</summary>
        public static readonly Error CannotModifyInactive = new("Branch.CannotModifyInactive", "An inactive branch cannot be modified. Reactivate the branch first.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.Chat"/> aggregate.</summary>
    public static class Chat
    {
        /// <summary>A user identifier is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new("Chat.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>Both users of a personal chat are the same.</summary>
        public static readonly Error DirectChatWithSelf = new("Chat.DirectChatWithSelf", "A personal chat needs two different users.", ErrorType.Validation);

        /// <summary>The title is null, empty, or whitespace.</summary>
        public static readonly Error TitleEmpty = new("Chat.TitleEmpty", "Chat title cannot be empty.", ErrorType.Validation);

        /// <summary>The title exceeds the maximum allowed length.</summary>
        public static readonly Error TitleTooLong = new("Chat.TitleTooLong", "Chat title exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The same user is listed more than once.</summary>
        public static readonly Error DuplicateMember = new("Chat.DuplicateMember", "Each member can be listed only once.", ErrorType.Validation);

        /// <summary>The study group identifier was provided but is an empty GUID.</summary>
        public static readonly Error StudyGroupIdEmpty = new("Chat.StudyGroupIdEmpty", "Study group ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The operation is available only in group chats.</summary>
        public static readonly Error NotGroupChat = new("Chat.NotGroupChat", "This operation is available only in group chats.", ErrorType.Conflict);

        /// <summary>The operation is available only in the office chat of a student.</summary>
        public static readonly Error NotOfficeChat = new("Chat.NotOfficeChat", "This operation is available only in the office chat of a student.", ErrorType.Conflict);

        /// <summary>The acting user is not an administrator of the chat.</summary>
        public static readonly Error NotAdministrator = new("Chat.NotAdministrator", "Only a chat administrator can do this.", ErrorType.Forbidden);

        /// <summary>The user is not a current member of the chat.</summary>
        public static readonly Error NotMember = new("Chat.NotMember", "The user is not a member of the chat.", ErrorType.NotFound);

        /// <summary>The user is already a current member of the chat.</summary>
        public static readonly Error AlreadyMember = new("Chat.AlreadyMember", "The user is already a member of the chat.", ErrorType.Conflict);

        /// <summary>An administrator tried to remove themselves.</summary>
        public static readonly Error CannotRemoveSelf = new("Chat.CannotRemoveSelf", "Use leave to exit the chat yourself.", ErrorType.Conflict);

        /// <summary>The role is not a defined <see cref="Enums.ChatMemberRole"/> value.</summary>
        public static readonly Error RoleNotDefined = new("Chat.RoleNotDefined", "Chat role is not valid.", ErrorType.Validation);

        /// <summary>The only administrator would be demoted.</summary>
        public static readonly Error LastAdministrator = new("Chat.LastAdministrator", "The chat must keep at least one administrator.", ErrorType.Conflict);

        /// <summary>Notifications of the chat are already off for the member.</summary>
        public static readonly Error AlreadyMuted = new("Chat.AlreadyMuted", "Notifications are already turned off.", ErrorType.Conflict);

        /// <summary>Notifications of the chat are already on for the member.</summary>
        public static readonly Error NotMuted = new("Chat.NotMuted", "Notifications are already turned on.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.ChatMessage"/> aggregate.</summary>
    public static class ChatMessage
    {
        /// <summary>The sender is not a current member of the chat.</summary>
        public static readonly Error SenderNotMember = new("ChatMessage.SenderNotMember", "Only a member of the chat can send messages.", ErrorType.Forbidden);

        /// <summary>The text exceeds the maximum allowed length.</summary>
        public static readonly Error TextTooLong = new("ChatMessage.TextTooLong", "Message text exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The message has neither text nor attachments.</summary>
        public static readonly Error Empty = new("ChatMessage.Empty", "A message needs text or an attachment.", ErrorType.Validation);

        /// <summary>More attachments than allowed were given.</summary>
        public static readonly Error TooManyAttachments = new("ChatMessage.TooManyAttachments", "A message can have at most 10 attachments.", ErrorType.Validation);

        /// <summary>An attachment identifier is empty or repeated.</summary>
        public static readonly Error InvalidAttachments = new("ChatMessage.InvalidAttachments", "Attachments must be distinct, non-empty IDs.", ErrorType.Validation);

        /// <summary>Only the sender may delete a message.</summary>
        public static readonly Error NotSender = new("ChatMessage.NotSender", "Only the sender can delete the message.", ErrorType.Forbidden);

        /// <summary>The message is already deleted.</summary>
        public static readonly Error AlreadyDeleted = new("ChatMessage.AlreadyDeleted", "The message is already deleted.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.Contract"/> aggregate.</summary>
    public static class Contract
    {
        /// <summary>The contract number is null, empty, or whitespace.</summary>
        /// <summary>The curator identifier is an empty GUID.</summary>
        public static readonly Error CuratorIdEmpty = new("Contract.CuratorIdEmpty", "Curator ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The manager is already the curator of the student.</summary>
        public static readonly Error CuratorAlreadyAssigned = new("Contract.CuratorAlreadyAssigned", "This manager is already the curator of the student.", ErrorType.Conflict);

        public static readonly Error NumberEmpty = new("Contract.NumberEmpty", "Contract number cannot be empty.", ErrorType.Validation);

        /// <summary>The contract number exceeds the maximum allowed length.</summary>
        public static readonly Error NumberTooLong = new("Contract.NumberTooLong", "Contract number exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The student's account is deactivated.</summary>
        public static readonly Error StudentInactive = new("Contract.StudentInactive", "A contract cannot be drawn up for an inactive user.", ErrorType.Conflict);

        /// <summary>The course is no longer offered.</summary>
        public static readonly Error CourseInactive = new("Contract.CourseInactive", "A contract cannot be drawn up for an inactive course.", ErrorType.Conflict);

        /// <summary>The price is zero or negative.</summary>
        public static readonly Error PriceNotPositive = new("Contract.PriceNotPositive", "Contract price must be greater than zero.", ErrorType.Validation);

        /// <summary>The branch identifier was provided but is an empty GUID.</summary>
        public static readonly Error BranchIdEmpty = new("Contract.BranchIdEmpty", "Branch ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The end date is equal to or earlier than the start date.</summary>
        public static readonly Error EndNotAfterStart = new("Contract.EndNotAfterStart", "End date must be later than start date.", ErrorType.Validation);

        /// <summary>The amount is not in the currency of the contract.</summary>
        public static readonly Error CurrencyMismatch = new("Contract.CurrencyMismatch", "Amount must be in the currency of the contract.", ErrorType.Validation);

        /// <summary>The payment or refund amount is zero or negative.</summary>
        public static readonly Error AmountNotPositive = new("Contract.AmountNotPositive", "Amount must be greater than zero.", ErrorType.Validation);

        /// <summary>The refund is larger than the amount paid so far.</summary>
        public static readonly Error RefundExceedsPaidAmount = new("Contract.RefundExceedsPaidAmount", "Refund cannot exceed the amount paid.", ErrorType.Conflict);

        /// <summary>The lesson length is not positive, exceeds the maximum, or has more than two decimals.</summary>
        public static readonly Error LessonHoursOutOfRange = new("Contract.LessonHoursOutOfRange", "Lesson hours must be greater than 0 and at most 12, with at most two decimals.", ErrorType.Validation);

        /// <summary>The grade is outside 1..5 or has more than two decimals.</summary>
        public static readonly Error GradeOutOfRange = new("Contract.GradeOutOfRange", "Grade must be between 1 and 5, with at most two decimals.", ErrorType.Validation);

        /// <summary>There is no recorded theory attendance to take back.</summary>
        public static readonly Error NoTheoryAttendance = new("Contract.NoTheoryAttendance", "No theory attendance has been recorded.", ErrorType.Conflict);

        /// <summary>No reason was given for the termination.</summary>
        public static readonly Error TerminationReasonEmpty = new("Contract.TerminationReasonEmpty", "A reason is required to terminate a contract.", ErrorType.Validation);

        /// <summary>The termination reason exceeds the maximum allowed length.</summary>
        public static readonly Error TerminationReasonTooLong = new("Contract.TerminationReasonTooLong", "Termination reason exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The completion date is earlier than the start date.</summary>
        public static readonly Error ClosedBeforeStart = new("Contract.ClosedBeforeStart", "A contract cannot be closed before its start date.", ErrorType.Validation);

        /// <summary>A contract that has not started is terminated with a past date rather than as of the current day.</summary>
        public static readonly Error TerminatedInPastBeforeStart = new(
            "Contract.TerminatedInPastBeforeStart",
            "Before its start date, a contract can be terminated only as of the current day.",
            ErrorType.Validation);

        /// <summary>The contract cannot be completed while money is owed.</summary>
        public static readonly Error OutstandingDebt = new("Contract.OutstandingDebt", "A contract with an outstanding debt cannot be completed.", ErrorType.Conflict);

        /// <summary>The operation requires an active contract.</summary>
        public static readonly Error NotActive = new("Contract.NotActive", "Only an active contract can be changed.", ErrorType.Conflict);

        /// <summary>The transmission is not a defined <see cref="Enums.Transmission"/> value.</summary>
        public static readonly Error TransmissionNotDefined = new("Contract.TransmissionNotDefined", "Transmission is not valid.", ErrorType.Validation);

        /// <summary>The new transmission is the same as the current one.</summary>
        public static readonly Error TransmissionUnchanged = new("Contract.TransmissionUnchanged", "The contract already uses this transmission.", ErrorType.Conflict);

        /// <summary>The quality window is below 1 or above the number of stored grades.</summary>
        public static readonly Error QualityWindowOutOfRange = new("Contract.QualityWindowOutOfRange", "Quality window must be between 1 and 50 lessons.", ErrorType.Validation);

        /// <summary>The discount leaves a price of zero or less.</summary>
        public static readonly Error DiscountLeavesNothing = new(
            "Contract.DiscountLeavesNothing", "The discount leaves nothing to pay.", ErrorType.Validation);

        /// <summary>The part of the payment schedule is not on the contract.</summary>
        public static readonly Error InstallmentNotFound = new(
            "Contract.InstallmentNotFound", "The contract has no such part of the payment schedule.", ErrorType.NotFound);

        /// <summary>A part of the schedule is due after the contract's end date.</summary>
        public static readonly Error ScheduleAfterEnd = new(
            "Contract.ScheduleAfterEnd", "A part of the payment schedule falls after the end of the contract.", ErrorType.Validation);

        /// <summary>The parts of the schedule do not add up to the price.</summary>
        public static readonly Error ScheduleNotPrice = new(
            "Contract.ScheduleNotPrice", "The parts of the payment schedule must add up to the contract price.", ErrorType.Validation);

        /// <summary>The parts of the schedule are not in order, or an amount is not valid.</summary>
        public static readonly Error ScheduleOutOfOrder = new(
            "Contract.ScheduleOutOfOrder", "The parts of the payment schedule must have increasing dates and positive amounts in the contract currency.", ErrorType.Validation);

        /// <summary>The schedule has too few or too many parts.</summary>
        public static readonly Error SchedulePartCountOutOfRange = new(
            "Contract.SchedulePartCountOutOfRange", "A payment schedule has from 1 to 60 parts.", ErrorType.Validation);

        /// <summary>The service line is not on the contract.</summary>
        public static readonly Error ServiceNotFound = new(
            "Contract.ServiceNotFound", "The contract has no such service.", ErrorType.NotFound);

        /// <summary>The service line was already provided.</summary>
        public static readonly Error ServiceProvided = new(
            "Contract.ServiceProvided", "A service already provided cannot be removed.", ErrorType.Conflict);

        /// <summary>The quantity of a service is out of range.</summary>
        public static readonly Error ServiceQuantityOutOfRange = new(
            "Contract.ServiceQuantityOutOfRange", "The quantity of a service must be from 1 to 1000.", ErrorType.Validation);

        /// <summary>The student passed in is not the student of the contract.</summary>
        public static readonly Error StudentMismatch = new(
            "Contract.StudentMismatch", "The student is not the student of the contract.", ErrorType.Validation);

        /// <summary>The reason of admission by hand is null, empty, or whitespace.</summary>
        public static readonly Error AdmissionReasonEmpty = new(
            "Contract.AdmissionReasonEmpty", "The reason of admission by hand is required.", ErrorType.Validation);

        /// <summary>The reason of admission by hand exceeds the maximum allowed length.</summary>
        public static readonly Error AdmissionReasonTooLong = new(
            "Contract.AdmissionReasonTooLong", "The reason of admission by hand exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The student was already admitted by hand.</summary>
        public static readonly Error AlreadyAdmittedManually = new(
            "Contract.AlreadyAdmittedManually", "The student is already admitted by hand.", ErrorType.Conflict);

        /// <summary>The student was not admitted by hand.</summary>
        public static readonly Error NotAdmittedManually = new(
            "Contract.NotAdmittedManually", "The student was not admitted by hand.", ErrorType.Conflict);

        /// <summary>The identifier of the user is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new("Contract.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The contract was terminated.</summary>
        public static readonly Error Terminated = new("Contract.Terminated", "The contract is terminated.", ErrorType.Conflict);

        /// <summary>The certificate of completed training was already issued.</summary>
        public static readonly Error CertificateAlreadyIssued = new(
            "Contract.CertificateAlreadyIssued", "The certificate is already issued.", ErrorType.Conflict);

        /// <summary>The student has not passed both parts of the internal exam.</summary>
        public static readonly Error InternalExamNotPassed = new(
            "Contract.InternalExamNotPassed", "The certificate is issued after both parts of the internal exam are passed.", ErrorType.Conflict);

        /// <summary>No certificate of completed training was issued.</summary>
        public static readonly Error NoCertificate = new(
            "Contract.NoCertificate", "The certificate is not issued yet.", ErrorType.Conflict);

        /// <summary>The certificate number is null, empty, or whitespace.</summary>
        public static readonly Error CertificateNumberEmpty = new(
            "Contract.CertificateNumberEmpty", "The certificate number is required.", ErrorType.Validation);

        /// <summary>The certificate number exceeds the maximum allowed length.</summary>
        public static readonly Error CertificateNumberTooLong = new(
            "Contract.CertificateNumberTooLong", "The certificate number exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The day of issue is before the start or after the current day.</summary>
        public static readonly Error CertificateDateOutOfRange = new(
            "Contract.CertificateDateOutOfRange", "The certificate is issued no earlier than the start of training and no later than today.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="ValueObjects.ContractOrganization"/> value object.</summary>
    public static class ContractOrganization
    {
        /// <summary>The name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new(
            "ContractOrganization.NameEmpty", "Organization name cannot be empty.", ErrorType.Validation);

        /// <summary>The name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new(
            "ContractOrganization.NameTooLong", "Organization name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The taxpayer number is null, empty, or whitespace.</summary>
        public static readonly Error TaxNumberEmpty = new(
            "ContractOrganization.TaxNumberEmpty", "Taxpayer number cannot be empty.", ErrorType.Validation);

        /// <summary>A code or number exceeds the maximum allowed length.</summary>
        public static readonly Error CodeTooLong = new(
            "ContractOrganization.CodeTooLong", "A code or number of the organization exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>A detail exceeds the maximum allowed length.</summary>
        public static readonly Error TextTooLong = new(
            "ContractOrganization.TextTooLong", "A detail of the organization exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The signatory's name is missing.</summary>
        public static readonly Error SignatoryEmpty = new(
            "ContractOrganization.SignatoryEmpty", "The person who signs for the organization is required.", ErrorType.Validation);

        /// <summary>The organization's email is missing.</summary>
        public static readonly Error EmailMissing = new(
            "ContractOrganization.EmailMissing", "The organization's email is required for receipts and documents.", ErrorType.Validation);
    }

    /// <summary>Errors related to the parties of a <see cref="Entities.Contract"/>: the customer and the legal representative.</summary>
    public static class ContractParty
    {
        /// <summary>The address exceeds the maximum allowed length.</summary>
        public static readonly Error AddressTooLong = new(
            "ContractParty.AddressTooLong", "Address exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The details given do not match the kind of customer.</summary>
        public static readonly Error CustomerDetailsMismatch = new(
            "ContractParty.CustomerDetailsMismatch", "The customer's details do not match who the customer is.", ErrorType.Validation);

        /// <summary>The kind is not a defined <see cref="Enums.CustomerKind"/> value.</summary>
        public static readonly Error CustomerKindNotDefined = new(
            "ContractParty.CustomerKindNotDefined", "Customer kind is not valid.", ErrorType.Validation);

        /// <summary>Neither a phone number nor an email was given.</summary>
        public static readonly Error NoContact = new(
            "ContractParty.NoContact", "A phone number or an email is required.", ErrorType.Validation);

        /// <summary>The relation is not a defined <see cref="Enums.PersonRelation"/> value.</summary>
        public static readonly Error RelationNotDefined = new(
            "ContractParty.RelationNotDefined", "Relation to the student is not valid.", ErrorType.Validation);

        /// <summary>A legal representative was given for an adult student.</summary>
        public static readonly Error RepresentativeForAdult = new(
            "ContractParty.RepresentativeForAdult", "An adult student signs without a legal representative.", ErrorType.Validation);

        /// <summary>The representative's relation is not one of a legal representative.</summary>
        public static readonly Error RepresentativeNotLegal = new(
            "ContractParty.RepresentativeNotLegal", "Only a parent, an adoptive parent, a guardian or a trustee can be a legal representative.", ErrorType.Validation);

        /// <summary>A minor student has no legal representative.</summary>
        public static readonly Error RepresentativeRequired = new(
            "ContractParty.RepresentativeRequired", "A minor student needs a legal representative: as the customer or alongside.", ErrorType.Validation);

        /// <summary>Both the customer and a separate representative are legal representatives.</summary>
        public static readonly Error RepresentativeTwice = new(
            "ContractParty.RepresentativeTwice", "The customer is already the legal representative.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Course"/> aggregate.</summary>
    public static class Course
    {
        /// <summary>The course name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new("Course.NameEmpty", "Course name cannot be empty.", ErrorType.Validation);

        /// <summary>The course name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new("Course.NameTooLong", "Course name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The category is not a defined <see cref="Enums.LicenseCategory"/> value.</summary>
        public static readonly Error CategoryNotDefined = new("Course.CategoryNotDefined", "Category is not a valid licence category.", ErrorType.Validation);

        /// <summary>The price is zero or negative.</summary>
        public static readonly Error PriceNotPositive = new("Course.PriceNotPositive", "Course price must be greater than zero.", ErrorType.Validation);

        /// <summary>Theory or practice hours are negative or above the maximum.</summary>
        public static readonly Error HoursOutOfRange = new("Course.HoursOutOfRange", "Theory and practice hours must be between 0 and 1000.", ErrorType.Validation);

        /// <summary>Both theory and practice hours are zero.</summary>
        public static readonly Error NoHours = new("Course.NoHours", "A course must have theory or practice hours.", ErrorType.Validation);

        /// <summary>The description exceeds the maximum allowed length.</summary>
        public static readonly Error DescriptionTooLong = new("Course.DescriptionTooLong", "Description exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The topic does not belong to the course.</summary>
        public static readonly Error TopicNotFound = new("Course.TopicNotFound", "Topic was not found in the course.", ErrorType.NotFound);

        /// <summary>The target position is outside 1..number of topics.</summary>
        public static readonly Error TopicPositionOutOfRange = new("Course.TopicPositionOutOfRange", "Topic position is out of range.", ErrorType.Validation);

        /// <summary>Another topic of the course has the same title, ignoring letter case.</summary>
        public static readonly Error DuplicateTopicTitle = new("Course.DuplicateTopicTitle", "The course already has a topic with this title.", ErrorType.Conflict);

        /// <summary>The course is already active, so activating it again is not a valid transition.</summary>
        public static readonly Error AlreadyActive = new("Course.AlreadyActive", "Course is already active.", ErrorType.Conflict);

        /// <summary>The course is already inactive, so deactivating it again is not a valid transition.</summary>
        public static readonly Error AlreadyInactive = new("Course.AlreadyInactive", "Course is already inactive.", ErrorType.Conflict);

        /// <summary>The operation modifies an inactive course, which is not allowed.</summary>
        public static readonly Error CannotModifyInactive = new("Course.CannotModifyInactive", "An inactive course cannot be modified. Reactivate the course first.", ErrorType.Conflict);

        /// <summary>The theory price is in another currency, not positive, or not below the price.</summary>
        public static readonly Error TheoryPriceOutOfRange = new(
            "Course.TheoryPriceOutOfRange", "The theory price must be in the course currency, greater than zero and less than the course price.", ErrorType.Validation);

        /// <summary>The course has no topics or no theory hours to split.</summary>
        public static readonly Error NothingToSplit = new(
            "Course.NothingToSplit", "The course has no topics or no theory hours to split.", ErrorType.Conflict);
    }

    /// <summary>Errors related to <see cref="Entities.CourseTopic"/>.</summary>
    public static class CourseTopic
    {
        /// <summary>The topic title is null, empty, or whitespace.</summary>
        public static readonly Error TitleEmpty = new("CourseTopic.TitleEmpty", "Topic title cannot be empty.", ErrorType.Validation);

        /// <summary>The topic title exceeds the maximum allowed length.</summary>
        public static readonly Error TitleTooLong = new("CourseTopic.TitleTooLong", "Topic title exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The topic description exceeds the maximum allowed length.</summary>
        public static readonly Error DescriptionTooLong = new("CourseTopic.DescriptionTooLong", "Topic description exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The academic hours of a topic must be from 0 to 200.</summary>
        public static readonly Error AcademicHoursOutOfRange = new(
            "CourseTopic.AcademicHoursOutOfRange", "The academic hours of a topic must be from 0 to 200.", ErrorType.Validation);

        /// <summary>The topics of the test must be distinct and at most 20.</summary>
        public static readonly Error TestTopicsNotValid = new(
            "CourseTopic.TestTopicsNotValid", "The topics of the test must be distinct and at most 20.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="ValueObjects.Currency"/> validation.</summary>
    public static class Currency
    {
        /// <summary>The currency code is null, empty, or whitespace.</summary>
        public static readonly Error Empty = new("Currency.Empty", "Currency code cannot be empty.", ErrorType.Validation);

        /// <summary>The currency code is not three Latin letters.</summary>
        public static readonly Error InvalidFormat = new("Currency.InvalidFormat", "Currency code must be a three-letter ISO 4217 code, e.g. RUB.", ErrorType.Validation);

        /// <summary>The currency code is well formed but not in the list of supported currencies.</summary>
        public static readonly Error NotSupported = new("Currency.NotSupported", "Currency is not supported.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Discount"/> aggregate.</summary>
    public static class Discount
    {
        /// <summary>The name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new("Discount.NameEmpty", "Discount name cannot be empty.", ErrorType.Validation);

        /// <summary>The name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new(
            "Discount.NameTooLong", "Discount name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The description exceeds the maximum allowed length.</summary>
        public static readonly Error DescriptionTooLong = new(
            "Discount.DescriptionTooLong", "Discount description exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The kind is not a defined <see cref="Enums.DiscountKind"/> value.</summary>
        public static readonly Error KindNotDefined = new("Discount.KindNotDefined", "Discount kind is not valid.", ErrorType.Validation);

        /// <summary>The scope is not a defined <see cref="Enums.DiscountScope"/> value.</summary>
        public static readonly Error ScopeNotDefined = new(
            "Discount.ScopeNotDefined", "What the discount applies to is not valid.", ErrorType.Validation);

        /// <summary>The percent is out of range or has more than two decimals.</summary>
        public static readonly Error PercentOutOfRange = new(
            "Discount.PercentOutOfRange", "A discount percent must be greater than 0 and less than 100, with at most two decimals.", ErrorType.Validation);

        /// <summary>The amount is zero or negative.</summary>
        public static readonly Error AmountNotPositive = new(
            "Discount.AmountNotPositive", "A discount amount must be greater than zero.", ErrorType.Validation);

        /// <summary>The discount is hidden.</summary>
        public static readonly Error Hidden = new("Discount.Hidden", "The discount is hidden and cannot be given.", ErrorType.Conflict);

        /// <summary>The discount is past its last day.</summary>
        public static readonly Error Expired = new("Discount.Expired", "The discount has expired.", ErrorType.Conflict);

        /// <summary>The discount amount is in another currency.</summary>
        public static readonly Error CurrencyMismatch = new(
            "Discount.CurrencyMismatch", "The discount is in another currency than the contract.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Document"/> aggregate.</summary>
    public static class Document
    {
        /// <summary>The file name is null, empty, or whitespace.</summary>
        public static readonly Error FileNameEmpty = new("Document.FileNameEmpty", "File name cannot be empty.", ErrorType.Validation);

        /// <summary>The file name exceeds the maximum allowed length.</summary>
        public static readonly Error FileNameTooLong = new("Document.FileNameTooLong", "File name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The file name contains a path or control characters.</summary>
        public static readonly Error FileNameInvalid = new("Document.FileNameInvalid", "File name must not contain a path or control characters.", ErrorType.Validation);

        /// <summary>The file extension is not in the list of allowed formats.</summary>
        public static readonly Error FormatNotAllowed = new("Document.FormatNotAllowed", "This file format is not allowed.", ErrorType.Validation);

        /// <summary>The declared content type does not match the file extension.</summary>
        public static readonly Error ContentTypeMismatch = new("Document.ContentTypeMismatch", "The file type does not match its extension.", ErrorType.Validation);

        /// <summary>The file is empty or larger than 20 MB.</summary>
        public static readonly Error SizeOutOfRange = new("Document.SizeOutOfRange", "File size must be between 1 byte and 20 MB.", ErrorType.Validation);

        /// <summary>The storage key is null, empty, or whitespace.</summary>
        public static readonly Error StorageKeyEmpty = new("Document.StorageKeyEmpty", "Storage key cannot be empty.", ErrorType.Validation);

        /// <summary>The storage key exceeds the maximum allowed length.</summary>
        public static readonly Error StorageKeyTooLong = new("Document.StorageKeyTooLong", "Storage key exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The description exceeds the maximum allowed length.</summary>
        public static readonly Error DescriptionTooLong = new("Document.DescriptionTooLong", "Description exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The uploader identifier is an empty GUID.</summary>
        public static readonly Error UploadedByUserIdEmpty = new("Document.UploadedByUserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>Deletion of the document was already requested.</summary>
        public static readonly Error AlreadyDeleted = new("Document.AlreadyDeleted", "The document is already deleted.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.DrivingSlot"/> aggregate.</summary>
    public static class DrivingSlot
    {
        /// <summary>The instructor identifier is an empty GUID.</summary>
        public static readonly Error InstructorIdEmpty = new("DrivingSlot.InstructorIdEmpty", "Instructor ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The vehicle is out of service.</summary>
        public static readonly Error VehicleInactive = new("DrivingSlot.VehicleInactive", "An inactive vehicle cannot be used for a slot.", ErrorType.Conflict);

        /// <summary>The place is no longer used.</summary>
        public static readonly Error PlaceInactive = new("DrivingSlot.PlaceInactive", "An inactive place cannot be used for a slot.", ErrorType.Conflict);

        /// <summary>The slot would start at or before the current time.</summary>
        public static readonly Error StartInPast = new("DrivingSlot.StartInPast", "A slot must start in the future.", ErrorType.Validation);

        /// <summary>The slot is longer than the maximum duration.</summary>
        public static readonly Error DurationTooLong = new("DrivingSlot.DurationTooLong", "A slot cannot be longer than 4 hours.", ErrorType.Validation);

        /// <summary>The slot is booked, completed or withdrawn.</summary>
        public static readonly Error NotAvailable = new("DrivingSlot.NotAvailable", "The slot is not available for booking.", ErrorType.Conflict);

        /// <summary>The lesson has already started.</summary>
        public static readonly Error AlreadyStarted = new("DrivingSlot.AlreadyStarted", "The lesson has already started.", ErrorType.Conflict);

        /// <summary>The lesson outcome can be recorded only once the lesson has started.</summary>
        public static readonly Error NotStarted = new("DrivingSlot.NotStarted", "The lesson has not started yet.", ErrorType.Conflict);

        /// <summary>Only an active contract can book a slot.</summary>
        public static readonly Error ContractNotActive = new("DrivingSlot.ContractNotActive", "Only an active contract can book a lesson.", ErrorType.Conflict);

        /// <summary>The contract's licence category differs from the vehicle's.</summary>
        public static readonly Error CategoryMismatch = new("DrivingSlot.CategoryMismatch", "The vehicle is for a different licence category than the contract.", ErrorType.Conflict);

        /// <summary>The slot has no active booking.</summary>
        public static readonly Error NotBooked = new("DrivingSlot.NotBooked", "The slot has no active booking.", ErrorType.Conflict);

        /// <summary>The slot is completed or already withdrawn.</summary>
        public static readonly Error NotOpen = new("DrivingSlot.NotOpen", "Only an available or booked slot can be withdrawn.", ErrorType.Conflict);

        /// <summary>The slot was not closed for the time its vehicle cannot be used.</summary>
        public static readonly Error NotPaused = new("DrivingSlot.NotPaused", "The slot is not paused.", ErrorType.Conflict);

        /// <summary>The contract passed in is not the contract of the active booking.</summary>
        public static readonly Error ContractMismatch = new("DrivingSlot.ContractMismatch", "The contract does not belong to the booking.", ErrorType.Validation);

        /// <summary>The identifier of the user making the change was provided but is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new("DrivingSlot.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>No reason was given for the cancellation.</summary>
        public static readonly Error ReasonEmpty = new("DrivingSlot.ReasonEmpty", "A reason is required.", ErrorType.Validation);

        /// <summary>The reason exceeds the maximum allowed length.</summary>
        public static readonly Error ReasonTooLong = new("DrivingSlot.ReasonTooLong", "Reason exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The same skill is graded more than once.</summary>
        public static readonly Error DuplicateSkillGrade = new("DrivingSlot.DuplicateSkillGrade", "Each skill can be graded only once.", ErrorType.Validation);

        /// <summary>The instructor note exceeds the maximum allowed length.</summary>
        public static readonly Error NoteTooLong = new("DrivingSlot.NoteTooLong", "Note exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>Only a completed lesson can be rated.</summary>
        public static readonly Error LessonNotCompleted = new("DrivingSlot.LessonNotCompleted", "Only a completed lesson can be rated.", ErrorType.Conflict);

        /// <summary>The student has already rated the lesson.</summary>
        public static readonly Error AlreadyRated = new("DrivingSlot.AlreadyRated", "The lesson has already been rated.", ErrorType.Conflict);

        /// <summary>The rating is outside 1..5.</summary>
        public static readonly Error RatingOutOfRange = new("DrivingSlot.RatingOutOfRange", "Rating must be between 1 and 5.", ErrorType.Validation);

        /// <summary>The rating comment exceeds the maximum allowed length.</summary>
        public static readonly Error RatingCommentTooLong = new("DrivingSlot.RatingCommentTooLong", "Comment exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The vehicle's gearbox differs from the one the contract trains on.</summary>
        public static readonly Error TransmissionMismatch = new("DrivingSlot.TransmissionMismatch", "The vehicle has a different transmission than the contract.", ErrorType.Conflict);

        /// <summary>The place in the instructor's own words is too long.</summary>
        public static readonly Error PlaceTextTooLong = new(
            "DrivingSlot.PlaceTextTooLong", "The place exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The window is held for a student from the waiting list.</summary>
        public static readonly Error HeldForAnother = new(
            "DrivingSlot.HeldForAnother", "The window is held for another student from the waiting list.", ErrorType.Conflict);

        /// <summary>The comment to the student is too long.</summary>
        public static readonly Error BookingCommentTooLong = new(
            "DrivingSlot.BookingCommentTooLong", "Comment exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The odometer reading is below zero or too high.</summary>
        public static readonly Error OdometerOutOfRange = new(
            "DrivingSlot.OdometerOutOfRange", "The odometer reading is not valid.", ErrorType.Validation);

        /// <summary>The missed lesson cost nothing, or it was taken back before.</summary>
        public static readonly Error NothingToForgive = new(
            "DrivingSlot.NothingToForgive", "Nothing was written off or charged for this lesson, or it has been returned already.", ErrorType.Conflict);

        /// <summary>The window is later than booking is open for.</summary>
        public static readonly Error BookingNotOpenYet = new(
            "DrivingSlot.BookingNotOpenYet", "Booking is not open that far ahead yet.", ErrorType.Conflict);

        /// <summary>The student has as many lessons ahead as allowed.</summary>
        public static readonly Error TooManyActiveBookings = new(
            "DrivingSlot.TooManyActiveBookings", "You already have as many lessons ahead as the school allows. Book the next one after a lesson.", ErrorType.Conflict);

        /// <summary>The student would drive too many hours in a day.</summary>
        public static readonly Error DayLimitReached = new(
            "DrivingSlot.DayLimitReached", "That would be more driving hours in a day than the school allows.", ErrorType.Conflict);

        /// <summary>The student would drive too many hours in a week.</summary>
        public static readonly Error WeekLimitReached = new(
            "DrivingSlot.WeekLimitReached", "That would be more driving hours in a week than the school allows.", ErrorType.Conflict);

        /// <summary>The contract has too few driving hours left.</summary>
        public static readonly Error NoHoursLeft = new(
            "DrivingSlot.NoHoursLeft", "The contract has not enough driving hours left. Extra hours can be bought at the school.", ErrorType.Conflict);

        /// <summary>The payments do not cover the hours yet.</summary>
        public static readonly Error HoursNotPaid = new(
            "DrivingSlot.HoursNotPaid", "Only paid hours can be booked. Pay the next part to book the lesson.", ErrorType.Conflict);

        /// <summary>A payment is overdue.</summary>
        public static readonly Error OverdueDebt = new(
            "DrivingSlot.OverdueDebt", "Booking is closed until the overdue payment is made.", ErrorType.Conflict);

        /// <summary>Only the own instructor may be booked, and none is chosen.</summary>
        public static readonly Error OwnInstructorNotChosen = new(
            "DrivingSlot.OwnInstructorNotChosen", "Choose your instructor first.", ErrorType.Conflict);

        /// <summary>The window is of another instructor, which the school does not allow.</summary>
        public static readonly Error OwnInstructorOnly = new(
            "DrivingSlot.OwnInstructorOnly", "The school lets you book only with your own instructor.", ErrorType.Conflict);

        /// <summary>Another instructor is allowed only when the own one has no windows.</summary>
        public static readonly Error OwnInstructorHasWindows = new(
            "DrivingSlot.OwnInstructorHasWindows", "Your own instructor has free windows in the coming days. Book with them.", ErrorType.Conflict);
    }

    /// <summary>Errors related to <see cref="ValueObjects.Email"/> validation.</summary>
    public static class Email
    {
        /// <summary>The email address is null, empty, or whitespace.</summary>
        public static readonly Error Empty = new("Email.Empty", "Email address cannot be empty.", ErrorType.Validation);

        /// <summary>The email address exceeds the maximum allowed length.</summary>
        public static readonly Error TooLong = new("Email.TooLong", "Email address exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The email address does not match the expected structure.</summary>
        public static readonly Error InvalidFormat = new("Email.InvalidFormat", "Email address is not in a valid format.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="ValueObjects.EntityReference"/> validation.</summary>
    public static class EntityReference
    {
        /// <summary>The kind is not a defined <see cref="Enums.EntityKind"/> value.</summary>
        public static readonly Error KindNotDefined = new("EntityReference.KindNotDefined", "Object kind is not valid.", ErrorType.Validation);

        /// <summary>The identifier is an empty GUID.</summary>
        public static readonly Error IdEmpty = new("EntityReference.IdEmpty", "Object ID cannot be an empty GUID.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Exam"/> aggregate.</summary>
    public static class Exam
    {
        /// <summary>The study group is inactive.</summary>
        public static readonly Error GroupInactive = new("Exam.GroupInactive", "An exam cannot be scheduled for an inactive group.", ErrorType.Conflict);

        /// <summary>The kind is not a defined <see cref="Enums.ExamKind"/> value.</summary>
        public static readonly Error KindNotDefined = new("Exam.KindNotDefined", "Exam kind is not valid.", ErrorType.Validation);

        /// <summary>A theory exam was scheduled without a test template.</summary>
        public static readonly Error TemplateRequired = new("Exam.TemplateRequired", "A theory exam requires a test template.", ErrorType.Validation);

        /// <summary>A practical exam was given a test template.</summary>
        public static readonly Error TemplateNotAllowed = new("Exam.TemplateNotAllowed", "A practical exam does not use a test template.", ErrorType.Validation);

        /// <summary>The test template is no longer used.</summary>
        public static readonly Error TemplateInactive = new("Exam.TemplateInactive", "An inactive test template cannot be used for an exam.", ErrorType.Conflict);

        /// <summary>The template is for another licence category than the group.</summary>
        public static readonly Error TemplateCategoryMismatch = new("Exam.TemplateCategoryMismatch", "The test template is for a different licence category than the group.", ErrorType.Conflict);

        /// <summary>The exam would start at or before the current time.</summary>
        public static readonly Error ScheduledInPast = new("Exam.ScheduledInPast", "An exam must be scheduled in the future.", ErrorType.Validation);

        /// <summary>The duration is outside the allowed range.</summary>
        public static readonly Error DurationOutOfRange = new("Exam.DurationOutOfRange", "An exam must last from 10 minutes to 10 hours.", ErrorType.Validation);

        /// <summary>The exam is cancelled.</summary>
        public static readonly Error NotScheduled = new("Exam.NotScheduled", "The exam is cancelled.", ErrorType.Conflict);

        /// <summary>The exam already has results, so it took place.</summary>
        public static readonly Error HasResults = new("Exam.HasResults", "An exam with results cannot be moved or cancelled.", ErrorType.Conflict);

        /// <summary>No reason was given for the cancellation.</summary>
        public static readonly Error CancellationReasonEmpty = new("Exam.CancellationReasonEmpty", "A reason is required to cancel an exam.", ErrorType.Validation);

        /// <summary>The cancellation reason exceeds the maximum allowed length.</summary>
        public static readonly Error CancellationReasonTooLong = new("Exam.CancellationReasonTooLong", "Cancellation reason exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The result does not match the kind of the exam.</summary>
        public static readonly Error WrongKind = new("Exam.WrongKind", "This kind of result cannot be recorded for this exam.", ErrorType.Conflict);

        /// <summary>The test attempt was not started for this exam.</summary>
        public static readonly Error SessionNotForExam = new("Exam.SessionNotForExam", "The test attempt does not belong to this exam.", ErrorType.Validation);

        /// <summary>The test attempt is still in progress.</summary>
        public static readonly Error SessionNotFinished = new("Exam.SessionNotFinished", "The test attempt is not finished yet.", ErrorType.Conflict);

        /// <summary>Results can be recorded only once the exam has started.</summary>
        public static readonly Error NotStarted = new("Exam.NotStarted", "The exam has not started yet.", ErrorType.Conflict);

        /// <summary>The group passed in is not the exam's group.</summary>
        public static readonly Error GroupMismatch = new("Exam.GroupMismatch", "The group does not belong to the exam.", ErrorType.Validation);

        /// <summary>The contract is not a current member of the exam's group.</summary>
        public static readonly Error NotGroupMember = new("Exam.NotGroupMember", "The student is not a member of the group.", ErrorType.Conflict);

        /// <summary>The student already has a result; correct it instead.</summary>
        public static readonly Error AlreadyRecorded = new("Exam.AlreadyRecorded", "The student already has a result for this exam.", ErrorType.Conflict);

        /// <summary>The student has no result to correct.</summary>
        public static readonly Error ResultNotFound = new("Exam.ResultNotFound", "The student has no result for this exam.", ErrorType.NotFound);

        /// <summary>The score is negative or above the maximum.</summary>
        public static readonly Error ScoreOutOfRange = new("Exam.ScoreOutOfRange", "Score must be between 0 and 1000.", ErrorType.Validation);

        /// <summary>The comment exceeds the maximum allowed length.</summary>
        public static readonly Error CommentTooLong = new("Exam.CommentTooLong", "Comment exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The identifier of the user entering the result is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new("Exam.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="ValueObjects.FullName"/> validation.</summary>
    public static class FullName
    {
        /// <summary>The last name is null, empty, or whitespace.</summary>
        public static readonly Error LastNameEmpty = new("FullName.LastNameEmpty", "Last name cannot be empty.", ErrorType.Validation);

        /// <summary>The last name exceeds the maximum allowed length.</summary>
        public static readonly Error LastNameTooLong = new("FullName.LastNameTooLong", "Last name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The first name is null, empty, or whitespace.</summary>
        public static readonly Error FirstNameEmpty = new("FullName.FirstNameEmpty", "First name cannot be empty.", ErrorType.Validation);

        /// <summary>The first name exceeds the maximum allowed length.</summary>
        public static readonly Error FirstNameTooLong = new("FullName.FirstNameTooLong", "First name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The middle name exceeds the maximum allowed length.</summary>
        public static readonly Error MiddleNameTooLong = new("FullName.MiddleNameTooLong", "Middle name exceeds the maximum allowed length.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="ValueObjects.IdentityDocument"/> value object.</summary>
    public static class IdentityDocument
    {
        /// <summary>The kind is not a defined <see cref="Enums.IdentityDocumentKind"/> value.</summary>
        public static readonly Error KindNotDefined = new(
            "IdentityDocument.KindNotDefined", "Document kind is not valid.", ErrorType.Validation);

        /// <summary>The number is null, empty, or whitespace.</summary>
        public static readonly Error NumberEmpty = new(
            "IdentityDocument.NumberEmpty", "Document number cannot be empty.", ErrorType.Validation);

        /// <summary>The number exceeds the maximum allowed length.</summary>
        public static readonly Error NumberTooLong = new(
            "IdentityDocument.NumberTooLong", "Document number exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The issuing authority exceeds the maximum allowed length.</summary>
        public static readonly Error IssuedByTooLong = new(
            "IdentityDocument.IssuedByTooLong", "Issuing authority exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The division code exceeds the maximum allowed length.</summary>
        public static readonly Error DivisionCodeTooLong = new(
            "IdentityDocument.DivisionCodeTooLong", "Division code exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The date of issue is after today.</summary>
        public static readonly Error IssuedInFuture = new(
            "IdentityDocument.IssuedInFuture", "The date of issue cannot be in the future.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Lead"/> aggregate.</summary>
    public static class Lead
    {
        /// <summary>The contact name is null, empty, or whitespace.</summary>
        public static readonly Error ContactNameEmpty = new("Lead.ContactNameEmpty", "Contact name cannot be empty.", ErrorType.Validation);

        /// <summary>The contact name exceeds the maximum allowed length.</summary>
        public static readonly Error ContactNameTooLong = new("Lead.ContactNameTooLong", "Contact name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>Neither a phone number nor an email address was given.</summary>
        public static readonly Error ContactRequired = new("Lead.ContactRequired", "A phone number or an email address is required.", ErrorType.Validation);

        /// <summary>The source is an item of another list than the lead sources.</summary>
        public static readonly Error SourceNotLeadSource = new("Lead.SourceNotLeadSource", "The source is not a lead source of the school.", ErrorType.Validation);

        /// <summary>The source is hidden, so it is not offered for new leads.</summary>
        public static readonly Error SourceHidden = new("Lead.SourceHidden", "This source is no longer offered for new leads.", ErrorType.Validation);

        /// <summary>The desired category is not a defined <see cref="Enums.LicenseCategory"/> value.</summary>
        public static readonly Error CategoryNotDefined = new("Lead.CategoryNotDefined", "Desired category is not a valid licence category.", ErrorType.Validation);

        /// <summary>The comment exceeds the maximum allowed length.</summary>
        public static readonly Error CommentTooLong = new("Lead.CommentTooLong", "Comment exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The branch identifier was provided but is an empty GUID.</summary>
        public static readonly Error BranchIdEmpty = new("Lead.BranchIdEmpty", "Branch ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The manager identifier is an empty GUID.</summary>
        public static readonly Error ManagerIdEmpty = new("Lead.ManagerIdEmpty", "Manager ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The contract identifier is an empty GUID.</summary>
        public static readonly Error ContractIdEmpty = new("Lead.ContractIdEmpty", "Contract ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The identifier of the user making the change was provided but is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new("Lead.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The reason for losing the lead is an item of another list than the lost reasons.</summary>
        public static readonly Error LostReasonNotInList = new("Lead.LostReasonNotInList", "The reason is not a lost reason of the school.", ErrorType.Validation);

        /// <summary>The reason for losing the lead is hidden, so it is not offered any more.</summary>
        public static readonly Error LostReasonHidden = new("Lead.LostReasonHidden", "This reason is no longer offered.", ErrorType.Validation);

        /// <summary>The comment on why the lead was lost exceeds the maximum allowed length.</summary>
        public static readonly Error LostCommentTooLong = new("Lead.LostCommentTooLong", "The comment exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The manager is already responsible for the lead.</summary>
        public static readonly Error ManagerAlreadyAssigned = new("Lead.ManagerAlreadyAssigned", "This manager is already assigned to the lead.", ErrorType.Conflict);

        /// <summary>The operation requires a new or in-progress lead.</summary>
        public static readonly Error NotOpen = new("Lead.NotOpen", "Only a new or in-progress lead can be changed.", ErrorType.Conflict);

        /// <summary>Work can be started only on a new lead.</summary>
        public static readonly Error NotNew = new("Lead.NotNew", "Only a new lead can be taken into work.", ErrorType.Conflict);

        /// <summary>Only a lost lead can be reopened.</summary>
        public static readonly Error NotLost = new("Lead.NotLost", "Only a lost lead can be reopened.", ErrorType.Conflict);

        /// <summary>The next contact is too far in the past or in the future.</summary>
        public static readonly Error NextContactOutOfRange = new("Lead.NextContactOutOfRange", "The next contact must be within a year from now.", ErrorType.Validation);

        /// <summary>The note on the next contact exceeds the maximum allowed length.</summary>
        public static readonly Error NextContactNoteTooLong = new("Lead.NextContactNoteTooLong", "The note on the next contact exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>No next contact is planned.</summary>
        public static readonly Error NoNextContact = new("Lead.NoNextContact", "No next contact is planned for this lead.", ErrorType.Conflict);
    }

    /// <summary>Errors related to <see cref="Entities.LeadNote"/>.</summary>
    public static class LeadNote
    {
        /// <summary>The note text is null, empty, or whitespace.</summary>
        public static readonly Error TextEmpty = new("LeadNote.TextEmpty", "Note text cannot be empty.", ErrorType.Validation);

        /// <summary>The note text exceeds the maximum allowed length.</summary>
        public static readonly Error TextTooLong = new("LeadNote.TextTooLong", "Note text exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The author identifier is an empty GUID.</summary>
        public static readonly Error AuthorIdEmpty = new("LeadNote.AuthorIdEmpty", "Author ID cannot be an empty GUID.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="Entities.LessonAttendance"/>.</summary>
    public static class LessonAttendance
    {
        /// <summary>The comment exceeds the maximum allowed length.</summary>
        public static readonly Error CommentTooLong = new("LessonAttendance.CommentTooLong", "Comment exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The identifier of the user making the mark is an empty GUID.</summary>
        public static readonly Error MarkedByUserIdEmpty = new("LessonAttendance.MarkedByUserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.ListItem"/> aggregate.</summary>
    public static class ListItem
    {
        /// <summary>The list is not a defined <see cref="Enums.SchoolList"/> value.</summary>
        public static readonly Error ListNotDefined = new("ListItem.ListNotDefined", "List is not a valid school list.", ErrorType.Validation);

        /// <summary>The name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new("ListItem.NameEmpty", "Name cannot be empty.", ErrorType.Validation);

        /// <summary>The name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new("ListItem.NameTooLong", "Name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The item is needed by the system and cannot be hidden or deleted.</summary>
        public static readonly Error SystemItem = new("ListItem.SystemItem", "This item is needed by the system and cannot be hidden or deleted.", ErrorType.Conflict);
    }

    /// <summary>Errors related to <see cref="ValueObjects.LicensePlate"/> validation.</summary>
    public static class LicensePlate
    {
        /// <summary>The plate is null, empty, or whitespace.</summary>
        public static readonly Error Empty = new("LicensePlate.Empty", "Licence plate cannot be empty.", ErrorType.Validation);

        /// <summary>The plate is not 2 to 15 letters and digits after removing spaces and hyphens.</summary>
        public static readonly Error InvalidFormat = new("LicensePlate.InvalidFormat", "Licence plate must consist of 2 to 15 letters and digits.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="ValueObjects.MedicalCertificate"/> validation.</summary>
    public static class MedicalCertificate
    {
        /// <summary>The number is null, empty, or whitespace.</summary>
        public static readonly Error NumberEmpty = new(
            "MedicalCertificate.NumberEmpty", "The certificate number is required.", ErrorType.Validation);

        /// <summary>The number exceeds the maximum allowed length.</summary>
        public static readonly Error NumberTooLong = new(
            "MedicalCertificate.NumberTooLong", "The certificate number exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The categories exceed the maximum allowed length.</summary>
        public static readonly Error CategoriesTooLong = new(
            "MedicalCertificate.CategoriesTooLong", "The categories exceed the maximum allowed length.", ErrorType.Validation);

        /// <summary>The day of issue is after the current day.</summary>
        public static readonly Error IssuedInFuture = new(
            "MedicalCertificate.IssuedInFuture", "The date of issue cannot be in the future.", ErrorType.Validation);

        /// <summary>The last valid day is not after the day of issue or too far after it.</summary>
        public static readonly Error ValidityOutOfRange = new(
            "MedicalCertificate.ValidityOutOfRange", "The certificate must end after the day of issue and within 10 years.", ErrorType.Validation);

        /// <summary>The identifier of the scan is an empty GUID.</summary>
        public static readonly Error DocumentIdEmpty = new(
            "MedicalCertificate.DocumentIdEmpty", "Document ID cannot be an empty GUID.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="ValueObjects.Money"/> validation.</summary>
    public static class Money
    {
        /// <summary>The amount has more decimal places than its currency allows.</summary>
        public static readonly Error TooManyDecimalPlaces = new("Money.TooManyDecimalPlaces", "Amount has more decimal places than the currency allows.", ErrorType.Validation);

        /// <summary>The absolute amount exceeds the maximum.</summary>
        public static readonly Error TooLarge = new("Money.TooLarge", "Amount exceeds the maximum allowed value.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Notification"/> aggregate.</summary>
    public static class Notification
    {
        /// <summary>The recipient identifier is an empty GUID.</summary>
        public static readonly Error RecipientIdEmpty = new("Notification.RecipientIdEmpty", "Recipient ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The type is not a defined <see cref="Enums.NotificationType"/> value.</summary>
        public static readonly Error TypeNotDefined = new("Notification.TypeNotDefined", "Notification type is not valid.", ErrorType.Validation);

        /// <summary>The title is null, empty, or whitespace.</summary>
        public static readonly Error TitleEmpty = new("Notification.TitleEmpty", "Notification title cannot be empty.", ErrorType.Validation);

        /// <summary>The title exceeds the maximum allowed length.</summary>
        public static readonly Error TitleTooLong = new("Notification.TitleTooLong", "Notification title exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The body exceeds the maximum allowed length.</summary>
        public static readonly Error BodyTooLong = new("Notification.BodyTooLong", "Notification body exceeds the maximum allowed length.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Payment"/> aggregate.</summary>
    public static class Payment
    {
        /// <summary>The identifier the client chose for the payment is empty.</summary>
        public static readonly Error IdEmpty = new("Payment.IdEmpty", "Payment identifier cannot be empty.", ErrorType.Validation);

        /// <summary>The amount is not in the currency of the contract.</summary>
        public static readonly Error CurrencyMismatch = new("Payment.CurrencyMismatch", "Payment must be in the currency of the contract.", ErrorType.Validation);

        /// <summary>The amount is zero or negative.</summary>
        public static readonly Error AmountNotPositive = new("Payment.AmountNotPositive", "Payment amount must be greater than zero.", ErrorType.Validation);

        /// <summary>The method is not a defined <see cref="Enums.PaymentMethod"/> value.</summary>
        public static readonly Error MethodNotDefined = new("Payment.MethodNotDefined", "Payment method is not valid.", ErrorType.Validation);

        /// <summary>The purpose is null, empty, or whitespace.</summary>
        public static readonly Error PurposeEmpty = new("Payment.PurposeEmpty", "Payment purpose cannot be empty.", ErrorType.Validation);

        /// <summary>The purpose exceeds the maximum allowed length.</summary>
        public static readonly Error PurposeTooLong = new("Payment.PurposeTooLong", "Payment purpose exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The external reference is null, empty, or whitespace.</summary>
        public static readonly Error ExternalReferenceEmpty = new("Payment.ExternalReferenceEmpty", "External reference cannot be empty.", ErrorType.Validation);

        /// <summary>The external reference exceeds the maximum allowed length.</summary>
        public static readonly Error ExternalReferenceTooLong = new("Payment.ExternalReferenceTooLong", "External reference exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The identifier of the user recording the payment was provided but is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new("Payment.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>No reason was given for the refund or cancellation.</summary>
        public static readonly Error ReasonEmpty = new("Payment.ReasonEmpty", "A reason is required.", ErrorType.Validation);

        /// <summary>The reason exceeds the maximum allowed length.</summary>
        public static readonly Error ReasonTooLong = new("Payment.ReasonTooLong", "Reason exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The contract passed in is not the contract of the payment.</summary>
        public static readonly Error ContractMismatch = new("Payment.ContractMismatch", "The payment belongs to a different contract.", ErrorType.Validation);

        /// <summary>The operation requires a registered, not yet confirmed payment.</summary>
        public static readonly Error NotRegistered = new("Payment.NotRegistered", "Only a registered payment can be confirmed, cancelled or updated.", ErrorType.Conflict);

        /// <summary>Only a confirmed payment can be refunded.</summary>
        public static readonly Error NotConfirmed = new("Payment.NotConfirmed", "Only a confirmed payment can be refunded.", ErrorType.Conflict);

        /// <summary>The payment was cancelled.</summary>
        public static readonly Error Cancelled = new("Payment.Cancelled", "The payment was cancelled.", ErrorType.Conflict);

        /// <summary>The operation needs an online payment.</summary>
        public static readonly Error NotOnline = new("Payment.NotOnline", "The payment was not made online.", ErrorType.Conflict);

        /// <summary>The payment service is not a defined <see cref="Enums.PaymentProvider"/> value.</summary>
        public static readonly Error ProviderNotDefined = new(
            "Payment.ProviderNotDefined", "Payment service is not valid.", ErrorType.Validation);

        /// <summary>The receipt number exceeds the maximum allowed length.</summary>
        public static readonly Error ReceiptNumberTooLong = new(
            "Payment.ReceiptNumberTooLong", "Receipt number exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The amount is more than what can still be returned from the payment.</summary>
        public static readonly Error RefundExceedsRefundable = new(
            "Payment.RefundExceedsRefundable", "The refund exceeds what can still be returned from the payment.", ErrorType.Validation);

        /// <summary>The receipt of full settlement was already sent.</summary>
        public static readonly Error SettlementReceiptSent = new(
            "Payment.SettlementReceiptSent", "The receipt of full settlement was already sent.", ErrorType.Conflict);

        /// <summary>The payment service sent no receipt of prepayment for the payment, so no receipt of settlement follows it.</summary>
        public static readonly Error NoServiceReceipt = new(
            "Payment.NoServiceReceipt", "The payment service sent no receipt of prepayment for this payment.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.PaymentGatewaySettings"/> aggregate.</summary>
    public static class PaymentGatewaySettings
    {
        /// <summary>The shop identifier is missing.</summary>
        public static readonly Error AccountIdEmpty = new(
            "PaymentGatewaySettings.AccountIdEmpty", "The shop identifier is required.", ErrorType.Validation);

        /// <summary>The shop identifier exceeds the maximum allowed length.</summary>
        public static readonly Error AccountIdTooLong = new(
            "PaymentGatewaySettings.AccountIdTooLong", "The shop identifier exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>A key is empty or too long.</summary>
        public static readonly Error KeyNotValid = new(
            "PaymentGatewaySettings.KeyNotValid", "The key is empty or too long.", ErrorType.Validation);

        /// <summary>Online payment is switched on before the connection was checked.</summary>
        public static readonly Error NotChecked = new(
            "PaymentGatewaySettings.NotChecked", "Check the connection to the payment service before switching online payment on.", ErrorType.Conflict);

        /// <summary>No payment service is set up.</summary>
        public static readonly Error NotConfigured = new(
            "PaymentGatewaySettings.NotConfigured", "No payment service is set up.", ErrorType.Conflict);

        /// <summary>The payment service is not a defined <see cref="Enums.PaymentProvider"/> value.</summary>
        public static readonly Error ProviderNotDefined = new(
            "PaymentGatewaySettings.ProviderNotDefined", "Payment service is not valid.", ErrorType.Validation);

        /// <summary>Receipts are switched on without the tax system or the VAT rate.</summary>
        public static readonly Error ReceiptDetailsMissing = new(
            "PaymentGatewaySettings.ReceiptDetailsMissing", "Receipts need the tax system and the VAT rate.", ErrorType.Validation);

        /// <summary>Receipts are asked of a service that does not send them.</summary>
        public static readonly Error ReceiptsNotSupported = new(
            "PaymentGatewaySettings.ReceiptsNotSupported", "This payment service does not send receipts.", ErrorType.Validation);

        /// <summary>No secret key was given for a new payment service.</summary>
        public static readonly Error SecretKeyRequired = new(
            "PaymentGatewaySettings.SecretKeyRequired", "The secret key is required.", ErrorType.Validation);

        /// <summary>The tax system is not a defined <see cref="Enums.TaxSystem"/> value.</summary>
        public static readonly Error TaxSystemNotDefined = new(
            "PaymentGatewaySettings.TaxSystemNotDefined", "Tax system is not valid.", ErrorType.Validation);

        /// <summary>The VAT rate is not a defined <see cref="Enums.VatRate"/> value.</summary>
        public static readonly Error VatRateNotDefined = new(
            "PaymentGatewaySettings.VatRateNotDefined", "VAT rate is not valid.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.PaymentRefund"/> aggregate.</summary>
    public static class PaymentRefund
    {
        /// <summary>The refund is no longer pending.</summary>
        public static readonly Error NotPending = new(
            "PaymentRefund.NotPending", "The refund is already completed or failed.", ErrorType.Conflict);

        /// <summary>An online refund was recorded by hand.</summary>
        public static readonly Error OnlineNeedsService = new(
            "PaymentRefund.OnlineNeedsService", "An online refund goes through the payment service.", ErrorType.Validation);

        /// <summary>The payment passed in is not the payment of the refund.</summary>
        public static readonly Error PaymentMismatch = new(
            "PaymentRefund.PaymentMismatch", "The refund belongs to a different payment.", ErrorType.Validation);

        /// <summary>The payment was not made online.</summary>
        public static readonly Error PaymentNotOnline = new(
            "PaymentRefund.PaymentNotOnline", "Only an online payment can be refunded through the payment service.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.PaymentScheduleTemplate"/> aggregate.</summary>
    public static class PaymentScheduleTemplate
    {
        /// <summary>The name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new(
            "PaymentScheduleTemplate.NameEmpty", "Template name cannot be empty.", ErrorType.Validation);

        /// <summary>The name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new(
            "PaymentScheduleTemplate.NameTooLong", "Template name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The kind is not a defined <see cref="Enums.ScheduleTemplateKind"/> value.</summary>
        public static readonly Error KindNotDefined = new(
            "PaymentScheduleTemplate.KindNotDefined", "Template kind is not valid.", ErrorType.Validation);

        /// <summary>The template has too few or too many parts.</summary>
        public static readonly Error PartCountOutOfRange = new(
            "PaymentScheduleTemplate.PartCountOutOfRange", "A template has from 1 to 60 parts.", ErrorType.Validation);

        /// <summary>The shares do not add up to 100 percent.</summary>
        public static readonly Error SharesNotWhole = new(
            "PaymentScheduleTemplate.SharesNotWhole", "The shares of the parts must add up to 100%.", ErrorType.Validation);

        /// <summary>The parts are not in order of their due dates.</summary>
        public static readonly Error PartsOutOfOrder = new(
            "PaymentScheduleTemplate.PartsOutOfOrder", "Each part must come later than the one before.", ErrorType.Validation);

        /// <summary>The share is out of range or has more than two decimals.</summary>
        public static readonly Error ShareOutOfRange = new(
            "PaymentScheduleTemplate.ShareOutOfRange", "A share must be greater than 0% and at most 100%, with at most two decimals.", ErrorType.Validation);

        /// <summary>The offset is out of range.</summary>
        public static readonly Error OffsetOutOfRange = new(
            "PaymentScheduleTemplate.OffsetOutOfRange", "A part comes at most 60 months and 365 days after the start.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.PushDevice"/> aggregate.</summary>
    public static class PushDevice
    {
        /// <summary>The user identifier is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new("PushDevice.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The installation identifier is empty.</summary>
        public static readonly Error InstallationIdEmpty =
            new("PushDevice.InstallationIdEmpty", "The installation of the application on the device is required.", ErrorType.Validation);

        /// <summary>
        /// The installation identifier is longer than <see cref="Entities.PushDevice.MaxInstallationIdLength"/> characters.
        /// </summary>
        public static readonly Error InstallationIdTooLong =
            new("PushDevice.InstallationIdTooLong", "The installation of the application on the device is too long.", ErrorType.Validation);

        /// <summary>The platform is not a <see cref="Enums.PushPlatform"/>.</summary>
        public static readonly Error PlatformNotDefined = new("PushDevice.PlatformNotDefined", "The push platform is not valid.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.PracticeRecord"/> aggregate.</summary>
    public static class PracticeRecord
    {
        /// <summary>The student identifier is an empty GUID.</summary>
        public static readonly Error StudentIdEmpty = new("PracticeRecord.StudentIdEmpty", "Student ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The question identifier is an empty GUID.</summary>
        public static readonly Error QuestionIdEmpty = new("PracticeRecord.QuestionIdEmpty", "Question ID cannot be an empty GUID.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="ValueObjects.PhoneNumber"/> validation.</summary>
    public static class PhoneNumber
    {
        /// <summary>The phone number is null, empty, or whitespace.</summary>
        public static readonly Error Empty = new("PhoneNumber.Empty", "Phone number cannot be empty.", ErrorType.Validation);

        /// <summary>The phone number is not in international E.164 format.</summary>
        public static readonly Error InvalidFormat = new("PhoneNumber.InvalidFormat", "Phone number must be in international E.164 format, e.g. +79991234567.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Question"/> aggregate.</summary>
    public static class Question
    {
        /// <summary>The question text is null, empty, or whitespace.</summary>
        public static readonly Error TextEmpty = new("Question.TextEmpty", "Question text cannot be empty.", ErrorType.Validation);

        /// <summary>The question text exceeds the maximum allowed length.</summary>
        public static readonly Error TextTooLong = new("Question.TextTooLong", "Question text exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The explanation exceeds the maximum allowed length.</summary>
        public static readonly Error ExplanationTooLong = new("Question.ExplanationTooLong", "Explanation exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The identifier of the image document is an empty GUID.</summary>
        public static readonly Error ImageDocumentIdEmpty = new("Question.ImageDocumentIdEmpty", "Image document ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The question has no illustration to remove.</summary>
        public static readonly Error ImageNotSet = new("Question.ImageNotSet", "The question has no image.", ErrorType.Conflict);

        /// <summary>The topic identifier is an empty GUID.</summary>
        public static readonly Error TopicIdEmpty = new("Question.TopicIdEmpty", "Topic ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>No licence category was given.</summary>
        public static readonly Error NoCategories = new("Question.NoCategories", "A question must apply to at least one licence category.", ErrorType.Validation);

        /// <summary>A category is not a defined <see cref="Enums.LicenseCategory"/> value.</summary>
        public static readonly Error CategoryNotDefined = new("Question.CategoryNotDefined", "Category is not a valid licence category.", ErrorType.Validation);

        /// <summary>The same category is listed more than once.</summary>
        public static readonly Error DuplicateCategory = new("Question.DuplicateCategory", "Each category can be listed only once.", ErrorType.Validation);

        /// <summary>The source is not a defined <see cref="Enums.QuestionSource"/> value.</summary>
        public static readonly Error SourceNotDefined = new("Question.SourceNotDefined", "Question source is not valid.", ErrorType.Validation);

        /// <summary>The external code exceeds the maximum allowed length.</summary>
        public static readonly Error ExternalCodeTooLong = new("Question.ExternalCodeTooLong", "External code exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>Fewer than two answer options were given.</summary>
        public static readonly Error TooFewOptions = new("Question.TooFewOptions", "A question must have at least 2 answer options.", ErrorType.Validation);

        /// <summary>More than six answer options were given.</summary>
        public static readonly Error TooManyOptions = new("Question.TooManyOptions", "A question can have at most 6 answer options.", ErrorType.Validation);

        /// <summary>The text of an answer option is null, empty, or whitespace.</summary>
        public static readonly Error OptionTextEmpty = new("Question.OptionTextEmpty", "Answer option text cannot be empty.", ErrorType.Validation);

        /// <summary>The text of an answer option exceeds the maximum allowed length.</summary>
        public static readonly Error OptionTextTooLong = new("Question.OptionTextTooLong", "Answer option text exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>Two answer options have the same text, ignoring letter case.</summary>
        public static readonly Error DuplicateOptionText = new("Question.DuplicateOptionText", "Answer options must have different texts.", ErrorType.Validation);

        /// <summary>None or several answer options are marked correct.</summary>
        public static readonly Error NotExactlyOneCorrectOption = new("Question.NotExactlyOneCorrectOption", "Exactly one answer option must be correct.", ErrorType.Validation);

        /// <summary>The question is already active, so activating it again is not a valid transition.</summary>
        public static readonly Error AlreadyActive = new("Question.AlreadyActive", "Question is already active.", ErrorType.Conflict);

        /// <summary>The question is already inactive, so deactivating it again is not a valid transition.</summary>
        public static readonly Error AlreadyInactive = new("Question.AlreadyInactive", "Question is already inactive.", ErrorType.Conflict);

        /// <summary>The operation modifies an inactive question, which is not allowed.</summary>
        public static readonly Error CannotModifyInactive = new("Question.CannotModifyInactive", "An inactive question cannot be modified. Reactivate it first.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.SignatureAgreement"/> aggregate.</summary>
    public static class SignatureAgreement
    {
        /// <summary>The text of the agreement is null, empty, or whitespace.</summary>
        public static readonly Error TextEmpty = new("SignatureAgreement.TextEmpty", "Agreement text cannot be empty.", ErrorType.Validation);

        /// <summary>The text of the agreement exceeds the maximum allowed length.</summary>
        public static readonly Error TextTooLong = new("SignatureAgreement.TextTooLong", "Agreement text exceeds the maximum allowed length.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.PrivacyPolicy"/> aggregate and the consents to it.</summary>
    public static class PrivacyPolicy
    {
        /// <summary>The text of the policy is null, empty, or whitespace.</summary>
        public static readonly Error TextEmpty = new("PrivacyPolicy.TextEmpty", "Privacy policy text cannot be empty.", ErrorType.Validation);

        /// <summary>The text of the policy exceeds the maximum allowed length.</summary>
        public static readonly Error TextTooLong = new("PrivacyPolicy.TextTooLong", "Privacy policy text exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>A consent names a version below the first one.</summary>
        public static readonly Error VersionOutOfRange = new("PrivacyPolicy.VersionOutOfRange", "Privacy policy version must be 1 or greater.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.RolePermission"/> entity.</summary>
    public static class RolePermission
    {
        /// <summary>The role is not a defined <see cref="Enums.UserRole"/> value.</summary>
        public static readonly Error RoleNotDefined = new("RolePermission.RoleNotDefined", "Role is not a valid user role.", ErrorType.Validation);

        /// <summary>The permission is not a defined <see cref="Enums.Permission"/> value.</summary>
        public static readonly Error PermissionNotDefined = new("RolePermission.PermissionNotDefined", "Permission is not a valid permission.", ErrorType.Validation);

        /// <summary>The permission does not apply to the role, or the role is the administrator, who holds every permission.</summary>
        public static readonly Error NotApplicable = new("RolePermission.NotApplicable", "This permission cannot be changed for this role.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.SchoolSettings"/> aggregate.</summary>
    public static class SchoolSettings
    {
        /// <summary>The name of the school is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new("SchoolSettings.NameEmpty", "School name cannot be empty.", ErrorType.Validation);

        /// <summary>The name of the school exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new("SchoolSettings.NameTooLong", "School name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The description of the school exceeds the maximum allowed length.</summary>
        public static readonly Error DescriptionTooLong = new("SchoolSettings.DescriptionTooLong", "School description exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The quality window is below 1 or above the number of grades a contract stores.</summary>
        public static readonly Error QualityWindowOutOfRange = new("SchoolSettings.QualityWindowOutOfRange", "Quality window must be between 1 and 50 lessons.", ErrorType.Validation);

        /// <summary>The low rating threshold is outside the range from 1 to 4.</summary>
        public static readonly Error LowRatingThresholdOutOfRange = new("SchoolSettings.LowRatingThresholdOutOfRange", "Low rating threshold must be between 1 and 4.", ErrorType.Validation);

        /// <summary>The student cancellation notice is negative or longer than 72 hours.</summary>
        public static readonly Error CancellationNoticeOutOfRange = new("SchoolSettings.CancellationNoticeOutOfRange", "Student cancellation notice must be between 0 and 72 hours.", ErrorType.Validation);

        /// <summary>More lesson reminders are configured than allowed.</summary>
        public static readonly Error TooManyReminders = new("SchoolSettings.TooManyReminders", "At most 3 lesson reminders are allowed.", ErrorType.Validation);

        /// <summary>A lesson reminder is closer than 15 minutes or further than 7 days before the lesson.</summary>
        public static readonly Error ReminderLeadTimeOutOfRange = new("SchoolSettings.ReminderLeadTimeOutOfRange", "Each lesson reminder must be between 15 minutes and 7 days before the lesson.", ErrorType.Validation);

        /// <summary>The same lesson reminder lead time is configured more than once.</summary>
        public static readonly Error DuplicateReminder = new("SchoolSettings.DuplicateReminder", "Lesson reminders must not repeat.", ErrorType.Validation);

        /// <summary>The time zone is empty.</summary>
        public static readonly Error TimeZoneEmpty = new("SchoolSettings.TimeZoneEmpty", "Time zone cannot be empty.", ErrorType.Validation);

        /// <summary>The time zone is not an IANA identifier known to the system.</summary>
        public static readonly Error TimeZoneUnknown = new("SchoolSettings.TimeZoneUnknown", "Time zone must be a known IANA identifier, e.g. Europe/Moscow.", ErrorType.Validation);

        /// <summary>No way of taking money is chosen.</summary>
        public static readonly Error NoPaymentMethods = new("SchoolSettings.NoPaymentMethods", "At least one payment method must be accepted.", ErrorType.Validation);

        /// <summary>A payment method is not a defined <see cref="Enums.PaymentMethod"/> value.</summary>
        public static readonly Error PaymentMethodNotDefined = new("SchoolSettings.PaymentMethodNotDefined", "Payment method is not valid.", ErrorType.Validation);

        /// <summary>A role that must sign in with a code is not a defined <see cref="Enums.UserRole"/> value.</summary>
        public static readonly Error TwoFactorRoleNotDefined = new("SchoolSettings.TwoFactorRoleNotDefined", "Role is not valid.", ErrorType.Validation);

        /// <summary>The sign-ins without a code left once one is required are fewer than 0 or more than 10.</summary>
        public static readonly Error GraceSignInsOutOfRange = new("SchoolSettings.GraceSignInsOutOfRange", "Sign-ins without a code must be between 0 and 10.", ErrorType.Validation);

        /// <summary>The time a device is spared the code is negative or longer than 90 days.</summary>
        public static readonly Error TrustedDeviceLifetimeOutOfRange = new("SchoolSettings.TrustedDeviceLifetimeOutOfRange", "A device can be spared the code for 0 to 90 days.", ErrorType.Validation);

        /// <summary>The wrong passwords or codes that close sign-in are fewer than 3 or more than 20.</summary>
        public static readonly Error MaxFailedSignInsOutOfRange = new("SchoolSettings.MaxFailedSignInsOutOfRange", "Failed sign-ins before the lockout must be between 3 and 20.", ErrorType.Validation);

        /// <summary>Sign-in is closed for less than a minute or longer than 24 hours.</summary>
        public static readonly Error LockoutDurationOutOfRange = new("SchoolSettings.LockoutDurationOutOfRange", "Lockout must last from 1 minute to 24 hours.", ErrorType.Validation);

        /// <summary>An unused session lives less than a day or longer than 90 days.</summary>
        public static readonly Error SessionIdleLifetimeOutOfRange = new("SchoolSettings.SessionIdleLifetimeOutOfRange", "An unused session must live from 1 to 90 days.", ErrorType.Validation);

        /// <summary>The access log keeps its entries less than a year or longer than 10 years.</summary>
        public static readonly Error AccessLogRetentionOutOfRange = new("SchoolSettings.AccessLogRetentionOutOfRange", "Access log entries must be kept from 1 to 10 years.", ErrorType.Validation);

        /// <summary>The way of giving leads to managers is not a defined <see cref="Enums.LeadDistribution"/> value.</summary>
        public static readonly Error LeadDistributionNotDefined = new("SchoolSettings.LeadDistributionNotDefined", "The way of giving leads to managers is not valid.", ErrorType.Validation);

        /// <summary>The limit mode is not a defined <see cref="Enums.LeadLimitMode"/> value.</summary>
        public static readonly Error LeadLimitModeNotDefined = new("SchoolSettings.LeadLimitModeNotDefined", "The limit mode is not valid.", ErrorType.Validation);

        /// <summary>More managers have a limit of their own than allowed.</summary>
        public static readonly Error TooManyLeadLimitExceptions = new("SchoolSettings.TooManyLeadLimitExceptions", "Too many managers have a limit of their own.", ErrorType.Validation);

        /// <summary>A manager is given a limit of their own twice.</summary>
        public static readonly Error DuplicateLeadLimitException = new("SchoolSettings.DuplicateLeadLimitException", "A manager can have only one limit of their own.", ErrorType.Validation);

        /// <summary>The reminder of a next contact is negative or more than a day before it.</summary>
        public static readonly Error NextContactReminderOutOfRange = new("SchoolSettings.NextContactReminderOutOfRange", "The reminder can come from 0 minutes to 24 hours before the contact.", ErrorType.Validation);

        /// <summary>The identifier of the default payment schedule template is an empty GUID.</summary>
        public static readonly Error ScheduleTemplateIdEmpty = new(
            "SchoolSettings.ScheduleTemplateIdEmpty", "Schedule template ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The number of days before a due part to remind is out of range.</summary>
        public static readonly Error PaymentReminderOutOfRange = new(
            "SchoolSettings.PaymentReminderOutOfRange", "A payment reminder can come from 0 to 30 days before the due date.", ErrorType.Validation);

        /// <summary>A condition of admission is out of range.</summary>
        public static readonly Error AdmissionOutOfRange = new(
            "SchoolSettings.AdmissionOutOfRange", "The share of theory must be from 1 to 100% and the number of tests from 1 to 10.", ErrorType.Validation);

        /// <summary>The value is not a defined <see cref="Enums.NotAdmittedPolicy"/> value.</summary>
        public static readonly Error NotAdmittedPolicyNotDefined = new(
            "SchoolSettings.NotAdmittedPolicyNotDefined", "What happens to a student who is not admitted is not valid.", ErrorType.Validation);

        /// <summary>The number of free retakes is out of range.</summary>
        public static readonly Error FreeExamRetakesOutOfRange = new(
            "SchoolSettings.FreeExamRetakesOutOfRange", "Free retakes must be from 0 to 10.", ErrorType.Validation);

        /// <summary>The identifier of the retake service is an empty GUID.</summary>
        public static readonly Error ExamRetakeServiceIdEmpty = new(
            "SchoolSettings.ExamRetakeServiceIdEmpty", "Retake service ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The days before the end of the certificate are out of range.</summary>
        public static readonly Error MedicalCertificateReminderOutOfRange = new(
            "SchoolSettings.MedicalCertificateReminderOutOfRange", "The reminder about the medical certificate must be from 0 to 90 days before it ends.", ErrorType.Validation);

        /// <summary>The value is not a defined <see cref="Enums.ContractCompletionMode"/> value.</summary>
        public static readonly Error ContractCompletionNotDefined = new(
            "SchoolSettings.ContractCompletionNotDefined", "When a contract is completed is not valid.", ErrorType.Validation);

        /// <summary>A rule of the exam in the traffic police is out of range.</summary>
        public static readonly Error StateExamRulesOutOfRange = new(
            "SchoolSettings.StateExamRulesOutOfRange", "A rule of the traffic police exam is out of range.", ErrorType.Validation);

        /// <summary>A rule of the theory is out of range.</summary>
        public static readonly Error TheoryRulesOutOfRange = new(
            "SchoolSettings.TheoryRulesOutOfRange", "A rule of the theory is out of range.", ErrorType.Validation);

        /// <summary>A rule of the practice is out of range.</summary>
        public static readonly Error PracticeRulesOutOfRange = new(
            "SchoolSettings.PracticeRulesOutOfRange", "A rule of the driving practice is out of range.", ErrorType.Validation);

        /// <summary>A rule for the vehicles is out of range or a reminder is repeated.</summary>
        public static readonly Error FleetRulesOutOfRange = new(
            "SchoolSettings.FleetRulesOutOfRange", "A rule for the vehicles is out of range or a reminder is repeated.", ErrorType.Validation);

        /// <summary>A rule for the staff is out of range.</summary>
        public static readonly Error StaffRulesOutOfRange = new(
            "SchoolSettings.StaffRulesOutOfRange", "A rule for the staff is out of range.", ErrorType.Validation);

        /// <summary>Missed lessons are charged, but no service is chosen.</summary>
        public static readonly Error MissedLessonServiceRequired = new(
            "SchoolSettings.MissedLessonServiceRequired", "Choose the service to charge for a missed lesson.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="ValueObjects.SkillGrade"/> validation.</summary>
    public static class SkillGrade
    {

        /// <summary>The grade is outside 1..5.</summary>
        public static readonly Error GradeOutOfRange = new("SkillGrade.GradeOutOfRange", "Skill grade must be between 1 and 5.", ErrorType.Validation);

        /// <summary>The skill identifier is an empty GUID.</summary>
        public static readonly Error SkillIdEmpty = new(
            "SkillGrade.SkillIdEmpty", "Skill ID cannot be an empty GUID.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.PracticeProfile"/> aggregate.</summary>
    public static class PracticeProfile
    {
        /// <summary>The instructor identifier is an empty GUID.</summary>
        public static readonly Error InstructorIdEmpty = new(
            "PracticeProfile.InstructorIdEmpty", "Instructor ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The identifier of the user making the change is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new(
            "PracticeProfile.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The instructor is the student's own already.</summary>
        public static readonly Error SameInstructor = new(
            "PracticeProfile.SameInstructor", "This instructor is already the student's own.", ErrorType.Conflict);

        /// <summary>The student has no own instructor.</summary>
        public static readonly Error NoInstructor = new(
            "PracticeProfile.NoInstructor", "The student has no own instructor.", ErrorType.Conflict);

        /// <summary>No reason was given.</summary>
        public static readonly Error ReasonEmpty = new("PracticeProfile.ReasonEmpty", "A reason is required.", ErrorType.Validation);

        /// <summary>The reason is too long.</summary>
        public static readonly Error ReasonTooLong = new(
            "PracticeProfile.ReasonTooLong", "Reason exceeds the maximum allowed length.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.TypicalWeek"/> aggregate.</summary>
    public static class TypicalWeek
    {
        /// <summary>The length of a lesson is out of range.</summary>
        public static readonly Error LessonMinutesOutOfRange = new(
            "TypicalWeek.LessonMinutesOutOfRange", "A lesson lasts from 30 minutes to 4 hours.", ErrorType.Validation);

        /// <summary>The day of the week is not defined.</summary>
        public static readonly Error DayNotDefined = new(
            "TypicalWeek.DayNotDefined", "The day of the week is not valid.", ErrorType.Validation);

        /// <summary>A day has too many windows.</summary>
        public static readonly Error TooManyWindows = new(
            "TypicalWeek.TooManyWindows", "There are too many windows on one day.", ErrorType.Validation);

        /// <summary>A window would end after midnight.</summary>
        public static readonly Error WindowAfterMidnight = new(
            "TypicalWeek.WindowAfterMidnight", "A lesson must end on the day it starts.", ErrorType.Validation);

        /// <summary>Two windows of a day overlap.</summary>
        public static readonly Error WindowsOverlap = new(
            "TypicalWeek.WindowsOverlap", "Windows of one day overlap.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.WaitingListEntry"/> aggregate.</summary>
    public static class WaitingList
    {
        /// <summary>The student no longer waits.</summary>
        public static readonly Error NotWaiting = new(
            "WaitingList.NotWaiting", "The student is not in the waiting list.", ErrorType.Conflict);

        /// <summary>No window is held for the student.</summary>
        public static readonly Error NoOffer = new("WaitingList.NoOffer", "No window is held for the student.", ErrorType.Conflict);

        /// <summary>No day of the week is chosen.</summary>
        public static readonly Error DaysEmpty = new("WaitingList.DaysEmpty", "Choose at least one day of the week.", ErrorType.Validation);

        /// <summary>The time ends before it begins.</summary>
        public static readonly Error TimeNotValid = new(
            "WaitingList.TimeNotValid", "The end of the time must be later than the beginning.", ErrorType.Validation);

        /// <summary>The last day is in the past or too far ahead.</summary>
        public static readonly Error UntilDateOutOfRange = new(
            "WaitingList.UntilDateOutOfRange", "The last day must be within 90 days from today.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.StaffTask"/> aggregate.</summary>
    public static class StaffTask
    {
        /// <summary>The title is null, empty, or whitespace.</summary>
        public static readonly Error TitleEmpty = new("StaffTask.TitleEmpty", "Task title cannot be empty.", ErrorType.Validation);

        /// <summary>The title exceeds the maximum allowed length.</summary>
        public static readonly Error TitleTooLong = new("StaffTask.TitleTooLong", "Task title exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The description exceeds the maximum allowed length.</summary>
        public static readonly Error DescriptionTooLong = new("StaffTask.DescriptionTooLong", "Task description exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The assignee identifier is an empty GUID.</summary>
        public static readonly Error AssigneeIdEmpty = new("StaffTask.AssigneeIdEmpty", "Assignee ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The deadline is at or before the current time.</summary>
        public static readonly Error DueInPast = new("StaffTask.DueInPast", "The deadline must be in the future.", ErrorType.Validation);

        /// <summary>The recurrence is not a defined <see cref="Enums.TaskRecurrence"/> value.</summary>
        public static readonly Error RecurrenceNotDefined = new("StaffTask.RecurrenceNotDefined", "Recurrence is not valid.", ErrorType.Validation);

        /// <summary>The task is already assigned to this staff member.</summary>
        public static readonly Error AlreadyAssigned = new("StaffTask.AlreadyAssigned", "The task is already assigned to this staff member.", ErrorType.Conflict);

        /// <summary>The task is already done.</summary>
        public static readonly Error AlreadyDone = new("StaffTask.AlreadyDone", "The task is already done.", ErrorType.Conflict);

        /// <summary>Only a new task can be started.</summary>
        public static readonly Error NotNew = new("StaffTask.NotNew", "Only a new task can be started.", ErrorType.Conflict);

        /// <summary>Only a done task can be reopened.</summary>
        public static readonly Error NotDone = new("StaffTask.NotDone", "Only a done task can be reopened.", ErrorType.Conflict);

        /// <summary>The deadline has not passed.</summary>
        public static readonly Error NotOverdue = new("StaffTask.NotOverdue", "The task is not overdue.", ErrorType.Conflict);

        /// <summary>The assignee was already reminded for this deadline.</summary>
        public static readonly Error OverdueAlreadyNotified = new("StaffTask.OverdueAlreadyNotified", "The overdue reminder was already sent.", ErrorType.Conflict);

        /// <summary>The identifier of the acting user is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new("StaffTask.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The priority is not a defined <see cref="Enums.TaskPriority"/> value.</summary>
        public static readonly Error PriorityNotDefined = new("StaffTask.PriorityNotDefined", "Priority is not valid.", ErrorType.Validation);

        /// <summary>The identifier of a watcher is an empty GUID.</summary>
        public static readonly Error WatcherIdEmpty = new("StaffTask.WatcherIdEmpty", "Watcher ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The task has more watchers than allowed.</summary>
        public static readonly Error TooManyWatchers = new("StaffTask.TooManyWatchers", "The task has too many watchers.", ErrorType.Validation);

        /// <summary>The comment is null, empty, or whitespace.</summary>
        public static readonly Error CommentEmpty = new("StaffTask.CommentEmpty", "The comment cannot be empty.", ErrorType.Validation);

        /// <summary>The comment exceeds the maximum allowed length.</summary>
        public static readonly Error CommentTooLong = new("StaffTask.CommentTooLong", "The comment exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The identifier of the record the system set the task for is an empty GUID.</summary>
        public static readonly Error SourceIdEmpty = new("StaffTask.SourceIdEmpty", "Source ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The task is closed without a check.</summary>
        public static readonly Error ReviewNotNeeded = new("StaffTask.ReviewNotNeeded", "The task does not need a review.", ErrorType.Conflict);

        /// <summary>The task is already waiting for the check.</summary>
        public static readonly Error AlreadyOnReview = new("StaffTask.AlreadyOnReview", "The task is already on review.", ErrorType.Conflict);

        /// <summary>Only a task on review can be returned to work.</summary>
        public static readonly Error NotOnReview = new("StaffTask.NotOnReview", "Only a task on review can be returned to work.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.StateExamAttempt"/> aggregate.</summary>
    public static class StateExamAttempt
    {
        /// <summary>The identifier the client chose for the attempt is empty.</summary>
        public static readonly Error IdEmpty = new(
            "StateExamAttempt.IdEmpty", "Attempt identifier cannot be empty.", ErrorType.Validation);

        /// <summary>The contract was terminated.</summary>
        public static readonly Error ContractTerminated = new(
            "StateExamAttempt.ContractTerminated", "An attempt cannot be recorded on a terminated contract.", ErrorType.Conflict);

        /// <summary>The identifier of the user is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new(
            "StateExamAttempt.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The attempt was already confirmed.</summary>
        public static readonly Error AlreadyConfirmed = new(
            "StateExamAttempt.AlreadyConfirmed", "The attempt is already confirmed.", ErrorType.Conflict);

        /// <summary>The part is not a defined <see cref="Enums.ExamKind"/> value.</summary>
        public static readonly Error PartNotDefined = new(
            "StateExamAttempt.PartNotDefined", "The part of the exam is not valid.", ErrorType.Validation);

        /// <summary>The outcome is not a defined <see cref="Enums.StateExamOutcome"/> value.</summary>
        public static readonly Error OutcomeNotDefined = new(
            "StateExamAttempt.OutcomeNotDefined", "The result is not valid.", ErrorType.Validation);

        /// <summary>A taken attempt is dated in the future.</summary>
        public static readonly Error TakenInFuture = new(
            "StateExamAttempt.TakenInFuture", "A result can be recorded only for a day that has come.", ErrorType.Validation);

        /// <summary>The points are out of range or given for an attempt not taken.</summary>
        public static readonly Error ScoreOutOfRange = new(
            "StateExamAttempt.ScoreOutOfRange", "Points are given only for a taken attempt: up to 99 penalty points for driving, up to 30 mistakes for theory.", ErrorType.Validation);

        /// <summary>The office exceeds the maximum allowed length.</summary>
        public static readonly Error OfficeTooLong = new(
            "StateExamAttempt.OfficeTooLong", "The office name exceeds the maximum allowed length.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.StudyGroup"/> aggregate.</summary>
    public static class StudyGroup
    {
        /// <summary>The group name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new("StudyGroup.NameEmpty", "Group name cannot be empty.", ErrorType.Validation);

        /// <summary>The group name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new("StudyGroup.NameTooLong", "Group name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The course is no longer offered.</summary>
        public static readonly Error CourseInactive = new("StudyGroup.CourseInactive", "A group cannot be formed for an inactive course.", ErrorType.Conflict);

        /// <summary>The theory instructor identifier is an empty GUID.</summary>
        public static readonly Error InstructorIdEmpty = new("StudyGroup.InstructorIdEmpty", "Theory instructor ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The branch identifier was provided but is an empty GUID.</summary>
        public static readonly Error BranchIdEmpty = new("StudyGroup.BranchIdEmpty", "Branch ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The end date is equal to or earlier than the start date.</summary>
        public static readonly Error EndNotAfterStart = new("StudyGroup.EndNotAfterStart", "End date must be later than start date.", ErrorType.Validation);

        /// <summary>The capacity is below 1 or above the maximum.</summary>
        public static readonly Error CapacityOutOfRange = new("StudyGroup.CapacityOutOfRange", "Capacity must be between 1 and 100.", ErrorType.Validation);

        /// <summary>The capacity is lower than the number of current members.</summary>
        public static readonly Error CapacityBelowMemberCount = new("StudyGroup.CapacityBelowMemberCount", "Capacity cannot be lower than the number of current members.", ErrorType.Conflict);

        /// <summary>Only an active contract can be enrolled.</summary>
        public static readonly Error ContractNotActive = new("StudyGroup.ContractNotActive", "Only an active contract can be enrolled in a group.", ErrorType.Conflict);

        /// <summary>The contract is for a different course than the group.</summary>
        public static readonly Error CourseMismatch = new("StudyGroup.CourseMismatch", "The contract is for a different course than the group.", ErrorType.Conflict);

        /// <summary>The contract is already a current member of the group.</summary>
        public static readonly Error AlreadyEnrolled = new("StudyGroup.AlreadyEnrolled", "The student is already a member of the group.", ErrorType.Conflict);

        /// <summary>The group has no free places.</summary>
        public static readonly Error GroupFull = new("StudyGroup.GroupFull", "The group is full.", ErrorType.Conflict);

        /// <summary>The contract is not a current member of the group.</summary>
        public static readonly Error NotEnrolled = new("StudyGroup.NotEnrolled", "The student is not a member of the group.", ErrorType.NotFound);

        /// <summary>The group is already active, so activating it again is not a valid transition.</summary>
        public static readonly Error AlreadyActive = new("StudyGroup.AlreadyActive", "Group is already active.", ErrorType.Conflict);

        /// <summary>The group is already inactive, so deactivating it again is not a valid transition.</summary>
        public static readonly Error AlreadyInactive = new("StudyGroup.AlreadyInactive", "Group is already inactive.", ErrorType.Conflict);

        /// <summary>The operation modifies an inactive group, which is not allowed.</summary>
        public static readonly Error CannotModifyInactive = new("StudyGroup.CannotModifyInactive", "An inactive group cannot be modified. Reactivate the group first.", ErrorType.Conflict);

        /// <summary>Choose at least one day of the week.</summary>
        public static readonly Error TemplateDaysEmpty = new(
            "StudyGroup.TemplateDaysEmpty", "Choose at least one day of the week.", ErrorType.Validation);

        /// <summary>A lesson must have from 1 to 6 academic hours.</summary>
        public static readonly Error TemplateHoursOutOfRange = new(
            "StudyGroup.TemplateHoursOutOfRange", "A lesson must have from 1 to 6 academic hours.", ErrorType.Validation);

        /// <summary>The format of the group is not valid.</summary>
        public static readonly Error FormatNotDefined = new(
            "StudyGroup.FormatNotDefined", "The format of the group is not valid.", ErrorType.Validation);

        /// <summary>The topic was not opened early.</summary>
        public static readonly Error TopicNotOpened = new(
            "StudyGroup.TopicNotOpened", "The topic was not opened early.", ErrorType.NotFound);
    }

    /// <summary>Errors related to <see cref="ValueObjects.TestBlock"/> validation.</summary>
    public static class TestBlock
    {
        /// <summary>The question count is below 1 or above 100.</summary>
        public static readonly Error QuestionCountOutOfRange = new("TestBlock.QuestionCountOutOfRange", "A block must draw between 1 and 100 questions.", ErrorType.Validation);

        /// <summary>A topic identifier is an empty GUID.</summary>
        public static readonly Error TopicIdEmpty = new("TestBlock.TopicIdEmpty", "Topic ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The same topic is listed more than once.</summary>
        public static readonly Error DuplicateTopic = new("TestBlock.DuplicateTopic", "Each topic can be listed only once.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="ValueObjects.TestRules"/> validation.</summary>
    public static class TestRules
    {
        /// <summary>The question count is below 1 or above 100.</summary>
        public static readonly Error QuestionCountOutOfRange = new("TestRules.QuestionCountOutOfRange", "Question count must be between 1 and 100.", ErrorType.Validation);

        /// <summary>The time limit is below 1 minute or above 3 hours.</summary>
        public static readonly Error TimeLimitOutOfRange = new("TestRules.TimeLimitOutOfRange", "Time limit must be between 1 minute and 3 hours.", ErrorType.Validation);

        /// <summary>The allowed mistakes are negative or not fewer than the questions.</summary>
        public static readonly Error MaxMistakesOutOfRange = new("TestRules.MaxMistakesOutOfRange", "Allowed mistakes must be at least 0 and fewer than the questions.", ErrorType.Validation);

        /// <summary>The mistakes allowed per block are negative or more than the mistakes allowed in total.</summary>
        public static readonly Error MaxMistakesPerBlockOutOfRange = new("TestRules.MaxMistakesPerBlockOutOfRange", "Mistakes allowed per block must be between 0 and the mistakes allowed in total.", ErrorType.Validation);

        /// <summary>The questions added per mistake are negative or above 20.</summary>
        public static readonly Error ExtraQuestionsOutOfRange = new("TestRules.ExtraQuestionsOutOfRange", "Questions added per mistake must be between 0 and 20.", ErrorType.Validation);

        /// <summary>The time added per mistake is negative or above 30 minutes.</summary>
        public static readonly Error ExtraTimeOutOfRange = new("TestRules.ExtraTimeOutOfRange", "Time added per mistake must be between 0 and 30 minutes.", ErrorType.Validation);

        /// <summary>Time is added per mistake although no questions are added.</summary>
        public static readonly Error ExtraTimeWithoutExtraQuestions = new("TestRules.ExtraTimeWithoutExtraQuestions", "Time can be added per mistake only together with added questions.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.TestSession"/> aggregate.</summary>
    public static class TestSession
    {
        /// <summary>The template is no longer used.</summary>
        public static readonly Error TemplateInactive = new("TestSession.TemplateInactive", "A test cannot be started from an inactive template.", ErrorType.Conflict);

        /// <summary>Only an active contract can start a test.</summary>
        public static readonly Error ContractNotActive = new("TestSession.ContractNotActive", "Only an active contract can start a test.", ErrorType.Conflict);

        /// <summary>The contract's licence category differs from the template's.</summary>
        public static readonly Error CategoryMismatch = new("TestSession.CategoryMismatch", "The template is for a different licence category than the contract.", ErrorType.Conflict);

        /// <summary>The exam identifier was provided but is an empty GUID.</summary>
        public static readonly Error ExamIdEmpty = new("TestSession.ExamIdEmpty", "Exam ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>Questions were given for a different number of blocks than the template has.</summary>
        public static readonly Error BlockCountMismatch = new("TestSession.BlockCountMismatch", "Questions must be given for every block of the template.", ErrorType.Validation);

        /// <summary>A block received a different number of questions than it draws.</summary>
        public static readonly Error BlockQuestionCountMismatch = new("TestSession.BlockQuestionCountMismatch", "Each block must receive exactly its number of questions.", ErrorType.Validation);

        /// <summary>A different number of added questions was given than the rules require.</summary>
        public static readonly Error AddOnCountMismatch = new("TestSession.AddOnCountMismatch", "Exactly the number of added questions in the rules must be given.", ErrorType.Validation);

        /// <summary>A question is taken out of use.</summary>
        public static readonly Error QuestionInactive = new("TestSession.QuestionInactive", "Inactive questions cannot be used in a test.", ErrorType.Validation);

        /// <summary>A question does not apply to the test's licence category.</summary>
        public static readonly Error QuestionCategoryMismatch = new("TestSession.QuestionCategoryMismatch", "A question does not apply to the licence category of the test.", ErrorType.Validation);

        /// <summary>A question's topic is not one of its block's topics.</summary>
        public static readonly Error QuestionOutsideBlock = new("TestSession.QuestionOutsideBlock", "A question does not belong to its block.", ErrorType.Validation);

        /// <summary>A question is repeated within the attempt.</summary>
        public static readonly Error DuplicateQuestion = new("TestSession.DuplicateQuestion", "A question cannot appear twice in one attempt.", ErrorType.Validation);

        /// <summary>The attempt is already finished.</summary>
        public static readonly Error NotInProgress = new("TestSession.NotInProgress", "The attempt is already finished.", ErrorType.Conflict);

        /// <summary>The deadline has passed.</summary>
        public static readonly Error TimeExpired = new("TestSession.TimeExpired", "The time for the attempt has run out.", ErrorType.Conflict);

        /// <summary>The deadline has not passed yet.</summary>
        public static readonly Error TimeNotExpired = new("TestSession.TimeNotExpired", "The attempt still has time.", ErrorType.Conflict);

        /// <summary>The question is not part of this attempt.</summary>
        public static readonly Error QuestionNotInSession = new("TestSession.QuestionNotInSession", "The question is not part of this attempt.", ErrorType.NotFound);

        /// <summary>The question has already been answered.</summary>
        public static readonly Error AlreadyAnswered = new("TestSession.AlreadyAnswered", "The question has already been answered.", ErrorType.Conflict);

        /// <summary>The option is not one of the question's options.</summary>
        public static readonly Error OptionNotInQuestion = new("TestSession.OptionNotInQuestion", "The option does not belong to the question.", ErrorType.Validation);

        /// <summary>No added questions are expected for the block.</summary>
        public static readonly Error AddOnNotPending = new("TestSession.AddOnNotPending", "No added questions are expected for this block.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.TestTemplate"/> aggregate.</summary>
    public static class TestTemplate
    {
        /// <summary>The name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new("TestTemplate.NameEmpty", "Template name cannot be empty.", ErrorType.Validation);

        /// <summary>The name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new("TestTemplate.NameTooLong", "Template name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The category is not a defined <see cref="Enums.LicenseCategory"/> value.</summary>
        public static readonly Error CategoryNotDefined = new("TestTemplate.CategoryNotDefined", "Category is not a valid licence category.", ErrorType.Validation);

        /// <summary>No block was given.</summary>
        public static readonly Error NoBlocks = new("TestTemplate.NoBlocks", "A template must have at least one block.", ErrorType.Validation);

        /// <summary>More blocks than allowed were given.</summary>
        public static readonly Error TooManyBlocks = new("TestTemplate.TooManyBlocks", "A template can have at most 10 blocks.", ErrorType.Validation);

        /// <summary>A block covering all topics is combined with other blocks.</summary>
        public static readonly Error AllTopicsBlockNotAlone = new("TestTemplate.AllTopicsBlockNotAlone", "A block covering all topics must be the only block.", ErrorType.Validation);

        /// <summary>The same topic belongs to more than one block.</summary>
        public static readonly Error TopicInSeveralBlocks = new("TestTemplate.TopicInSeveralBlocks", "A topic can belong to only one block.", ErrorType.Validation);

        /// <summary>The blocks together draw a different number of questions than the rules require.</summary>
        public static readonly Error BlocksDoNotMatchQuestionCount = new("TestTemplate.BlocksDoNotMatchQuestionCount", "The blocks must draw exactly the number of questions in the rules.", ErrorType.Validation);

        /// <summary>The source is not a defined <see cref="Enums.QuestionSource"/> value.</summary>
        public static readonly Error SourceNotDefined = new("TestTemplate.SourceNotDefined", "Question source is not valid.", ErrorType.Validation);

        /// <summary>The template is already active, so activating it again is not a valid transition.</summary>
        public static readonly Error AlreadyActive = new("TestTemplate.AlreadyActive", "Template is already active.", ErrorType.Conflict);

        /// <summary>The template is already inactive, so deactivating it again is not a valid transition.</summary>
        public static readonly Error AlreadyInactive = new("TestTemplate.AlreadyInactive", "Template is already inactive.", ErrorType.Conflict);

        /// <summary>The operation modifies an inactive template, which is not allowed.</summary>
        public static readonly Error CannotModifyInactive = new("TestTemplate.CannotModifyInactive", "An inactive template cannot be modified. Reactivate it first.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.TheoryLesson"/> aggregate.</summary>
    public static class TheoryLesson
    {
        /// <summary>The study group is inactive.</summary>
        public static readonly Error GroupInactive = new("TheoryLesson.GroupInactive", "Lessons cannot be scheduled for an inactive group.", ErrorType.Conflict);

        /// <summary>The course passed in is not the group's course.</summary>
        public static readonly Error CourseMismatch = new("TheoryLesson.CourseMismatch", "The course does not belong to the group.", ErrorType.Validation);

        /// <summary>The topic is not part of the group's course.</summary>
        public static readonly Error TopicNotInCourse = new("TheoryLesson.TopicNotInCourse", "The topic does not belong to the group's course.", ErrorType.Validation);

        /// <summary>The instructor identifier is an empty GUID.</summary>
        public static readonly Error InstructorIdEmpty = new("TheoryLesson.InstructorIdEmpty", "Instructor ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The lesson would start at or before the current time.</summary>
        public static readonly Error StartInPast = new("TheoryLesson.StartInPast", "A lesson must start in the future.", ErrorType.Validation);

        /// <summary>The lesson is longer than the maximum duration.</summary>
        public static readonly Error DurationTooLong = new("TheoryLesson.DurationTooLong", "A lesson cannot be longer than 8 hours.", ErrorType.Validation);

        /// <summary>No reason was given for the cancellation.</summary>
        public static readonly Error CancellationReasonEmpty = new("TheoryLesson.CancellationReasonEmpty", "A reason is required to cancel a lesson.", ErrorType.Validation);

        /// <summary>The cancellation reason exceeds the maximum allowed length.</summary>
        public static readonly Error CancellationReasonTooLong = new("TheoryLesson.CancellationReasonTooLong", "Cancellation reason exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The operation requires a scheduled lesson.</summary>
        public static readonly Error NotScheduled = new("TheoryLesson.NotScheduled", "Only a scheduled lesson can be changed or cancelled.", ErrorType.Conflict);

        /// <summary>Attendance has been marked, so the lesson took place.</summary>
        public static readonly Error AttendanceAlreadyMarked = new("TheoryLesson.AttendanceAlreadyMarked", "The lesson already has attendance marks.", ErrorType.Conflict);

        /// <summary>Attendance cannot be marked for a cancelled lesson.</summary>
        public static readonly Error LessonCancelled = new("TheoryLesson.LessonCancelled", "The lesson was cancelled.", ErrorType.Conflict);

        /// <summary>Attendance can be marked only once the lesson has started.</summary>
        public static readonly Error NotStarted = new("TheoryLesson.NotStarted", "The lesson has not started yet.", ErrorType.Conflict);

        /// <summary>The group passed in is not the lesson's group.</summary>
        public static readonly Error GroupMismatch = new("TheoryLesson.GroupMismatch", "The group does not belong to the lesson.", ErrorType.Validation);

        /// <summary>The contract is not a current member of the lesson's group.</summary>
        public static readonly Error NotGroupMember = new("TheoryLesson.NotGroupMember", "The student is not a member of the group.", ErrorType.Conflict);

        /// <summary>Topic ID cannot be an empty GUID.</summary>
        public static readonly Error TopicIdEmpty = new(
            "TheoryLesson.TopicIdEmpty", "Topic ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The hours of a topic in a lesson must start from 1 and not go backwards.</summary>
        public static readonly Error PartHoursNotValid = new(
            "TheoryLesson.PartHoursNotValid", "The hours of a topic in a lesson must start from 1 and not go backwards.", ErrorType.Validation);

        /// <summary>A lesson must cover at least one topic.</summary>
        public static readonly Error PartsEmpty = new(
            "TheoryLesson.PartsEmpty", "A lesson must cover at least one topic.", ErrorType.Validation);

        /// <summary>The hours go beyond the academic hours of the topic.</summary>
        public static readonly Error PartBeyondTopic = new(
            "TheoryLesson.PartBeyondTopic", "The hours go beyond the academic hours of the topic.", ErrorType.Validation);

        /// <summary>The same hour of a topic is twice in the lesson.</summary>
        public static readonly Error PartsOverlap = new(
            "TheoryLesson.PartsOverlap", "The same hour of a topic is twice in the lesson.", ErrorType.Validation);

        /// <summary>A lesson may cover at most 10 academic hours.</summary>
        public static readonly Error TooManyHours = new(
            "TheoryLesson.TooManyHours", "A lesson may cover at most 10 academic hours.", ErrorType.Validation);

        /// <summary>The format of the lesson is not valid.</summary>
        public static readonly Error FormatNotDefined = new(
            "TheoryLesson.FormatNotDefined", "The format of the lesson is not valid.", ErrorType.Validation);

        /// <summary>Classroom ID cannot be an empty GUID.</summary>
        public static readonly Error ClassroomIdEmpty = new(
            "TheoryLesson.ClassroomIdEmpty", "Classroom ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The link of the video call must be a web address.</summary>
        public static readonly Error VideoLinkNotValid = new(
            "TheoryLesson.VideoLinkNotValid", "The link of the video call must be a web address.", ErrorType.Validation);

        /// <summary>A guest must study the same course.</summary>
        public static readonly Error GuestCourseMismatch = new(
            "TheoryLesson.GuestCourseMismatch", "A guest must study the same course.", ErrorType.Validation);

        /// <summary>A guest must have an active contract.</summary>
        public static readonly Error GuestContractNotActive = new(
            "TheoryLesson.GuestContractNotActive", "A guest must have an active contract.", ErrorType.Conflict);

        /// <summary>The student is a member of this group.</summary>
        public static readonly Error GuestIsMember = new(
            "TheoryLesson.GuestIsMember", "The student is a member of this group.", ErrorType.Conflict);

        /// <summary>The student is already a guest of the lesson.</summary>
        public static readonly Error AlreadyGuest = new(
            "TheoryLesson.AlreadyGuest", "The student is already a guest of the lesson.", ErrorType.Conflict);

        /// <summary>The student is not a guest of the lesson.</summary>
        public static readonly Error NotGuest = new(
            "TheoryLesson.NotGuest", "The student is not a guest of the lesson.", ErrorType.NotFound);

        /// <summary>The guest was marked present and cannot be removed.</summary>
        public static readonly Error GuestAttended = new(
            "TheoryLesson.GuestAttended", "The guest was marked present and cannot be removed.", ErrorType.Conflict);
    }

    /// <summary>Errors related to <see cref="ValueObjects.TimeInterval"/> validation.</summary>
    public static class TimeInterval
    {
        /// <summary>The start or the end is not a UTC time.</summary>
        public static readonly Error NotUtc = new("TimeInterval.NotUtc", "Start and end must be UTC times.", ErrorType.Validation);

        /// <summary>The end is equal to or earlier than the start.</summary>
        public static readonly Error EndNotAfterStart = new("TimeInterval.EndNotAfterStart", "End must be later than start.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.Place"/> aggregate.</summary>
    public static class Place
    {
        /// <summary>The name is null, empty, or whitespace.</summary>
        public static readonly Error NameEmpty = new("Place.NameEmpty", "Place name cannot be empty.", ErrorType.Validation);

        /// <summary>The name exceeds the maximum allowed length.</summary>
        public static readonly Error NameTooLong = new("Place.NameTooLong", "Place name exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The description exceeds the maximum allowed length.</summary>
        public static readonly Error DescriptionTooLong = new("Place.DescriptionTooLong", "Description exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The branch identifier was provided but is an empty GUID.</summary>
        public static readonly Error BranchIdEmpty = new("Place.BranchIdEmpty", "Branch ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The place is already active, so activating it again is not a valid transition.</summary>
        public static readonly Error AlreadyActive = new("Place.AlreadyActive", "Place is already active.", ErrorType.Conflict);

        /// <summary>The place is already inactive, so deactivating it again is not a valid transition.</summary>
        public static readonly Error AlreadyInactive = new("Place.AlreadyInactive", "Place is already inactive.", ErrorType.Conflict);

        /// <summary>The operation modifies an inactive place, which is not allowed.</summary>
        public static readonly Error CannotModifyInactive = new("Place.CannotModifyInactive", "An inactive place cannot be modified. Reactivate it first.", ErrorType.Conflict);

        /// <summary>The kind is not a defined value.</summary>
        public static readonly Error KindNotDefined = new(
            "Place.KindNotDefined", "The kind of the place is not valid.", ErrorType.Validation);

        /// <summary>The map link is not a web address.</summary>
        public static readonly Error MapLinkNotValid = new(
            "Place.MapLinkNotValid", "The map link must be a web address.", ErrorType.Validation);
    }

    /// <summary>Errors related to the <see cref="Entities.User"/> entity.</summary>
    public static class User
    {
        /// <summary>The branch identifier was provided but is an empty GUID.</summary>
        public static readonly Error BranchIdEmpty = new("User.BranchIdEmpty", "Branch ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>A work zone limited to some branches needs the user's own branch.</summary>
        public static readonly Error ZoneBranchRequired = new(
            "User.ZoneBranchRequired", "A work zone limited to some branches needs the user's own branch.", ErrorType.Validation);

        /// <summary>The identifier of the photo document is an empty GUID.</summary>
        public static readonly Error PhotoDocumentIdEmpty = new("User.PhotoDocumentIdEmpty", "Photo document ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The user is already active, so activating it again is not a valid transition.</summary>
        public static readonly Error AlreadyActive = new("User.AlreadyActive", "User is already active.", ErrorType.Conflict);

        /// <summary>The user is already inactive, so deactivating it again is not a valid transition.</summary>
        public static readonly Error AlreadyInactive = new("User.AlreadyInactive", "User is already inactive.", ErrorType.Conflict);

        /// <summary>The operation modifies an inactive user, which is not allowed.</summary>
        public static readonly Error CannotModifyInactive = new("User.CannotModifyInactive", "An inactive user cannot be modified. Reactivate the user first.", ErrorType.Conflict);

        /// <summary>The new email address is the same as the current one.</summary>
        public static readonly Error EmailUnchanged = new("User.EmailUnchanged", "The new email address is the same as the current one.", ErrorType.Conflict);

        /// <summary>The user has no profile photo to remove.</summary>
        public static readonly Error PhotoNotSet = new("User.PhotoNotSet", "User has no profile photo.", ErrorType.Conflict);

        /// <summary>The language is not a defined <see cref="Enums.Language"/> value.</summary>
        public static readonly Error LanguageNotDefined = new("User.LanguageNotDefined", "Language is not supported.", ErrorType.Validation);

        /// <summary>The number of leads a manager may have in progress is out of range.</summary>
        public static readonly Error LeadLimitOutOfRange = new(
            "User.LeadLimitOutOfRange", "The number of leads in progress must be from 1 to 1000.", ErrorType.Validation);

        /// <summary>The date of birth is in the future or more than 120 years ago.</summary>
        public static readonly Error BirthDateOutOfRange = new(
            "User.BirthDateOutOfRange", "The date of birth must not be in the future or more than 120 years ago.", ErrorType.Validation);

        /// <summary>No medical certificate is recorded.</summary>
        public static readonly Error NoMedicalCertificate = new(
            "User.NoMedicalCertificate", "No medical certificate is recorded.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.UserRoleAssignment"/> entity.</summary>
    public static class UserRoleAssignment
    {
        /// <summary>The user identifier is an empty GUID.</summary>
        public static readonly Error UserIdEmpty = new("UserRoleAssignment.UserIdEmpty", "User ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The role is not a defined <see cref="Enums.UserRole"/> value.</summary>
        public static readonly Error RoleNotDefined = new("UserRoleAssignment.RoleNotDefined", "Role is not a valid user role.", ErrorType.Validation);

        /// <summary>The role is granted to an inactive user.</summary>
        public static readonly Error UserInactive = new("UserRoleAssignment.UserInactive", "A role cannot be granted to an inactive user.", ErrorType.Conflict);

        /// <summary>The user already holds the role.</summary>
        public static readonly Error AlreadyAssigned = new("UserRoleAssignment.AlreadyAssigned", "User already holds this role.", ErrorType.Conflict);

        /// <summary>The user does not hold the role being taken away.</summary>
        public static readonly Error NotAssigned = new("UserRoleAssignment.NotAssigned", "User does not hold this role.", ErrorType.NotFound);

        /// <summary>The role cannot be combined with a role the user already holds.</summary>
        public static readonly Error IncompatibleRoles = new("UserRoleAssignment.IncompatibleRoles", "A student cannot hold an instructor role at the same time.", ErrorType.Conflict);

        /// <summary>The role being taken away belongs to the last active administrator.</summary>
        public static readonly Error LastAdministrator = new("UserRoleAssignment.LastAdministrator", "The school must keep at least one active administrator.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the <see cref="Entities.Vehicle"/> aggregate.</summary>
    public static class Vehicle
    {
        /// <summary>The make is null, empty, or whitespace.</summary>
        public static readonly Error MakeEmpty = new("Vehicle.MakeEmpty", "Make cannot be empty.", ErrorType.Validation);

        /// <summary>The make exceeds the maximum allowed length.</summary>
        public static readonly Error MakeTooLong = new("Vehicle.MakeTooLong", "Make exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The model exceeds the maximum allowed length.</summary>
        public static readonly Error ModelTooLong = new("Vehicle.ModelTooLong", "Model exceeds the maximum allowed length.", ErrorType.Validation);

        /// <summary>The model year is before 1950 or after next year.</summary>
        public static readonly Error YearOutOfRange = new("Vehicle.YearOutOfRange", "Model year is out of range.", ErrorType.Validation);

        /// <summary>The category is not a defined <see cref="Enums.LicenseCategory"/> value.</summary>
        public static readonly Error CategoryNotDefined = new("Vehicle.CategoryNotDefined", "Category is not a valid licence category.", ErrorType.Validation);

        /// <summary>The transmission is not a defined <see cref="Enums.Transmission"/> value.</summary>
        public static readonly Error TransmissionNotDefined = new("Vehicle.TransmissionNotDefined", "Transmission is not valid.", ErrorType.Validation);

        /// <summary>The branch identifier was provided but is an empty GUID.</summary>
        public static readonly Error BranchIdEmpty = new("Vehicle.BranchIdEmpty", "Branch ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The vehicle is already active, so activating it again is not a valid transition.</summary>
        public static readonly Error AlreadyActive = new("Vehicle.AlreadyActive", "Vehicle is already active.", ErrorType.Conflict);

        /// <summary>The vehicle is already inactive, so deactivating it again is not a valid transition.</summary>
        public static readonly Error AlreadyInactive = new("Vehicle.AlreadyInactive", "Vehicle is already inactive.", ErrorType.Conflict);

        /// <summary>The operation modifies an inactive vehicle, which is not allowed.</summary>
        public static readonly Error CannotModifyInactive = new("Vehicle.CannotModifyInactive", "An inactive vehicle cannot be modified. Reactivate it first.", ErrorType.Conflict);

        /// <summary>Instructor ID cannot be an empty GUID.</summary>
        public static readonly Error InstructorIdEmpty = new(
            "Vehicle.InstructorIdEmpty", "Instructor ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The mileage is out of range.</summary>
        public static readonly Error OdometerOutOfRange = new(
            "Vehicle.OdometerOutOfRange", "The mileage is out of range.", ErrorType.Validation);

        /// <summary>The mileage cannot be below the one recorded before.</summary>
        public static readonly Error OdometerGoesDown = new(
            "Vehicle.OdometerGoesDown", "The mileage cannot be below the one recorded before.", ErrorType.Validation);

        /// <summary>The vehicle must return after the first day of the repair.</summary>
        public static readonly Error RepairEndsBeforeStart = new(
            "Vehicle.RepairEndsBeforeStart", "The vehicle must return after the first day of the repair.", ErrorType.Validation);

        /// <summary>The reason of the repair is too long.</summary>
        public static readonly Error RepairReasonTooLong = new(
            "Vehicle.RepairReasonTooLong", "The reason of the repair is too long.", ErrorType.Validation);

        /// <summary>No repair of the vehicle is known.</summary>
        public static readonly Error NotInRepair = new(
            "Vehicle.NotInRepair", "No repair of the vehicle is known.", ErrorType.Conflict);

        /// <summary>The vehicle is in repair on that day.</summary>
        public static readonly Error InRepair = new(
            "Vehicle.InRepair", "The vehicle is in repair on that day.", ErrorType.Conflict);

        /// <summary>The insurance of the vehicle has ended by that day.</summary>
        public static readonly Error InsuranceExpired = new(
            "Vehicle.InsuranceExpired", "The insurance of the vehicle has ended by that day.", ErrorType.Conflict);

        /// <summary>Choose the kind of work.</summary>
        public static readonly Error WorkIdEmpty = new(
            "Vehicle.WorkIdEmpty", "Choose the kind of work.", ErrorType.Validation);

        /// <summary>Set every how many kilometres or months the service is needed, within the limits.</summary>
        public static readonly Error MaintenanceIntervalOutOfRange = new(
            "Vehicle.MaintenanceIntervalOutOfRange", "Set every how many kilometres or months the service is needed, within the limits.", ErrorType.Validation);

        /// <summary>The vehicle has too many planned services.</summary>
        public static readonly Error TooManyMaintenanceRules = new(
            "Vehicle.TooManyMaintenanceRules", "The vehicle has too many planned services.", ErrorType.Conflict);

        /// <summary>This service is not planned.</summary>
        public static readonly Error MaintenanceNotPlanned = new(
            "Vehicle.MaintenanceNotPlanned", "This service is not planned.", ErrorType.NotFound);

        /// <summary>The day cannot be ahead.</summary>
        public static readonly Error EventInFuture = new(
            "Vehicle.EventInFuture", "The day cannot be ahead.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="Entities.VehiclePaper"/>.</summary>
    public static class VehiclePaper
    {
        /// <summary>Vehicle ID cannot be empty.</summary>
        public static readonly Error VehicleIdEmpty = new(
            "VehiclePaper.VehicleIdEmpty", "Vehicle ID cannot be empty.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="Entities.TermPaper"/>.</summary>
    public static class TermPaper
    {
        /// <summary>Choose the kind of the document.</summary>
        public static readonly Error KindIdEmpty = new(
            "TermPaper.KindIdEmpty", "Choose the kind of the document.", ErrorType.Validation);

        /// <summary>The number of the document is too long.</summary>
        public static readonly Error NumberTooLong = new(
            "TermPaper.NumberTooLong", "The number of the document is too long.", ErrorType.Validation);

        /// <summary>The note is too long.</summary>
        public static readonly Error NoteTooLong = new(
            "TermPaper.NoteTooLong", "The note is too long.", ErrorType.Validation);

        /// <summary>The document ends before it starts.</summary>
        public static readonly Error EndsBeforeStart = new(
            "TermPaper.EndsBeforeStart", "The document ends before it starts.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="Entities.StaffPaper"/>.</summary>
    public static class StaffPaper
    {
        /// <summary>Choose the staff member.</summary>
        public static readonly Error UserIdEmpty = new(
            "StaffPaper.UserIdEmpty", "Choose the staff member.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="Entities.StaffAbsence"/>.</summary>
    public static class StaffAbsence
    {
        /// <summary>Choose the staff member.</summary>
        public static readonly Error UserIdEmpty = new(
            "StaffAbsence.UserIdEmpty", "Choose the staff member.", ErrorType.Validation);

        /// <summary>Choose why the staff member is away.</summary>
        public static readonly Error KindNotDefined = new(
            "StaffAbsence.KindNotDefined", "Choose why the staff member is away.", ErrorType.Validation);

        /// <summary>The absence ends before it starts.</summary>
        public static readonly Error EndsBeforeStart = new(
            "StaffAbsence.EndsBeforeStart", "The absence ends before it starts.", ErrorType.Validation);

        /// <summary>The absence is too long.</summary>
        public static readonly Error TooLong = new(
            "StaffAbsence.TooLong", "The absence is too long.", ErrorType.Validation);

        /// <summary>The comment is too long.</summary>
        public static readonly Error CommentTooLong = new(
            "StaffAbsence.CommentTooLong", "The comment is too long.", ErrorType.Validation);

        /// <summary>The stand-in must be someone else.</summary>
        public static readonly Error StandInIsAbsent = new(
            "StaffAbsence.StandInIsAbsent", "The stand-in must be someone else.", ErrorType.Validation);

        /// <summary>The absence was declined or called off.</summary>
        public static readonly Error NotOpen = new(
            "StaffAbsence.NotOpen", "The absence was declined or called off.", ErrorType.Conflict);

        /// <summary>The absence does not wait for a decision.</summary>
        public static readonly Error AlreadyDecided = new(
            "StaffAbsence.AlreadyDecided", "The absence does not wait for a decision.", ErrorType.Conflict);

        /// <summary>The absence is over.</summary>
        public static readonly Error Over = new(
            "StaffAbsence.Over", "The absence is over.", ErrorType.Conflict);
    }

    /// <summary>Errors related to the hours and the pay of the staff.</summary>
    public static class Pay
    {
        /// <summary>Choose the staff member.</summary>
        public static readonly Error UserIdEmpty = new(
            "Pay.UserIdEmpty", "Choose the staff member.", ErrorType.Validation);

        /// <summary>A rate cannot be below zero or this large, and the share is from 0 to 100 percent.</summary>
        public static readonly Error RateOutOfRange = new(
            "Pay.RateOutOfRange", "A rate cannot be below zero or this large, and the share is from 0 to 100 percent.", ErrorType.Validation);

        /// <summary>Enter an amount other than zero, with at most two decimals.</summary>
        public static readonly Error AdjustmentOutOfRange = new(
            "Pay.AdjustmentOutOfRange", "Enter an amount other than zero, with at most two decimals.", ErrorType.Validation);

        /// <summary>Give the reason.</summary>
        public static readonly Error ReasonRequired = new(
            "Pay.ReasonRequired", "Give the reason.", ErrorType.Validation);

        /// <summary>The reason is too long.</summary>
        public static readonly Error ReasonTooLong = new(
            "Pay.ReasonTooLong", "The reason is too long.", ErrorType.Validation);

        /// <summary>The month is not over yet.</summary>
        public static readonly Error MonthNotOver = new(
            "Pay.MonthNotOver", "The month is not over yet.", ErrorType.Conflict);
    }

    /// <summary>Errors related to <see cref="Entities.VehicleEvent"/>.</summary>
    public static class VehicleEvent
    {
        /// <summary>Entry identifier cannot be empty.</summary>
        public static readonly Error IdEmpty = new("VehicleEvent.IdEmpty", "Entry identifier cannot be empty.", ErrorType.Validation);

        /// <summary>Vehicle ID cannot be empty.</summary>
        public static readonly Error VehicleIdEmpty = new(
            "VehicleEvent.VehicleIdEmpty", "Vehicle ID cannot be empty.", ErrorType.Validation);

        /// <summary>Choose what happened.</summary>
        public static readonly Error KindNotDefined = new(
            "VehicleEvent.KindNotDefined", "Choose what happened.", ErrorType.Validation);

        /// <summary>Choose the kind of work.</summary>
        public static readonly Error WorkRequired = new(
            "VehicleEvent.WorkRequired", "Choose the kind of work.", ErrorType.Validation);

        /// <summary>The cost cannot be below zero.</summary>
        public static readonly Error CostNegative = new(
            "VehicleEvent.CostNegative", "The cost cannot be below zero.", ErrorType.Validation);

        /// <summary>The comment is too long.</summary>
        public static readonly Error CommentTooLong = new(
            "VehicleEvent.CommentTooLong", "The comment is too long.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="Entities.Classroom"/>.</summary>
    public static class Classroom
    {
        /// <summary>Branch ID cannot be an empty GUID.</summary>
        public static readonly Error BranchIdEmpty = new(
            "Classroom.BranchIdEmpty", "Branch ID cannot be an empty GUID.", ErrorType.Validation);

        /// <summary>The name of a classroom is required.</summary>
        public static readonly Error NameEmpty = new(
            "Classroom.NameEmpty", "The name of a classroom is required.", ErrorType.Validation);

        /// <summary>The name of a classroom is too long.</summary>
        public static readonly Error NameTooLong = new(
            "Classroom.NameTooLong", "The name of a classroom is too long.", ErrorType.Validation);

        /// <summary>A classroom must seat from 1 to 500 students.</summary>
        public static readonly Error CapacityOutOfRange = new(
            "Classroom.CapacityOutOfRange", "A classroom must seat from 1 to 500 students.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="Entities.NonWorkingDay"/>.</summary>
    public static class NonWorkingDay
    {
        /// <summary>The last day is before the first.</summary>
        public static readonly Error EndBeforeStart = new(
            "NonWorkingDay.EndBeforeStart", "The last day is before the first.", ErrorType.Validation);

        /// <summary>Days off may not last more than 62 days.</summary>
        public static readonly Error TooLong = new(
            "NonWorkingDay.TooLong", "Days off may not last more than 62 days.", ErrorType.Validation);

        /// <summary>The name of the days off is too long.</summary>
        public static readonly Error NameTooLong = new(
            "NonWorkingDay.NameTooLong", "The name of the days off is too long.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="Entities.TopicMaterial"/>.</summary>
    public static class TopicMaterial
    {
        /// <summary>The kind of the material is not valid.</summary>
        public static readonly Error KindNotDefined = new(
            "TopicMaterial.KindNotDefined", "The kind of the material is not valid.", ErrorType.Validation);

        /// <summary>The title of a material is required.</summary>
        public static readonly Error TitleEmpty = new(
            "TopicMaterial.TitleEmpty", "The title of a material is required.", ErrorType.Validation);

        /// <summary>The title of a material is too long.</summary>
        public static readonly Error TitleTooLong = new(
            "TopicMaterial.TitleTooLong", "The title of a material is too long.", ErrorType.Validation);

        /// <summary>The time of a material must be from 1 to 600 minutes.</summary>
        public static readonly Error MinutesOutOfRange = new(
            "TopicMaterial.MinutesOutOfRange", "The time of a material must be from 1 to 600 minutes.", ErrorType.Validation);

        /// <summary>A file material needs its file.</summary>
        public static readonly Error DocumentRequired = new(
            "TopicMaterial.DocumentRequired", "A file material needs its file.", ErrorType.Validation);

        /// <summary>The link must be a web address starting with http or https.</summary>
        public static readonly Error UrlNotValid = new(
            "TopicMaterial.UrlNotValid", "The link must be a web address starting with http or https.", ErrorType.Validation);

        /// <summary>The text of an article is required.</summary>
        public static readonly Error BodyEmpty = new(
            "TopicMaterial.BodyEmpty", "The text of an article is required.", ErrorType.Validation);

        /// <summary>The text of an article is too long.</summary>
        public static readonly Error BodyTooLong = new(
            "TopicMaterial.BodyTooLong", "The text of an article is too long.", ErrorType.Validation);
    }

    /// <summary>Errors related to <see cref="Entities.TopicCredit"/>.</summary>
    public static class TopicCredit
    {
        /// <summary>The comment is too long.</summary>
        public static readonly Error CommentTooLong = new(
            "TopicCredit.CommentTooLong", "The comment is too long.", ErrorType.Validation);

        /// <summary>The check of the topic is not passed.</summary>
        public static readonly Error CheckNotPassed = new(
            "TopicCredit.CheckNotPassed", "The check of the topic is not passed.", ErrorType.Conflict);

        /// <summary>The contract is for a different course.</summary>
        public static readonly Error CourseMismatch = new(
            "TopicCredit.CourseMismatch", "The contract is for a different course.", ErrorType.Validation);

        /// <summary>The contract is not active.</summary>
        public static readonly Error ContractNotActive = new(
            "TopicCredit.ContractNotActive", "The contract is not active.", ErrorType.Conflict);
    }

    /// <summary>Errors related to <see cref="Entities.TopicCheck"/>.</summary>
    public static class TopicCheck
    {
        /// <summary>A check needs from 1 to 30 distinct questions.</summary>
        public static readonly Error QuestionsNotValid = new(
            "TopicCheck.QuestionsNotValid", "A check needs from 1 to 30 distinct questions.", ErrorType.Validation);

        /// <summary>The answers of the check were already sent.</summary>
        public static readonly Error AlreadySubmitted = new(
            "TopicCheck.AlreadySubmitted", "The answers of the check were already sent.", ErrorType.Conflict);
    }
}
