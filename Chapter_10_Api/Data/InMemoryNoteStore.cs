using Chapter_10_Api.Models;

namespace Chapter_10_Api.Data;

public sealed class InMemoryNoteStore : INoteStore
{
    /*
     * Book-friendly store:
     * - Global ID space so “guess an ID” is meaningful in Chapter 10.
     * - In production, use a DB and keep object-level checks anyway.
     *
     * References (reviewer-friendly):
     * - OWASP API1:2023 Broken Object Level Authorization (BOLA):
     *   https://owasp.org/API-Security/editions/2023/en/0xa1-broken-object-level-authorization/
     * - OWASP IDOR Cheat Sheet:
     *   https://cheatsheetseries.owasp.org/cheatsheets/Insecure_Direct_Object_Reference_Prevention_Cheat_Sheet.html
     */

    // Seed subs (same identities as earlier chapters)
    private const string VinitaSub = "36c434ff-888f-4820-a316-1a025f8a4f0c"; // pro
    private const string AppaSub   = "da0d5f9a-8217-4a68-8398-db8506fdf618"; // moderator
    private const string ScoutSub  = "88c2db1b-9d50-4a8b-aa4a-4920948de22b"; // admin
    private const string ArjunSub  = "1c94f897-2af3-46d4-a131-8a147d18a2f2"; // none

    private static readonly object LockObj = new();

    private static readonly List<Note> Notes = new()
    {
        new Note { Id = 17, OwnerSub = VinitaSub, CreatedUtc = DateTime.UtcNow.AddDays(-10), Title = "Vinita Note 17", Content = "Vinita private note content #17" },
        new Note { Id = 18, OwnerSub = VinitaSub, CreatedUtc = DateTime.UtcNow.AddDays(-3),  Title = "Vinita Note 18", Content = "Vinita private note content #18" },

        new Note { Id = 21, OwnerSub = AppaSub, CreatedUtc = DateTime.UtcNow.AddDays(-20), Title = "Appa Note 21", Content = "Appa private note content #21" },

        new Note { Id = 31, OwnerSub = ScoutSub, CreatedUtc = DateTime.UtcNow.AddDays(-100), Title = "Scout Note 31", Content = "Scout private note content #31" },
        new Note { Id = 32, OwnerSub = ScoutSub, CreatedUtc = DateTime.UtcNow.AddDays(-1),   Title = "Scout Note 32", Content = "Scout private note content #32" },

        new Note { Id = 41, OwnerSub = ArjunSub, CreatedUtc = DateTime.UtcNow.AddDays(-2), Title = "Arjun Note 41", Content = "Arjun private note content #41" },
    };

    public List<Note> ListByOwner(string ownerSub)
    {
        lock (LockObj)
        {
            return Notes.Where(n => n.OwnerSub == ownerSub)
                        .OrderBy(n => n.Id)
                        .Select(Clone)
                        .ToList();
        }
    }

    public Note? FindById(int id)
    {
        lock (LockObj)
        {
            var n = Notes.SingleOrDefault(x => x.Id == id);
            return n == null ? null : Clone(n);
        }
    }

    public Note Create(string ownerSub, CreateNoteRequest request)
    {
        lock (LockObj)
        {
            var nextId = Notes.Count == 0 ? 1 : Notes.Max(n => n.Id) + 1;

            var created = new Note
            {
                Id = nextId,
                OwnerSub = ownerSub,
                CreatedUtc = DateTime.UtcNow,
                Title = request.Title,
                Content = request.Content
            };

            Notes.Add(created);
            return Clone(created);
        }
    }

    public Note? Update(int id, UpdateNoteRequest request)
    {
        lock (LockObj)
        {
            var n = Notes.SingleOrDefault(x => x.Id == id);
            if (n == null) return null;

            if (!string.IsNullOrWhiteSpace(request.Title))
                n.Title = request.Title;

            if (!string.IsNullOrWhiteSpace(request.Content))
                n.Content = request.Content;

            return Clone(n);
        }
    }

    public bool Delete(int id)
    {
        lock (LockObj)
        {
            var n = Notes.SingleOrDefault(x => x.Id == id);
            if (n == null) return false;
            return Notes.Remove(n);
        }
    }

    private static Note Clone(Note n) => new()
    {
        Id = n.Id,
        OwnerSub = n.OwnerSub,
        CreatedUtc = n.CreatedUtc,
        Title = n.Title,
        Content = n.Content
    };
}
