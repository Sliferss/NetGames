using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;

using NetGames.Application;
using NetGames.Infrastructure;
using NetGames.Infrastructure.Identity;
using NetGames.Infrastructure.Persistence;
using NetGames.Web.Components;
using NetGames.Web.Components.Account;
using NetGames.Web.Services;
using NetGames.Games.Abstractions;
using NetGames.Games.GuessTheNumber;
using NetGames.Games.TicTacToe;
using NetGames.Games.Coup;
using NetGames.Games.Cheat;
using NetGames.Games.CastleDuel;

var builder = WebApplication.CreateBuilder(args);

// ---------- Blazor ----------
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---------- Onion layers ----------
builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found."));

// ---------- Authentication (sign up / sign in) ----------
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = IdentityConstants.ApplicationScheme;
    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
})
    .AddIdentityCookies();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;           // No email server yet, so sign up logs straight in
    options.Stores.SchemaVersion = IdentitySchemaVersions.Version3; // Latest Identity tables (includes passkeys)
    options.Password.RequiredLength = 8;
})
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// Re-check the login cookie against the database on every request.
// A cookie for an account that no longer exists (e.g. after resetting the local database)
// signs the user out instead of causing errors.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();
builder.Services.AddScoped<CurrentPlayer>();
// ---------- Games: one line per installed game ----------
builder.Services.AddGame<GuessTheNumberModule>();
builder.Services.AddGame<TicTacToeModule>();
builder.Services.AddGame<CoupModule>();
builder.Services.AddGame<CheatModule>();
builder.Services.AddGame<CastleDuelModule>();

// ---------- HTTP pipeline ----------
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    await app.Services.InitialiseDatabaseAsync();
}

await app.Services.SyncGameCatalogAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints(); // Logout, passkey and other endpoints used by the Account pages

app.Run();