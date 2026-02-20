using Microsoft.AspNetCore.Authentication;
using System.Text.Json;

namespace Chapter_10_Resource_Authorization.Services;

public sealed class TokenRefreshService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly Chapter10FrontendSettings _settings;

    public TokenRefreshService(
        IHttpContextAccessor httpContextAccessor,
        IHttpClientFactory httpClientFactory,
        Chapter10FrontendSettings settings)
    {
        _httpContextAccessor = httpContextAccessor;
        _httpClientFactory = httpClientFactory;
        _settings = settings;
    }

    public async Task<(string? accessToken, string? error)> GetValidAccessTokenAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null) return (null, "No HttpContext");

        var accessToken = await httpContext.GetTokenAsync("access_token");
        if (!string.IsNullOrWhiteSpace(accessToken))
            return (accessToken, null);

        // If we don't have an access token, try refresh.
        var refreshToken = await httpContext.GetTokenAsync("refresh_token");
        if (string.IsNullOrWhiteSpace(refreshToken))
            return (null, "No access token and no refresh token");

        var tokenEndpoint = $"{_settings.Authority}/connect/token";
        var client = _httpClientFactory.CreateClient();

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = _settings.ClientId,
            ["client_secret"] = _settings.ClientSecret
        };

        var response = await client.PostAsync(tokenEndpoint, new FormUrlEncodedContent(form));
        var raw = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            return (null, $"Refresh failed: {(int)response.StatusCode} {response.ReasonPhrase}");

        using var doc = JsonDocument.Parse(raw);
        var root = doc.RootElement;

        var newAccess = root.TryGetProperty("access_token", out var at) ? at.GetString() : null;
        var newRefresh = root.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null;

        if (string.IsNullOrWhiteSpace(newAccess))
            return (null, "Refresh succeeded but no access_token returned");

        var tokens = new List<AuthenticationToken>
        {
            new AuthenticationToken { Name = "access_token", Value = newAccess }
        };

        if (!string.IsNullOrWhiteSpace(newRefresh))
            tokens.Add(new AuthenticationToken { Name = "refresh_token", Value = newRefresh });

        var authResult = await httpContext.AuthenticateAsync();
        authResult.Properties.StoreTokens(tokens);
        await httpContext.SignInAsync(authResult.Principal!, authResult.Properties);

        return (newAccess, null);
    }
}
