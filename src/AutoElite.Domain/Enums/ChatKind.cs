namespace AutoElite.Domain.Enums;

/// <summary>The kind of a chat.</summary>
public enum ChatKind
{
    /// <summary>A personal chat between exactly two users.</summary>
    Direct = 1,

    /// <summary>A group chat with a title, administrators and any number of members.</summary>
    Group = 2,

    /// <summary>
    /// The chat of a student with the school, answered by the student's curator; when the curator changes, the chat and
    /// its history pass to the new one.
    /// </summary>
    Office = 3
}
