using AutoElite.Application.DrivingPractice;
using AutoElite.Application.DrivingSlots.BookDrivingSlot;
using AutoElite.Application.DrivingSlots.CancelDrivingBooking;
using AutoElite.Application.DrivingSlots.CompleteDrivingLesson;
using AutoElite.Application.DrivingSlots.ForgiveMissedLesson;
using AutoElite.Application.DrivingSlots.MarkDrivingNoShow;
using AutoElite.Application.DrivingSlots.OfferDrivingSlot;
using AutoElite.Application.DrivingSlots.RateDrivingLesson;
using AutoElite.Application.DrivingSlots.WithdrawDrivingSlot;
using AutoElite.Application.Exams.RecordPracticeExamResult;
using AutoElite.Application.Exams.ScheduleExam;
using AutoElite.Application.Exams.StartExamTest;
using AutoElite.Application.Practice;
using AutoElite.Application.Practice.AnswerPracticeQuestion;
using AutoElite.Application.Practice.GetPracticeQuestions;
using AutoElite.Application.StaffTasks;
using AutoElite.Application.StaffTasks.CompleteStaffTask;
using AutoElite.Application.StaffTasks.CreateStaffTask;
using AutoElite.Application.StaffTasks.StartStaffTask;
using AutoElite.Application.StudentPaths.Admission;
using AutoElite.Application.StudentPaths;
using AutoElite.Application.StudentPaths.Certificate;
using AutoElite.Application.StudentPaths.GetStudentPath;
using AutoElite.Application.StudentPaths.MedicalCertificates;
using AutoElite.Application.StudentPaths.StateExam;
using AutoElite.Application.TestSessions.AnswerTestQuestion;
using AutoElite.Application.TestSessions.GetTestSession;
using AutoElite.Application.TestSessions.StartTest;
using AutoElite.Application.Theory;
using AutoElite.Application.TheoryLessons.MarkAttendance;
using AutoElite.Application.TheoryLessons.ScheduleTheoryLesson;
using AutoElite.Domain.Entities;

namespace AutoElite.API.DemoData;

/// <content>
/// The training of the demo groups: the theory lessons with the attendance, the driving lessons with grades, notes and
/// ratings, the exams, the mock tests, the practice of the questions and the tasks of the staff.
/// </content>
internal sealed partial class DemoDataSeeder
{
    // What a student writes about their lessons.
    private static readonly string[] _reviews =
    [
        "Спасибо, всё понятно", "Спокойно объясняет, не кричит", "Наконец получилась парковка", "Хорошо разобрали перекрёстки",
        "Немного опоздали с началом, но отъездили всё время", "Показал, как чувствовать сцепление"
    ];

    private static readonly Guid[] _skills =
    [
        BuiltInListItems.VehicleControl.Id, BuiltInListItems.GearShifting.Id, BuiltInListItems.Manoeuvring.Id,
        BuiltInListItems.TrafficRules.Id, BuiltInListItems.Observation.Id, BuiltInListItems.CityDriving.Id
    ];

    private static readonly string[] _notes =
    [
        "Уверенно трогается на подъёме, поработать над парковкой задним ходом.",
        "Хорошо держит полосу, нужно чаще смотреть в зеркала.",
        "Отработали нерегулируемые перекрёстки, к экзамену почти готов.",
        "Плавно тормозит, но поздно включает поворотник.",
        "Змейка и эстакада без ошибок, в следующий раз выезжаем в город."
    ];

    // The students of B-1 who sit the internal exams before the end of the course.
    private static readonly string[] _examTakers = ["student1", "student2", "student4", "student5"];

