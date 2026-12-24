using static AutoElite.Domain.Tests.Entities.PracticeFixture;

namespace AutoElite.Domain.Tests.Entities;

public class PracticeProfileTests
{
    [Fact]
    public void ChooseInstructor_First_KeepsHistoryAndRaisesEvent()
    {
        var contract = Contract();
        var profile = PracticeProfile.Create(contract);

        profile.ChooseInstructor(InstructorId, contract.StudentId, null, Now).IsSuccess.Should().BeTrue();

        profile.InstructorId.Should().Be(InstructorId);
        profile.InstructorChanges.Should().ContainSingle().Which.InstructorId.Should().Be(InstructorId);
        profile.DomainEvents.Should().ContainSingle().Which.Should().Be(new OwnInstructorChangedDomainEvent(
            contract.Id, contract.StudentId, null, InstructorId, contract.StudentId, null, Now));
    }

    [Fact]
    public void ChooseInstructor_Same_ReturnsSameInstructorError()
    {
        var profile = PracticeProfile.Create(Contract());
        profile.ChooseInstructor(InstructorId, ManagerId, null, Now);

        profile.ChooseInstructor(InstructorId, ManagerId, null, Now).Error.Should().Be(DomainErrors.PracticeProfile.SameInstructor);
    }

    [Fact]
    public void ReleaseInstructor_NeedsReasonAndInstructor()
    {
        var profile = PracticeProfile.Create(Contract());
        profile.ReleaseInstructor(InstructorId, "Full", Now).Error.Should().Be(DomainErrors.PracticeProfile.NoInstructor);
        profile.ChooseInstructor(InstructorId, ManagerId, null, Now);

        profile.ReleaseInstructor(InstructorId, " ", Now).Error.Should().Be(DomainErrors.PracticeProfile.ReasonEmpty);
        profile.ReleaseInstructor(InstructorId, "Too many students", Now).IsSuccess.Should().BeTrue();

        profile.InstructorId.Should().BeNull();
        profile.InstructorChanges.Should().HaveCount(2);
        profile.InstructorChanges[1].Reason.Should().Be("Too many students");
    }

    [Fact]
    public void OpenSkills_ReplacesOpenedOnes()
    {
        var profile = PracticeProfile.Create(Contract());
        profile.OpenSkillIds.Should().BeEmpty();

        profile.OpenSkills([BuiltInListItems.Manoeuvring.Id, BuiltInListItems.Manoeuvring.Id, Guid.Empty]);
        profile.OpenSkills([BuiltInListItems.CityDriving.Id, BuiltInListItems.Manoeuvring.Id]);

        profile.OpenSkillIds.Should().Equal(BuiltInListItems.CityDriving.Id, BuiltInListItems.Manoeuvring.Id);
    }
}
