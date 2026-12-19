using static AutoElite.Domain.Tests.Entities.TheoryProgrammeFixture;

namespace AutoElite.Domain.Tests.Entities;

public class TheoryLessonPartsTests
{
    private static readonly DateTime _start = new(2026, 12, 7, 15, 30, 0, DateTimeKind.Utc);

    private readonly TheoryProgrammeFixture _fixture = new();

    [Fact]
    public void Schedule_SeveralParts_KeepsThemWithHoursAndFirstTopic()
    {
        var lesson = _fixture.Lesson(_fixture.Group, _start, Part(_fixture.Signs, 5, 6), Part(_fixture.Marking, 1, 1));

        lesson.Parts.Should().HaveCount(2);
        lesson.AcademicHours.Should().Be(3);
        lesson.TopicId.Should().Be(_fixture.Signs.Id);
        lesson.HoursOf(_fixture.Signs.Id).Should().Be(2);
        lesson.Format.Should().Be(LessonFormat.InPerson);
    }

    [Fact]
    public void Schedule_NoParts_Fails()
    {
        var result = TheoryLesson.Schedule(_fixture.Group, _fixture.Course, [], InstructorId, At(_start), LessonSetting.InPerson, Now);

        result.Error.Should().Be(DomainErrors.TheoryLesson.PartsEmpty);
    }

    [Fact]
    public void Schedule_HoursBeyondTheTopic_Fails()
    {
        var result = TheoryLesson.Schedule(
            _fixture.Group, _fixture.Course, [Part(_fixture.Marking, 2, 3)], InstructorId, At(_start), LessonSetting.InPerson, Now);

        result.Error.Should().Be(DomainErrors.TheoryLesson.PartBeyondTopic);
    }

    [Fact]
    public void Schedule_SameHourTwice_Fails()
    {
        var result = TheoryLesson.Schedule(
            _fixture.Group, _fixture.Course, [Part(_fixture.Signs, 1, 2), Part(_fixture.Signs, 2, 3)], InstructorId, At(_start),
            LessonSetting.InPerson, Now);

        result.Error.Should().Be(DomainErrors.TheoryLesson.PartsOverlap);
    }

    [Fact]
    public void LessonTopicPart_HoursGoingBackwards_Fail()
    {
        LessonTopicPart.Create(_fixture.Signs.Id, 3, 2).Error.Should().Be(DomainErrors.TheoryLesson.PartHoursNotValid);
        LessonTopicPart.Create(_fixture.Signs.Id, 0, 2).Error.Should().Be(DomainErrors.TheoryLesson.PartHoursNotValid);
    }

    [Fact]
    public void Online_DropsTheClassroom_AndChecksTheLink()
    {
        var classroom = Guid.NewGuid();
        var lesson = TheoryLesson.Schedule(
            _fixture.Group, _fixture.Course, [Part(_fixture.Signs, 1, 2)], InstructorId, At(_start),
            new LessonSetting(LessonFormat.Online, classroom, " https://telemost.yandex.ru/j/1 "), Now).Value;

        lesson.ClassroomId.Should().BeNull();
        lesson.VideoLink.Should().Be("https://telemost.yandex.ru/j/1");
        lesson.ChangeSetting(new LessonSetting(LessonFormat.Online, null, "not a link")).Error
            .Should().Be(DomainErrors.TheoryLesson.VideoLinkNotValid);
        lesson.ChangeSetting(new LessonSetting(LessonFormat.InPerson, classroom)).IsSuccess.Should().BeTrue();
        lesson.ClassroomId.Should().Be(classroom);
    }

    [Fact]
    public void ReplaceParts_BeforeAttendance_ReplacesThem_AfterIt_Fails()
    {
        var lesson = _fixture.Lesson(_fixture.Group, _start, Part(_fixture.Signs, 1, 2));
        _fixture.Group.Enroll(_fixture.Contract, Now);
        _fixture.Group.Enroll(_fixture.NewContract("petr@example.com"), Now);

        lesson.ReplaceParts(_fixture.Course, [Part(_fixture.Lights, 1, 2)]).IsSuccess.Should().BeTrue();
        lesson.TopicId.Should().Be(_fixture.Lights.Id);

        lesson.MarkAttendance(_fixture.Group, _fixture.Contract, true, null, InstructorId, _start.AddMinutes(5));
        lesson.ReplaceParts(_fixture.Course, [Part(_fixture.Signs, 1, 2)]).Error
            .Should().Be(DomainErrors.TheoryLesson.AttendanceAlreadyMarked);
        lesson.IsReplaceable.Should().BeFalse();
    }

    [Fact]
    public void Guest_FromAnotherGroup_IsMarked_WithoutTheCounterOfLessons()
    {
        _fixture.OtherGroup.Enroll(_fixture.Contract, Now);
        var lesson = _fixture.Lesson(_fixture.Group, _start, Part(_fixture.Marking, 1, 2));

        lesson.AddGuest(_fixture.Group, _fixture.Contract, _fixture.Contract.StudentId, Now).IsSuccess.Should().BeTrue();
        lesson.AddGuest(_fixture.Group, _fixture.Contract, _fixture.Contract.StudentId, Now).Error
            .Should().Be(DomainErrors.TheoryLesson.AlreadyGuest);

        lesson.MarkAttendance(_fixture.Group, _fixture.Contract, true, null, InstructorId, _start.AddMinutes(5)).IsSuccess.Should().BeTrue();

        lesson.Attendance.Single().IsGuest.Should().BeTrue();
        _fixture.Contract.AttendedTheoryLessons.Should().Be(0);
        lesson.RemoveGuest(_fixture.Contract.Id).Error.Should().Be(DomainErrors.TheoryLesson.GuestAttended);
    }

    [Fact]
    public void Guest_MemberOfTheGroup_OrOfAnotherCourse_Fails()
    {
        var lesson = _fixture.Lesson(_fixture.Group, _start, Part(_fixture.Marking, 1, 2));
        _fixture.Group.Enroll(_fixture.Contract, Now);

        lesson.AddGuest(_fixture.Group, _fixture.Contract, InstructorId, Now).Error.Should().Be(DomainErrors.TheoryLesson.GuestIsMember);

        var guest = _fixture.NewContract("guest@example.com");
        lesson.AddGuest(_fixture.Group, guest, InstructorId, Now).IsSuccess.Should().BeTrue();
        lesson.RemoveGuest(guest.Id).IsSuccess.Should().BeTrue();
        lesson.Guests.Should().BeEmpty();
        lesson.RemoveGuest(guest.Id).Error.Should().Be(DomainErrors.TheoryLesson.NotGuest);
    }
}
