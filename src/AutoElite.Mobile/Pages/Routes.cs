namespace AutoElite.Mobile.Pages;

/// <summary>The routes of the pages in the shell, which the application moves between with absolute routes.</summary>
internal static class Routes
{
    /// <summary>The start page, which chooses the first page.</summary>
    public const string Start = "start";

    /// <summary>The address of the school.</summary>
    public const string School = "school";

    /// <summary>Signing in.</summary>
    public const string SignIn = "sign-in";

    /// <summary>The tabs of the signed-in user.</summary>
    public const string Main = "main";

    /// <summary>The route of the setup of the sign-in code that the school requires before anything else.</summary>
    public const string TwoFactor = "two-factor";

    /// <summary>The route of the signature agreement offered after signing in.</summary>
    public const string Agreement = "agreement";

    /// <summary>The route of the setup of the sign-in code, opened from the security of the account.</summary>
    public const string TwoFactorSetup = "two-factor-setup";

    /// <summary>The route of the password and the email address, opened from the security of the account.</summary>
    public const string Password = "password";

    /// <summary>The home page of the signed-in user, the first tab.</summary>
    public const string Home = Main + "/home";

    /// <summary>The schedule of the signed-in user, a tab.</summary>
    public const string Schedule = Main + "/schedule";

    /// <summary>The studies of a student or of a theory instructor, a tab.</summary>
    public const string Study = Main + "/study";

    /// <summary>A new practice slot of a driving instructor, opened over the schedule with a <see cref="SlotRequest"/>.</summary>
    public const string OfferSlot = "offer-slot";

    /// <summary>
    /// A theory lesson to schedule or move, opened over the schedule or the home page with a <see cref="TheoryLessonRequest"/>.
    /// </summary>
    public const string PlanTheory = "plan-theory";

    /// <summary>The questions of the school for the practice tests, opened over the tab of studies.</summary>
    public const string Questions = "questions";

    /// <summary>A question to write, or to correct with its identifier as a parameter, opened over the questions.</summary>
    public const string Question = "question";

    /// <summary>The progress of a student for their instructor, opened with a <see cref="StudentRequest"/>.</summary>
    public const string Student = "student";

    /// <summary>An exam with its members and results, opened over the schedule with its identifier.</summary>
    public const string Exam = "exam";

    /// <summary>A result of an exam to record or correct, opened over the exam with an <see cref="ExamResultRequest"/>.</summary>
    public const string ExamResult = "exam-result";

    /// <summary>The tasks of a member of the staff, opened over the home page.</summary>
    public const string Tasks = "tasks";

    /// <summary>A task of the staff, opened over the tasks with its identifier.</summary>
    public const string StaffTask = "task";

    /// <summary>The documents of a student, opened over the tab of studies.</summary>
    public const string Documents = "documents";

    /// <summary>Booking a driving lesson, opened over the home page.</summary>
    public const string Booking = "booking";

    /// <summary>The attendance at a theory lesson, opened over the home page with the lesson in the query.</summary>
    public const string Attendance = "attendance";

    /// <summary>The choice of the own instructor of a contract, opened with a <see cref="ContractPracticeRequest"/>.</summary>
    public const string ChooseInstructor = "choose-instructor";

    /// <summary>What a student on the waiting list waits for, opened with a <see cref="ContractPracticeRequest"/>.</summary>
    public const string WaitingList = "waiting-list";

    /// <summary>Cancelling a driving lesson booked, opened with a <see cref="CancelLessonRequest"/>.</summary>
    public const string CancelLesson = "cancel-lesson";

    /// <summary>The typical week of a driving instructor, opened over the schedule.</summary>
    public const string TypicalWeek = "typical-week";

    /// <summary>Completing a driving lesson, opened over the home page with a <see cref="CompletionRequest"/>.</summary>
    public const string Completion = "completion";

    /// <summary>The practice tests of a student, opened over the tab of studies.</summary>
    public const string Tests = "tests";

    /// <summary>A practice test attempt, opened over the tests page with the attempt as a parameter.</summary>
    public const string TestSession = "test-session";

    /// <summary>The notifications of the user, opened from the bell above the tabs.</summary>
    public const string Notifications = "notifications";

