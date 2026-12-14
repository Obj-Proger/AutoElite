namespace AutoElite.API.DemoData;

/// <summary>A branch of the demo school with its training ground.</summary>
/// <param name="Name">The name of the branch.</param>
/// <param name="Address">The address of the office.</param>
/// <param name="Phone">The phone of the office.</param>
/// <param name="GroundName">The name of the training ground.</param>
/// <param name="GroundAddress">The address of the training ground.</param>
/// <param name="GroundDescription">What the ground has.</param>
internal sealed record DemoBranch(
    string Name, string Address, string Phone, string GroundName, string GroundAddress, string GroundDescription);

/// <summary>A vehicle of the demo school.</summary>
/// <param name="Plate">The registration plate, all of one series of the region 799.</param>
/// <param name="Make">The make.</param>
/// <param name="Model">The model.</param>
/// <param name="Year">The year it was made.</param>
/// <param name="Transmission">The gearbox.</param>
/// <param name="North">Whether it belongs to the northern branch rather than the central one.</param>
/// <param name="InService">Whether it is in service; a vehicle out of it is being repaired.</param>
internal sealed record DemoVehicle(
    string Plate, string Make, string Model, int Year, Transmission Transmission, bool North, bool InService);

/// <summary>A course of the catalog of the demo school.</summary>
/// <param name="Name">The name.</param>
/// <param name="Category">The licence category it prepares for.</param>
/// <param name="Price">The price in roubles.</param>
/// <param name="TheoryHours">The theory hours.</param>
/// <param name="PracticeHours">The practice hours.</param>
/// <param name="Description">The description.</param>
internal sealed record DemoCourse(
    string Name, LicenseCategory Category, decimal Price, int TheoryHours, int PracticeHours, string Description);

/// <summary>A person of the demo school, who signs in at <c>{Login}@autoelite.example</c>.</summary>
/// <param name="Login">The part of the email before the domain.</param>
/// <param name="LastName">The last name.</param>
/// <param name="FirstName">The first name.</param>
/// <param name="MiddleName">The middle name, if any.</param>
/// <param name="Phone">The phone, all of one series, or none.</param>
/// <param name="Role">The role.</param>
/// <param name="North">Whether they belong to the northern branch; the administrator belongs to none.</param>
/// <param name="Language">The language of the application and the notifications.</param>
/// <param name="Avatar">The scene of their avatar, if they set one; not everybody does.</param>
/// <param name="Story">What they show in the demo, for the cheat sheet.</param>
internal sealed record DemoPerson(
    string Login,
    string LastName,
    string FirstName,
    string? MiddleName,
    string? Phone,
    UserRole Role,
    bool North,
    Language Language,
    AvatarScene? Avatar,
    string Story)
{
    /// <summary>Gets the name as the school writes it: last name, first name and middle name.</summary>
    public string FullName => MiddleName is null ? $"{LastName} {FirstName}" : $"{LastName} {FirstName} {MiddleName}";
}

/// <summary>
/// What the demo school is made of, in one place: a driving school in Moscow with two branches, its vehicles, its
/// courses, its staff and its students, each student at another stage of the training. The data looks real but is
/// easy to tell for a demo: the people are made up, every email is at <c>autoelite.example</c>, a domain reserved for
/// examples, every phone is of the series +7 900 000-01-xx, the plates are of one series of the region 799, the
/// addresses have round house numbers and every document carries an «ОБРАЗЕЦ» stamp.
/// </summary>
internal static class DemoCatalog
{
    /// <summary>The time zone of the school.</summary>
    public const string TimeZoneId = "Europe/Moscow";

    /// <summary>The city of the school.</summary>
    public const string City = "Москва";

    /// <summary>The name of the school, as the website shows it.</summary>
    public const string SchoolName = "Автошкола «АвтоЭлит»";

    /// <summary>What the start page of the website tells about the school.</summary>
    public const string SchoolDescription =
        "Учим водить спокойно и без спешки. Теория в небольших группах, вождение на механике или автомате с одним "
        + "инструктором от первого занятия до экзамена, тренировочные тесты в приложении и на сайте.\n\n"
        + "Два отделения в Москве, собственные автодромы, запись на вождение в пару касаний.";

    /// <summary>The main phone of the school, the one of the central branch.</summary>
    public const string SchoolPhone = "+74950000100";

    /// <summary>The email address for questions.</summary>
    public const string SchoolEmail = "info@autoelite.example";

