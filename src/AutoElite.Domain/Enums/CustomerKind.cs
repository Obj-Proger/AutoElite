namespace AutoElite.Domain.Enums;

/// <summary>
/// Who orders and pays for the training under a contract (the customer, «заказчик»). When it is not the student, the
/// contract has three parties: the school, the customer and the student.
/// </summary>
public enum CustomerKind
{
    /// <summary>The student orders and pays for their own training.</summary>
    Student = 1,

    /// <summary>Another person, such as a parent, a guardian or a relative.</summary>
    Person = 2,

    /// <summary>An organization, such as the student's employer.</summary>
    Organization = 3
}
