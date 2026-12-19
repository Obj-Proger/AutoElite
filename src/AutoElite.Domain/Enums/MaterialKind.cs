namespace AutoElite.Domain.Enums;

/// <summary>The kind of a study material of a course topic.</summary>
public enum MaterialKind
{
    /// <summary>A file attached to the topic.</summary>
    File = 1,

    /// <summary>A link to a page elsewhere.</summary>
    Link = 2,

    /// <summary>A video by its link; YouTube, RuTube and VK Video are shown on the page.</summary>
    Video = 3,

    /// <summary>An article written in the system, in simple formatted text.</summary>
    Article = 4
}
