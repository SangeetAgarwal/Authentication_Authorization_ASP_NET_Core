using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.OAuth;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddAuthentication(defaultScheme: "cookie")
    .AddCookie("cookie", options =>
    {
        options.Cookie.Name = "chapter1basic";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        options.LoginPath = new PathString("/account/login");
    })
    .AddGitHub("GitHub", options =>
    {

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
        options.ClientId = "Ov23liuVml6fiM5Sj5JJ";
        options.ClientSecret = "b8329274f5150881cbb48854541fee23d3ba9d17";

        options.CallbackPath = new PathString("/signin-github");
        options.SignInScheme = "cookie";
        options.Events = new OAuthEvents
        {
            OnCreatingTicket = context =>
            {
                const string nameIdentifierClaimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier";
                const string nameClaimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name";

                var nameIdentifierClaim = context.Identity?.FindFirst(nameIdentifierClaimType);
                if (nameIdentifierClaim != null)
                {
                    context.Identity?.RemoveClaim(nameIdentifierClaim);
                    context.Identity?.AddClaim(new Claim("sub", nameIdentifierClaim.Value));
                }

                var nameClaim = context.Identity?.FindFirst(nameClaimType);
                if (nameClaim != null)
                {
                    context.Identity?.RemoveClaim(nameClaim);
                    context.Identity?.AddClaim(new Claim("name", nameClaim.Value));
                }
                return Task.CompletedTask;
            }

        };
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();
