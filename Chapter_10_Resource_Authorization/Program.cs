using Chapter_10_Resource_Authorization.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<TokenRefreshService>();

// ------------------------------------------------------------
// BOOK SAMPLE (INLINE SETTINGS)
// ------------------------------------------------------------
// For the book sample, we keep these inline so readers can run quickly.
//
// Production best practice:
// - Do NOT store secrets (client secrets, API keys, connection strings) in code.
// - Do NOT commit secrets to git.
// - Use a secret store such as Azure Key Vault (prefer Managed Identity in Azure),
//   or an equivalent secret store in your cloud.
// - For local development: use environment variables or .NET user-secrets.
//
// Microsoft guidance (official docs):
// - Safe storage of app secrets (dev): https://learn.microsoft.com/aspnet/core/security/app-secrets
// - Azure Key Vault config provider (prod): https://learn.microsoft.com/aspnet/core/security/key-vault-configuration
//
// ------------------------------------------------------------

const string ApiBaseUrl = "https://localhost:7109";
const string Authority = "https://makebitbyte-idp-f5c608fcebdb.herokuapp.com/";
const string ClientId = "chapter9claimsauth";
const string ClientSecret = "secret";

// Make these available to DI without creating a separate file.
builder.Services.AddSingleton(new Chapter10FrontendSettings(
    ApiBaseUrl: ApiBaseUrl.TrimEnd('/'),
    Authority: Authority.TrimEnd('/'),
    ClientId: ClientId,
    ClientSecret: ClientSecret));

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "cookie";
        options.DefaultChallengeScheme = "oidc";
    })
    .AddCookie("cookie", options =>
    {
        options.Cookie.Name = "chapter10resourceauth";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        options.SlidingExpiration = true;
    })
    .AddOpenIdConnect("oidc", options =>
    {
        options.Authority = Authority;
        options.ClientId = ClientId;
        options.ClientSecret = ClientSecret;

        options.ResponseType = "code";
        options.GetClaimsFromUserInfoEndpoint = true;
        options.SaveTokens = true;
        options.MapInboundClaims = false;

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("roles");
        options.Scope.Add("subscriberSince");

        options.Scope.Add("notesapi.read");
        options.Scope.Add("notesapi.write");
        options.Scope.Add("notesapi.fullaccess");

        options.Scope.Add("offline_access");

        options.ClaimActions.MapJsonKey("role", "role");
        options.ClaimActions.MapJsonKey("subscriberSince", "subscriberSince");
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.Run();

// Simple “settings bag” defined in Program.cs (no extra file).
public sealed record Chapter10FrontendSettings(
    string ApiBaseUrl,
    string Authority,
    string ClientId,
    string ClientSecret);
