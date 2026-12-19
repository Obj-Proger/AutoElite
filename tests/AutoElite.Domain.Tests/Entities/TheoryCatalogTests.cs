using static AutoElite.Domain.Tests.Entities.TheoryProgrammeFixture;

namespace AutoElite.Domain.Tests.Entities;

public class TheoryCatalogTests
{
    private readonly TheoryProgrammeFixture _fixture = new();

    [Fact]
    public void Classroom_IsCreatedInUse_AndChecksItsValues()
    {
        var classroom = Classroom.Create(Guid.NewGuid(), " Room 2 ", 24).Value;

        classroom.Name.Should().Be("Room 2");
        classroom.IsActive.Should().BeTrue();
        classroom.Update("Room 2", 0).Error.Should().Be(DomainErrors.Classroom.CapacityOutOfRange);
        Classroom.Create(Guid.Empty, "Room", 10).Error.Should().Be(DomainErrors.Classroom.BranchIdEmpty);
        Classroom.Create(Guid.NewGuid(), " ", 10).Error.Should().Be(DomainErrors.Classroom.NameEmpty);
        classroom.SetActive(false);
        classroom.IsActive.Should().BeFalse();
    }

    [Fact]
    public void NonWorkingDay_SingleDayOrStretch_CoversItsDays()
    {
        var single = NonWorkingDay.Create(new DateOnly(2027, 3, 8), null, null).Value;
        var holidays = NonWorkingDay.Create(new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 8), "Holidays").Value;