    // Theory in the evening, two academic hours a lesson through the programme of the course, three weeks back and three
    // ahead: B-1 on Mondays, Wednesdays and Fridays, B-2 on Tuesdays and Thursdays, each in the classroom of its branch.
    // The instructor marks the attendance after each lesson held, of the students in the group that day, with a few
    // away; the next lesson of B-1 is held online. One who missed a topic comes to B-2 as a guest, another had it counted.
    private async Task PlanTheoryAsync(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var central = 0;
        var north = 0;
        Guid? nextCentral = null;
        Guid? nextNorth = null;
        for (var day = school.Start.AddDays(1); day <= school.Today.AddDays(DaysAhead); day = day.AddDays(1))
        {
            if (day == school.Today)
                continue;

            if (day.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Wednesday or DayOfWeek.Friday)
            {
                var lessonId = await ScheduleAsync(
                    school.Theory, school.CentralGroupId, school.CentralClassroomId, day, central++, CentralMarks);
                nextCentral ??= day > school.Today ? lessonId : null;
            }
            else if (day.DayOfWeek is DayOfWeek.Tuesday or DayOfWeek.Thursday)
            {
                var lessonId = await ScheduleAsync(
                    school.NorthTheory, school.NorthGroupId, school.NorthClassroomId, day, north++, NorthMarks);
                nextNorth ??= day > school.Today ? lessonId : null;
            }
        }

        if (nextCentral is { } online)
        {
            await SendAsync(
                school.Theory, new ChangeLessonSettingCommand(online, LessonFormat.Online, null, CentralVideoLink), cancellationToken);
        }

        // The student who was ill when B-1 went through the road signs comes to the next lesson of B-2 on them; the one
        // who missed a lesson on the general provisions had the topic counted individually.
        var lastEvening = school.UtcOf(school.Today.AddDays(-1), 21, 0);
        if (nextNorth is { } guestLesson)
        {
            timeline.At(lastEvening, () => SendAsync(
                school.Administrator, new AddLessonGuestCommand(guestLesson, school.Contracts["student2"]), cancellationToken));
        }

        timeline.At(lastEvening, () => SendAsync(
            school.Theory,
            new CreditTopicCommand(
                school.Contracts["student4"], school.TopicIds[0], school.Today.AddDays(-1), "Отработал индивидуально с преподавателем"),
            cancellationToken));

        async Task<Guid> ScheduleAsync(
            DemoCaller instructor,
            Guid groupId,
            Guid classroomId,
            DateOnly day,
            int lesson,
            Func<DateOnly, int, AttendanceMark[]> marks)
        {
            var (topicId, firstHour) = PartOf(school, lesson);
            var start = school.UtcOf(day, 18, 30);
            var lessonId = await SendAsync(
                instructor,
                new ScheduleTheoryLessonCommand(groupId, topicId, start, start.Add(LessonLength)),
                cancellationToken);
            await SendAsync(
                instructor,
                new ChangeLessonTopicsCommand(lessonId, [new LessonPartInput(topicId, firstHour, firstHour + LessonHours - 1)]),
                cancellationToken);
            await SendAsync(
                instructor, new ChangeLessonSettingCommand(lessonId, LessonFormat.InPerson, classroomId, null), cancellationToken);
            if (day < school.Today)
            {
                timeline.At(start.Add(LessonLength).AddMinutes(5), () => SendAsync(
                    instructor, new MarkAttendanceCommand(lessonId, marks(day, lesson)), cancellationToken));
            }

            return lessonId;
        }

        // The group B-1 that day: the one who left until the week they left, the newcomer from the day they came.
        AttendanceMark[] CentralMarks(DateOnly day, int lesson)
        {
            List<AttendanceMark> marks =
            [
                new(school.Contracts["student1"], true),
                new(school.Contracts["student2"], lesson != SignsLessonMissed, lesson == SignsLessonMissed ? "Болела" : null),
                new(school.Contracts["student4"], lesson % 4 != 1),
                new(school.Contracts["student5"], true)
            ];
            if (day < school.Today.AddDays(-7))
                marks.Add(new(school.Contracts["student7"], lesson % 3 != 2));

            if (day >= school.Today.AddDays(-2))
                marks.Add(new(school.Contracts["student3"], true));

            return [.. marks];
        }

        AttendanceMark[] NorthMarks(DateOnly day, int lesson) =>
        [
            new(school.Contracts[DemoCatalog.NorthManager.Login], lesson != 3, lesson == 3 ? "Командировка" : null),
            new(school.Contracts["student8"], true)
        ];
    }

