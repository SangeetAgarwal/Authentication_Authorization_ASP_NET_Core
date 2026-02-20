using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "cookie";
        options.DefaultChallengeScheme = "oidc";
    })
    .AddCookie("cookie", options =>
    {
        options.Cookie.Name = "chapter5OpenId";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        options.LoginPath = new PathString("/account/login");
    })
    .AddOpenIdConnect("oidc", options =>
    {
        options.Authority = "https://makebitbyte-idp-f5c608fcebdb.herokuapp.com/";
        options.ClientId = "demonstrate-openid";
        options.ClientSecret = "secret";
        options.ResponseType = "code";

        options.GetClaimsFromUserInfoEndpoint = true;

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");

        // Clear defaults, then explicitly map only what you want
        //options.ClaimActions.Clear();
        //options.ClaimActions.MapJsonKey("given_name", "given_name");
        //options.ClaimActions.MapJsonKey("family_name", "family_name");
        // Add other claims you want: email, name, etc.


        //options.SaveTokens = true;
        options.MapInboundClaims = false;

        options.Events = new OpenIdConnectEvents()
        {
            OnAuthenticationFailed = context =>
            {
                // Access the exception
                var exception = context.Exception;

                // Log it
                Console.WriteLine($"Auth failed: {exception.Message}");

                // Redirect to an error page
                context.Response.Redirect("/Error");
                context.HandleResponse(); // Suppress the exception

                return Task.CompletedTask; // Required because it returns Task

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
