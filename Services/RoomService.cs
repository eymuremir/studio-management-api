using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Salonları listeler, ekler, adını günceller ve oturumu olmayan salonu siler.
public class RoomService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetRooms()
    {
        return repository.GetRooms()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public LookupDto Create(NameRequest request)
    {
        var room = repository.AddRoom(CatalogRules.Name(request.Name, "Salon adı"));
        return new LookupDto(room.Id, room.Name);
    }

    public LookupDto Update(int id, NameRequest request)
    {
        var name = CatalogRules.Name(request.Name, "Salon adı");
        GetRequired(id);
        repository.UpdateRoomName(id, name);
        return new LookupDto(id, name);
    }

    public LookupDto Delete(int id)
    {
        var room = GetRequired(id);
        // İş kuralı: bağlı oturumu olan salon silinmez; kullanıcıya ne yapacağı söylenir.
        var sessionCount = repository.CountSessionsInRoom(id);
        if (sessionCount > 0)
            throw new ConflictException($"{room.Name} silinemez: bu salonda {sessionCount} oturum var. Önce oturumları başka salona taşıyın veya silin.");
        repository.DeleteRoom(id);
        return room;
    }

    private LookupDto GetRequired(int id) => repository.GetRooms().Where(x => x.Id == id)
        .Select(x => new LookupDto(x.Id, x.Name)).SingleOrDefault() ?? throw new KeyNotFoundException("Salon bulunamadı.");
}