    // Driving on the weekdays of the three weeks behind. In the centre the students of the manual car book their
    // lessons the evening before, the instructor completes them with grades and notes, one student once did not come, one
    // cancelled too late and got the hours back, and the first rates their lessons; in the north the two students of the
    // automatic car drive in turns.
    private async Task PlanPastDrivingAsync(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var weekday = 0;
        for (var day = school.Start.AddDays(1); day < school.Today; day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            List<(Guid SlotId, string Login, DateTime Start, DemoCaller Instructor)> lessons = [];
            var eveningBefore = school.UtcOf(day.AddDays(-1), 19, 0);
            async Task OfferAsync(DemoCaller instructor, Guid vehicleId, Guid placeId, int hour, string login)
            {
                var startUtc = school.UtcOf(day, hour, 0);
                var slotId = await SendAsync(
                    instructor,
                    new OfferDrivingSlotCommand(vehicleId, startUtc, startUtc.AddMinutes(90), placeId),
                    cancellationToken);
                timeline.At(eveningBefore, () => SendAsync(
                    school.Students[login], new BookDrivingSlotCommand(slotId, school.Contracts[login]), cancellationToken));
                lessons.Add((slotId, login, startUtc, instructor));
            }

            if (weekday % 2 == 0)
                await OfferAsync(school.Driving, school.Vesta, school.CentralPlaceId, 9, "student1");
            if (weekday % 3 == 1)
                await OfferAsync(school.Driving, school.Vesta, school.CentralPlaceId, 11, "student2");
            if (weekday % 2 == 1)
                await OfferAsync(school.Driving, school.Vesta, school.CentralPlaceId, 13, "student4");
            if (weekday % 3 == 0)
                await OfferAsync(school.Driving, school.Vesta, school.MeetingPlaceId, 15, "student5");
            if (weekday % 4 == 2 && day < school.Today.AddDays(-7))
                await OfferAsync(school.Driving, school.Vesta, school.CentralPlaceId, 17, "student7");
            if (weekday % 2 == 0)
                await OfferAsync(school.NorthDriving, school.Solaris, school.NorthPlaceId, 10, DemoCatalog.NorthManager.Login);
            if (weekday % 2 == 1)
                await OfferAsync(school.NorthDriving, school.Solaris, school.NorthPlaceId, 12, "student8");

            foreach (var (slotId, login, start, instructor) in lessons)
            {
                var grade = 3 + ((weekday + login.Length) % 3);
                var note = _notes[(weekday + login[^1]) % _notes.Length];
                var isNoShow = login == "student2" && weekday == 4;
                if (login == "student4" && weekday == 5)
                {
                    PlanLateCancellation(slotId, login, start);

                    continue;
                }

                timeline.At(start.AddMinutes(95), async () =>
                {
                    if (isNoShow)
                    {
                        await SendAsync(
                            instructor,
                            new MarkDrivingNoShowCommand(slotId, "Не пришла на занятие", "Телефон не отвечал, ждал 20 минут"),
                            cancellationToken);

                        return;
                    }

                    await CompleteAsync(instructor, slotId, grade, note, OdometerAt(start), cancellationToken);
                    if (login == "student1")
                    {
                        await SendAsync(
                            school.Students[login], new RateDrivingLessonCommand(slotId, grade >= 4 ? 5 : 4, _reviews[start.Day % _reviews.Length]),
                            cancellationToken);
                    }
                    else if (login == "student8" && grade >= 4)
                    {
                        await SendAsync(
                            school.Students[login], new RateDrivingLessonCommand(slotId, 5, "Great lesson, thank you!"), cancellationToken);
                    }
                });
            }

            weekday++;
        }

        // Cancelled two hours before the start, so the hours burned; the next day the manager gave them back.
        void PlanLateCancellation(Guid slotId, string login, DateTime start)
        {
            timeline.At(start.AddHours(-2), async () =>
            {
                await SendAsync(school.Students[login], new CancelDrivingBookingCommand(slotId, "Заболела"), cancellationToken);
                await SendAsync(school.Driving, new WithdrawDrivingSlotCommand(slotId, "Ученица отменила занятие"), cancellationToken);
            });
            timeline.At(start.AddDays(1), async () =>
            {
                var lessons = await QueryAsync(
                    school.Manager, new GetContractDrivingLessonsQuery(school.Contracts[login]), cancellationToken);
                var missed = lessons.Single(lesson => lesson.Slot.Id == slotId).Booking.Id;
                await SendAsync(
                    school.Manager, new ForgiveMissedLessonCommand(slotId, missed, "Принесла справку от врача"), cancellationToken);
            });
        }

        // About fifty kilometres a working day.
        int OdometerAt(DateTime start) => 41_200 + ((int)(start - school.UtcOf(school.Start, 0, 0)).TotalHours * 2);
    }

