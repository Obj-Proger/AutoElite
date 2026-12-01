using AutoElite.Application.Chats.CreateGroupChat;
using AutoElite.Application.Chats.GetMyChats;
using AutoElite.Application.Chats.OpenDirectChat;
using AutoElite.Application.Chats.SendChatMessage;

namespace AutoElite.API.DemoData;

/// <content>
/// The chats of the demo school: personal chats of students with their instructors, one in English, with a file and a
/// picture; the chat of the group B-1; and the chat of the instructors of the central branch.
/// </content>
internal sealed partial class DemoDataSeeder
{
    // How long the chat of a group may take to appear: the outbox creates it after the first enrolment.
    private static readonly TimeSpan _groupChatWait = TimeSpan.FromSeconds(30);

    private void PlanChats(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var today = school.Today;
        var first = school.Students["student1"];
        var drivingChat = Guid.Empty;
        timeline.At(school.UtcOf(today.AddDays(-6), 10, 0), async () =>
        {
            drivingChat = await SendAsync(first, new OpenDirectChatCommand(school.Driving.UserId), cancellationToken);
            await Say(first, drivingChat, "Здравствуйте! Можно в четверг заниматься на автодроме, а не в городе?");
        });
        timeline.At(school.UtcOf(today.AddDays(-6), 10, 20), async () =>
        {
            var route = await AttachPdfAsync(
                school.Driving, EntityKind.Chat, drivingChat, "Маршрут занятия.pdf",
                new DemoDocument("Маршрут занятия", ["Автодром «Демо-Юг»: змейка, эстакада, параллельная парковка", "Затем выезд в город"]),
                null, cancellationToken);
            await Say(school.Driving, drivingChat, "Добрый день! Да, начнём с автодрома, потом выедем по этому маршруту.", route);
        });
        timeline.At(school.UtcOf(today.AddDays(-2), 19, 0), async () =>
        {
            var picture = await AttachAsync(
                school.Driving, EntityKind.Chat, drivingChat, "Перекрёсток.png", "image/png", DemoPictures.Png(DemoPicture.EqualCrossing),
                null, cancellationToken);
            await Say(school.Driving, drivingChat, "Посмотрите схему: кто здесь проезжает первым? Разберём на занятии.", picture);
        });
        timeline.At(school.UtcOf(today.AddDays(-1), 20, 30), () => Say(
            first, drivingChat, "Автомобиль Б, помеха справа. Спасибо за занятие!"));

        var second = school.Students["student2"];
        var theoryChat = Guid.Empty;
        timeline.At(school.UtcOf(today.AddDays(-4), 19, 0), async () =>
        {
            theoryChat = await SendAsync(second, new OpenDirectChatCommand(school.Theory.UserId), cancellationToken);
            await Say(second, theoryChat, "Михаил Игоревич, я пропустила занятие, что прочитать?");
        });
        timeline.At(school.UtcOf(today.AddDays(-4), 19, 40), () => Say(
            school.Theory, theoryChat, "Разделы 6 и 13 ПДД, а в приложении пройдите тест «Знаки и разметка»."));

        var emily = school.Students["student8"];
        var northChat = Guid.Empty;
        timeline.At(school.UtcOf(today.AddDays(-3), 18, 0), async () =>
        {
            northChat = await SendAsync(emily, new OpenDirectChatCommand(school.NorthDriving.UserId), cancellationToken);
            await Say(emily, northChat, "Hello! Could we move Thursday's lesson to noon? Thank you.");
        });
        timeline.At(school.UtcOf(today.AddDays(-3), 18, 30), () => Say(
            school.NorthDriving, northChat, "Hello, Emily! Yes, see you on Thursday at 12:00. Удачи!"));

        timeline.At(school.UtcOf(school.Start.AddDays(1), 9, 0), async () =>
        {
            var staffChat = await SendAsync(
                school.Manager,
                new CreateGroupChatCommand(
                    "Инструкторы Центрального", [school.Driving.UserId, school.SecondDriving.UserId, school.Theory.UserId]),
                cancellationToken);
            await Say(school.Manager, staffChat, "Коллеги, с понедельника стартовала группа B-1. Расписание вождения — в приложении.");
            await Say(school.SecondDriving, staffChat, "Granta ещё в ремонте, пока беру Kia Rio.");
        });

        timeline.At(school.UtcOf(today.AddDays(-4), 12, 0), async () =>
        {
            var groupChat = await GroupChatAsync(school.Theory, school.CentralGroupId, cancellationToken);
            await Say(school.Theory, groupChat, "Напоминаю: завтра в 17:00 экзамен по теории. Повторите знаки и перекрёстки.");
        });

        Task<Guid> Say(DemoCaller caller, Guid chatId, string text, params Guid[] attachments) =>
            SendAsync(caller, new SendChatMessageCommand(chatId, text, attachments), cancellationToken);
    }

    // Finds the chat of a study group among the chats of its instructor, waiting for the outbox to create it.
    private async Task<Guid> GroupChatAsync(DemoCaller instructor, Guid groupId, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + _groupChatWait;
        while (true)
        {
            var chats = await QueryAsync(instructor, new GetMyChatsQuery(), cancellationToken);
            if (chats.FirstOrDefault(chat => chat.StudyGroupId == groupId) is { } chat)
                return chat.Id;

            if (DateTime.UtcNow > deadline)
                throw new InvalidOperationException($"The chat of the study group {groupId} did not appear in time.");

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }
    }
}
