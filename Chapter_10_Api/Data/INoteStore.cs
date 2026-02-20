using Chapter_10_Api.Models;

namespace Chapter_10_Api.Data;

public interface INoteStore
{
    List<Note> ListByOwner(string ownerSub);
    Note? FindById(int id);

    Note Create(string ownerSub, CreateNoteRequest request);

    Note? Update(int id, UpdateNoteRequest request);

    bool Delete(int id);
}
