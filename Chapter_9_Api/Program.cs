using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = "https://makebitbyte-idp-f5c608fcebdb.herokuapp.com/";
        options.Audience = "notesapi";
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateAudience = true,
            ValidateIssuer = true,
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Scope-based policies (from Chapter 8)
    options.AddPolicy("ReadScope", policy =>
        policy.RequireClaim("scope", "notesapi.read"));

    options.AddPolicy("WriteScope", policy =>
        policy.RequireClaim("scope", "notesapi.write"));

    options.AddPolicy("FullAccessScope", policy =>
        policy.RequireClaim("scope", "notesapi.fullaccess"));

    // Claims-based policies (Chapter 9)
    options.AddPolicy("ProUser", policy =>
        policy.RequireClaim("role", "pro"));

    options.AddPolicy("AdminUser", policy =>
        policy.RequireClaim("role", "admin"));

    // Combined: scope + claims (Chapter 9)
    options.AddPolicy("WriteAccess", policy =>
    {
        policy.RequireClaim("scope", "notesapi.write");
        policy.RequireClaim("role", "pro", "admin");
    });

    options.AddPolicy("DeleteAccess", policy =>
    {
        policy.RequireClaim("scope", "notesapi.fullaccess");
        policy.RequireClaim("role", "admin", "moderator");
    });

    // Custom policy: subscriber for at least 1 year (Chapter 9)
    options.AddPolicy("LongTimeSubscriber", policy =>
        policy.RequireAssertion(context =>
        {
            var claim = context.User.FindFirst("subscriberSince");
            if (claim == null) return false;

            // Accept either:
            // - 2024-01-01T00:00:00Z
            // - "2024-01-01T00:00:00Z"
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
