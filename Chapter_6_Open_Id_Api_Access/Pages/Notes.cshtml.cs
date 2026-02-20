using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Chapter_6_Open_Id_Api_Access.Pages;

[Authorize]
public class NotesModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;

    public NotesModel(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public string? AccessToken { get; set; }
    public string? NotesData { get; set; }
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        // Get the access token from the authentication properties
        AccessToken = await HttpContext.GetTokenAsync("access_token");

        if (string.IsNullOrEmpty(AccessToken))
        {
            ErrorMessage = "No access token found. Make sure you're logged in.";
            return;
        }

        // Call the protected API
        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", AccessToken);

        try
        {
            var response = await client.GetAsync("https://localhost:7109/api/notes");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                
                // Pretty print the JSON
                var jsonDoc = JsonDocument.Parse(content);
                NotesData = JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions 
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