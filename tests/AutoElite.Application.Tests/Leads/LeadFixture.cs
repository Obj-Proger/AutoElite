using AutoElite.Application.Leads;
using AutoElite.Application.Settings;
using AutoElite.Application.Users;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Leads;

/// <summary>Leads, branches and staff shared by the lead command tests.</summary>
internal sealed class LeadFixture
{
    public LeadFixture()
    {
        Roles = new FakeUserRoleRepository(Users);
    }

    public FakeLeadRepository Leads { get; } = new();

    public InMemoryRepository<Branch> Branches { get; } = new();

    public FakeUserRepository Users { get; } = new();

    public FakeUserRoleRepository Roles { get; }

    /// <summary>Gets the settings of the school, with the rules of leads; none until a test saves some.</summary>
    public FakeSchoolSettingsRepository Settings { get; } = new();

    /// <summary>Gets the school lists, holding the built-in items.</summary>
    public FakeListItemRepository Lists { get; } = new();

    public LeadManagers CreateLeadManagers() => new(new StaffMembers(Users, Roles));

    public LeadAccess CreateLeadAccess(FakeCurrentUser caller) => new(Leads, caller);

    public LeadLimits CreateLeadLimits() => new(new SchoolSettingsProvider(Settings), Users);

    public LeadCapacity CreateLeadCapacity(FakeCurrentUser caller) => new(CreateLeadLimits(), new FakeLeadQueries(Leads.Items), caller);

    public LeadQueue CreateLeadQueue() =>
        new(new SchoolSettingsProvider(Settings), Roles, new FakeLeadQueries(Leads.Items), Absences, TestData.Clock());

    public FakeStaffAbsenceRepository Absences { get; } = new();

    /// <summary>Lets the manager work on no more leads at a time than the limit.</summary>
    public void SetLeadLimit(FakeCurrentUser manager, int limit) =>
        Users.Items.Single(user => user.Id == manager.UserId).SetLeadLimit(limit).IsSuccess.Should().BeTrue();

    /// <summary>Seeds a lead that the manager is working on.</summary>
    public Lead SeedLeadInProgress(FakeCurrentUser manager, Guid? branchId = null)
    {
        var lead = SeedLead(branchId);
        lead.AssignManager(manager.UserId!.Value, null, TestData.Now).IsSuccess.Should().BeTrue();
        lead.StartWork(null, TestData.Now).IsSuccess.Should().BeTrue();
        lead.ClearDomainEvents();

        return lead;
    }

    public Branch SeedBranch(string name = "Central")
    {
        var branch = TestData.NewBranch(name);
        Branches.Seed(branch);

        return branch;
    }

    /// <summary>Seeds an active manager and returns the manager as a caller.</summary>
    public FakeCurrentUser SeedManager(Guid? branchId, string email = "manager@example.com")
    {
        var user = TestData.NewUser(email, branchId);
        Users.Seed(user);
        Roles.Seed(user.Id, UserRole.Manager);

        return new FakeCurrentUser { UserId = user.Id, BranchId = branchId, Roles = new HashSet<UserRole> { UserRole.Manager } };
    }

    public Lead SeedLead(Guid? branchId = null)
    {
        var lead = Lead.Create("Anna", PhoneNumber.Create("+79991234567").Value, null, Lists.Of(BuiltInListItems.PhoneCall), null, null, branchId, null, TestData.Now)
            .Value;
        lead.ClearDomainEvents();
        Leads.Seed(lead);

        return lead;
    }
}
