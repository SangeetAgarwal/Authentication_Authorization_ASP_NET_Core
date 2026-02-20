using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chapter_6_Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotesController : ControllerBase
{
    private static List<Note> _notes = new()

    {
        new Note { Id = 1, CreatedUtc = DateTime.UtcNow.AddDays(-10), Title = "Meeting Notes", Content = "Discussed project timeline and milestones" },
        new Note { Id = 2, CreatedUtc = DateTime.UtcNow.AddDays(-5), Title = "Ideas", Content = "Brainstorming session for new features" },
        new Note { Id = 3, CreatedUtc = DateTime.UtcNow.AddDays(-2), Title = "To-Do List", Content = "Complete API integration, write tests, update docs" },
        new Note { Id = 4, CreatedUtc = DateTime.UtcNow.AddDays(-1), Title = "Research", Content = "OAuth 2.0 best practices and security considerations" },
    };

    [HttpGet]
    [Authorize]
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