    // The own instructors of the students of the centre and of the north. The first student sees the grades of the skills
    // the instructor opened.
    private async Task ChooseInstructorsAsync(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        foreach (var login in new[] { "student1", "student2", "student4", "student5", "student7" })
        {
            await SendAsync(
                school.Manager, new ChooseOwnInstructorCommand(school.Contracts[login], school.Driving.UserId), cancellationToken);
        }

        foreach (var login in new[] { DemoCatalog.NorthManager.Login, "student8" })
        {
            await SendAsync(
                school.Administrator, new ChooseOwnInstructorCommand(school.Contracts[login], school.NorthDriving.UserId), cancellationToken);
        }

        timeline.At(school.UtcOf(school.Today.AddDays(-4), 20, 0), () => SendAsync(
            school.Driving, new OpenSkillsCommand(school.Contracts["student1"], [.. _skills.Take(5)]), cancellationToken));
    }

    // The lessons of the graduate long ago: every other weekday in the evening from a day, each completed with grades.
    private async Task OfferPastLessonsAsync(
        DemoSchool school, DemoTimeline timeline, string login, DateOnly from, int count, CancellationToken cancellationToken)
    {
        var day = from;
        for (var lesson = 0; lesson < count; day = day.AddDays(2))
        {
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            var startUtc = school.UtcOf(day, 17, 0);
            var slotId = await SendAsync(
                school.Driving, new OfferDrivingSlotCommand(school.Vesta, startUtc, startUtc.AddMinutes(90), school.CentralPlaceId),
                cancellationToken);
            timeline.At(startUtc.AddHours(-22), () => SendAsync(
                school.Students[login], new BookDrivingSlotCommand(slotId, school.Contracts[login]), cancellationToken));
            var grade = 4 + (lesson % 2);
            var note = _notes[lesson % _notes.Length];
            timeline.At(startUtc.AddMinutes(95), () => CompleteAsync(school.Driving, slotId, grade, note, null, cancellationToken));
            lesson++;
        }
    }

    private async Task CompleteAsync(
        DemoCaller instructor, Guid slotId, int grade, string note, int? odometerKm, CancellationToken cancellationToken) =>
        await SendAsync(
            instructor,
            new CompleteDrivingLessonCommand(
                slotId,
                1.5m,
                [.. _skills.Select((skill, index) => new SkillGradeInput(skill, Math.Clamp(grade + (index % 2), 1, 5)))],
                note,
                grade == 3 ? "Нервничает в плотном потоке, маршрут подбирать спокойнее" : null,
                odometerKm),
            cancellationToken);

    // Two lessons of today that have begun and wait for the instructor, booked by the first two students one after the
    // other: one to complete with grades, one to mark missed.
    private async Task OfferStartedDrivingAsync(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var latest = LatestLessonStart(school);
        foreach (var (lessonStart, login) in new[] { (latest, "student1"), (latest.AddMinutes(-90), "student2") })
        {
            var slotId = await SendAsync(
                school.Driving,
                new OfferDrivingSlotCommand(school.Vesta, lessonStart, lessonStart.AddMinutes(90), school.CentralPlaceId),
                cancellationToken);
            timeline.At(lessonStart.AddHours(-20), () => SendAsync(
                school.Students[login], new BookDrivingSlotCommand(slotId, school.Contracts[login]), cancellationToken));
            var student = DemoCatalog.Students.Single(person => person.Login == login);
            school.Facts.Add(
                "driving",
                $"Сегодня в {school.LocalOf(lessonStart):HH:mm} — занятие ({student.LastName} {student.FirstName}), "
                + "ждёт отметки инструктора.");
        }
    }

    // The start of the later of the two lessons of today that wait for the instructor: two hours before now, on the half
    // hour.
    private static DateTime LatestLessonStart(DemoSchool school)
    {
        var halfHour = TimeSpan.FromMinutes(30).Ticks;

        return new DateTime(school.Now.Ticks - (school.Now.Ticks % halfHour), DateTimeKind.Utc).AddHours(-2);
    }

