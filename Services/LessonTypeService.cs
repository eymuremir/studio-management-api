using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Ders türlerini listeler, ekler, adını günceller ve kullanılmayan ders türünü siler.
public class LessonTypeService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetLessonTypes()
    {
        return repository.GetLessonTypes()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public LookupDto Create(NameRequest request)
    {
        var lesson = repository.AddLessonType(CatalogRules.Name(request.Name, "Ders türü adı"));
        return new LookupDto(lesson.Id, lesson.Name);
    }

    public LookupDto Update(int id, NameRequest request)
    {
        var name = CatalogRules.Name(request.Name, "Ders türü adı");
        GetRequired(id);
        repository.UpdateLessonTypeName(id, name);
        return new LookupDto(id, name);
    }

    public LookupDto Delete(int id)
    {
        var lesson = GetRequired(id);
        // Ders türü hem oturumlarda hem üye ders kayıtlarında kullanılır; ikisi de sayılır.
        var usage = repository.CountLessonTypeUsage(id);
        if (usage > 0)
            throw new ConflictException($"{lesson.Name} silinemez: {usage} oturum veya üye ders kaydında kullanılıyor. Önce onları başka ders türüne geçirin veya kaldırın.");
        repository.DeleteLessonType(id);
        return lesson;
    }

    private LookupDto GetRequired(int id) => repository.GetLessonTypes().Where(x => x.Id == id)
        .Select(x => new LookupDto(x.Id, x.Name)).SingleOrDefault() ?? throw new KeyNotFoundException("Ders türü bulunamadı.");
}
