using static AutoElite.Domain.Tests.Entities.ContractFixture35;

namespace AutoElite.Domain.Tests.Policies;

public class RefundEstimatorTests
{
    [Fact]
    public void Estimate_TakesOffTheoryPracticeAndServicesAtDiscountedPrices()
    {
        // Theory 19 000 of 70 000; 10% off the course: theory 17 100, practice 45 900.
        var contract = NewContract(NewCourse(70000m, theoryPrice: 19000m, theoryHours: 28, practiceHours: 56));
        contract.ApplyDiscount(ContractDiscount.Of(
            Discount.Create("Student", null, DiscountKind.Percent, 10m, null, DiscountScope.Course, null).Value));
        var service = contract.AddService(AdditionalService.Create("Exam car", null, ServiceUnit.Exam, Of(3000m)).Value, 1, Now).Value;
        contract.MarkServiceProvided(service.Id, true);
        contract.ApplyPayment(Of(50000m));
        for (var lesson = 0; lesson < 7; lesson++)
        {
            contract.RecordTheoryAttendance();
            contract.RecordPracticeLesson(2m, null, 10).IsSuccess.Should().BeTrue();
        }

        var estimate = RefundEstimator.Estimate(contract, contract.AttendedTheoryLessons, 28, 56);

        estimate.Paid.Should().Be(Of(50000m));
        estimate.Theory.Price.Should().Be(Of(17100m));
        estimate.Theory.Used.Should().Be(Of(4275m));
        estimate.Practice.Price.Should().Be(Of(45900m));
        estimate.Practice.Used.Should().Be(Of(11475m));
        estimate.ServicesProvided.Should().Be(Of(3000m));
        estimate.Refundable.Should().Be(Of(31250m));
    }

    [Fact]
    public void Estimate_NeverBelowZero()
    {
        var contract = NewContract(NewCourse(60000m));
        contract.ApplyPayment(Of(1000m));
        contract.RecordPracticeLesson(2m, null, 10);

        var estimate = RefundEstimator.Estimate(contract, 20, 20, 56);

        estimate.Refundable.Should().Be(Of(0m));
    }

    [Fact]
    public void Estimate_DiscountOnEverything_ReducesServices()
    {
        var contract = NewContract(NewCourse(60000m, theoryPrice: 20000m));
        var service = contract.AddService(AdditionalService.Create("Exam car", null, ServiceUnit.Exam, Of(4000m)).Value, 1, Now).Value;
        contract.MarkServiceProvided(service.Id, true);
        contract.ApplyDiscount(ContractDiscount.Of(
            Discount.Create("All", null, DiscountKind.Percent, 25m, null, DiscountScope.Everything, null).Value));
        contract.ApplyPayment(Of(10000m));

        var estimate = RefundEstimator.Estimate(contract, 0, 0, 56);

        estimate.ServicesProvided.Should().Be(Of(3000m));
        estimate.Theory.Price.Should().Be(Of(15000m));
        estimate.Refundable.Should().Be(Of(7000m));
    }
}
