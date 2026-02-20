using Chapter_10_Resource_Authorization.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Chapter_10_Resource_Authorization.Pages;

[Authorize]
public class ResourceAuthorizationDemoModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TokenRefreshService _tokenRefreshService;
    private readonly Chapter10FrontendSettings _settings;

    public ResourceAuthorizationDemoModel(
        IHttpClientFactory httpClientFactory,
        TokenRefreshService tokenRefreshService,
        Chapter10FrontendSettings settings)
    {
        _httpClientFactory = httpClientFactory;
        _tokenRefreshService = tokenRefreshService;
        _settings = settings;
    }

    private string ApiBaseUrl => _settings.ApiBaseUrl;

    // Token display (debug/learning)
    public List<string> TokenScopes { get; set; } = new();
    public string? TokenRole { get; set; }
    public string? TokenSubscriberSince { get; set; }
    public string? TokenSubject { get; set; }

    public bool HasReadScope => TokenScopes.Contains("notesapi.read");
    public bool HasWriteScope => TokenScopes.Contains("notesapi.write");
    public bool HasFullAccessScope => TokenScopes.Contains("notesapi.fullaccess");

    public bool IsPro => TokenRole == "pro";
    public bool IsModerator => TokenRole == "moderator";
    public bool IsAdmin => TokenRole == "admin";
    public bool IsElevated => IsAdmin || IsModerator;

    // Session claims
    public string? UserRole { get; set; }
    public string? UserSubscriberSince { get; set; }
    public string? UserName { get; set; }

    // Inputs
    [BindProperty] public int NoteId { get; set; } = 17;
    [BindProperty] public string? UpdateTitle { get; set; }
    [BindProperty] public string? UpdateContent { get; set; }

    // My notes table
    public List<ApiNoteSummary> MyNotes { get; set; } = new();
    public string? MyNotesLoadError { get; set; }

    // Results
    public string? ReadMyNotesResult { get; set; }
    public string? ReadMyNotesError { get; set; }

    public string? ReadOneResult { get; set; }
    public string? ReadOneError { get; set; }
    public string? ReadOneInterpretation { get; set; }

    public string? CreateResult { get; set; }
    public string? CreateError { get; set; }
    public string? CreateInterpretation { get; set; }

    public string? UpdateResult { get; set; }
    public string? UpdateError { get; set; }
    public string? UpdateInterpretation { get; set; }

    public string? DeleteResult { get; set; }
    public string? DeleteError { get; set; }
    public string? DeleteInterpretation { get; set; }

    public string? PremiumResult { get; set; }
    public string? PremiumError { get; set; }

    public async Task OnGetAsync()
    {
        await LoadTokenAndClaimsInfo();

        if (HasReadScope)
            await RefreshMyNotesBestEffortAsync();
        else
            MyNotesLoadError = "Missing notesapi.read; cannot load your notes table.";

        // Default to a note you own (unless elevated role).
        if (!IsElevated && MyNotes.Count > 0)
            NoteId = MyNotes[0].Id;

        DefaultEditorValues();
    }

    private void DefaultEditorValues()
    {
        UpdateTitle ??= $"Updated title @ {DateTime.UtcNow:u}";
        UpdateContent ??= $"Updated content @ {DateTime.UtcNow:u}";
    }

    private async Task LoadTokenAndClaimsInfo()
    {
        UserRole = User.FindFirst("role")?.Value;
        UserSubscriberSince = User.FindFirst("subscriberSince")?.Value;
        UserName = User.FindFirst("name")?.Value ?? User.FindFirst("given_name")?.Value;

        var (token, _) = await _tokenRefreshService.GetValidAccessTokenAsync();
        if (string.IsNullOrEmpty(token)) return;

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        TokenScopes = jwt.Claims.Where(c => c.Type == "scope").Select(c => c.Value).ToList();
        TokenRole = jwt.Claims.FirstOrDefault(c => c.Type == "role")?.Value;
        TokenSubscriberSince = jwt.Claims.FirstOrDefault(c => c.Type == "subscriberSince")?.Value;
        TokenSubject = jwt.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
    }

    // -------------------------
    // Handlers
    // -------------------------

    public async Task<IActionResult> OnPostReadMyNotesAsync()
    {
        await LoadTokenAndClaimsInfo();

        (ReadMyNotesResult, ReadMyNotesError, var raw) =
            await CallApiAsync(HttpMethod.Get, $"{ApiBaseUrl}/api/notes");

        if (string.IsNullOrEmpty(ReadMyNotesError) && !string.IsNullOrEmpty(raw))
            MyNotes = ParseMyNotes(raw);

        DefaultEditorValues();
        return Page();
    }

    public async Task<IActionResult> OnPostReadOneAsync()
    {
        await LoadTokenAndClaimsInfo();
        await RefreshMyNotesBestEffortAsync();

        (ReadOneResult, ReadOneError, _) =
            await CallApiAsync(HttpMethod.Get, $"{ApiBaseUrl}/api/notes/{NoteId}");

        ReadOneInterpretation = InterpretOutcome(
            actionName: "Read One",
            statusLineOrNull: ReadOneError,
            endpoint: $"/api/notes/{NoteId}",
            optionBMeaning: OptionBMeaningFor(NoteId));

        DefaultEditorValues();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        await LoadTokenAndClaimsInfo();
        await RefreshMyNotesBestEffortAsync();

        var body = new
        {
            title = "Demo note created from Resource Authorization UI",
            content = $"Created at {DateTime.UtcNow:u}"
        };

        (CreateResult, CreateError, _) =
            await CallApiAsync(HttpMethod.Post, $"{ApiBaseUrl}/api/notes", body);

        CreateInterpretation =
            string.IsNullOrEmpty(CreateError)
            ? "✅ Create succeeded. The API assigned OwnerSub from your token subject (server owns ownership)."
            : $"❌ Create failed: {CreateError}. Requires notesapi.write + role pro/admin.";

        if (string.IsNullOrEmpty(CreateError))
        {
            await RefreshMyNotesBestEffortAsync();
            if (MyNotes.Count > 0) NoteId = MyNotes[^1].Id;
        }

        DefaultEditorValues();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync()
    {
        await LoadTokenAndClaimsInfo();
        await RefreshMyNotesBestEffortAsync();

        var body = new { title = UpdateTitle, content = UpdateContent };

        (UpdateResult, UpdateError, _) =
            await CallApiAsync(HttpMethod.Put, $"{ApiBaseUrl}/api/notes/{NoteId}", body);

        UpdateInterpretation = InterpretOutcome(
            actionName: "Update",
            statusLineOrNull: UpdateError,
            endpoint: $"/api/notes/{NoteId}",
            optionBMeaning: OptionBMeaningFor(NoteId));

        await RefreshMyNotesBestEffortAsync();
        DefaultEditorValues();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        await LoadTokenAndClaimsInfo();
        await RefreshMyNotesBestEffortAsync();

        (DeleteResult, DeleteError, _) =
            await CallApiAsync(HttpMethod.Delete, $"{ApiBaseUrl}/api/notes/{NoteId}");

        DeleteInterpretation =
            string.IsNullOrEmpty(DeleteError)
            ? "✅ Delete succeeded (requires notesapi.fullaccess + role admin/moderator)."
            : $"❌ Delete failed: {DeleteError}. Requires notesapi.fullaccess + role admin/moderator.";

        await RefreshMyNotesBestEffortAsync();
        DefaultEditorValues();
        return Page();
    }

    public async Task<IActionResult> OnPostPremiumAsync()
    {
        await LoadTokenAndClaimsInfo();

        (PremiumResult, PremiumError, _) =
            await CallApiAsync(HttpMethod.Get, $"{ApiBaseUrl}/api/notes/premium");

        DefaultEditorValues();
        return Page();
    }

    // -------------------------
    // API helper
    // -------------------------
    private async Task<(string? prettyJson, string? statusLine, string? rawBody)> CallApiAsync(HttpMethod method, string url, object? body = null)
    {
        var (token, tokenError) = await _tokenRefreshService.GetValidAccessTokenAsync();
        if (string.IsNullOrEmpty(token))
            return (null, tokenError ?? "No access token available", null);

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage response;

        try
        {
            if (method == HttpMethod.Get)
                response = await client.GetAsync(url);
            else if (method == HttpMethod.Post)
                response = await client.PostAsync(url, ToJson(body));
            else if (method == HttpMethod.Put)
                response = await client.PutAsync(url, ToJson(body));
            else if (method == HttpMethod.Delete)
                response = await client.DeleteAsync(url);
            else
                return (null, "Unsupported method", null);

            var raw = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
                return (Pretty(raw), null, raw);

            return (null, $"{(int)response.StatusCode} {response.ReasonPhrase}", raw);
        }
        catch (Exception ex)
        {
            return (null, ex.Message, null);
        }
    }

    private static StringContent ToJson(object? body)
        => new(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

    private static string Pretty(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            return JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
        }
        catch
        {
            return raw;
        }
    }

    private async Task RefreshMyNotesBestEffortAsync()
    {
        if (!HasReadScope) return;

        (_, var status, var raw) = await CallApiAsync(HttpMethod.Get, $"{ApiBaseUrl}/api/notes");
        if (string.IsNullOrEmpty(status) && !string.IsNullOrEmpty(raw))
        {
            MyNotes = ParseMyNotes(raw);
            MyNotesLoadError = null;
        }
        else
        {
            MyNotesLoadError = status;
        }
    }

    private List<ApiNoteSummary> ParseMyNotes(string rawJson)
    {
        var notes = new List<ApiNoteSummary>();

        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;

            if (!TryGetPropertyCaseInsensitive(root, "notes", out var notesArray) ||
                notesArray.ValueKind != JsonValueKind.Array)
                return notes;

            foreach (var n in notesArray.EnumerateArray())
            {
                var id = TryGetInt(n, "id");
                var title = TryGetString(n, "title");
                if (id.HasValue)
                    notes.Add(new ApiNoteSummary { Id = id.Value, Title = title ?? "(no title)" });
            }

            return notes.OrderBy(x => x.Id).ToList();
        }
        catch
        {
            return notes;
        }
    }

    private string OptionBMeaningFor(int noteId)
    {
        if (IsElevated)
            return "You are admin/moderator in this demo, so the API will allow cross-note access.";

        if (MyNotes.Any(n => n.Id == noteId))
            return "This NoteId appears in your 'my notes' table, so it should be accessible.";

        return "This NoteId does NOT appear in your 'my notes'. Under Option B, the API returns 404 for both 'not found' and 'exists but hidden from you'. Some internal APIs return 403 instead.";
    }

    private static string InterpretOutcome(string actionName, string? statusLineOrNull, string endpoint, string optionBMeaning)
    {
        if (string.IsNullOrEmpty(statusLineOrNull))
        {
            return
                $"✅ {actionName} succeeded.\n" +
                $"Authorization = Subject + Action + Resource\n" +
                $"- Subject: authenticated user.\n" +
                $"- Action: permitted by policy (scope/role).\n" +
                $"- Resource: permitted by ownership/elevated role.\n" +
                $"Endpoint: {endpoint}";
        }

        if (statusLineOrNull.StartsWith("401"))
            return $"❌ {actionName} failed with 401.\nAuthentication failed.\nEndpoint: {endpoint}";

        if (statusLineOrNull.StartsWith("403"))
            return $"❌ {actionName} failed with 403.\nPolicy (scope/role) blocked the action.\nEndpoint: {endpoint}";

        if (statusLineOrNull.StartsWith("404"))
            return $"❌ {actionName} failed with 404.\nOption B: not found OR intentionally hidden.\n{optionBMeaning}\nEndpoint: {endpoint}";

        return $"❌ {actionName} failed: {statusLineOrNull}\nEndpoint: {endpoint}";
    }

    private static bool TryGetPropertyCaseInsensitive(JsonElement element, string name, out JsonElement value)
    {
        foreach (var prop in element.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static int? TryGetInt(JsonElement element, string name)
    {
        if (TryGetPropertyCaseInsensitive(element, name, out var prop) && prop.TryGetInt32(out var v))
            return v;
        return null;
    }

    private static string? TryGetString(JsonElement element, string name)
    {
        if (TryGetPropertyCaseInsensitive(element, name, out var prop) && prop.ValueKind == JsonValueKind.String)
            return prop.GetString();
        return null;
    }
}

public sealed class ApiNoteSummary
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
}