    // The exams: of the group B-1 a theory exam three days ago, a practice exam earlier today with two results
    // recorded, and the retake ahead; of B-2 a theory exam ahead.
    private async Task PlanExamsAsync(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var theoryAt = school.UtcOf(school.Today.AddDays(-3), 17, 0);
        var theoryExamId = await SendAsync(
            school.Theory,
            new ScheduleExamCommand(school.CentralGroupId, ExamKind.Theory, theoryAt, school.ExamTemplateId),
            cancellationToken);
        // Today, on the hour, as an exam is set for a round time, and over before the lessons of the morning begin, as the
        // students of those lessons are of the same group and cannot be at both.
        var firstLesson = LatestLessonStart(school).AddMinutes(-90);
        var practiceAt = new DateTime(
            firstLesson.Year, firstLesson.Month, firstLesson.Day, firstLesson.Hour, 0, 0, DateTimeKind.Utc).AddHours(-1);
        var practiceExamId = await SendAsync(
            school.Theory,
            new ScheduleExamCommand(
                school.CentralGroupId, ExamKind.Practice, practiceAt, ExaminerId: school.Driving.UserId, DurationMinutes: 60),
            cancellationToken);
        var retakeAt = school.UtcOf(school.Today.AddDays(10), 17, 0);
        await SendAsync(
            school.Theory,
            new ScheduleExamCommand(school.CentralGroupId, ExamKind.Theory, retakeAt, school.ExamTemplateId),
            cancellationToken);
        var northAt = school.UtcOf(school.Today.AddDays(14), 18, 0);
        await SendAsync(
            school.NorthTheory,
            new ScheduleExamCommand(school.NorthGroupId, ExamKind.Theory, northAt, school.ExamTemplateId),
            cancellationToken);

        // The medical certificates the students brought: the second one's ends soon, so she and the curator are reminded.
        timeline.At(theoryAt.AddDays(-2), async () =>
        {
            foreach (var (login, number, issuedDaysAgo) in new[]
                     { ("student1", "МС-4417", 200), ("student2", "МС-3902", 355), ("student4", "МС-5120", 60), ("student5", "МС-4876", 100) })
            {
                var issuedOn = school.Today.AddDays(-issuedDaysAgo);
                await SendAsync(
                    school.Manager,
                    new SetMedicalCertificateCommand(school.Students[login].UserId, number, "B", issuedOn, issuedOn.AddYears(1), null),
                    cancellationToken);
            }
        });

        // The group sits its internal exams before the end of the course, so the students are not admitted by the rules of
        // the school; the manager admits them by hand the day before, with the reason.
        timeline.At(theoryAt.AddDays(-1), async () =>
        {
            foreach (var login in _examTakers)
            {
                await SendAsync(
                    school.Manager,
                    new AdmitStudentManuallyCommand(
                        school.Contracts[login], "Группа сдаёт внутренний экзамен до конца курса по решению руководителя школы"),
                    cancellationToken);
            }
        });
        timeline.At(theoryAt.AddMinutes(5), async () =>
        {
            foreach (var (login, mistakes) in new[] { ("student1", 1), ("student2", 3), ("student4", 4), ("student5", 0) })
            {
                var sessionId = await SendAsync(
                    school.Students[login], new StartExamTestCommand(theoryExamId, school.Contracts[login]), cancellationToken);
                await AnswerAsync(school.Students[login], sessionId, mistakes, cancellationToken);
            }
        });
        timeline.At(practiceAt.AddMinutes(50), () => SendAsync(
            school.Driving,
            new RecordPracticeExamResultCommand(practiceExamId, school.Contracts["student5"], true, 98, "Чисто, без замечаний"),
            cancellationToken));
        timeline.At(practiceAt.AddMinutes(80), () => SendAsync(
            school.Driving,
            new RecordPracticeExamResultCommand(
                practiceExamId, school.Contracts["student1"], true, 92, "Уверенно, одна мелкая ошибка на парковке"),
            cancellationToken));

        // The fifth student, who passed both parts, gets the certificate of training with the next number at once, which
        // completes her contract, and is booked for the theory in the traffic police next week.
        // Early in the morning the exam was still yesterday, and so is the date of the certificate.
        var certifiedAt = practiceAt.AddMinutes(100);
        timeline.At(certifiedAt, async () =>
        {
            var path = await WaitForInternalExamAsync(school, "student5", cancellationToken);
            await RetryOnConflictAsync(
                () => SendAsync(
                    school.Manager,
                    new IssueCertificateCommand(
                        school.Contracts["student5"],
                        path.Rules.SuggestedCertificateNumber ?? "000124",
                        DateOnly.FromDateTime(school.LocalOf(certifiedAt))),
                    cancellationToken),
                cancellationToken);
        });
        timeline.At(practiceAt.AddMinutes(110), () => SendAsync(
            school.Manager,
            new RecordStateExamAttemptCommand(
                school.Contracts["student5"], ExamKind.Theory, StateExamOutcome.Planned, school.Today.AddDays(8), new TimeOnly(9, 30), null,
                "МРЭО ГИБДД № 3"),
            cancellationToken));

        var retake = school.LocalOf(retakeAt);
        school.Facts.Add(
            "student2", $"Не сдала экзамен по теории {school.LocalOf(theoryAt):dd.MM}; пересдача {retake:dd.MM} в {retake:HH:mm}.");
        school.Facts.Add("student2", "Медсправка заканчивается через 10 дней: ей и куратору пришло напоминание.");
        school.Facts.Add("student5", "Выдано свидетельство об обучении, договор завершён; записана на теорию в ГИБДД через 8 дней.");
        school.Facts.Add("student4", $"Пересдача экзамена по теории {retake:dd.MM} в {retake:HH:mm}.");
        school.Facts.Add("student5", $"Практический экзамен начался сегодня в {school.LocalOf(practiceAt):HH:mm}, результат «сдал».");
        school.Facts.Add("theory", $"Пересдача экзамена B-1 по теории {retake:dd.MM}.");
        school.Facts.Add("theory2", $"Экзамен B-2 по теории {school.LocalOf(northAt):dd.MM} в {school.LocalOf(northAt):HH:mm}.");
        school.Facts.Add("driving", "Практический экзамен B-1 сегодня: результаты Волковой и Козловой ещё не внесены.");
    }

