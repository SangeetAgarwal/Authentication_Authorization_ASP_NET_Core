using Chapter_9_Claims_Authorization.Services;
using Microsoft.AspNetCore.Authentication;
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
        options.Cookie.Name = "chapter9claimsauth";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        options.LoginPath = new PathString("/account/login");
    })
    .AddOpenIdConnect("oidc", options =>
    {
        options.Authority = "https://makebitbyte-idp-f5c608fcebdb.herokuapp.com/";
        options.ClientId = "chapter9claimsauth";
        options.ClientSecret = "secret";
        options.ResponseType = "code";

        options.GetClaimsFromUserInfoEndpoint = true;

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("roles");           // Request role claim
        options.Scope.Add("subscriberSince"); // Request subscriberSince claim
        options.Scope.Add("notesapi.read");
        options.Scope.Add("notesapi.write");
        options.Scope.Add("notesapi.fullaccess");
        options.Scope.Add("offline_access");

        options.SaveTokens = true;
        options.MapInboundClaims = false;

        // Map custom claims to the ClaimsPrincipal
        options.ClaimActions.MapJsonKey("role", "role");
        options.ClaimActions.MapJsonKey("subscriberSince", "subscriberSince");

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
