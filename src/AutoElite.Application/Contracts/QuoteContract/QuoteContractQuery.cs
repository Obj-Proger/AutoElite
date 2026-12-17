namespace AutoElite.Application.Contracts.QuoteContract;

/// <summary>
/// Works out the price of a contract being drawn up and plans its payment schedule, for the summary next to the form:
/// the course price, the services, the discount, the price to pay and the parts of the schedule.
/// </summary>
/// <param name="CourseId">The course.</param>
/// <param name="StartDate">The first day of training.</param>
/// <param name="EndDate">The planned last day of training.</param>
/// <param name="PriceAmount">The agreed course price; empty for the course's.</param>
/// <param name="DiscountId">A discount of the catalog, if any.</param>
/// <param name="Services">Additional services with their quantities, if any.</param>
/// <param name="ScheduleTemplateId">The template to plan the schedule from; empty for the school's default.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record QuoteContractQuery(
    Guid CourseId,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal? PriceAmount = null,
    Guid? DiscountId = null,
    IReadOnlyList<ContractServiceInput>? Services = null,
    Guid? ScheduleTemplateId = null) : IQuery<ContractQuote>;

/// <summary>The price of a contract being drawn up and its planned schedule.</summary>
/// <param name="Currency">The currency of the course.</param>
/// <param name="CoursePrice">The course price.</param>
/// <param name="Services">The services with their totals.</param>
/// <param name="ServicesTotal">The total of the services.</param>
/// <param name="DiscountName">The name of the discount, if any.</param>
/// <param name="DiscountAmount">What the discount takes off.</param>
/// <param name="Price">The price to pay.</param>
/// <param name="Schedule">The planned parts of the schedule.</param>
public sealed record ContractQuote(
    string Currency,
    decimal CoursePrice,
    IReadOnlyList<ContractQuoteService> Services,
    decimal ServicesTotal,
    string? DiscountName,
    decimal DiscountAmount,
    decimal Price,
    IReadOnlyList<InstallmentInput> Schedule);

/// <summary>A service in a quote.</summary>
/// <param name="ServiceId">The service.</param>
/// <param name="Name">The name.</param>
/// <param name="Unit">What its price is for.</param>
/// <param name="UnitPrice">The price of one unit.</param>
/// <param name="Quantity">How many units.</param>
/// <param name="Total">The price of the line.</param>
public sealed record ContractQuoteService(Guid ServiceId, string Name, ServiceUnit Unit, decimal UnitPrice, int Quantity, decimal Total);
