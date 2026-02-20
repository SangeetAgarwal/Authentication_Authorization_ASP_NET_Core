using Chapter_10_Api.Data;
using Chapter_10_Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chapter_10_Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotesController : ControllerBase
{
    /*
     * Chapter 10 focus: Resource Authorization (Object-Level Authorization)
     *
     * Teaching choice (intentionally simple):
     * - We implement resource authorization directly in the controller
     *   so students can see the logic in one place.
     *
     * Production note:
     * - In a real app, centralize this logic using Microsoft’s
     *   resource-based authorization pattern (handlers + IAuthorizationService)
     *   to avoid duplication and missed endpoints.
     *   https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resourcebased
     *
     * Option B (anti-enumeration):
     * - Return 404 when a note exists but the caller is not allowed to access it,
     *   so you don’t confirm whether an ID is valid.
     * - Some internal APIs return 403 for “exists but forbidden” because it’s clearer.
     *
     * References:
     * - OWASP API1:2023 BOLA (Broken Object Level Authorization):
     *   https://owasp.org/API-Security/editions/2023/en/0xa1-broken-object-level-authorization/
     * - OWASP IDOR Cheat Sheet (Insecure Direct Object Reference):
     *   https://cheatsheetseries.owasp.org/cheatsheets/Insecure_Direct_Object_Reference_Prevention_Cheat_Sheet.html
     * - MDN notes servers may return 404 instead of 403 to avoid acknowledging existence:
     *   https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Status/403
     */

    private readonly INoteStore _store;

    public NotesController(INoteStore store)
    {
        _store = store;
    }

    private string? Sub => User.FindFirst("sub")?.Value;
    private string Role => User.FindFirst("role")?.Value ?? string.Empty;

    private bool IsElevatedRole() => Role == "admin" || Role == "moderator";

    private bool CanRead(Note note)
        => IsElevatedRole() || note.OwnerSub == (Sub ?? "");

    private bool CanUpdate(Note note)
        => IsElevatedRole() || note.OwnerSub == (Sub ?? "");

    private bool CanDelete(Note note)
        => IsElevatedRole(); // demo rule: only admin/moderator delete

    // ---------------------------
    // GET /api/notes (resource filtering)
    // ---------------------------
    [HttpGet]
    [Authorize(Policy = "ReadScope")]
    public IActionResult GetMyNotes()
    {
        if (string.IsNullOrWhiteSpace(Sub))
            return Unauthorized();

        var mine = _store.ListByOwner(Sub);

        return Ok(new
        {
            UserId = Sub,
            Role,
            Endpoint = "GET /api/notes (notesapi.read) - returns only your notes (OwnerSub == sub)",
            Notes = mine
        });
    }

    // ---------------------------
    // GET /api/notes/{id} (resource authorization)
    // Option B: 404 for not-found OR not-allowed
    // ---------------------------
    [HttpGet("{id:int}")]
    [Authorize(Policy = "ReadScope")] // action gate first
    public IActionResult GetById(int id)
    {
        if (string.IsNullOrWhiteSpace(Sub))
            return Unauthorized();

        var note = _store.FindById(id);
        if (note == null)
            return NotFound();

        // Resource authorization (object-level)
        if (!CanRead(note))
            return NotFound(); // Option B: hide existence

        return Ok(new
        {
            UserId = Sub,
            Role,
            Endpoint = "GET /api/notes/{id} (notesapi.read) - resource rule enforced (owner or elevated role)",
            Note = note
        });
    }

    // ---------------------------
    // POST /api/notes (create)
    // Server assigns OwnerSub from token subject (client cannot set owner)
    // ---------------------------
    [HttpPost]
    [Authorize(Policy = "WriteAccess")] // notesapi.write + role pro/admin
    public IActionResult Create([FromBody] CreateNoteRequest request)
    {
        if (string.IsNullOrWhiteSpace(Sub))
            return Unauthorized();

        if (request == null)
            return BadRequest();

        if (string.IsNullOrWhiteSpace(request.Title) && string.IsNullOrWhiteSpace(request.Content))
            return BadRequest("Provide at least a title or content.");

        var created = _store.Create(Sub, request);

        return Ok(new
        {
            UserId = Sub,
            Role,
            Endpoint = "POST /api/notes (notesapi.write + role pro/admin) - OwnerSub assigned by API",
            Note = created
        });
    }

    // ---------------------------
    // PUT /api/notes/{id} (update)
    // Action gate first: UpdateAccess (write + pro/admin/moderator)
    // Then resource auth (owner or elevated)
    // Option B: 404 for not-found OR not-allowed
    // ---------------------------
    [HttpPut("{id:int}")]
    [Authorize(Policy = "UpdateAccess")]
    public IActionResult Update(int id, [FromBody] UpdateNoteRequest request)
    {
        if (string.IsNullOrWhiteSpace(Sub))
            return Unauthorized();

        if (request == null)
            return BadRequest();

        var existing = _store.FindById(id);
        if (existing == null)
            return NotFound();

        // Resource authorization (object-level)
        if (!CanUpdate(existing))
            return NotFound(); // Option B: hide existence

        var updated = _store.Update(id, request);
        if (updated == null)
            return NotFound();

        return Ok(new
        {
            UserId = Sub,
            Role,
            Endpoint = "PUT /api/notes/{id} (notesapi.write + role + resource rule) - Option B hides existence",
            Note = updated
        });
    }

    // ---------------------------
    // DELETE /api/notes/{id} (delete)
    // Action gate: DeleteAccess (fullaccess + admin/moderator)
    // Resource rule also enforced for completeness.
    // ---------------------------
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "DeleteAccess")]
    public IActionResult Delete(int id)
    {
        if (string.IsNullOrWhiteSpace(Sub))
            return Unauthorized();

        var existing = _store.FindById(id);
        if (existing == null)
            return NotFound();

        // Resource authorization (object-level)
        if (!CanDelete(existing))
        {
            // Policy already restricts to admin/moderator.
            // If this ever hits, treat as forbidden (and investigate).
            return Forbid();
        }

        var removed = _store.Delete(id);

        return Ok(new
        {
            UserId = Sub,
            Role,
            Endpoint = "DELETE /api/notes/{id} (notesapi.fullaccess + role admin/moderator)",
            Deleted = removed
        });
    }

    // Chapter 9 carry-over
    [HttpGet("premium")]
    [Authorize(Policy = "LongTimeSubscriber")]
    public IActionResult Premium()
    {
        return Ok(new
        {
            UserId = Sub,
            Role,
            Endpoint = "GET /api/notes/premium (LongTimeSubscriber policy)",
            Features = new[] { "Full-text search", "Export notes", "Version history" }
        });
    }

    [HttpGet("public")]
    public IActionResult Public() => Ok(new { Message = "This endpoint doesn't require authentication." });
}
