using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// In-memory store for book/demo. In production, replace with DB-backed store.
builder.Services.AddSingleton<Chapter_10_Api.Data.INoteStore, Chapter_10_Api.Data.InMemoryNoteStore>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = "https://makebitbyte-idp-f5c608fcebdb.herokuapp.com/";
        options.Audience = "notesapi";
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = true,
            ValidateIssuer = true,
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Chapter 8: scope gates (action permission)
    options.AddPolicy("ReadScope", policy => policy.RequireClaim("scope", "notesapi.read"));
    options.AddPolicy("WriteScope", policy => policy.RequireClaim("scope", "notesapi.write"));
    options.AddPolicy("FullAccessScope", policy => policy.RequireClaim("scope", "notesapi.fullaccess"));

    // Chapter 9: scope + role gate for CREATE
    options.AddPolicy("WriteAccess", policy =>
    {
        policy.RequireClaim("scope", "notesapi.write");
        policy.RequireClaim("role", "pro", "admin");
    });

    // Chapter 10: update is write + (pro/admin/moderator)
    // Action gating first: reject early before loading the resource.
    options.AddPolicy("UpdateAccess", policy =>
    {
        policy.RequireClaim("scope", "notesapi.write");
        policy.RequireClaim("role", "pro", "admin", "moderator");
    });

    // Delete gate
    options.AddPolicy("DeleteAccess", policy =>
    {
        policy.RequireClaim("scope", "notesapi.fullaccess");
        policy.RequireClaim("role", "admin", "moderator");
    });

    // Chapter 9 carry-over: long-time subscriber
    options.AddPolicy("LongTimeSubscriber", policy =>
        policy.RequireAssertion(context =>
        {
            var claim = context.User.FindFirst("subscriberSince");
            if (claim == null) return false;

            var raw = (claim.Value ?? string.Empty).Trim().Trim('"');

            if (!DateTime.TryParse(
                    raw,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var subscriberSinceUtc))
            {
                return false;
            }

            return DateTime.UtcNow - subscriberSinceUtc > TimeSpan.FromDays(365);
        }));
});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
