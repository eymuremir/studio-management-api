using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Programı filtreler, yeni oturumun tarihini ve ilişkili kayıtlarını doğrular.
public class SessionService(IStudioRepository repository, StudioClock clock)
{
    public IReadOnlyList<TodaySessionDto> GetToday()
    {
        return repository.GetSessions(clock.Today)
            .Select(ToDto)
            .Select(x => new TodaySessionDto(x.Id, x.Time, x.Lesson, x.Room, x.Trainer))
            .ToArray();
    }

    public IReadOnlyList<SessionDto> GetSessions(DateOnly? date, int? roomId)
    {
        if (roomId.HasValue && roomId <= 0)
            throw new ValidationException("Salon kimliği pozitif olmalıdır.");
        if (roomId.HasValue && !repository.GetRooms().Any(x => x.Id == roomId))
            throw new KeyNotFoundException("Salon bulunamadı.");
        return repository.GetSessions(date, roomId).Select(ToDto).ToArray();
    }

    public SessionDto GetById(int id) => ToDto(repository.GetSession(id)
        ?? throw new KeyNotFoundException("Oturum bulunamadı."));

    public SessionDto Create(SessionRequest request)
    {
        var session = ValidateAndMap(0, request);
        return ToDto(repository.AddSession(session));
    }

    public SessionDto Update(int id, SessionRequest request)
    {
        if (repository.GetSession(id) is null) throw new KeyNotFoundException("Oturum bulunamadı.");
        var session = ValidateAndMap(id, request);
        repository.UpdateSession(session);
        return ToDto(session);
    }

    // Oturumla birlikte üye–oturum kayıtları da silinir, üyeler korunur; silinen oturum döndürülür.
    public SessionDto Delete(int id)
    {
        var session = GetById(id);
        repository.DeleteSession(id);
        return session;
    }

    private Session ValidateAndMap(int id, SessionRequest request)
    {
        if (request.Date is null || request.Date == DateOnly.MinValue)
            throw new ValidationException("Geçerli bir tarih girin (yyyy-MM-dd).");
        if (!TimeOnly.TryParseExact(request.Time, "HH.mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new ValidationException("Saat HH.mm biçiminde olmalıdır; örnek: 17.00.");
        if (!repository.GetLessonTypes().Any(x => x.Id == request.LessonTypeId))
            throw new ValidationException("Seçilen ders türü mevcut değil.");
        if (!repository.GetRooms().Any(x => x.Id == request.RoomId))
            throw new ValidationException("Seçilen salon mevcut değil.");
        if (repository.GetTrainer(request.TrainerId) is null)
            throw new ValidationException("Seçilen eğitmen mevcut değil.");
        var session = new Session(id, request.Date.Value, time, request.LessonTypeId, request.RoomId, request.TrainerId);
        CheckConflict(session);
        return session;
    }

    // Aynı tarih ve saatte salon veya eğitmen doluysa kaydı durdurur (409).
    // Ders süresi tutulmadığı için yalnızca başlangıç saati karşılaştırılır.
    private void CheckConflict(Session session)
    {
        // Güncellenen oturum kendisiyle çakışmış sayılmaz (Id farklı olmalı).
        var others = repository.GetSessions(session.Date).Where(x => x.Time == session.Time && x.Id != session.Id).ToArray();
        if (others.Any(x => x.RoomId == session.RoomId))
            throw new ConflictException("Bu tarih ve saatte seçilen salonda başka bir oturum var. Başka saat veya salon seçin.");
        if (others.Any(x => x.TrainerId == session.TrainerId))
            throw new ConflictException("Bu tarih ve saatte seçilen eğitmenin başka bir oturumu var. Başka saat veya eğitmen seçin.");
    }

    private SessionDto ToDto(Session session)
    {
        // Oturum kimliklerle saklanır; ekranda ders, salon ve eğitmen adları da gerekir.
        var lesson = repository.GetLessonTypes().Single(x => x.Id == session.LessonTypeId);
        var room = repository.GetRooms().Single(x => x.Id == session.RoomId);
        var trainer = repository.GetTrainer(session.TrainerId)!;
        return new SessionDto(session.Id, session.Date, session.Time.ToString("HH.mm", CultureInfo.InvariantCulture),
            lesson.Id, lesson.Name, room.Id, room.Name, trainer.Id, trainer.Name);
    }
}
