using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chapter_9_Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotesController : ControllerBase
{
    // Chapter 9 focus: scopes + claims.
    // This controller intentionally avoids "access someone else's note by id" endpoints.
    // Chapter 10 will cover resource-level authorization (IDOR/BOLA prevention) in detail.

    // NOTE: Static in-memory store is for demo only.
    private static readonly Dictionary<string, List<Note>> NotesBySub = new()
    {
        // Vinita (pro)
        ["36c434ff-888f-4820-a316-1a025f8a4f0c"] = new List<Note>
        {
            new Note { Id = 1, CreatedUtc = DateTime.UtcNow.AddDays(-10), Title = "Vinita Note 1", Content = "Vinita private note content #1" },
            new Note { Id = 2, CreatedUtc = DateTime.UtcNow.AddDays(-3),  Title = "Vinita Note 2", Content = "Vinita private note content #2" },
        },

        // Appa (moderator)
        ["da0d5f9a-8217-4a68-8398-db8506fdf618"] = new List<Note>
        {
            new Note { Id = 1, CreatedUtc = DateTime.UtcNow.AddDays(-20), Title = "Appa Note 1", Content = "Appa private note content #1" },
        },

        // Scout (admin)
        ["88c2db1b-9d50-4a8b-aa4a-4920948de22b"] = new List<Note>
        {
            new Note { Id = 1, CreatedUtc = DateTime.UtcNow.AddDays(-100), Title = "Scout Note 1", Content = "Scout private note content #1" },
            new Note { Id = 2, CreatedUtc = DateTime.UtcNow.AddDays(-1),   Title = "Scout Note 2", Content = "Scout private note content #2" },
        },

        // Arjun (none)
        ["1c94f897-2af3-46d4-a131-8a147d18a2f2"] = new List<Note>
        {
            new Note { Id = 1, CreatedUtc = DateTime.UtcNow.AddDays(-2), Title = "Arjun Note 1", Content = "Arjun private note content #1" },
        },
    };

    private static readonly object NotesLock = new();

    private string? GetSub() => User.FindFirst("sub")?.Value;
    private string? GetRole() => User.FindFirst("role")?.Value;
    private List<string> GetScopes() => User.FindAll("scope").Select(c => c.Value).ToList();

    private static int GetNextId(List<Note> notes) => notes.Count == 0 ? 1 : notes.Max(n => n.Id) + 1;

    [HttpGet]
    [Authorize(Policy = "ReadScope")] // scope only (Chapter 8)
    public IActionResult GetNotes()
    {
        var sub = GetSub();
        if (string.IsNullOrWhiteSpace(sub))
            return Unauthorized("Missing sub claim.");

        List<Note> notes;
        lock (NotesLock)
        {
            NotesBySub.TryGetValue(sub, out notes!);
            notes ??= new List<Note>();
        }

        return Ok(new
        {
            UserId = sub,
            Role = GetRole(),
            Scopes = GetScopes(),
            Endpoint = "GET /api/notes - Requires notesapi.read",
            Notes = notes
        });
    }

    [HttpPost]
    [Authorize(Policy = "WriteAccess")] // scope + role=pro/admin (Chapter 9 combined)
    public IActionResult CreateNote([FromBody] Note note)
    {
        var sub = GetSub();
        if (string.IsNullOrWhiteSpace(sub))
            return Unauthorized("Missing sub claim.");

        if (note == null)
            return BadRequest("Note body is required.");

        if (string.IsNullOrWhiteSpace(note.Title) && string.IsNullOrWhiteSpace(note.Content))
            return BadRequest("Provide at least a title or content.");

        Note created;
        lock (NotesLock)
        {
            if (!NotesBySub.TryGetValue(sub, out var userNotes))
            {
                userNotes = new List<Note>();
                NotesBySub[sub] = userNotes;
            }

            created = new Note
            {
                Id = GetNextId(userNotes),
                CreatedUtc = DateTime.UtcNow,
                Title = note.Title,
                Content = note.Content
            };

            userNotes.Add(created);
        }

        return Ok(new
        {
            UserId = sub,
            Role = GetRole(),
            Scopes = GetScopes(),
            Endpoint = "POST /api/notes - Requires notesapi.write AND role=pro/admin",
            Message = "Note created",
            Note = created
        });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "DeleteAccess")] // scope + role=admin/moderator (Chapter 9 combined)
    public IActionResult DeleteMyNote(int id)
    {
        // Chapter 9 (by design): even admins/moderators delete from their own notes in this demo.
        // Chapter 10 will introduce cross-user / admin operations safely.
        var sub = GetSub();
        if (string.IsNullOrWhiteSpace(sub))
            return Unauthorized("Missing sub claim.");

        bool removed;
        lock (NotesLock)
        {
            if (!NotesBySub.TryGetValue(sub, out var userNotes) || userNotes.Count == 0)
                return NotFound("No notes found for the current user.");

            var note = userNotes.FirstOrDefault(n => n.Id == id);
            if (note == null)
                return NotFound($"Note {id} not found for the current user.");

            removed = userNotes.Remove(note);
        }

        return Ok(new
        {
            UserId = sub,
            Role = GetRole(),
            Scopes = GetScopes(),
            Endpoint = "DELETE /api/notes/{id} - Requires notesapi.fullaccess AND role=admin/moderator (demo deletes current user's note)",
            Message = removed ? $"Note {id} deleted" : $"Note {id} not deleted"
        });
    }

    [HttpGet("premium")]
    [Authorize(Policy = "LongTimeSubscriber")] // claims-only (Chapter 9)
    public IActionResult GetPremiumFeatures()
    {
        return Ok(new
        {
            UserId = GetSub(),
            SubscriberSince = User.FindFirst("subscriberSince")?.Value,
            Endpoint = "GET /api/notes/premium - Requires subscriberSince >= 1 year",
            Features = new[] { "Full-text search", "Export notes", "Note version history" }
        });
    }

    [HttpGet("public")]
    public IActionResult GetPublicData()
    {
        return Ok(new { Message = "This endpoint doesn't require authentication" });
    }
}

public class Note
{
    public int Id { get; set; }
    public DateTime CreatedUtc { get; set; }
    public string? Title { get; set; }
    public string? Content { get; set; }
}
