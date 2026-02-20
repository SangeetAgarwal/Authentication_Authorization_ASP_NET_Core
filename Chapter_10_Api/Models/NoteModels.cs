namespace Chapter_10_Api.Models;

public sealed class Note
{
    public int Id { get; set; }

    // Chapter 10: ownership attribute used for object-level authorization
    public string OwnerSub { get; set; } = "";

    public DateTime CreatedUtc { get; set; }

    public string? Title { get; set; }
    public string? Content { get; set; }
}

public sealed class CreateNoteRequest
{
    public string? Title { get; set; }
    public string? Content { get; set; }
}

public sealed class UpdateNoteRequest
{
    public string? Title { get; set; }
    public string? Content { get; set; }
}