    /// <summary>A chat, opened over the tab of chats with a <see cref="ChatRequest"/>.</summary>
    public const string Chat = "chat";

    /// <summary>The people to start a personal chat with, opened over the tab of chats.</summary>
    public const string NewChat = "new-chat";

    /// <summary>The contracts of a student with the progress and the payments, opened over the tab of studies.</summary>
    public const string Contracts = "contracts";

    /// <summary>The change of the password and of the email address, opened over the profile.</summary>
    public const string Security = "security";

    /// <summary>Booking a student on a free slot by a manager, opened over the schedule with a <see cref="BookStudentRequest"/>.</summary>
    public const string BookStudent = "book-student";

    /// <summary>
    /// The card of a student for a manager, opened over the students or the schedule with a <see cref="StudentRequest"/>.
    /// </summary>
    public const string ManagedStudent = "managed-student";

    /// <summary>A payment a manager records, opened over the card of the student with a <see cref="PaymentRequest"/>.</summary>
    public const string Payment = "payment";

    /// <summary>
    /// An attempt at the exam in the traffic police, reported by the student or recorded by a manager, opened over the
    /// studies or the card of the student with a <see cref="StateExamReportRequest"/>.
    /// </summary>
    public const string StateExamReport = "state-exam-report";

    /// <summary>
    /// The medical certificate of a student, opened over the card of the student with a <see cref="MedicalCertificateRequest"/>.
    /// </summary>
    public const string MedicalCertificate = "medical-certificate";

    /// <summary>
    /// How an online payment of a student went, opened over the contracts with a <see cref="PaymentResultRequest"/>.
    /// </summary>
    public const string PaymentResult = "payment-result";

    /// <summary>A topic of the programme of a student, opened over the studies with a <see cref="TopicRequest"/>.</summary>
    public const string TheoryTopic = "theory-topic";

    /// <summary>The test on a topic a student makes up on their own, opened over the topic with a <see cref="TopicRequest"/>.</summary>
    public const string TopicCheck = "topic-check";

    /// <summary>
    /// A theory lesson to cancel, with the topics after it shifted or not, opened over the schedule with a
    /// <see cref="TheoryLessonRequest"/>.
    /// </summary>
    public const string CancelTheoryLesson = "cancel-theory-lesson";

    /// <summary>
    /// A student to transfer to another group of the course, opened over the card of the student with a
    /// <see cref="TransferRequest"/>.
    /// </summary>
    public const string TransferStudent = "transfer-student";

    /// <summary>The leads of a manager or an administrator, a tab.</summary>
    public const string Leads = Main + "/leads";

    /// <summary>The profile and the settings of the user, opened from the avatar above the tabs.</summary>
    public const string Profile = "profile";

    /// <summary>A lesson opened from a list of lessons.</summary>
    public const string Lesson = "lesson";

    /// <summary>The personal details of the user, opened from the profile.</summary>
    public const string Personal = "personal";

    /// <summary>The settings of the school as a menu of sections, opened from the profile of an administrator.</summary>
    public const string SchoolSettings = "school-settings";

    /// <summary>The profile of the school, a section of its settings.</summary>
    public const string ProfileSettings = "settings-profile";

    /// <summary>The contract and money, a section of the settings of the school.</summary>
    public const string MoneySettings = "settings-money";

    /// <summary>The practice, a section of the settings of the school.</summary>
    public const string PracticeSettings = "settings-practice";

    /// <summary>A list of the school, opened over its settings with a <c>SchoolList</c>.</summary>
    public const string SchoolList = "school-list";

    /// <summary>What each role may do, a section of the settings of the school.</summary>
    public const string RolePermissions = "role-permissions";

    /// <summary>The photo of the profile cut from a picture, opened from the profile with a <see cref="NewPhotoRequest"/>.</summary>
    public const string NewPhoto = "new-photo";

    /// <summary>The profile photo of a person shown whole, opened from their avatar with a <see cref="PhotoViewerRequest"/>.</summary>
    public const string PhotoViewer = "photo-viewer";

    /// <summary>A lead for a manager, opened over the leads with a <see cref="LeadRequest"/>.</summary>
    public const string Lead = "lead";

    /// <summary>A lead that a manager records from a call or a visit, opened over the leads.</summary>
    public const string NewLead = "new-lead";

