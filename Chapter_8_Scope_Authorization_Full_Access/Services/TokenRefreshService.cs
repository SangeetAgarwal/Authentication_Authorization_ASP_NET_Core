using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;

namespace Chapter_8_Scope_Authorization_Full_Access.Services;

public class TokenRefreshService(IHttpContextAccessor httpContextAccessor, IHttpClientFactory httpClientFactory)
{
    public async Task<(string? accessToken, bool wasRefreshed)> GetValidAccessTokenAsync()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext == null) return (null, false);

        var accessToken = await httpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(accessToken)) return (null, false);

        // Check if token is expired or about to expire (within 60 seconds)
        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(accessToken);
        
        if (token.ValidTo > DateTime.UtcNow.AddSeconds(60))
        {
            // Token is still valid
            return (accessToken, false);
        }

        // Token expired or about to expire, refresh it
        var newToken = await RefreshTokenAsync();
        return (newToken, newToken != null);
    }

    private async Task<string?> RefreshTokenAsync()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext == null) return null;

        var refreshToken = await httpContext.GetTokenAsync("refresh_token");
        if (string.IsNullOrEmpty(refreshToken)) return null;

        var client = httpClientFactory.CreateClient();
        
        var requestBody = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = "chapter7refreshtokens",
            ["client_secret"] = "secret",
            ["refresh_token"] = refreshToken
        });

        var response = await client.PostAsync(
            "https://makebitbyte-idp-f5c608fcebdb.herokuapp.com/connect/token",
            requestBody);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var content = await response.Content.ReadAsStringAsync();
        var tokenResponse = System.Text.Json.JsonSerializer.Deserialize<TokenResponse>(content);

        if (tokenResponse == null) return null;

        // Update the authentication cookie with new tokens
        var authenticateResult = await httpContext.AuthenticateAsync("cookie");
        if (authenticateResult?.Principal == null) return null;

        var tokens = new List<AuthenticationToken>
        {
            new AuthenticationToken { Name = OpenIdConnectParameterNames.AccessToken, Value = tokenResponse.access_token },
            new AuthenticationToken { Name = OpenIdConnectParameterNames.RefreshToken, Value = tokenResponse.refresh_token ?? refreshToken },
            new AuthenticationToken { Name = OpenIdConnectParameterNames.IdToken, Value = await httpContext.GetTokenAsync("id_token") ?? "" },
            new AuthenticationToken { Name = "expires_at", Value = DateTime.UtcNow.AddSeconds(tokenResponse.expires_in).ToString("o", CultureInfo.InvariantCulture) }
        };

        authenticateResult.Properties!.StoreTokens(tokens);
        
        await httpContext.SignInAsync(
          "cookie", 
            authenticateResult.Principal,
            authenticateResult.Properties);

        return tokenResponse.access_token;
    }

    private class TokenResponse
    {
        public string access_token { get; set; } = "";
        public string? refresh_token { get; set; }
        public int expires_in { get; set; }
        public string token_type { get; set; } = "";
    }
}