using System.Globalization;
using AutoElite.Client;
using AutoElite.Client.Api;
using AutoElite.Client.Authentication;
using AutoElite.Client.Realtime;
using AutoElite.Web.Appearance;
using AutoElite.Web.Authentication;
using AutoElite.Web.Common;
using AutoElite.Web.Layout;
using AutoElite.Web.Leads;
using AutoElite.Web.Notifications;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

// The host renders the page and marks where the routes of the site run; they start here, in the browser.
var builder = WebAssemblyHostBuilder.CreateDefault(args);

// The API of the school: Api:BaseUrl in wwwroot/appsettings.json, or the site itself when the API serves it.
var apiAddress = builder.Configuration["Api:BaseUrl"] is { Length: > 0 } configured
    ? new Uri(configured)
    : new Uri(builder.HostEnvironment.BaseAddress);

// The session: the refresh token in the HttpOnly cookie of the API, which the requests of the session send, the access
// token in memory, renewed by one tab of the browser at a time.
builder.Services.AddSingleton<ISessionRenewalLock, BrowserTabsLock>();
builder.Services.AddAutoEliteWebsiteClient(
    apiAddress, authentication => authentication.AddHttpMessageHandler(() => new BrowserCookiesHandler()));
builder.Services.AddSingleton<Func<AutoEliteApiClient>>(provider => () => provider.GetRequiredService<AutoEliteApiClient>());
builder.Services.AddSingleton(new ApiAddress(apiAddress));

// Who is signed in, for the pages that need signing in and for the frame of the site.
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddSingleton<WebAuthenticationState>();
builder.Services.AddSingleton<AuthenticationStateProvider>(provider => provider.GetRequiredService<WebAuthenticationState>());

// The connection to the hub of the API, through which new notifications arrive at once, the number of unread ones that
// the bell shows, the numbers that the menu shows, and the photos of people, each read once.
builder.Services.AddSingleton(provider => new RealtimeConnection(() => apiAddress, provider.GetRequiredService<BrowserSession>()));
builder.Services.AddSingleton<UnreadNotifications>();
builder.Services.AddSingleton<NewLeads>();
builder.Services.AddSingleton<MenuCounts>();
builder.Services.AddSingleton<Photos>();

// The theme of the site that the user chose on this browser.
builder.Services.AddSingleton<ThemeChoice>();

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

var host = builder.Build();

// The page speaks the language of its texts: Russian for a Russian browser, English otherwise.
var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? "ru" : "en";
((IJSInProcessRuntime)host.Services.GetRequiredService<IJSRuntime>()).InvokeVoid("autoElitePage.setLanguage", language);

await host.RunAsync();
