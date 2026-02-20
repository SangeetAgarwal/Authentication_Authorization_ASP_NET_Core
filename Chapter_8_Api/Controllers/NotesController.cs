using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;

namespace Chapter_8_Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotesController : ControllerBase
{
    private static List<Note> _notes =
    [
        new Note { Id = 1, CreatedUtc = DateTime.UtcNow.AddDays(-10), Title = "Meeting Notes", Content = "Discussed project timeline and milestones" },
        new Note { Id = 2, CreatedUtc = DateTime.UtcNow.AddDays(-5), Title = "Ideas", Content = "Brainstorming session for new features" },
        new Note { Id = 3, CreatedUtc = DateTime.UtcNow.AddDays(-2), Title = "To-Do List", Content = "Complete API integration, write tests, update docs" },
        new Note { Id = 4, CreatedUtc = DateTime.UtcNow.AddDays(-1), Title = "Research", Content = "OAuth 2.0 best practices and security considerations" },
    ];

    [HttpGet]
    [Authorize(Policy = "ReadScope")]
    public IActionResult GetNotes()
    {
        var userId = User.FindFirst("sub")?.Value;
        var scopes = User.FindAll("scope").Select(c => c.Value).ToList();

        return Ok(new
        {
            UserId = userId,
            Scopes = scopes,
            Endpoint = "GET (Read)",

            Notes = _notes
        });
    }

    [HttpPost]
    [Authorize(Policy = "WriteScope")]
    public IActionResult CreateNote([FromBody] Note note)
    {
        note.Id = _notes.Count > 0 ? _notes.Max(n => n.Id) + 1 : 1;
        note.CreatedUtc = DateTime.UtcNow;
        _notes.Add(note);

        var userId = User.FindFirst("sub")?.Value;
        var scopes = User.FindAll("scope").Select(c => c.Value).ToList();

        return Ok(new
        {
            UserId = userId,
            Scopes = scopes,
            Endpoint = "POST (Write)",
            Message = "Note created",
            Note = note
        });
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "FullAccessScope")]
    public IActionResult DeleteNote(int id)
    {
        var note = _notes.FirstOrDefault(n => n.Id == id);
        if (note is not null)
        {
            _notes.Remove(note);
        }

        var userId = User.FindFirst("sub")?.Value;
        var scopes = User.FindAll("scope").Select(c => c.Value).ToList();

        return Ok(new
        {
            UserId = userId,
            Scopes = scopes,
            Endpoint = "DELETE (Full Access)",
            Message = $"Note {id} deleted"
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
