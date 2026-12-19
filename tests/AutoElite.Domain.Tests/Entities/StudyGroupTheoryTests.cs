using static AutoElite.Domain.Tests.Entities.TheoryProgrammeFixture;

namespace AutoElite.Domain.Tests.Entities;

public class StudyGroupTheoryTests
{
    private readonly TheoryProgrammeFixture _fixture = new();

    [Fact]
    public void SetTheoryFormat_KeepsFormatAndLink_RejectsABadLink()
    {
        _fixture.Group.SetTheoryFormat(GroupFormat.Online, "https://meet.example.com/b1").IsSuccess.Should().BeTrue();

        _fixture.Group.Format.Should().Be(GroupFormat.Online);
        _fixture.Group.VideoLink.Should().Be("https://meet.example.com/b1");
        _fixture.Group.SetTheoryFormat(GroupFormat.Online, "ftp://x").Error.Should().Be(DomainErrors.TheoryLesson.VideoLinkNotValid);
        _fixture.Group.SetTheoryFormat((GroupFormat)9, null).Error.Should().Be(DomainErrors.StudyGroup.FormatNotDefined);
    }

    [Fact]
    public void Template_KeepsDaysFromMonday()
    {
        var template = GroupScheduleTemplate.Create(
            [DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Wednesday], new TimeOnly(18, 30), 3, LessonFormat.InPerson, null).Value;

        _fixture.Group.SetTemplate(template).IsSuccess.Should().BeTrue();

        _fixture.Group.Template!.Days.Should().Equal(DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday);
        template.Includes(DayOfWeek.Tuesday).Should().BeFalse();
    }

    [Fact]
    public void Template_WithoutDaysOrWithTooManyHours_Fails()
    {
        GroupScheduleTemplate.Create([], new TimeOnly(18, 0), 2, LessonFormat.InPerson, null).Error
            .Should().Be(DomainErrors.StudyGroup.TemplateDaysEmpty);
        GroupScheduleTemplate.Create([DayOfWeek.Monday], new TimeOnly(18, 0), 7, LessonFormat.InPerson, null).Error
            .Should().Be(DomainErrors.StudyGroup.TemplateHoursOutOfRange);
    }

    [Fact]
    public void OpenTopics_OpensOnce_AndCloseTakesItBack()
    {
        _fixture.Group.OpenTopics(_fixture.Course, [_fixture.Signs.Id, _fixture.Signs.Id], InstructorId, Now).IsSuccess.Should().BeTrue();
        _fixture.Group.OpenTopics(_fixture.Course, [_fixture.Signs.Id], InstructorId, Now).IsSuccess.Should().BeTrue();

        _fixture.Group.OpenedTopics.Should().ContainSingle();
        _fixture.Group.IsOpened(_fixture.Signs.Id).Should().BeTrue();
        _fixture.Group.CloseTopic(_fixture.Signs.Id).IsSuccess.Should().BeTrue();
        _fixture.Group.CloseTopic(_fixture.Signs.Id).Error.Should().Be(DomainErrors.StudyGroup.TopicNotOpened);
        _fixture.Group.OpenTopics(_fixture.Course, [Guid.NewGuid()], InstructorId, Now).Error.Should().Be(DomainErrors.Course.TopicNotFound);
    }

    [Fact]
    public void Enroll_AfterATransfer_RemembersTheFormerGroup()
    {
        var enrollment = _fixture.Group.Enroll(_fixture.Contract, Now, _fixture.OtherGroup.Id).Value;

        enrollment.TransferredFromGroupId.Should().Be(_fixture.OtherGroup.Id);
    }
}
