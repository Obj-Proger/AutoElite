using System.Globalization;
using System.Text;

namespace AutoElite.API.DemoData;

/// <summary>
/// The demo kit: a folder written with the demo data, which Git ignores, so that a tester finds in one place who is who
/// in the demo school and the files to try the application with. It holds <c>README.md</c>, the cheat sheet, with the
/// dates of this run, such as the exam ahead, and <c>uploads</c>: avatars to change one to, a ZIP archive of new
/// questions with pictures to import, and documents to attach. The kit is written anew with each new demo; a folder
/// it did not write is never deleted.
/// </summary>
internal static class DemoKit
{
    // The file that marks a folder as written by the kit, so that only such a folder is cleared.
    private const string Marker = ".autoelite-demo";

    /// <summary>
    /// Gets the folder of the kit: the one of the options, or else <c>demo</c> at the root of the repository, the
    /// nearest folder above the content root with <c>AutoElite.slnx</c>, or else <c>demo</c> in the content root.
    /// </summary>
    /// <param name="options">The options of the demo data.</param>
    /// <param name="environment">The environment of the host.</param>
    /// <returns>The full path of the folder.</returns>
    public static string FolderOf(DemoDataOptions options, IHostEnvironment environment)
    {
        if (!string.IsNullOrWhiteSpace(options.Folder))
            return Path.GetFullPath(options.Folder, environment.ContentRootPath);

        for (var folder = new DirectoryInfo(environment.ContentRootPath); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "AutoElite.slnx")))
                return Path.Combine(folder.FullName, "demo");
        }

        return Path.Combine(environment.ContentRootPath, "demo");
    }

    /// <summary>Writes the kit to a folder, replacing a kit written there before.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="facts">What the cheat sheet tells about this run.</param>
    public static void Write(string folder, DemoFacts facts)
    {
        if (Directory.Exists(folder))
        {
            if (!File.Exists(Path.Combine(folder, Marker)) && Directory.EnumerateFileSystemEntries(folder).Any())
                throw new IOException($"The folder {folder} is not empty and was not written by the demo kit; it is left as it is.");

            Directory.Delete(folder, recursive: true);
        }

        var uploads = Path.Combine(folder, "uploads");
        Directory.CreateDirectory(Path.Combine(uploads, "avatars"));
        Directory.CreateDirectory(Path.Combine(uploads, "documents"));
        File.WriteAllText(Path.Combine(folder, Marker), "Written by the AutoElite demo data; deleted with the next demo.\n");

        var seed = 101;
        foreach (var (scene, fileName) in DemoCatalog.SpareAvatars)
            File.WriteAllBytes(Path.Combine(uploads, "avatars", fileName), DemoAvatars.Jpeg(scene, seed++));

        File.WriteAllBytes(Path.Combine(uploads, "questions-new.zip"), DemoQuestionFiles.Zip([.. DemoQuestions.New]));
        File.WriteAllBytes(
            Path.Combine(uploads, "documents", "Медицинская справка (образец).pdf"),
            DemoDocuments.Pdf(DemoDataSeeder.MedicalCertificate("Новиков Дмитрий Сергеевич")));
        File.WriteAllBytes(
            Path.Combine(uploads, "documents", "Квитанция об оплате (образец).jpg"),
            DemoDocuments.Jpeg(new DemoDocument(
                "Квитанция об оплате", ["Плательщик: Волкова Мария Андреевна", "Назначение: обучение, категория B", "Сумма: 5 000 ₽"])));
        File.WriteAllText(Path.Combine(folder, "README.md"), CheatSheet(facts), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    // The cheat sheet in Russian, as the demo school is Russian.
    private static string CheatSheet(DemoFacts facts)
    {
        var text = new StringBuilder();
        void Line(string line = "") => text.Append(line).Append('\n');

        Line("# Демо-данные АвтоЭлит");
        Line();
        Line(string.Create(CultureInfo.InvariantCulture, $"Созданы {facts.CreatedAt:dd.MM.yyyy HH:mm} по московскому времени."));
        Line();
        Line("Автошкола «АвтоЭлит (демо)» в Москве: два филиала, группа B-1 третью неделю учится в Центральном, B-2 — в Северном, "
            + "ученики на разных этапах обучения.");
        Line();
        Line("Всё здесь выдумано: люди, телефоны (+7 900 000-01-xx), госномера (серия 799), почта на `autoelite.example` — "
            + "домене для примеров, письма никуда не уходят. На документах штамп «ОБРАЗЕЦ».");
        Line();
        Line("## Как войти");
        Line();
        Line("- Пароль у всех один — тот, что задан в `DemoData:Password` (user-secrets API).");
        Line("- Почта для входа: `<логин>@autoelite.example`, например `student1@autoelite.example`.");
        Line(facts.SignInWithCode
            ? "- Администратор и менеджеры входят с кодом из приложения-аутентификатора с ключом `DemoData:AuthenticatorKey` "
                + "(user-secrets API); добавьте ключ в приложение один раз."
            : "- `DemoData:AuthenticatorKey` не задан: администратор и менеджеры подключат своё приложение-аутентификатор "
                + "после трёх входов без кода.");
        Line("- Приложение: адрес школы `http://10.0.2.2:5080` с эмулятора Android, `http://localhost:5080` на Windows.");
        Line("- Сайт: `http://localhost:5173`. Справочник API: `http://localhost:5080/scalar`.");
        Line();
        Line("## Кто есть кто");
        Line();
        Line("| Логин | Кто | Филиал | Аватарка | Что посмотреть |");
        Line("|---|---|---|---|---|");
        foreach (var person in DemoCatalog.People)
        {
            var story = person.Story;
            if (facts.ByLogin.TryGetValue(person.Login, out var lines))
                story += " " + string.Join(" ", lines);

            var branch = person.Role == UserRole.Administrator ? "—" : person.North ? DemoCatalog.North.Name : DemoCatalog.Central.Name;
            var avatar = person.Avatar is null ? "нет" : "есть";
            Line($"| `{person.Login}` | {person.FullName}, {RoleOf(person)} | {branch} | {avatar} | {story} |");
        }

        Line();
        Line("## Файлы для проверки (`uploads/`)");
        Line();
        Line("- `avatars/` — квадратные картинки для смены аватарки. На эмулятор Android их можно перетащить мышью, "
            + "они попадут в «Загрузки».");
        Line("- `questions-new.zip` — четыре новых вопроса для темы «Дорожные знаки», три с картинками. "
            + "Импортирует преподаватель теории (`theory`) или администратор.");
        Line("- `documents/` — справка и квитанция для раздела документов ученика.");
        Line();
        Line("## Начать заново");
        Line();
        Line("`scripts/Reset-DevDatabase.ps1` очищает базу; при следующем запуске API создаст демо и эту папку заново, "
            + "с датами нового дня.");

        return text.ToString();
    }

    private static string RoleOf(DemoPerson person) => person.Login == DemoCatalog.NorthManager.Login
        ? "менеджер и ученик"
        : person.Role switch
        {
            UserRole.Administrator => "администратор",
            UserRole.Manager => "менеджер",
            UserRole.TheoryInstructor => "преподаватель теории",
            UserRole.DrivingInstructor => "инструктор по вождению",
            _ => "ученик"
        };
}
