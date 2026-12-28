using System.Globalization;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Repositories;

// Veritabanı olmadan çalışabilmek için örnek kayıtları uygulama belleğinde tutar.
public class MockStudioRepository : IStudioRepository
{
    private readonly object gate = new();
    private readonly List<Room> rooms = [new(1, "Salon 1"), new(2, "Salon 2"), new(3, "Salon 3")];
    private readonly List<Trainer> trainers = [new(1, "Ece", 600), new(2, "Deniz", 550), new(3, "Ada", 650), new(4, "Can", 500)];
    private readonly List<LessonType> lessonTypes = [new(1, "Reformer"), new(2, "Mat Pilates"), new(3, "Yoga")];
    private readonly List<Member> members = Enumerable.Range(1, 12)
        .Select(id => new Member(id, $"Örnek Üye {id:00}", 1800)).ToList();
    private readonly List<Enrollment> enrollments = Enumerable.Range(1, 12)
        .Select(id => new Enrollment(id, (id - 1) % 3 + 1)).ToList();
    private readonly List<Session> sessions;
    private readonly List<SessionRegistration> registrations = [new(1, 1), new(1, 4), new(2, 2)];
    private readonly List<MembershipDue> dues;
    private int nextSessionId = 5;
    private int nextMemberId = 13;
    private readonly StudioClock clock;
    private readonly bool dailyDemoDates;
    private readonly DateOnly seedDate;

    public MockStudioRepository(StudioClock clock, bool dailyDemoDates = false)
    {
        this.clock = clock;
        this.dailyDemoDates = dailyDemoDates;
        var today = clock.Today;
        seedDate = today;
        sessions = [
            new(1, today, new TimeOnly(17, 0), 1, 1, 1),
            new(2, today, new TimeOnly(18, 0), 2, 2, 2),
            new(3, today.AddDays(1), new TimeOnly(10, 0), 3, 3, 3),
            new(4, today.AddDays(-1), new TimeOnly(16, 0), 1, 1, 4)
        ];
        var period = today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        dues = [new(1, period, 1800, true, today), new(2, period, 1800, false)];
    }

    // Kopya listeler ve değiştirilemez record'lar, verinin dışarıdan değiştirilmesini önler.

    // Salon, eğitmen ve ders türü
    public IReadOnlyList<Room> GetRooms() { lock (gate) return rooms.ToArray(); }
    public IReadOnlyList<LessonType> GetLessonTypes() { lock (gate) return lessonTypes.ToArray(); }

    public Room AddRoom(string name)
    {
        lock (gate) { var room = new Room(rooms.Count == 0 ? 1 : rooms.Max(x => x.Id) + 1, name); rooms.Add(room); return room; }
    }
    public void UpdateRoomName(int id, string name)
    {
        lock (gate) { var i = rooms.FindIndex(x => x.Id == id); if (i < 0) throw new KeyNotFoundException("Salon bulunamadı."); rooms[i] = rooms[i] with { Name = name }; }
    }
    public void DeleteRoom(int id)
    {
        lock (gate) { if (rooms.RemoveAll(x => x.Id == id) == 0) throw new KeyNotFoundException("Salon bulunamadı."); }
    }
    public Trainer AddTrainer(string name, decimal hourlyFee)
    {
        lock (gate) { var trainer = new Trainer(trainers.Count == 0 ? 1 : trainers.Max(x => x.Id) + 1, name, hourlyFee); trainers.Add(trainer); return trainer; }
    }
    public void UpdateTrainerName(int id, string name)
    {
        lock (gate) { var i = trainers.FindIndex(x => x.Id == id); if (i < 0) throw new KeyNotFoundException("Eğitmen bulunamadı."); trainers[i] = trainers[i] with { Name = name }; }
    }
    public void DeleteTrainer(int id)
    {
        lock (gate) { if (trainers.RemoveAll(x => x.Id == id) == 0) throw new KeyNotFoundException("Eğitmen bulunamadı."); }
    }
    public LessonType AddLessonType(string name)
    {
        lock (gate) { var lesson = new LessonType(lessonTypes.Count == 0 ? 1 : lessonTypes.Max(x => x.Id) + 1, name); lessonTypes.Add(lesson); return lesson; }
    }
    public void UpdateLessonTypeName(int id, string name)
    {
        lock (gate) { var i = lessonTypes.FindIndex(x => x.Id == id); if (i < 0) throw new KeyNotFoundException("Ders türü bulunamadı."); lessonTypes[i] = lessonTypes[i] with { Name = name }; }
    }
    public void DeleteLessonType(int id)
    {
        lock (gate) { if (lessonTypes.RemoveAll(x => x.Id == id) == 0) throw new KeyNotFoundException("Ders türü bulunamadı."); }
    }
    public int CountSessionsInRoom(int roomId) { lock (gate) return sessions.Count(x => x.RoomId == roomId); }
    public int CountSessionsOfTrainer(int trainerId) { lock (gate) return sessions.Count(x => x.TrainerId == trainerId); }
    public int CountLessonTypeUsage(int lessonTypeId)
    {
        lock (gate) return sessions.Count(x => x.LessonTypeId == lessonTypeId) + enrollments.Count(x => x.LessonTypeId == lessonTypeId);
    }
    public IReadOnlyList<Trainer> GetTrainers() { lock (gate) return trainers.ToArray(); }
    public Trainer? GetTrainer(int id) { lock (gate) return trainers.Find(x => x.Id == id); }
    public void UpdateTrainer(Trainer trainer)
    {
        lock (gate) trainers[trainers.FindIndex(x => x.Id == trainer.Id)] = trainer;
    }