    /// <summary>
    /// The privacy policy of the demo, a sample marked as such: a real school publishes the text its lawyer wrote.
    /// </summary>
    public const string PrivacyPolicy =
        "ОБРАЗЕЦ. Текст политики для демонстрации; школа публикует собственный текст в настройках.\n\n"
        + "1. Общие положения. Политика определяет, как автошкола обрабатывает персональные данные учеников, их "
        + "представителей и тех, кто оставляет заявку на сайте, в соответствии с Федеральным законом № 152-ФЗ "
        + "«О персональных данных».\n\n"
        + "2. Какие данные обрабатываются. Фамилия, имя и отчество; номер телефона и адрес электронной почты; данные "
        + "договора об обучении и платежей; результаты занятий, тестов и экзаменов; документы, которые ученик передаёт "
        + "для обучения.\n\n"
        + "3. Цели обработки. Ответ на заявку и консультация; заключение и исполнение договора об обучении; составление "
        + "расписания и учёт занятий; подготовка документов для экзамена в Госавтоинспекции.\n\n"
        + "4. Срок обработки. Данные заявки хранятся не дольше года, если договор не заключён; данные договора — в течение "
        + "срока, установленного законом для учебной и бухгалтерской документации.\n\n"
        + "5. Передача данных. Данные не передаются третьим лицам, кроме случаев, предусмотренных законом, и подготовки "
        + "документов для экзамена.\n\n"
        + "6. Права субъекта данных. Вы можете узнать, какие ваши данные обрабатываются, потребовать их уточнения или "
        + "удаления и отозвать согласие, написав на адрес школы или обратившись в отделение.";

    /// <summary>The central branch, where the group B-1 trains.</summary>
    public static readonly DemoBranch Central = new(
        "Центральный",
        "ул. Таганская, д. 10",
        "+74950000100",
        "Автодром «Демо-Юг»",
        "Волгоградский проспект, вл. 100",
        "Площадка с эстакадой, змейкой, параллельной парковкой и разметкой перекрёстка");

    /// <summary>The northern branch, smaller, with an automatic car.</summary>
    public static readonly DemoBranch North = new(
        "Северный",
        "Алтуфьевское шоссе, д. 100",
        "+74950000200",
        "Автодром «Демо-Север»",
        "ул. Римского-Корсакова, вл. 10",
        "Закрытая площадка с эстакадой и гаражом для парковки задним ходом");

    /// <summary>The vehicles: three of the central branch, one of them under repair, and one of the northern.</summary>
    public static readonly DemoVehicle[] Vehicles =
    [
        new("А100АА799", "Lada", "Vesta", 2024, Transmission.Manual, North: false, InService: true),
        new("В200ВВ799", "Kia", "Rio", 2023, Transmission.Automatic, North: false, InService: true),
        new("Е300ЕЕ799", "Lada", "Granta", 2021, Transmission.Manual, North: false, InService: false),
        new("К400КК799", "Hyundai", "Solaris", 2024, Transmission.Automatic, North: true, InService: true)
    ];

    /// <summary>The courses; the students of the demo all take the first.</summary>
    public static readonly DemoCourse[] Courses =
    [
        new("Категория B", LicenseCategory.B, 62000m, 134, 56,
            "Обучение вождению легкового автомобиля с нуля: теория в группе, вождение на механике или автомате."),
        new("Категория A", LicenseCategory.A, 32000m, 108, 18, "Мотоцикл: теория в группе и вождение на закрытой площадке."),
        new("Восстановление навыков вождения", LicenseCategory.B, 15000m, 0, 10,
            "Для тех, у кого есть права, но давно не было практики: десять часов с инструктором в городе.")
    ];

    /// <summary>The administrator, who sets the school up.</summary>
    public static readonly DemoPerson Administrator = new(
        "admin", "Иванова", "Ольга", "Сергеевна", null, UserRole.Administrator, false, Language.Russian, AvatarScene.MountainsAtDawn,
        "Пользователи и филиалы на сайте, лимиты заявок менеджеров, сводка школы и отчёты.");

    /// <summary>The manager of the central branch.</summary>
    public static readonly DemoPerson Manager = new(
        "manager", "Петрова", "Анна", "Викторовна", "+79000000101", UserRole.Manager, false, Language.Russian, AvatarScene.Sea,
        "Ученики и договоры Центрального, заявки, платёж к подтверждению, долги, бронь ученика на слот.");

    /// <summary>The manager of the northern branch, who also learns to drive there.</summary>
    public static readonly DemoPerson NorthManager = new(
        "manager2", "Соколов", "Денис", "Андреевич", "+79000000102", UserRole.Manager, true, Language.Russian, null,
        "Менеджер Северного и одновременно ученик: учится на категорию B на автомате. Видит только свой филиал.");

    /// <summary>The theory instructor of the central branch, who keeps the question bank.</summary>
    public static readonly DemoPerson TheoryInstructor = new(
        "theory", "Сидоров", "Михаил", "Игоревич", "+79000000103", UserRole.TheoryInstructor, false, Language.Russian,
        AvatarScene.MountainsInFog,
        "Группа B-1: занятия, посещаемость, экзамены по теории; банк вопросов и импорт новых вопросов с картинками.");