    // Waits until both parts of the internal exam of a student count as passed, the result of the theory exam being recorded
    // by the outbox once the test is finished, and gives the way of the student then.
    private async Task<StudentPathDetails> WaitForInternalExamAsync(DemoSchool school, string login, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + _groupChatWait;
        while (true)
        {
            var path = await QueryAsync(school.Manager, new GetStudentPathQuery(school.Contracts[login]), cancellationToken);
            if (path.InternalExam.TheoryPassedOn is not null && path.InternalExam.PracticePassedOn is not null)
                return path;

            if (DateTime.UtcNow > deadline)
                throw new InvalidOperationException($"The internal exam of {login} did not count as passed in time.");

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }
    }

    // Sends a command again while the outbox, recording the results of the exam in the background, changes the same
    // contract at the same moment.
    private static async Task RetryOnConflictAsync(Func<Task> send, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await send();

                return;
            }
            catch (InvalidOperationException exception)
                when (attempt < 10 && exception.Message.Contains("Concurrency.Conflict", StringComparison.Ordinal))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
            }
        }
    }

    // The mock tests the students took at home in the evening, passed and failed.
    private void PlanTests(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        (string Login, int DaysAgo, int Mistakes)[] tests =
            [("student1", 15, 4), ("student1", 10, 1), ("student2", 5, 0), ("student4", 12, 5), ("student4", 6, 3), ("student8", 4, 1)];
        foreach (var (login, daysAgo, mistakes) in tests)
        {
            timeline.At(school.UtcOf(school.Today.AddDays(-daysAgo), 21, 0), async () =>
            {
                var sessionId = await SendAsync(
                    school.Students[login], new StartTestCommand(school.Contracts[login], school.ExamTemplateId), cancellationToken);
                await AnswerAsync(school.Students[login], sessionId, mistakes, cancellationToken);
            });
        }
    }

    // The practice of the questions: the first student ran a marathon with a few mistakes, the fourth practised the
    // signs, so that both have questions under «Мои ошибки».
    private void PlanPractice(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        timeline.At(school.UtcOf(school.Today.AddDays(-5), 20, 0), () => PractiseAsync(
            school, "student1", PracticeMode.Marathon, null, 15, everyWrong: 4, cancellationToken));
        timeline.At(school.UtcOf(school.Today.AddDays(-2), 21, 0), () => PractiseAsync(
            school, "student4", PracticeMode.Topic, school.TopicIds[1], 8, everyWrong: 3, cancellationToken));
    }

    private async Task PractiseAsync(
        DemoSchool school, string login, PracticeMode mode, Guid? topicId, int count, int everyWrong, CancellationToken cancellationToken)
    {
        var student = school.Students[login];
        var contractId = school.Contracts[login];
        var page = await QueryAsync(student, new GetPracticeQuestionsQuery(contractId, mode, topicId, 7, 0, count), cancellationToken);
        var index = 0;
        foreach (var question in page.Questions)
        {
            var right = CorrectOptionsOf(question.Text);
            var wrong = ++index % everyWrong == 0;
            var option = question.Options.FirstOrDefault(option => right.Contains(option.Text) != wrong) ?? question.Options[0];
            await SendAsync(student, new AnswerPracticeQuestionCommand(contractId, question.Id, option.Id), cancellationToken);
        }
    }

    // The tasks of the staff: one overdue, one started, one recurring, one on review with
    // comments, one the instructor set for themselves, a few coming and one done.
    private async Task PlanTasksAsync(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var today = school.Today;
        Task<Guid> Task(DemoCaller author, string title, string? description, DemoCaller assignee, DateOnly due, int hour,
            EntityKind? kind = null, Guid? subjectId = null, TaskRecurrence recurrence = TaskRecurrence.None,
            TaskPriority priority = TaskPriority.Normal, bool needsReview = false, params Guid[] watcherIds) =>
            SendAsync(author, new CreateStaffTaskCommand(
                title, description, assignee.UserId, school.UtcOf(due, hour, 0), kind, subjectId, recurrence, priority, needsReview,
                watcherIds), cancellationToken);

        await Task(school.Manager, "Пройти техосмотр Lada Vesta", "Записаться на техосмотр и привезти диагностическую карту в офис.",
            school.Driving, today.AddDays(-1), 18, EntityKind.Vehicle, school.Vesta,
            priority: TaskPriority.Urgent);
        var started = await Task(school.Manager, "Подготовить маршрут к экзамену",
            "Прокатать экзаменационный маршрут с учениками, которые готовятся к ГИБДД.", school.Driving, today.AddDays(3), 18);
        await Task(school.Manager, "Сдать путевые листы", null, school.Driving, today.AddDays(2), 12, recurrence: TaskRecurrence.Weekly);
        await Task(school.Manager, "Проверить посещаемость группы B-1", "Позвонить ученикам, пропустившим больше двух занятий.",
            school.Theory, today.AddDays(2), 18, EntityKind.StudyGroup, school.CentralGroupId);
        var done = await Task(school.Manager, "Подготовить билеты к пробному экзамену", null, school.Theory, today.AddDays(-4), 18);
        await Task(school.Manager, "Забрать Kia Rio после замены резины", null, school.SecondDriving, today.AddDays(1), 12,
            EntityKind.Vehicle, school.Rio);
        await Task(school.Administrator, "Обновить стенд с ценами в Северном", "Повесить новый прайс на курсы A и восстановление навыков.",
            school.NorthManager, today.AddDays(5), 18);

        var checkedTask = await Task(school.Administrator, "Договор с автодромом «Юг»", "Согласовать цену и часы на весну.",
            school.Manager, today.AddDays(4), 18, priority: TaskPriority.High, needsReview: true, watcherIds: school.Driving.UserId);
        await Task(school.Driving, "Купить конусы для площадки", null, school.Driving, today.AddDays(6), 18);

        timeline.At(school.UtcOf(today.AddDays(-5), 11, 0), () => SendAsync(
            school.Theory, new CompleteStaffTaskCommand(done), cancellationToken));
        timeline.At(school.UtcOf(today.AddDays(-2), 10, 0), () => SendAsync(
            school.Manager, new AddStaffTaskCommentCommand(checkedTask, "Отправил им наши условия, ответят до обеда."), cancellationToken));
        timeline.At(school.UtcOf(today.AddDays(-2), 11, 0), () => SendAsync(
            school.Administrator, new AddStaffTaskCommentCommand(checkedTask, "Хорошо, проверю вечером."), cancellationToken));
        timeline.At(school.UtcOf(today.AddDays(-1), 15, 0), () => SendAsync(
            school.Manager, new CompleteStaffTaskCommand(checkedTask), cancellationToken));
        timeline.At(school.UtcOf(today.AddDays(-1), 12, 0), () => SendAsync(
            school.Driving, new StartStaffTaskCommand(started), cancellationToken));
    }

    // The driving lessons of the next two weeks: the manual car of the centre in the morning and the afternoon, the
    // automatic of the centre and the car of the north; the students book up to two each, and the instructor books one.
    // Then the typical week of the instructor of the centre opens the windows of the Saturdays, and a student waits for one
    // in the evening.
    private async Task OfferFutureDrivingAsync(DemoSchool school, CancellationToken cancellationToken)
    {
        await SendAsync(
            school.Manager,
            new ChooseOwnInstructorCommand(school.Contracts["student3"], school.SecondDriving.UserId),
            cancellationToken);
        var weekday = 0;
        for (var day = school.Today.AddDays(1); weekday < 10; day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            async Task OfferAsync(
                DemoCaller instructor, Guid vehicleId, Guid placeId, int hour, string? login, string? staffComment = null)
            {
                var startUtc = school.UtcOf(day, hour, 0);
                var slotId = await SendAsync(
                    instructor,
                    new OfferDrivingSlotCommand(vehicleId, startUtc, startUtc.AddMinutes(90), placeId),
                    cancellationToken);
                if (login is not null)
                {
                    await SendAsync(
                        staffComment is null ? school.Students[login] : instructor,
                        new BookDrivingSlotCommand(slotId, school.Contracts[login], staffComment),
                        cancellationToken);
                }
            }

            await OfferAsync(school.Driving, school.Vesta, school.CentralPlaceId, 9, weekday is 0 or 2 ? "student1" : null);
            await OfferAsync(school.Driving, school.Vesta, school.CentralPlaceId, 11, weekday == 1 ? "student2" : null);
            await OfferAsync(school.Driving, school.Vesta, school.CentralPlaceId, 13, weekday is 1 or 3 ? "student4" : null);
            await OfferAsync(
                school.Driving,
                school.Vesta,
                school.MeetingPlaceId,
                15,
                weekday == 3 ? "student2" : null,
                "Едем по экзаменационному маршруту, повторим разворот и парковку");
            await OfferAsync(school.SecondDriving, school.Rio, school.CentralPlaceId, 10, weekday == 1 ? "student3" : null);
            await OfferAsync(school.SecondDriving, school.Rio, school.CentralPlaceId, 14, weekday == 2 ? "student3" : null);
            await OfferAsync(
                school.NorthDriving, school.Solaris, school.NorthPlaceId, 10, weekday is 0 or 2 ? DemoCatalog.NorthManager.Login : null);
            await OfferAsync(school.NorthDriving, school.Solaris, school.NorthPlaceId, 12, weekday is 1 or 3 ? "student8" : null);
            if (weekday == 1)
                school.Facts.Add("student3", $"Первое занятие на автомате {day:dd.MM} в 10:00 с Морозовой Е. В.");

            weekday++;
        }

        DayOfWeek[] workdays =
            [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
        int[] hours = [9, 11, 13, 15];
        List<WeeklyWindowItem> windows =
        [
            .. workdays.SelectMany(day => hours.Select(hour => new WeeklyWindowItem(day, new TimeOnly(hour, 0)))),
            new(DayOfWeek.Saturday, new TimeOnly(10, 0)),
            new(DayOfWeek.Saturday, new TimeOnly(12, 0))
        ];
        await SendAsync(
            school.Driving,
            new SaveTypicalWeekCommand(
                new TypicalWeekInput(90, school.Vesta, school.CentralPlaceId, null, true, windows), null, OpenNow: true),
            cancellationToken);
        await SendAsync(
            school.Students["student4"],
            new JoinWaitingListCommand(
                school.Contracts["student4"], school.Driving.UserId, workdays, new TimeOnly(17, 0), new TimeOnly(20, 0),
                school.Today.AddDays(14)),
            cancellationToken);
    }

    // The texts of the correct options of the demo questions with a text; several questions share a text, such as
    // the questions on signs, and their options tell them apart.
    private static HashSet<string> CorrectOptionsOf(string text) =>
    [
        .. DemoQuestions.Topics.SelectMany(topic => topic.Questions)
            .Where(question => question.Text == text)
            .Select(question => question.CorrectOption)
    ];

    // Answers the questions of an attempt in order, correctly but for the given number of mistakes first; the attempt
    // finishes with the last answer, or earlier once the mistakes are more than the test allows.
    private async Task AnswerAsync(DemoCaller student, Guid sessionId, int mistakes, CancellationToken cancellationToken)
    {
        var session = await QueryAsync(student, new GetTestSessionQuery(sessionId), cancellationToken);
        foreach (var question in session.Questions.OrderBy(question => question.Position))
        {
            var right = CorrectOptionsOf(question.Text);
            var option = question.Options.FirstOrDefault(option => right.Contains(option.Text) != (mistakes > 0)) ?? question.Options[0];
            if (mistakes > 0)
                mistakes--;

            var status = await SendAsync(
                student, new AnswerTestQuestionCommand(sessionId, question.Id, option.OptionId), cancellationToken);
            if (status != TestSessionStatus.InProgress)
                return;
        }
    }
}
