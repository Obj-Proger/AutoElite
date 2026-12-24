# AutoElite

[![CI](https://github.com/Obj-Proger/AutoElite/actions/workflows/ci.yml/badge.svg)](https://github.com/Obj-Proger/AutoElite/actions/workflows/ci.yml)

Management system for driving schools: the full student lifecycle from the first enquiry to
graduation, in one self-hosted application.

> **Status: early development.** The domain model, the application layer and the infrastructure are in
> place; the HTTP API is being written; the clients are not written yet. Nothing here is ready for
> production use.

## Planned scope

| Area | Scope |
|---|---|
| Users and branches | Accounts with one or more roles, profiles, deactivation, branches of one school |
| CRM | Leads from the public form, statuses, notes, a limit of leads in progress per manager, conversion into a contract |
| Courses, contracts, groups | Course catalog by licence category, contracts, payments due, study groups |
| Theory | Lesson schedule, attendance, learning materials |
| Vehicles | Documents with their terms, services by mileage and time, repairs, a journal, an instructor of each |
| Practice | Places to meet, driving windows and bookings, typical weeks, waiting list, skills |
| Testing and exams | Traffic-rules question bank, test templates, timed attempts, theory and practical exams |
| Communication | Personal and group chats (encrypted at rest), in-app notifications, reminders |
| Finance | Payments, refunds, online card payments, multi-currency amounts |
| Staff | Tasks with deadlines, recurrence and a check, documents, absences with a replacement, hours and pay |
| Analytics | Revenue, conversion, contract outcomes, instructor workload; PDF and Excel export |

Roles: administrator, manager, driving instructor, theory instructor, student.

## Architecture

Clean architecture in four layers; dependencies point inwards only.

| Project | Responsibility |
|---|---|
| `AutoElite.Domain` | Entities, value objects, domain events and business rules; no dependencies |
| `AutoElite.Application` | Commands and queries (CQRS) with a small in-house dispatcher and pipeline behaviors |
| `AutoElite.Infrastructure` | Persistence (EF Core, PostgreSQL), identity, background jobs, mail, files, import and reports |
| `AutoElite.API` | Versioned public HTTP API with an OpenAPI document *(in progress)* |

Expected failures are returned as `Result` values with typed errors rather than thrown; validation
errors are reported per field. Each school deploys its own instance (single-tenant).

Planned stack: .NET 10, ASP.NET Core, EF Core with PostgreSQL, Blazor (web), .NET MAUI (mobile).

## Getting started

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) and, for the mobile application, the .NET MAUI
workload (see [The mobile application](#the-mobile-application)).

```shell
dotnet build
dotnet test
```

The infrastructure tests need PostgreSQL 18; each test class creates a database of its own and drops it
afterwards. By default they start a throwaway container, which needs a local Docker engine. To use a
PostgreSQL server instead, give the tests the connection string of a user who may create databases:

```shell
# PowerShell
$env:AUTOELITE_TEST_POSTGRES = "Host=...;Port=5432;Username=...;Password=..."
dotnet test
```

The tests of the S3 file storage need an S3-compatible storage; each test class creates a bucket of its own and
removes it afterwards. By default they start SeaweedFS in a throwaway container, which also needs a local Docker
engine; without Docker they are skipped, and CI, which has Docker, runs them on every push. To use a storage already
running instead, such as `weed.exe` of SeaweedFS started locally, give the tests an account that may create buckets:

```shell
# PowerShell
$env:AUTOELITE_TEST_S3 = "ServiceUrl=http://...:8333;AccessKey=...;SecretKey=..."
dotnet test
```

### Quick start

The quickest way to run the API and the website on Windows, with PostgreSQL in Docker and the [demo data](#demo-data),
needs the .NET 10 SDK, Docker Desktop and PowerShell:

```powershell
.\scripts\Initialize-DevEnvironment.ps1   # once: the database, the keys and the settings; asks for the demo password
.\scripts\Start-DevEnvironment.ps1        # each time: the database, then the API and the website in two windows
.\scripts\Reset-DevDatabase.ps1           # to start the demo again: an empty database, filled on the next start
```

The first script writes a random password of the database to `.env`, which git ignores, starts PostgreSQL 18 from
`compose.dev.yaml` at `localhost:5433`, reachable from this machine only, and keeps everything else in the user secrets
of the API: random keys of the tokens and of the chats, the folders of the files and of the emails under
`%LOCALAPPDATA%\AutoElite`, the address of the website and the demo data with the password it asks for. It keeps what is
already set, so it may be run again, except the connection string, which it points to the database in Docker. The API
then answers at `http://localhost:5080/scalar` and the website at `http://localhost:5173`; emails, such as invitations,
are `.eml` files in `%LOCALAPPDATA%\AutoElite\mail`, which any mail program opens. `docker compose -f compose.dev.yaml
down` stops PostgreSQL, and with `-v` also deletes its data, so that the next start creates the demo data again. On
Linux and macOS the scripts run in PowerShell 7 as well; start the API and the website with `dotnet run --project
src/AutoElite.API` and `dotnet run --project src/AutoElite.Web`.

Windows PowerShell runs no script of a file until it is allowed once for the user: `Set-ExecutionPolicy -Scope
CurrentUser RemoteSigned` lets local scripts run and still stops unsigned ones downloaded from the internet.

`Start-DevEnvironment.ps1` builds everything once, starts both without building again and ends when the API answers. The
API answers only once its database is ready: in seconds as a rule, in minutes when it creates the demo data, and longer
over a network. Close the windows before building in Visual Studio, as Windows does not let the files of a running
program be replaced.

With a PostgreSQL server that already runs, such as one on another machine or behind a Docker context of a remote host,
pass `-ExistingDatabase` to the scripts: the first asks for the connection string without showing it, keeps it in the
user secrets and starts nothing in Docker. The API creates the database when it first starts, if the user of the
connection string may create databases; otherwise create an empty one first. `Reset-DevDatabase.ps1 -ExistingDatabase`
drops the database of the connection string and creates it empty, owned by its user, with psql or, without it, psql in
Docker; it asks to type the name of the database first, and the password goes to psql through the environment of the
script only.

### Running the API

Without the scripts above, the API needs PostgreSQL and a few settings and secrets of the machine, which stay out of
the repository in user secrets. Generate each key once (in PowerShell: `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))`):

```shell
dotnet user-secrets set "ConnectionStrings:AutoElite" "Host=...;Database=autoelite;Username=...;Password=..." --project src/AutoElite.API
dotnet user-secrets set "Jwt:SigningKey" "<a random key>" --project src/AutoElite.API
dotnet user-secrets set "ChatEncryption:CurrentKeyId" "key_1" --project src/AutoElite.API
dotnet user-secrets set "ChatEncryption:Keys:key_1" "<a random key>" --project src/AutoElite.API
dotnet user-secrets set "FileStorage:RootPath" "C:\AutoElite\files" --project src/AutoElite.API
dotnet user-secrets set "Client:BaseUrl" "http://localhost:5173" --project src/AutoElite.API
dotnet user-secrets set "Email:Mode" "PickupDirectory" --project src/AutoElite.API
dotnet user-secrets set "Email:PickupDirectory" "C:\AutoElite\mail" --project src/AutoElite.API
dotnet user-secrets set "Email:FromAddress" "no-reply@autoelite.localhost" --project src/AutoElite.API
dotnet user-secrets set "FirstAdministrator:Email" "admin@autoelite.localhost" --project src/AutoElite.API
dotnet user-secrets set "FirstAdministrator:LastName" "Administrator" --project src/AutoElite.API
dotnet user-secrets set "FirstAdministrator:FirstName" "First" --project src/AutoElite.API
dotnet run --project src/AutoElite.API
```

The API creates the database schema when it starts and invites the first administrator; the invitation is in the mail
folder (see [First start](#first-start)).

With the `PickupDirectory` mode, emails are written as files to that folder instead of being sent; `Client:BaseUrl`
is the address of the web client that the links in emails lead to. In development the API reference (Scalar) opens at
`/scalar`. The OpenAPI document is at `/openapi/v1.json`; `/health/live` and `/health/ready` report
the health of the host and of its database. Errors are [problem details](https://www.rfc-editor.org/rfc/rfc9457):
`detail` in the language of the `Accept-Language` header (English without one), a `code` for clients to choose their
own text by, and the failed fields in `errors`, named as in the JSON of the request.

Behind a reverse proxy, the API takes the client address and scheme from `X-Forwarded-For` and `X-Forwarded-Proto` of
the proxies it trusts: one on the same machine, and those named in `ReverseProxy:KnownProxies` (addresses) or
`ReverseProxy:KnownNetworks` (such as `172.18.0.0/16` of a Docker network). Pages of `Client:BaseUrl` and of the
origins in `Cors:AllowedOrigins` may call the API from the browser. A client may send `RateLimiting:PermitsPerMinute`
requests a minute (600 by default, counted per signed-in user or per address) and
`RateLimiting:SensitivePermitsPerMinute` to signing in, the password reset and the public form (20 by default, per
address); over a limit the API answers 429 with `Retry-After`.

Every response tells browsers not to guess its type, not to show it in a frame and not to send the API's address in
the Referer of a link; outside development it also asks them to reach the API only over HTTPS for a year (HSTS, sent
over HTTPS only), and the answers of `/api/v1/auth`, which carry tokens, are never stored.

The website keeps no refresh token where a script could read it. It signs in with `POST /api/v1/auth/browser/login`,
which answers the access token only, kept in memory, and sets the refresh token as an HttpOnly, Secure,
SameSite=Strict cookie sent only to `/api/v1/auth/browser`; `POST .../refresh` renews the session with it, when the
site starts and when the access token expires, and `POST .../logout` ends it. These endpoints answer only requests with
the header `X-AutoElite-Client: browser`, which no page of another site can send without a CORS preflight the API
refuses. So that the browser sends the cookie, the website and the API must be on the same site, such as
`school.example` and `api.school.example`, and the website at `Client:BaseUrl` or in `Cors:AllowedOrigins`, the only
origins allowed to send credentials.

Administrators watch and retry the background jobs in the Hangfire dashboard at `/jobs`. A browser does not send the
access token when it opens a page, so an administrator first calls `POST /api/v1/jobs-dashboard/session` with it: the
API answers with a cookie that only the dashboard receives and that lasts 30 minutes.

Signed-in users receive updates at once through the SignalR hub at `/hubs/realtime`: `NotificationReceived` for a new
notification and `ChatMessageReceived` for a new message in their chats. The updates carry identifiers only; the client
reads the rest through the API. Browsers send the access token in the `access_token` parameter of the hub's address.

The API tests start the API on a database of their own, on the same PostgreSQL server as the infrastructure tests.

### The client of the API

Every build of the API writes its OpenAPI document to `src/AutoElite.API/obj/openapi.json`. `src/AutoElite.Client`
generates the .NET client of the API from it with [Kiota](https://learn.microsoft.com/openapi/kiota/) (MIT), a local
tool of the repository that the build restores, whenever the document changes; the generated code is in
`src/AutoElite.Client/obj/Kiota` and is not kept in the repository, so the client always matches the API. The
applications of the school register it with `services.AddAutoEliteClient(apiAddress)`: `AuthSessionManager` signs in and
out, and the requests of `AutoEliteApiClient` carry the access token, which is renewed with the refresh token when it
expires or the API rejects it. A file is attached with `AttachDocumentAsync`, which sends the multipart form as parts,
since the model that Kiota makes of the form cannot be written as one. An application keeps the session in its own
`IAuthSessionStore`, such as secure storage on a device.

### The mobile application

`src/AutoElite.Mobile` is the .NET MAUI application of students, driving instructors and theory instructors, for
Android and Windows. Building it, and so the whole solution, needs the MAUI workload: `dotnet workload install maui`,
or the *.NET Multi-platform App UI development* workload of Visual Studio, which also installs the Android SDK. The
application keeps the session in the secure storage of the device. On the first start it asks for the address of the
school's API, which must use HTTPS; a debug build also takes HTTP and offers the API of the development machine:
`http://localhost:5080` on Windows, `http://10.0.2.2:5080` from the Android emulator. Students, instructors, managers
and administrators sign in; the rest of the work of the staff is on the website. Above every tab are its title, the
bell with the count of unread notifications, up to 99+, and the avatar, which opens the profile. The tabs follow the
width of the window on every platform: a bar at the bottom of a phone, a rail of icons at the left of a narrow window
and a menu with captions at the left of one from 1000 wide. The content follows the canonical layouts of adaptive
design: it starts under the title of the page, forms and lists of rows keep a readable width, cards of the same kind
form as many columns as fit, and today, the card of a student and that of a lead put what supports the main content
beside it on a wide window and under it on a phone. They lead to today, the schedule, the studies of a student (their
practice tests and contracts), the students and the leads of a manager, with the count of new leads, and the chats,
with the count of unread messages. The schedule switches between a day, chosen in the strip of its week, and the week.
A lesson is a card with a bar in the colour of its kind, who it is with, where, its state and, when something is to be
done, its button; a free window is a dashed card. The office looks at a day by people, a column for each instructor
and as many of them as the width holds, or as a list. The week is a list under the names of its days with lessons; on
a wide window a day puts the card of the lesson chosen in it, with what can be done with it, beside its list, as
desktop calendars open a lesson beside the day, and the week is a grid of hours; arrows or a swipe move the schedule
and a link brings it back to today. It shows the lessons of each role of the user, a student also the free windows
they can book, and tapping a lesson shows what the user can do with it, such as booking, cancelling, completing or
marking the attendance. A student sees on the tab of today their next lesson in a highlighted card, with the way to
its place, a window offered to them from the waiting list, the hours they have driven and burned, the skills their
instructor opened to them and what they owe, and their following lessons. They book a window of their own instructor
or of another one with a comment, choose or change that instructor, wait for a window that suits them, and cancel a
booking, told beforehand what a late cancellation costs, which all need a network. A student takes practice tests and
theory exams with the timer and a review of their mistakes, which need a network, rates a completed lesson and follows
the progress of their training with its payments; pulling the page down sends the waiting actions and reads the
lessons again. A driving instructor opens a window with its length, vehicle and meeting place, or keeps a typical week
whose windows open by themselves every night, closes a window with a reason and books one of their students on a
window, which needs a network, cancels a booking before the lesson and, once it has started, completes it with the
hours, the grades of the skills, a note for the student, a note for the colleagues and the mileage, or records that
the student did not come, also without a network. In the tab of students they see their own ones with the hours driven
and the next lesson, take a student who has no instructor and give one up with a reason. A theory instructor schedules
a lesson of one of their groups on a topic of its course by tapping free time on the schedule, moves or cancels a
lesson before it starts, with the students notified, which needs a network, sees their theory lessons and marks the
attendance of a lesson that has started for the whole group at once, in a classroom without a network too. A manager
or an administrator sees the slots, theory lessons and exams of every instructor, narrowed to one of them if they
choose, books a student found by a part of the name, the email address or the phone number on a free window for their
contract that fits the vehicle, told when it goes over the limits of the school, and cancels a booking; in the tab of
students they find a student and open their card with each contract, what was paid and what is owed, the progress and
the payments, change the driving instructor, give back the hours of a missed lesson with a reason, record a payment,
received at once or waiting for its money, and confirm a waiting one. In the tab of leads a manager sees the leads,
the new ones and those they work on with how many of them their limit allows, takes a new lead on, which makes them
its manager within that limit, calls or writes to the person, writes notes, marks a lead lost with the reason and
opens it again; the contract of a lead is drawn up on the website. An administrator sets the limit of each manager,
ten leads in progress at first, on the card of the user on the website, and may give a manager leads beyond it. In the
tab of studies, a theory instructor finds the questions the school wrote for the practice tests, writes a new one and
corrects one: its text and illustration, the topic of a course, the licence categories, two to six options with the
correct one marked and an explanation; a question is taken out of new tests rather than deleted. Every user reads
their notifications, all of them or the unread ones by days, each with the icon of what it is about and opening it,
such as the schedule, the chats or the leads, when tapped; their number on the bell changes at once through the
SignalR hub, and their chats, where new messages appear at once and a message written without a network is sent later.
The chats are found by a search; on a wide window a chat opens next to their list, with the person or the group above
its messages, and on a phone on a page of its own. A personal chat starts, by the + button, from the people the user
studies or teaches with (`GET /api/v1/chats/contacts`): a student's instructors, an instructor's students. A message
carries up to ten files, which need a network and open in another application from the cache of the device, emptied
when the user signs out; the user deletes their own messages, turns the notifications of a chat off and leaves a group
chat. The profile is a menu: the avatar sets or removes the photo; the personal details, on a page of their own with
each field under its caption, are the name, phone and the language of the notifications and emails; the theme is
chosen from three cards that show it; a student opens their contracts and documents from it. There the user changes
their password, which signs out their other devices, and asks for a new email address, which changes once they follow
the link sent to it. An instructor opens the progress of a student they teach from a lesson or a personal chat (`GET
/api/v1/students/{id}/progress`, without the money of the contracts): the practice hours, the driving lessons, the
attendance of the group, the tests and the exams, and for a driving instructor every driving lesson of the contract
with its grade and both notes and the skills, each opened to the student or closed; they write to or call the student
from there. The schedule shows the school exams too: a student's own with their result, the practice exams of a
driving instructor's branch and the exams of a theory instructor's groups. An exam opens with the current members of
its group (`members` of `GET /api/v1/exams/{id}`) and their results; once a practice exam has begun, a driving
instructor records each result, and a recorded result is corrected with a reason, a practice one by a driving
instructor and a theory one by the instructor responsible for the group. In the tab of studies, a student opens the
documents of their contracts and adds their own, such as a scan of their passport, with a description, and deletes
those they added; an opened file is kept in the cache of the device until they sign out. The texts of the application
are in English, with a Russian translation, in `Resources/Strings`; the device's language chooses between them unless
the user chooses one in the profile, where they also change the school and sign out. The colors follow the light or
dark theme of the device, or the theme the user chooses in the profile, which shows at once.

A member of the staff sees on the tab of today how many of their tasks are open and overdue; the tasks stand by when
they are due, given to them, given by them or watched, and one is marked done in the list or on its page, without a
network too, after which a recurring one comes back and one that asks for a check waits for who gave it. They write
comments and give new tasks. A driving instructor opens the car they are assigned to with its services, documents and
journal, and writes down its mileage and what was done with it, without a network too: the identifier of an entry is
chosen on the device, so an entry sent again is recorded once. Administrators and managers see every car, with those
that need attention, and the lessons that lost their car or instructor: each with a free car or instructor that suits
it, replaced with one tap, or the student is asked to choose another time and the hours are not burned. Everyone who
works at the school sees in the profile their hours and pay for a month and asks for a vacation, which an
administrator agrees to on the website, or says they are ill, which counts at once; they are told first how many
bookings and windows those days hold.

The application works without a network too (`src/AutoElite.Client.Offline`). A SQLite database in its private storage
keeps what the user last read, shown as possibly out of date while the API cannot be reached, and the actions the user
takes, such as booking a practice slot, wait in a queue that is sent in order when the device connects to a network or
the application comes back to the foreground. Without a network a request fails at once and a read waits for the API
no longer than 15 seconds (`NetworkHandler`), so a page never stays empty for long. The API decides each action when
it receives it: one it refuses, such as the booking of a slot that another student took meanwhile, stays in the queue
for the user to see. What the database keeps is encrypted with AES-GCM under a key in the secure storage of the
device, so a copy of the file alone cannot be read, and each content is bound to its place. The data on the device
belongs to one user: `OfflineDatabase.ClaimAsync` forgets the data of another user, with its key, when a user signs
in, and `ForgetAsync` forgets everything when the user signs out. Android backups are turned off, and only a debug
build may reach the API of the development machine over HTTP.

Push notifications reach Android devices through Firebase Cloud Messaging, from the Firebase project of the school. Each
new notification goes, from the outbox, to the devices of its recipient, addressed by the Firebase installation ID of
the application on each (`POST /api/v1/push-devices` registers one after signing in, and signing out unregisters it),
and tapping it opens the page of what it is about; in the foreground the bell changes instead. To turn them on, create a
Firebase project with an Android application of the package `io.github.objproger.autoelite`, put its
`google-services.json` in `src/AutoElite.Mobile/Platforms/Android`, and create a private key of a service account of the
project, kept outside the repository, whose path the API reads: `dotnet user-secrets set "Push:ServiceAccountFile"
"C:\secrets\autoelite-firebase.json" --project src/AutoElite.API`, or the `Push__ServiceAccountFile` environment
variable with the file mounted as a secret when deployed. Neither file is committed, which `.gitignore` sees to; without
them the application and the API run without push notifications. Windows gets no push notifications; its application
shows them through the bell.

### The website

The website of the school is a Blazor Web App in two projects. `src/AutoElite.Web` is the host: it renders the public
pages of the school on the server, as plain HTML that works before any script and that search engines read, and serves
the rest. `src/AutoElite.Web.Client` holds the pages of signed-in users, which run in the browser in WebAssembly and
call the API through the same generated client as the mobile application. Their design is Noir Modern, like the
application's: `src/AutoElite.Web.Client/wwwroot/css/tokens.css` copies the tokens of `design/tokens.json` and
`wwwroot/fonts` the fonts of `design/fonts`, and the architecture tests check both copies. The texts of both projects
are in `src/AutoElite.Web.Client/Resources/WebTexts.resx`, in English, with a Russian translation, and follow the
language of the browser. The pages in the browser call the API of `Api:BaseUrl` in
`src/AutoElite.Web.Client/wwwroot/appsettings.json`, `http://localhost:5080/` for development, or the site's own address
when that is empty; the host calls the API of `Api:BaseUrl` in its own `appsettings.json`. Run the host next to the API
with

```bash
dotnet run --project src/AutoElite.Web
```

and open `http://localhost:5173`, the `Client:BaseUrl` of the API, whose pages the API lets call it.

Users of every role sign in on the website (`/sign-in`). The refresh token of its session stays in an HttpOnly cookie of
the API that no script of the page can read, sent only to the endpoints of the browser session with the header of the
website; the access token is kept in the memory of the page and renewed with the cookie (`BrowserSession`), by one tab
of the browser at a time, since the API accepts a refresh token once. The cookie is SameSite=Strict, so in production
the site and the API must be on the same site, such as `school.example` and `api.school.example`, both over HTTPS.

A signed-in user sees the menu of the sections their roles may open (`WebRoles`). Administrators and managers find the
users of the school by name, email address or phone, role and status (`/users`), invite them (`/users/new`), and on the
card of a user correct their name and phone, send the invitation again and deactivate or reactivate them; an
administrator also grants and revokes roles and moves users between branches. A manager works with the students of their
branch, as the API decides, and the errors of the API are shown in the language of the browser. Every page but the
public ones and signing in needs signing in, which an architecture test checks; the menu only shows what a role may do,
and the API checks the roles on every request.

Administrators and managers keep the cars (`/vehicles`): their documents with files and terms, the services due every
so many kilometres or months, repairs and the journal. A repair or an absence closes the free windows of its days and
sends the bookings to `/lessons-to-move`, where each gets another car or instructor. The staff (`/staff`) have cards
with their documents, absences and ratings, the ratings for the administration only; the tasks (`/tasks`) are a list
by their terms or a board; and `/pay` counts the hours and the pay of a month by the rates in force on each day, with
additions and deductions, exports it and closes it, after which it does not change. An expired insurance or driving
licence closes new windows, and the system reminds of the terms 30, 7 and 1 day ahead and gives tasks about them; the
settings change these rules.

The start page of the site (`/`) shows the school as the administrator describes it in the settings (`/settings`): its
name, description and contacts, the courses shown on the site with their prices, the branches with their addresses, and
the form of a request for training, which asks consent to the current version of the privacy policy (`/privacy`). The
form is closed until the school publishes a policy; each new version is asked for again, and the lead and the user keep
the version they agreed to and when. The host keeps the public data of the school for a minute, so that visitors do not
reach the limits of the API, and passes the address of the visitor on with the request in `X-Forwarded-For`; the API
counts requests per visitor only when the host is one of its trusted proxies (`ReverseProxy:KnownProxies` or
`ReverseProxy:KnownNetworks`), otherwise all requests of the form count as those of the host. A signed-in user who opens
`/` goes on to their pages (`/start`); `/?site` shows the site to them as to anyone.

The links that the API emails open pages of the website: an invited user sets their first password
(`/accept-invitation`), a user who forgot theirs asks for a link (`/forgot-password`) and sets a new one
(`/reset-password`), and a new email address is confirmed with a button (`/confirm-email-change`), so that a mail
program that opens links to check them does not confirm it. Each page takes the token out of the address as soon as it
has read it, so that it stays neither in the history of the browser nor on the screen.

### First start

When the API starts, it applies the pending migrations, unless `Database:MigrateOnStartup` is `false` where the schema
is updated otherwise. A new school has no administrator to invite the others, so the API invites the first one by email
while the school has no active administrator: set `FirstAdministrator:Email`, `FirstAdministrator:LastName`,
`FirstAdministrator:FirstName` and, optionally, `FirstAdministrator:PreferredLanguage` (`English` by default). The
administrator sets a password from the invitation; no password is ever kept in the settings. Once the school has an
active administrator, these settings change nothing.

### Demo data

To see every part of the system in use while developing, the API can create demo data in a new database: a driving
school in Moscow with two branches, its staff and students at every stage of the training, from a contract signed the
day before yesterday to a graduate. The central branch has two cars, a spare one and another under repair, the group
B-1 three weeks into its training and a second driving instructor on the automatic car; the northern branch has its
own manager, who also learns to drive there, its theory instructor, the group B-2 and a student who uses the
application in English. Behind them: theory lessons with the attendance marked, driving lessons with grades, notes and
ratings, a missed one, a theory exam passed by some and failed by others, mock tests, the practice of the questions
with mistakes, chats with a file and a picture, the chat of the group and of the instructors, staff tasks, documents
about to expire, an absence and a planned repair with lessons to move, the hours and the pay of the month, leads in
every state, one converted into a contract, a payment waiting for its money, a debt, a terminated contract with a
refund and a completed one. Today: two driving lessons that have begun and wait for the instructor and a practice exam
with two results recorded. Ahead: theory lessons for three weeks, driving lessons for two, some booked, and the theory
exams. The question bank of eight topics, a few questions with pictures of signs and crossings, is imported from a
workbook as a theory instructor would import it. About half of the users have an avatar, as in real life.

The data looks real and is easy to tell for a demo: the people are made up, every email is at `autoelite.example`, a
domain reserved for examples, so no email reaches anybody, every phone is of the series +7 900 000-01-xx, the plates are
of one series, and every document carries an «ОБРАЗЕЦ» stamp. Its pictures and documents are drawn when it is created,
so the repository holds no files of the demo; what it is made of is in one place, `DemoData/DemoCatalog.cs` with the
questions in `DemoData/DemoQuestions.cs`. Each step is a command of the application sent on behalf of the user who would
take it, so the data follows the rules of the school; the past is created with the clock of the host turned back to when
it happened, and the clock is the system clock again before the API answers. It is created only in the Development
environment and only when asked for, with one password for every demo user, kept in the user secrets like any other
secret:

```bash
dotnet user-secrets --project src/AutoElite.API set "DemoData:Enabled" "true"
dotnet user-secrets --project src/AutoElite.API set "DemoData:Password" "<8 to 128 characters with a letter and a digit>"
```

With the data the API writes the demo kit to `demo` at the root of the repository, which Git ignores (or to
`DemoData:Folder`): `demo/README.md`, the cheat sheet of who is who with the dates of this run, such as the exam ahead,
and `demo/uploads` with files to try the applications with: avatars to change one to, new questions with pictures to
import and documents to attach. The data and the kit are created once: a database that has the data is left as it is,
and a failed step is logged; drop the database to start again (`scripts/Reset-DevDatabase.ps1`), which also moves the
past and the future of the demo to the new day and writes the kit anew.

### A tour of the demo

The demo users sign in at `admin`, `manager`, `manager2`, `theory`, `theory2`, `driving`, `driving2`, `driving3` and
`student1` to `student8`, each `@autoelite.example`; `demo/README.md` tells what each of them shows. The website is at
`http://localhost:5173`, the mobile application reaches the API at `http://10.0.2.2:5080` from the Android emulator or
`http://localhost:5080` on Windows, and the API reference is at `/scalar`. A short tour:

- **Administrator** (`admin`, on the website): the users of both branches, inviting one and opening the invitation from
  the mail folder, granting a role, setting how many leads a manager may work on at a time; the summary of the school
  and its reports in the application.
- **Manager** (`manager`; `manager2` for the northern branch, who sees only it): the students and their cards, the
  payment of `student2` waiting to be confirmed and the debts, booking a student on a free slot, the leads with the
  limit in progress.
- **Student** (`student1` to `student8`, in the application): the next lesson on the home page, booking and cancelling a
  slot, rating a lesson, the mock tests and the practice of the questions with «Мои ошибки», the contract with its
  payments and documents, the chats and the notifications, the profile with the photo; `student8` in English. Turned
  offline, the application shows what it last read and sends a booking once the network is back.
- **Driving instructor** (`driving`, `driving2`, `driving3`, in the application): the schedule of slots, offering,
  repeating and withdrawing them, the lessons of today to complete with grades or mark missed, the practice exam, the
  tasks, one overdue, the car with its journal and the hours of the month.
- **Theory instructor** (`theory`, `theory2`, in the application): the lessons of the group and the attendance, the
  exams, the question bank; `theory` imports `demo/uploads/questions-new.zip` into «Дорожные знаки».

### Database migrations

The schema is created by EF Core migrations in `src/AutoElite.Infrastructure/Persistence/Migrations`. The EF Core
tools are pinned in the repository's tool manifest:

```shell
dotnet tool restore
dotnet ef migrations add <Name> --project src/AutoElite.Infrastructure --output-dir Persistence/Migrations
dotnet ef database update --project src/AutoElite.Infrastructure --connection "Host=...;Database=...;Username=...;Password=..."
```

Objects that EF Core does not model, such as exclusion constraints, are SQL scripts in `Persistence/Sql`. A migration
applies the scripts it names with `DatabaseObjects.Create` in `Up` and `DatabaseObjects.Drop` in `Down`; a script that
a migration has applied is never changed, so a change to those objects is a new script in a new migration. The tests
create their databases with the migrations and fail when the model has changes that no migration holds.

## Importing questions

Questions are imported into one course topic from a file, alone or in a ZIP archive with the images it names. An
archive may hold several files of questions, read in the order of their paths, and the images in any folders: a
question names an image by its path, or by the end of its path when no other file ends the same way.

| Format | Extension | Content |
|---|---|---|
| [pdd_russia](https://github.com/etspring/pdd_russia) | `.json` | A list of questions of the official tickets. The `A,B` tickets go to categories A, A1, B, B1 and M, the `C,D` tickets to C, C1, D and D1; a question repeated in several tickets is imported once. Zip the `questions/A_B/tickets` (or `C_D`) folder together with `images` |
| AutoElite | `.json` | `{"format": "autoelite.questions", "version": 1, "questions": [...]}`, each question with `code`, `text`, `explanation`, `categories`, `image` and `options` (`text`, `isCorrect`) |
| Table | `.csv`, `.xlsx` | The first row names the columns: `question`, `correct` (the number of the correct option) and `option1`, `option2`, ... are required; `code`, `explanation`, `categories` and `image` are optional; other columns are ignored. Russian names work too (`Вопрос`, `Правильный ответ`, `Вариант 1`, `Код`, `Пояснение`, `Категории`, `Картинка`). CSV may be UTF-8 or Windows-1251, separated by commas or semicolons, as Excel saves it; of a workbook, the first worksheet is read |

A file is at most 32 MB and an archive at most 512 MB. A question whose code is already in the bank is updated.

## Repository layout

```
src/     production code, one project per layer, the client of the API, its offline mode, the mobile application and
         the website
tests/   one test project per layer (xUnit v3, AwesomeAssertions), plus architecture tests
          that check layer dependencies, code conventions and the copies of the design tokens
design/  Noir Modern, the design system of the mobile application and the website: tokens and fonts
```

## Security

Please report a vulnerability privately, as [SECURITY.md](SECURITY.md) describes, never in a public issue. Dependabot
keeps the packages and the actions up to date, CodeQL analyses the code, NuGet Audit and a check of vulnerable packages
fail the build on a package with a known vulnerability, the actions are pinned by commit and packages come from
nuget.org only.

## License

[GPL-3.0](LICENSE)

The PDF reports use the PT Sans font by ParaType, embedded in the infrastructure assembly under the
[SIL Open Font License 1.1](src/AutoElite.Infrastructure/Reports/Fonts/OFL.txt). The application and the website use
Inter and Unbounded under the same license ([`design/fonts`](design/fonts)), and the icons of the application are drawn
after Lucide, under the [ISC License](design/icons/Lucide-LICENSE.txt).