    // Ders programı
    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null)
    {
        lock (gate) return sessions.Select(x => dailyDemoDates
            ? x with { Date = clock.Today.AddDays(x.Date.DayNumber - seedDate.DayNumber) } : x)
            .Where(x => (!date.HasValue || x.Date == date) &&
            (!roomId.HasValue || x.RoomId == roomId)).OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.Id).ToArray();
    }
    public Session? GetSession(int id) { lock (gate) return sessions.Find(x => x.Id == id); }
    public Session AddSession(Session session)
    {
        lock (gate)
        {
            var saved = session with { Id = nextSessionId++ };
            sessions.Add(saved);
            return saved;
        }
    }
    public void UpdateSession(Session session)
    {
        lock (gate) sessions[sessions.FindIndex(x => x.Id == session.Id)] = session;
    }

    public void DeleteSession(int id)
    {
        lock (gate)
        {
            if (sessions.RemoveAll(x => x.Id == id) == 0) throw new KeyNotFoundException("Oturum bulunamadı.");
            registrations.RemoveAll(x => x.SessionId == id);
        }
    }

    // Üye–oturum kayıtları
    public IReadOnlyList<Member> GetSessionMembers(int sessionId)
    {
        lock (gate) return members.Where(m => registrations.Contains(new(sessionId, m.Id))).ToArray();
    }
    public void AddSessionRegistration(int sessionId, int memberId)
    {
        lock (gate)
        {
            var registration = new SessionRegistration(sessionId, memberId);
            if (registrations.Contains(registration)) throw new ConflictException("Üye bu oturuma zaten kayıtlı.");
            registrations.Add(registration);
        }
    }
    public void DeleteSessionRegistration(int sessionId, int memberId)
    {
        lock (gate) { if (!registrations.Remove(new(sessionId, memberId))) throw new KeyNotFoundException("Kayıt bulunamadı."); }
    }

    // Üye ve aylık aidat tutarı
    public IReadOnlyList<Member> GetMembers() { lock (gate) return members.ToArray(); }
    public Member? GetMember(int id) { lock (gate) return members.Find(x => x.Id == id); }
    public Member AddMember(string name)
    {
        lock (gate)
        {
            var member = new Member(nextMemberId++, name, 0);
            members.Add(member);
            return member;
        }
    }
    public void UpdateMemberName(int id, string name)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { Name = name };
        }
    }
    public void UpdateMonthlyFee(int id, decimal amount)
    {
        lock (gate)
        {
            var index = members.FindIndex(x => x.Id == id);
            members[index] = members[index] with { MonthlyFee = amount };
        }
    }

    // Üye ders kayıtları
    public void DeleteMember(int id)
    {
        lock (gate)
        {
            if (members.RemoveAll(x => x.Id == id) == 0) throw new KeyNotFoundException("Üye bulunamadı.");
            enrollments.RemoveAll(x => x.MemberId == id);
            registrations.RemoveAll(x => x.MemberId == id);
            dues.RemoveAll(x => x.MemberId == id);
        }
    }

    public IReadOnlyList<Enrollment> GetEnrollments(int memberId)
    {
        lock (gate) return enrollments.Where(x => x.MemberId == memberId).ToArray();
    }
    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        lock (gate)
        {
            enrollments.RemoveAll(x => x.MemberId == memberId);
            enrollments.AddRange(lessonTypeIds.Select(id => new Enrollment(memberId, id)));
        }
    }

    // Aylık ödeme kayıtları
    public void DeleteEnrollment(int memberId, int lessonTypeId)
    {
        lock (gate)
        {
            if (enrollments.RemoveAll(x => x.MemberId == memberId && x.LessonTypeId == lessonTypeId) == 0)
                throw new KeyNotFoundException("Kayıt bulunamadı.");
        }
    }

    public MembershipDue? GetDue(int memberId, string period)
    {
        lock (gate) return dues.Find(x => x.MemberId == memberId && x.Period == period);
    }
    public void SaveDue(MembershipDue due)
    {
        lock (gate)
        {
            dues.RemoveAll(x => x.MemberId == due.MemberId && x.Period == due.Period);
            dues.Add(due);
        }
    }
    public IReadOnlyList<MembershipDue> GetDues(string? period, bool? isPaid)
    {
        lock (gate) return dues.Where(x => (period is null || x.Period == period) && (isPaid is null || x.IsPaid == isPaid))
            .OrderByDescending(x => x.Period).ThenBy(x => x.MemberId).ToArray();
    }
    public CollectionTotals GetCollectionTotals(DateOnly weekStart, DateOnly weekEnd, DateOnly monthStart, DateOnly monthEnd, string period)
    {
        lock (gate)
        {
            var week = dues.Where(d => d.IsPaid && d.PaidAt >= weekStart && d.PaidAt <= weekEnd).ToArray();
            var month = dues.Where(d => d.IsPaid && d.PaidAt >= monthStart && d.PaidAt <= monthEnd).ToArray();
            var pendingPeriod = dues.Where(d => !d.IsPaid && d.Period == period).ToArray();
            var pending = dues.Where(d => !d.IsPaid).ToArray();
            return new CollectionTotals(week.Sum(d => d.Amount), week.Length, month.Sum(d => d.Amount), month.Length,
                pendingPeriod.Sum(d => d.Amount), pendingPeriod.Length, pending.Sum(d => d.Amount), pending.Length);
        }
    }
    public void DeleteDue(int memberId, string period)
    {
        lock (gate)
        {
            if (dues.RemoveAll(x => x.MemberId == memberId && x.Period == period) == 0)
                throw new KeyNotFoundException("Aidat kaydı bulunamadı.");
        }
    }
}