    /// <summary>The theory instructor of the northern branch.</summary>
    public static readonly DemoPerson NorthTheoryInstructor = new(
        "theory2", "Никитина", "Татьяна", "Юрьевна", "+79000000107", UserRole.TheoryInstructor, true, Language.Russian, null,
        "Группа B-2 в Северном: занятия по вторникам и четвергам, посещаемость, экзамен впереди.");

    /// <summary>The driving instructor of the manual car of the central branch.</summary>
    public static readonly DemoPerson DrivingInstructor = new(
        "driving", "Кузнецов", "Алексей", "Петрович", "+79000000104", UserRole.DrivingInstructor, false, Language.Russian,
        AvatarScene.Night,
        "Механика в Центральном: слоты, занятия сегодня, оценки навыков, неявка, практический экзамен, задачи (одна просрочена).");

    /// <summary>The driving instructor of the automatic car of the central branch.</summary>
    public static readonly DemoPerson SecondDrivingInstructor = new(
        "driving2", "Морозова", "Елена", "Владимировна", "+79000000105", UserRole.DrivingInstructor, false, Language.Russian, null,
        "Автомат в Центральном: свободные слоты на две недели вперёд, первый урок нового ученика.");

    /// <summary>The driving instructor of the northern branch.</summary>
    public static readonly DemoPerson NorthDrivingInstructor = new(
        "driving3", "Фёдоров", "Николай", "Иванович", "+79000000106", UserRole.DrivingInstructor, true, Language.Russian,
        AvatarScene.Dunes,
        "Автомат в Северном: ученики Соколов и Кларк, чат на английском.");

    /// <summary>The students, each at another stage; the first five and the seventh train in the group B-1.</summary>
    public static readonly DemoPerson[] Students =
    [
        new("student1", "Смирнов", "Олег", "Дмитриевич", "+79000000111", UserRole.Student, false, Language.Russian, AvatarScene.City,
            "Середина обучения, всё оплачено: много вождения с оценками, оценивает занятия, тренировка по вопросам и «Мои ошибки»."),
        new("student2", "Волкова", "Мария", "Андреевна", "+79000000112", UserRole.Student, false, Language.Russian, AvatarScene.Hills,
            "Должница: оплатила часть, перевод ждёт подтверждения, пропустила занятие и не пришла на вождение."),
        new("student3", "Новиков", "Дмитрий", "Сергеевич", "+79000000113", UserRole.Student, false, Language.Russian, null,
            "Только что пришёл с заявки с сайта: договор на днях, ничего не оплачено, первое занятие на автомате впереди."),
        new("student4", "Козлова", "Анастасия", "Павловна", "+79000000114", UserRole.Student, false, Language.Russian,
            AvatarScene.MountainsAtDawn,
            "Не сдала внутренний экзамен по теории, пересдача впереди; два неудачных пробных теста."),
        new("student5", "Павлов", "Игорь", "Николаевич", "+79000000115", UserRole.Student, false, Language.Russian, null,
            "Готов к экзамену в ГИБДД: всё оплачено, теория сдана, практический экзамен сдан сегодня."),
        new("student6", "Лебедева", "Екатерина", "Олеговна", "+79000000116", UserRole.Student, false, Language.Russian, AvatarScene.Night,
            "Выпускница: договор завершён, вождение в прошлом, итоговые оценки."),
        new("student7", "Орлов", "Максим", "Ильич", "+79000000117", UserRole.Student, false, Language.Russian, null,
            "Расторг договор из-за переезда, часть денег возвращена."),
        new("student8", "Clarke", "Emily", null, "+79000000118", UserRole.Student, true, Language.English, AvatarScene.Sea,
            "Учится в Северном на автомате; приложение и уведомления на английском.")
    ];

    /// <summary>Gets everybody who signs in, staff first.</summary>
    public static IEnumerable<DemoPerson> People =>
    [
        Administrator, Manager, NorthManager, TheoryInstructor, NorthTheoryInstructor, DrivingInstructor, SecondDrivingInstructor,
        NorthDrivingInstructor,
        .. Students
    ];

    /// <summary>The avatars of <c>demo/uploads/avatars</c>, for a user who wants to change theirs.</summary>
    public static readonly (AvatarScene Scene, string FileName)[] SpareAvatars =
    [
        (AvatarScene.Dunes, "дюны.jpg"),
        (AvatarScene.MountainsInFog, "горы-туман.jpg"),
        (AvatarScene.City, "город.jpg"),
        (AvatarScene.Hills, "холмы.jpg")
    ];
}
