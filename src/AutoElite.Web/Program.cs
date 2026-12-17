using AutoElite.Client;
using AutoElite.Web.Components;
using AutoElite.Web.Site;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);

// The public pages are rendered here; the pages of signed-in users run in the browser (AutoElite.Web.Client).
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

// The routes of the site are shared with the browser, and take who is signed in: on the server, nobody. The pages that
// need signing in are checked in the browser, which holds the session, so the host serves every page to anyone.
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

// The pages speak the language of the browser, Russian or English, as the pages that run in it do.
builder.Services.AddRequestLocalization(options =>
{
    options.SetDefaultCulture("en");
    options.AddSupportedCultures("en", "ru");
    options.AddSupportedUICultures("en", "ru");
    options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
});

// What the public pages show comes from the API, asked in the language of the visitor and for the visitor's address.
var apiAddress = new Uri(builder.Configuration["Api:BaseUrl"] is { Length: > 0 } configured ? configured : "http://localhost:5080/");
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<AcceptLanguageHandler>();
builder.Services.AddTransient<VisitorAddressHandler>();
builder.Services.AddHttpClient<PublicSite>(client => client.BaseAddress = apiAddress)
    .AddHttpMessageHandler<AcceptLanguageHandler>()
    .AddHttpMessageHandler<VisitorAddressHandler>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/not-found", createScopeForErrors: true);
    app.UseHsts();
}

// An unknown address shows the page of the site that says so.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseRequestLocalization();

// A visitor who came by an advertisement is remembered, so that a request sent later tells which one.
app.Use(AdAttribution.RememberAsync);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(AutoElite.Web.Routes).Assembly)
    .AllowAnonymous();

await app.RunAsync();
