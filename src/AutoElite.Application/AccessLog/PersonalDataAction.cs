namespace AutoElite.Application.AccessLog;

/// <summary>What a member of staff did with personal data, as the access log records it.</summary>
public enum PersonalDataAction
{
    /// <summary>Opened the card of a student: contracts, progress, debt.</summary>
    ViewStudentCard = 1,

    /// <summary>Opened the card of a user: name, contacts, roles.</summary>
    ViewUserCard = 2,

    /// <summary>Opened a contract with the passport and contact details of its student.</summary>
    ViewContract = 3,

    /// <summary>Opened or downloaded the file of a document, such as a medical certificate.</summary>
    OpenDocument = 4,

    /// <summary>Opened a lead with the contacts of the prospective student.</summary>
    ViewLead = 5,

    /// <summary>Exported a report with the data of students.</summary>
    ExportReport = 6,

    /// <summary>Changed the name or the contacts of a user.</summary>
    ChangeUser = 7,

    /// <summary>Changed the contacts of a lead.</summary>
    ChangeLead = 8,

    /// <summary>Exported the access log itself.</summary>
    ExportAccessLog = 9,

    /// <summary>Changed who orders and pays for a contract or represents its student, with their details.</summary>
    ChangeContractParties = 10
}

/// <summary>The kinds of actions the access log is filtered by.</summary>
public enum PersonalDataAccessKind
{
    /// <summary>Data was looked at.</summary>
    View = 1,

    /// <summary>Data left the system in a file.</summary>
    Export = 2,

    /// <summary>Data was changed.</summary>
    Change = 3
}

/// <summary>Sorts the actions into their kinds.</summary>
public static class PersonalDataActions
{
    /// <summary>Gets the kind of an action.</summary>
    /// <param name="action">The action.</param>
    public static PersonalDataAccessKind KindOf(PersonalDataAction action) => action switch
    {
        PersonalDataAction.ExportReport or PersonalDataAction.ExportAccessLog => PersonalDataAccessKind.Export,
        PersonalDataAction.ChangeUser or PersonalDataAction.ChangeLead or PersonalDataAction.ChangeContractParties
            => PersonalDataAccessKind.Change,
        _ => PersonalDataAccessKind.View
    };

    /// <summary>Gets the actions of a kind.</summary>
    /// <param name="kind">The kind.</param>
    public static IReadOnlyList<PersonalDataAction> Of(PersonalDataAccessKind kind) =>
        [.. Enum.GetValues<PersonalDataAction>().Where(action => KindOf(action) == kind)];
}
