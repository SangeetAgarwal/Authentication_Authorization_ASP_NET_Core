using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using Chapter_9_Claims_Authorization.Services;

namespace Chapter_9_Claims_Authorization.Pages;

[Authorize]
public class ClaimsDemoModel : PageModel
{
	private readonly IHttpClientFactory _httpClientFactory;
	private readonly TokenRefreshService _tokenRefreshService;

	public ClaimsDemoModel(IHttpClientFactory httpClientFactory, TokenRefreshService tokenRefreshService)
	{
		_httpClientFactory = httpClientFactory;
		_tokenRefreshService = tokenRefreshService;
	}

	// Token information
	public List<string> TokenScopes { get; set; } = new();
	public string? TokenRole { get; set; }
	public string? TokenSubscriberSince { get; set; }
	public string? TokenSubject { get; set; }

	// User claims from ClaimsPrincipal (cookie)
	public string? UserRole { get; set; }
	public string? UserSubscriberSince { get; set; }
	public string? UserName { get; set; }

	// API call results
	public string? ReadResult { get; set; }
	public string? ReadError { get; set; }

	public string? WriteResult { get; set; }
	public string? WriteError { get; set; }

	public string? DeleteResult { get; set; }
	public string? DeleteError { get; set; }

	public string? PremiumResult { get; set; }
	public string? PremiumError { get; set; }

	public async Task OnGetAsync()
	{
		await LoadTokenAndClaimsInfo();
	}

	private async Task LoadTokenAndClaimsInfo()
	{
		// Get claims from the user's ClaimsPrincipal (from cookie)
		UserRole = User.FindFirst("role")?.Value;
		UserSubscriberSince = User.FindFirst("subscriberSince")?.Value;
		UserName = User.FindFirst("name")?.Value ?? User.FindFirst("given_name")?.Value;

		// Get claims from the access token
		var (token, _) = await _tokenRefreshService.GetValidAccessTokenAsync();

		if (!string.IsNullOrEmpty(token))
		{
			var handler = new JwtSecurityTokenHandler();
			var jwt = handler.ReadJwtToken(token);

			TokenScopes = jwt.Claims
				.Where(c => c.Type == "scope")
				.Select(c => c.Value)
				.ToList();

			TokenRole = jwt.Claims.FirstOrDefault(c => c.Type == "role")?.Value;
			TokenSubscriberSince = jwt.Claims.FirstOrDefault(c => c.Type == "subscriberSince")?.Value;
			TokenSubject = jwt.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
		}
	}

	public async Task<IActionResult> OnPostReadAsync()
	{
		await LoadTokenAndClaimsInfo();
		(ReadResult, ReadError) = await CallApiAsync(
			HttpMethod.Get,
			"https://localhost:7109/api/notes");
		return Page();
	}

	public async Task<IActionResult> OnPostWriteAsync()
	{
		await LoadTokenAndClaimsInfo();
		var body = new
		{
			title = "Demo note from ClaimsDemo",
			content = $"Created at {DateTime.UtcNow:u}"
		};
		(WriteResult, WriteError) = await CallApiAsync(
			HttpMethod.Post,
			"https://localhost:7109/api/notes",
			body);
		return Page();
	}

	public async Task<IActionResult> OnPostDeleteAsync()
	{
		await LoadTokenAndClaimsInfo();
		(DeleteResult, DeleteError) = await CallApiAsync(
			HttpMethod.Delete,
			"https://localhost:7109/api/notes/1");
		return Page();
	}

	public async Task<IActionResult> OnPostPremiumAsync()
	{
		await LoadTokenAndClaimsInfo();
		(PremiumResult, PremiumError) = await CallApiAsync(
			HttpMethod.Get,
			"https://localhost:7109/api/notes/premium");
		return Page();
	}

	private async Task<(string? result, string? error)> CallApiAsync(
		HttpMethod method, string url, object? body = null)
	{
		var (token, _) = await _tokenRefreshService.GetValidAccessTokenAsync();

		if (string.IsNullOrEmpty(token))
			return (null, "No access token available");

		var client = _httpClientFactory.CreateClient();
		client.DefaultRequestHeaders.Authorization =
			new AuthenticationHeaderValue("Bearer", token);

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
				return (JsonSerializer.Serialize(jsonDoc,
					new JsonSerializerOptions { WriteIndented = true }), null);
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
