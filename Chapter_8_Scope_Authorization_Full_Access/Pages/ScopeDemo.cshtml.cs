using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Chapter_8_Scope_Authorization_Full_Access.Services;

namespace Chapter_8_Scope_Authorization_Full_Access.Pages;

[Authorize]
public class ScopeDemoModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TokenRefreshService _tokenRefreshService;

    public ScopeDemoModel(IHttpClientFactory httpClientFactory, TokenRefreshService tokenRefreshService)
    {
        _httpClientFactory = httpClientFactory;
        _tokenRefreshService = tokenRefreshService;
    }

    public string? AccessToken { get; set; }
    public List<string> TokenScopes { get; set; } = [];
    
    public string? ReadResult { get; set; }
    public string? ReadError { get; set; }
    
    public string? WriteResult { get; set; }
    public string? WriteError { get; set; }
    
    public string? DeleteResult { get; set; }
    public string? DeleteError { get; set; }

    public async Task OnGetAsync()
    {
        var (token, _) = await _tokenRefreshService.GetValidAccessTokenAsync();
        AccessToken = token;

        if (!string.IsNullOrEmpty(AccessToken))
        {
            var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(AccessToken);
            TokenScopes = jwt.Claims.Where(c => c.Type == "scope").Select(c => c.Value).ToList();
        }
    }

    public async Task<IActionResult> OnPostReadAsync()
    {
        await OnGetAsync();
        (ReadResult, ReadError) = await CallApiAsync(HttpMethod.Get, "https://localhost:7109/api/Notes");
        return Page();
    }

    public async Task<IActionResult> OnPostWriteAsync()
    {
        await OnGetAsync();
        var body = new { Title = "New Note", Content = "This is a test note created via API" };
        (WriteResult, WriteError) = await CallApiAsync(HttpMethod.Post, "https://localhost:7109/api/Notes", body);
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        await OnGetAsync();
        (DeleteResult, DeleteError) = await CallApiAsync(HttpMethod.Delete, "https://localhost:7109/api/Notes/1");
        return Page();
    }

    private async Task<(string? result, string? error)> CallApiAsync(HttpMethod method, string url, object? body = null)
    {
        var (token, _) = await _tokenRefreshService.GetValidAccessTokenAsync();
        
        if (string.IsNullOrEmpty(token))
        {
            return (null, "No access token available");
        }

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            HttpResponseMessage response;

            if (method == HttpMethod.Get)
            {
                response = await client.GetAsync(url);
            }
            else if (method == HttpMethod.Post)
            {
                var json = JsonSerializer.Serialize(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                response = await client.PostAsync(url, content);
            }
            else if (method == HttpMethod.Delete)
            {
                response = await client.DeleteAsync(url);
            }
            else
            {
                return (null, "Unsupported method");
            }

            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var jsonDoc = JsonDocument.Parse(responseContent);
                return (JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true }), null);
            }
            else
            {
                return (null, $"{(int)response.StatusCode} {response.ReasonPhrase}");
            }
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }
}