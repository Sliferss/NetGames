using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;

using NetGames.Application;
using NetGames.Infrastructure;
using NetGames.Infrastructure.Identity;
using NetGames.Infrastructure.Persistence;
using NetGames.Web.Components;
using NetGames.Web.Components.Account;
using NetGames.Web.Services;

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

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();
builder.Services.AddScoped<CurrentPlayer>();

// ---------- HTTP pipeline ----------
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    await app.Services.InitialiseDatabaseAsync(seedSampleData: true);
}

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