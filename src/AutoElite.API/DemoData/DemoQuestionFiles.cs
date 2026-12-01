using System.IO.Compression;
using ClosedXML.Excel;

namespace AutoElite.API.DemoData;

/// <summary>
/// Makes the files of the demo questions in the format of the import of questions: a workbook with a row per question,
/// its columns named in Russian as a theory instructor would name them, packed in a ZIP archive with the pictures it
/// names in an <c>images</c> folder.
/// </summary>
internal static class DemoQuestionFiles
{
    // The columns of the workbook, as the import reads them.
    private static readonly string[] _columns =
        ["Код", "Вопрос", "Пояснение", "Категории", "Картинка", "Правильный ответ", "Вариант 1", "Вариант 2", "Вариант 3", "Вариант 4"];

    /// <summary>Makes a ZIP archive with a workbook of the questions and their pictures.</summary>
    /// <param name="questions">The questions.</param>
    /// <returns>The bytes of the archive.</returns>
    public static byte[] Zip(IReadOnlyCollection<DemoQuestion> questions)
    {
        using var content = new MemoryStream();
        using (var archive = new ZipArchive(content, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(archive, "questions.xlsx", Workbook(questions));
            foreach (var picture in questions.Select(question => question.Picture).OfType<DemoPicture>().Distinct())
                Add(archive, $"images/{DemoPictures.FileName(picture)}", DemoPictures.Png(picture));
        }

        return content.ToArray();
    }

    /// <summary>Makes the workbook of the questions, its pictures named by their path in the archive.</summary>
    /// <param name="questions">The questions.</param>
    /// <returns>The bytes of the workbook.</returns>
    public static byte[] Workbook(IReadOnlyCollection<DemoQuestion> questions)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Вопросы");
        for (var column = 0; column < _columns.Length; column++)
            sheet.Cell(1, column + 1).Value = _columns[column];

        var row = 2;
        foreach (var question in questions)
        {
            sheet.Cell(row, 1).Value = question.Code;
            sheet.Cell(row, 2).Value = question.Text;
            sheet.Cell(row, 3).Value = question.Explanation;
            sheet.Cell(row, 4).Value = "B";
            sheet.Cell(row, 5).Value = question.Picture is { } picture ? $"images/{DemoPictures.FileName(picture)}" : string.Empty;
            sheet.Cell(row, 6).Value = question.Correct;
            for (var option = 0; option < question.Options.Count; option++)
                sheet.Cell(row, 7 + option).Value = question.Options[option];

            row++;
        }

        // Widths set by hand, since measuring the text needs fonts the server may not have.
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Columns().Width = 24;
        sheet.Column(2).Width = 60;
        sheet.Column(3).Width = 60;
        using var content = new MemoryStream();
        workbook.SaveAs(content);

        return content.ToArray();
    }

    private static void Add(ZipArchive archive, string path, byte[] bytes)
    {
        using var entry = archive.CreateEntry(path, CompressionLevel.Optimal).Open();
        entry.Write(bytes);
    }
}
