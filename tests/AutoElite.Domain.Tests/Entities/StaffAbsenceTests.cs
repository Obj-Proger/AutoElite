namespace AutoElite.Domain.Tests.Entities;

public class StaffAbsenceTests
{
    private static readonly DateTime _now = new(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly _today = new(2026, 3, 10);
    private static readonly Guid _administrator = Guid.CreateVersion7();
    private static readonly Guid _user = Guid.CreateVersion7();

    private static Result<StaffAbsence> Enter(
        int fromDay = 0, int untilDay = 5, bool needsApproval = false, Guid? standInId = null, string? comment = null) =>
        StaffAbsence.Enter(
            _user, AbsenceKind.Vacation,
            new AbsencePlan(_today.AddDays(fromDay), _today.AddDays(untilDay), comment, standInId), needsApproval, _user);

    [Fact]
    public void Enter_NeedingApproval_IsNotInForceUntilApproved()
    {
        var absence = Enter(needsApproval: true).Value;

        absence.IsAwayOn(_today).Should().BeFalse();
        absence.Approve(_administrator, _now).IsSuccess.Should().BeTrue();

        absence.IsAwayOn(_today).Should().BeTrue();
        absence.IsAwayOn(_today.AddDays(5)).Should().BeTrue();
        absence.IsAwayOn(_today.AddDays(6)).Should().BeFalse();
        absence.DecidedByUserId.Should().Be(_administrator);
        absence.Decline(_administrator, null, _now).Error.Should().Be(DomainErrors.StaffAbsence.AlreadyDecided);
    }

    [Fact]
    public void Enter_InvalidPlans_AreRefused()
    {
        Enter(3, 2).Error.Should().Be(DomainErrors.StaffAbsence.EndsBeforeStart);
        Enter(0, StaffAbsence.MaxDays).Error.Should().Be(DomainErrors.StaffAbsence.TooLong);
        Enter(standInId: _user).Error.Should().Be(DomainErrors.StaffAbsence.StandInIsAbsent);
        Enter(comment: new string('a', StaffAbsence.MaxCommentLength + 1)).Error.Should().Be(DomainErrors.StaffAbsence.CommentTooLong);
    }

    [Fact]
    public void Cancel_BeforeItBegins_CallsItOff()
    {
        var absence = Enter(2).Value;

        absence.Cancel(_user, _today, _now).IsSuccess.Should().BeTrue();

        absence.Status.Should().Be(AbsenceStatus.Cancelled);
        absence.Change(new AbsencePlan(_today, _today, null, null), false).Error.Should().Be(DomainErrors.StaffAbsence.NotOpen);
    }

    [Fact]
    public void Cancel_AfterItBegan_EndsItTheDayBefore()
    {
        var absence = Enter(-3).Value;

        absence.Cancel(_user, _today, _now).IsSuccess.Should().BeTrue();

        absence.Status.Should().Be(AbsenceStatus.Approved);
        absence.Until.Should().Be(_today.AddDays(-1));
        absence.Cancel(_user, _today, _now).Error.Should().Be(DomainErrors.StaffAbsence.Over);
    }

    [Fact]
    public void Change_OnlyTheComment_KeepsTheApproval()
    {
        var absence = Enter().Value;

        absence.Change(new AbsencePlan(absence.From, absence.Until, "By the sea", null), true).IsSuccess.Should().BeTrue();
        absence.Status.Should().Be(AbsenceStatus.Approved);

        absence.Change(new AbsencePlan(absence.From, absence.Until.AddDays(1), null, null), true).IsSuccess.Should().BeTrue();
        absence.Status.Should().Be(AbsenceStatus.Requested);
    }

    [Fact]
    public void Rules_RepeatedOrForStudents_AreRefused()
    {
        var settings = SchoolSettings.CreateDefault(Currency.Create("RUB").Value);

        settings.UpdateStaffRules(StaffRules.Default with { PaperReminderDays = [7, 7] }).Error
            .Should().Be(DomainErrors.SchoolSettings.StaffRulesOutOfRange);
        settings.UpdateStaffRules(StaffRules.Default with { RolesWithPapers = [UserRole.Student] }).Error
            .Should().Be(DomainErrors.SchoolSettings.StaffRulesOutOfRange);
        settings.UpdateStaffRules(StaffRules.Default with { PaperReminderDays = [1, 14], CountsPay = false }).IsSuccess.Should().BeTrue();
        settings.StaffRules.PaperReminderDays.Should().Equal(14, 1);
        settings.CountsPay.Should().BeFalse();
    }
}