        single.Covers(new DateOnly(2027, 3, 8)).Should().BeTrue();
        single.Covers(new DateOnly(2027, 3, 9)).Should().BeFalse();
        holidays.Covers(new DateOnly(2027, 1, 3)).Should().BeTrue();
        NonWorkingDay.Create(new DateOnly(2027, 1, 8), new DateOnly(2027, 1, 1), null).Error.Should().Be(DomainErrors.NonWorkingDay.EndBeforeStart);
        NonWorkingDay.Create(new DateOnly(2027, 1, 1), new DateOnly(2027, 6, 1), null).Error.Should().Be(DomainErrors.NonWorkingDay.TooLong);
    }

    [Fact]
    public void PlanTopic_SetsHoursAndTestTopics()
    {
        _fixture.Course.PlanTopic(_fixture.Lights.Id, 4, [_fixture.Signs.Id, _fixture.Lights.Id]).IsSuccess.Should().BeTrue();

        _fixture.Lights.AcademicHours.Should().Be(4);
        _fixture.Lights.QuestionTopicIds.Should().Equal(_fixture.Signs.Id, _fixture.Lights.Id);
        _fixture.Signs.QuestionTopicIds.Should().Equal(_fixture.Signs.Id);
        _fixture.Course.PlannedTopicHours.Should().Be(12);
        _fixture.Course.PlanTopic(_fixture.Lights.Id, 201, []).Error.Should().Be(DomainErrors.CourseTopic.AcademicHoursOutOfRange);
        _fixture.Course.PlanTopic(_fixture.Lights.Id, 2, [_fixture.Signs.Id, _fixture.Signs.Id]).Error
            .Should().Be(DomainErrors.CourseTopic.TestTopicsNotValid);
        _fixture.Course.PlanTopic(_fixture.Lights.Id, 2, [Guid.NewGuid()]).Error.Should().Be(DomainErrors.Course.TopicNotFound);
    }

    [Fact]
    public void SplitTheoryHours_GivesTheLeftOverToTheFirstTopics()
    {
        _fixture.Course.SplitTheoryHours().IsSuccess.Should().BeTrue();

        _fixture.Course.OrderedTopics.Select(topic => topic.AcademicHours).Should().Equal(4, 3, 3);
        _fixture.Course.PlannedTopicHours.Should().Be(_fixture.Course.TheoryHours);
    }

    [Theory]
    [InlineData(MaterialKind.Video, "https://rutube.ru/video/abc/", null, null, true)]
    [InlineData(MaterialKind.Link, "javascript:alert(1)", null, null, false)]
    [InlineData(MaterialKind.Article, null, "## Signs\nText", null, true)]
    [InlineData(MaterialKind.Article, null, " ", null, false)]
    [InlineData(MaterialKind.File, null, null, null, false)]
    public void TopicMaterial_ContentMustSuitTheKind(MaterialKind kind, string? url, string? body, Guid? document, bool valid)
    {
        var result = TopicMaterial.Create(_fixture.Course, _fixture.Signs.Id, kind, new MaterialContent("Signs", url, body, document, 10), 1);

        result.IsSuccess.Should().Be(valid);
        if (valid)
        {
            result.Value.Url.Should().Be(url);
            result.Value.Body.Should().Be(body?.Trim());
        }
    }

    [Fact]
    public void TopicMaterial_File_KeepsTheDocument_OtherTopicFails()
    {
        var documentId = Guid.NewGuid();
        var material = TopicMaterial.Create(_fixture.Course, _fixture.Signs.Id, MaterialKind.File, new MaterialContent("Notes", DocumentId: documentId), 3).Value;

        material.DocumentId.Should().Be(documentId);
        material.Position.Should().Be(3);
        material.Update(new MaterialContent("Notes", Minutes: 0)).Error.Should().Be(DomainErrors.TopicMaterial.MinutesOutOfRange);
        TopicMaterial.Create(_fixture.Course, Guid.NewGuid(), MaterialKind.Link, new MaterialContent("X", "https://x.ru"), 1).Error
            .Should().Be(DomainErrors.Course.TopicNotFound);
    }

    [Fact]
    public void TopicCheck_GradesByTheShareOfRightAnswers_Once()
    {
        var questions = Enumerable.Range(1, 5).Select(number => Question.Create(
            $"Question {number}", null, _fixture.Signs.Id, [LicenseCategory.B], QuestionSource.School, null,
            [new("Right", true), new("Wrong", false)]).Value).ToList();
        var check = TopicCheck.Start(_fixture.Contract, _fixture.Signs.Id, [.. questions.Select(question => question.Id)], Now).Value;
        var answers = questions.Take(4).ToDictionary(question => question.Id, question => question.CorrectOption.Id);

        check.Submit(questions, answers, 80, Now).Value.Should().BeTrue();
        check.CorrectCount.Should().Be(4);
        check.Submit(questions, answers, 80, Now).Error.Should().Be(DomainErrors.TopicCheck.AlreadySubmitted);
        TopicCheck.Start(_fixture.Contract, _fixture.Signs.Id, [], Now).Error.Should().Be(DomainErrors.TopicCheck.QuestionsNotValid);
    }

    [Fact]
    public void TopicCredit_SelfStudyNeedsAPassedCheck_IndividualTakesAComment()
    {
        var question = Question.Create("Q", null, _fixture.Signs.Id, [LicenseCategory.B], QuestionSource.School, null,
            [new("Right", true), new("Wrong", false)]).Value;
        var check = TopicCheck.Start(_fixture.Contract, _fixture.Signs.Id, [question.Id], Now).Value;
        check.Submit([question], new Dictionary<Guid, Guid>(), 80, Now);

        TopicCredit.SelfStudy(_fixture.Contract, _fixture.Course, _fixture.Signs.Id, check, new DateOnly(2026, 12, 1)).Error
            .Should().Be(DomainErrors.TopicCredit.CheckNotPassed);
        TopicCredit.SelfStudy(_fixture.Contract, _fixture.Course, _fixture.Signs.Id, null, new DateOnly(2026, 12, 1)).Value.Kind
            .Should().Be(TopicCreditKind.SelfStudy);

        var credit = TopicCredit.Individual(_fixture.Contract, _fixture.Course, _fixture.Signs.Id, new DateOnly(2026, 12, 2), "Talked it over", InstructorId).Value;
        credit.Kind.Should().Be(TopicCreditKind.Individual);
        credit.Comment.Should().Be("Talked it over");
        credit.CreditedByUserId.Should().Be(InstructorId);
    }

    [Fact]
    public void SchoolSettings_UpdateTheory_KeepsTheRules_RejectsOutOfRange()
    {
        var settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);
        var rules = TheoryRules.Default with { AcademicHourMinutes = 40, MaterialVisibility = MaterialVisibility.ByInstructor };

        settings.TheoryRules.Should().Be(TheoryRules.Default);
        settings.UpdateTheory(rules).IsSuccess.Should().BeTrue();
        settings.TheoryRules.Should().Be(rules);
        settings.UpdateTheory(rules with { BreakMinutes = 31 }).Error.Should().Be(DomainErrors.SchoolSettings.TheoryRulesOutOfRange);
    }
}
