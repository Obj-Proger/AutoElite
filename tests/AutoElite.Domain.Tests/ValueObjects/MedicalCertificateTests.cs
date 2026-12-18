namespace AutoElite.Domain.Tests.ValueObjects;

/// <summary>Tests of the medical certificate and of keeping it on the student.</summary>
public class MedicalCertificateTests
{
    private static readonly DateOnly _today = new(2026, 12, 18);
    private static readonly DateOnly _issued = new(2026, 3, 14);

    [Fact]
    public void Create_Valid_TrimsAndKeepsTheValues()
    {
        var certificate = MedicalCertificate.Create(" 1234 ", " A, B ", _issued, _issued.AddYears(1), null, _today).Value;

        certificate.Number.Should().Be("1234");
        certificate.Categories.Should().Be("A, B");
        certificate.IsValidOn(_today).Should().BeTrue();
        certificate.IsValidOn(_issued.AddYears(1)).Should().BeTrue();
        certificate.IsValidOn(_issued.AddYears(1).AddDays(1)).Should().BeFalse();
    }

    [Fact]
    public void Create_InvalidValues_Fail()
    {
        MedicalCertificate.Create(" ", null, _issued, _issued.AddYears(1), null, _today).Error
            .Should().Be(DomainErrors.MedicalCertificate.NumberEmpty);
        MedicalCertificate.Create("1", null, _today.AddDays(1), _today.AddYears(1), null, _today).Error
            .Should().Be(DomainErrors.MedicalCertificate.IssuedInFuture);
        MedicalCertificate.Create("1", null, _issued, _issued, null, _today).Error
            .Should().Be(DomainErrors.MedicalCertificate.ValidityOutOfRange);
        MedicalCertificate.Create("1", null, _issued, _issued.AddYears(11), null, _today).Error
            .Should().Be(DomainErrors.MedicalCertificate.ValidityOutOfRange);
        MedicalCertificate.Create("1", null, _issued, _issued.AddYears(1), Guid.Empty, _today).Error
            .Should().Be(DomainErrors.MedicalCertificate.DocumentIdEmpty);
    }

    [Fact]
    public void SetMedicalCertificate_NewCertificate_ClearsTheReminder()
    {
        var student = User.Create(FullName.Create("Ivanov", "Ivan").Value, Email.Create("ivan@example.com").Value, null, null, DateTime.UtcNow).Value;
        student.RecordMedicalCertificateReminder(_today).Error.Should().Be(DomainErrors.User.NoMedicalCertificate);
        var first = MedicalCertificate.Create("1", "B", _issued, _issued.AddYears(1), null, _today).Value;
        student.SetMedicalCertificate(first);
        student.RecordMedicalCertificateReminder(_today).IsSuccess.Should().BeTrue();

        student.SetMedicalCertificate(first);
        student.MedicalCertificateRemindedOn.Should().Be(_today);

        student.SetMedicalCertificate(MedicalCertificate.Create("2", "B", _today, _today.AddYears(1), null, _today).Value);
        student.MedicalCertificateRemindedOn.Should().BeNull();
        student.MedicalCertificate!.Number.Should().Be("2");
    }
}
