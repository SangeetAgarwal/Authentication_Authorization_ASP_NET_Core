using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using System.Text.Json;
using Chapter_8_Scope_Authorization_Read_Only.Services;

namespace Chapter_8_Scope_Authorization_Read_Only.Pages;

[Authorize]
public class WeatherModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TokenRefreshService _tokenRefreshService;

    public WeatherModel(IHttpClientFactory httpClientFactory, TokenRefreshService tokenRefreshService)
    {
        _httpClientFactory = httpClientFactory;
        _tokenRefreshService = tokenRefreshService;
    }

    public string? AccessToken { get; set; }
    public string? WeatherData { get; set; }
    public string? ErrorMessage { get; set; }
    public bool TokenWasRefreshed { get; set; }

    public async Task OnGetAsync()
    {
        // Get a valid access token (will refresh if needed)
        var (token, wasRefreshed) = await _tokenRefreshService.GetValidAccessTokenAsync();
        AccessToken = token;
        TokenWasRefreshed = wasRefreshed;

        if (string.IsNullOrEmpty(AccessToken))
        {
            ErrorMessage = "No access token found and unable to refresh.";
            return;
        }

        // Call the protected API
        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", AccessToken);

        try
        {
            var response = await client.GetAsync("https://localhost:7109/api/weather");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                
                var jsonDoc = JsonDocument.Parse(content);
                WeatherData = JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions 
                { 
                    WriteIndented = true 
                });
            }
            else
            {
                ErrorMessage = $"API call failed: {response.StatusCode} - {response.ReasonPhrase}";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error calling API: {ex.Message}";
        }
    }
}