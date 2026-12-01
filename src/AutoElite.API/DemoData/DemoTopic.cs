namespace AutoElite.API.DemoData;

/// <summary>A topic of the demo course with its questions.</summary>
/// <param name="Title">The title of the topic.</param>
/// <param name="Questions">The questions.</param>
internal sealed record DemoTopic(string Title, IReadOnlyList<DemoQuestion> Questions);

/// <summary>A question of the demo question bank, as a row of the workbook the theory instructor imports.</summary>
/// <param name="Code">The code of the question, which a later import of the same question updates.</param>
/// <param name="Text">The question.</param>
/// <param name="Explanation">The explanation shown after the test.</param>
/// <param name="Picture">The picture of the question, if any.</param>
/// <param name="Correct">The number of the correct option, from 1.</param>
/// <param name="Options">The answer options.</param>
internal sealed record DemoQuestion(
    string Code, string Text, string Explanation, DemoPicture? Picture, int Correct, IReadOnlyList<string> Options)
{
    /// <summary>Gets the text of the correct option.</summary>
    public string CorrectOption => Options[Correct - 1];
}
