using Chapter_8_Scope_Authorization_Read_Only.Services;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

// Add HttpClient for calling the API
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<TokenRefreshService>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "cookie";
        options.DefaultChallengeScheme = "oidc";
    })
    .AddCookie("cookie", options =>
    {
        options.Cookie.Name = "chapter8scopeauthorization";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        options.LoginPath = new PathString("/account/login");
    })
    .AddOpenIdConnect("oidc", options =>
    {
        options.Authority = "https://makebitbyte-idp-f5c608fcebdb.herokuapp.com/";
        //options.ClientId = "chapter8readonly";
        options.ClientId = "chapter8optionalwrite";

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
        options.ClientSecret = "secret";
        options.ResponseType = "code";

        options.GetClaimsFromUserInfoEndpoint = true;

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("notesapi.write");
        options.Scope.Add("notesapi.read");
        options.Scope.Add("offline_access");

        options.SaveTokens = true;
        options.MapInboundClaims = false;

        options.Events = new OpenIdConnectEvents()
        {
            OnAuthenticationFailed = context =>
            {
                var exception = context.Exception;
                Console.WriteLine($"Auth failed: {exception.Message}");
                context.Response.Redirect("/Error");
                context.HandleResponse();
                return Task.CompletedTask;
            }
        };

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
