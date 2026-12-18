namespace AutoElite.Domain.Tests.Entities;

/// <summary>Tests of the settings of admission, exams, the medical certificate and the completion of contracts.</summary>
public class SchoolSettingsExamsTests
{
    private static readonly Currency _rub = Currency.Create("RUB").Value;
    private static readonly Guid _service = new("55555555-5555-5555-5555-555555555555");

    [Fact]
    public void CreateDefault_RecommendedRules()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.AdmissionRules.Should().Be(AdmissionRules.Default);
        settings.StateExamRules.Should().Be(StateExamRules.Default);
        settings.NotAdmittedPolicy.Should().Be(NotAdmittedPolicy.Block);
        settings.FreeExamRetakes.Should().Be(1);
        settings.ExamRetakeServiceId.Should().BeNull();
        settings.MedicalCertificateReminderDays.Should().Be(30);
        settings.ContractCompletion.Should().Be(ContractCompletionMode.OnCertificate);
        settings.StudentsMayReportStateExam.Should().BeTrue();
    }

    [Fact]
    public void UpdateExams_ValidValues_AppliesThem()
    {
        var settings = SchoolSettings.CreateDefault(_rub);
        var admission = new AdmissionRules(true, 90, false, true, true, 5, true);
        var stateExam = new StateExamRules(10, 4, 3, 12);

        settings.UpdateExams(admission, NotAdmittedPolicy.Warn, 2, _service, 14, ContractCompletionMode.Manual, false, stateExam)
            .IsSuccess.Should().BeTrue();

        settings.AdmissionRules.Should().Be(admission);
        settings.StateExamRules.Should().Be(stateExam);
        settings.NotAdmittedPolicy.Should().Be(NotAdmittedPolicy.Warn);
        settings.FreeExamRetakes.Should().Be(2);
        settings.ExamRetakeServiceId.Should().Be(_service);
        settings.MedicalCertificateReminderDays.Should().Be(14);
        settings.ContractCompletion.Should().Be(ContractCompletionMode.Manual);
        settings.StudentsMayReportStateExam.Should().BeFalse();
    }

    public static TheoryData<AdmissionRules, int, Guid?, int, StateExamRules, string> InvalidValues => new()
    {
        { AdmissionRules.Default with { TheoryPercent = 0 }, 1, null, 30, StateExamRules.Default, "SchoolSettings.AdmissionOutOfRange" },
        { AdmissionRules.Default with { TestCount = 11 }, 1, null, 30, StateExamRules.Default, "SchoolSettings.AdmissionOutOfRange" },
        { AdmissionRules.Default, 11, null, 30, StateExamRules.Default, "SchoolSettings.FreeExamRetakesOutOfRange" },
        { AdmissionRules.Default, 1, Guid.Empty, 30, StateExamRules.Default, "SchoolSettings.ExamRetakeServiceIdEmpty" },
        { AdmissionRules.Default, 1, null, 91, StateExamRules.Default, "SchoolSettings.MedicalCertificateReminderOutOfRange" },
        { AdmissionRules.Default, 1, null, 30, StateExamRules.Default with { RetakeDays = 0 }, "SchoolSettings.StateExamRulesOutOfRange" },
        { AdmissionRules.Default, 1, null, 30, StateExamRules.Default with { TheoryValidMonths = 25 }, "SchoolSettings.StateExamRulesOutOfRange" },
    };

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void UpdateExams_ValueOutOfRange_FailsAndKeepsTheSettings(
        AdmissionRules admission, int free, Guid? service, int reminder, StateExamRules stateExam, string code)
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = settings.UpdateExams(admission, NotAdmittedPolicy.Block, free, service, reminder, ContractCompletionMode.OnCertificate, true, stateExam);

        result.Error.Code.Should().Be(code);
        settings.AdmissionRules.Should().Be(AdmissionRules.Default);
    }

    [Fact]
    public void UpdateExams_UndefinedEnums_Fail()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.UpdateExams(AdmissionRules.Default, (NotAdmittedPolicy)9, 1, null, 30, ContractCompletionMode.Manual, true, StateExamRules.Default)
            .Error.Should().Be(DomainErrors.SchoolSettings.NotAdmittedPolicyNotDefined);
        settings.UpdateExams(AdmissionRules.Default, NotAdmittedPolicy.Warn, 1, null, 30, (ContractCompletionMode)9, true, StateExamRules.Default)
            .Error.Should().Be(DomainErrors.SchoolSettings.ContractCompletionNotDefined);
    }
}