    /// <summary>The payments waiting for their money and the debts of the students, for the office.</summary>
    public const string Money = "money";

    /// <summary>The move of a booked driving lesson, opened from the card of a student with a <see cref="MoveLessonRequest"/>.</summary>
    public const string MoveLesson = "move-lesson";

    /// <summary>The summary of the school for the office.</summary>
    public const string Summary = "summary";

    /// <summary>The hub of the practice of the questions, for a student.</summary>
    public const string Practice = "practice";

    /// <summary>A practice of the questions, opened from its hub with a <see cref="PracticeRequest"/>.</summary>
    public const string PracticeSession = "practice-session";

    /// <summary>The cars of the school, or those of the instructor.</summary>
    public const string Vehicles = "vehicles";

    /// <summary>A car with its papers, services and journal.</summary>
    public const string Vehicle = "vehicle";

    /// <summary>A new entry of the journal of a car.</summary>
    public const string JournalEntry = "journal-entry";

    /// <summary>A new task.</summary>
    public const string NewTask = "new-task";

    /// <summary>The hours and the pay of the user.</summary>
    public const string MyPay = "my-pay";

    /// <summary>The absences of the user, and entering one.</summary>
    public const string Absence = "absence";

    /// <summary>The booked lessons that need another car, instructor or time.</summary>
    public const string LessonsToMove = "lessons-to-move";

    // How often and how long a navigation waits for one that the shell is still finishing.
    private const int NavigationAttempts = 20;
    private static readonly TimeSpan _navigationRetryDelay = TimeSpan.FromMilliseconds(50);

    /// <summary>
    /// Shows a page in place of the current one, with no way back. When the shell is still finishing another
    /// navigation, such as its first one, it refuses a new one ("Pending Navigations still processing"); the
    /// navigation then waits a moment and tries again.
    /// </summary>
    /// <param name="route">The route of the page.</param>
    /// <returns>A task that completes when the page is shown.</returns>
    public static async Task GoToAsync(string route)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await Shell.Current.GoToAsync("//" + route);

                return;
            }
            catch (Exception exception) when (attempt < NavigationAttempts
                && exception.Message.Contains("Pending Navigations", StringComparison.Ordinal))
            {
                await Task.Delay(_navigationRetryDelay);
            }
        }
    }

    /// <summary>Opens a page over the current one, which the back button returns to.</summary>
    /// <param name="route">The route of the page.</param>
    /// <returns>A task that completes when the page is shown.</returns>
    public static Task OpenAsync(string route) => Shell.Current.GoToAsync(route);

    /// <summary>
    /// Gives where a signed-in user goes: to the setup of the sign-in code if the school requires it of them, then to
    /// the signature agreement if an edition waits to be accepted, otherwise home.
    /// </summary>
    /// <param name="mustSetUpTwoFactor">Whether the user must set up the sign-in code first.</param>
    /// <param name="hasAgreementToAccept">Whether an edition of the signature agreement waits to be accepted.</param>
    /// <returns>The route.</returns>
    public static string AfterSignIn(bool mustSetUpTwoFactor, bool hasAgreementToAccept) =>
        mustSetUpTwoFactor ? TwoFactor : hasAgreementToAccept ? Agreement : Home;

    /// <summary>Opens a page over the current one and passes it parameters, which need no escaping.</summary>
    /// <param name="route">The route of the page.</param>
    /// <param name="parameters">The parameters, which the page receives in <see cref="IQueryAttributable"/>.</param>
    /// <returns>A task that completes when the page is shown.</returns>
    public static Task OpenAsync(string route, IDictionary<string, object> parameters) =>
        Shell.Current.GoToAsync(route, parameters);

    /// <summary>
    /// Shows a page in place of the one opened over the tabs, with its parameters, so that the back button skips the
    /// page that chose it.
    /// </summary>
    /// <param name="route">The route of the page.</param>
    /// <param name="parameters">The parameters, which the page receives in <see cref="IQueryAttributable"/>.</param>
    /// <returns>A task that completes when the page is shown.</returns>
    public static Task ReplaceAsync(string route, IDictionary<string, object> parameters) =>
        Shell.Current.GoToAsync("../" + route, parameters);
}
