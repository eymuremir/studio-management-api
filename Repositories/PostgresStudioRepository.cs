using Npgsql;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Repositories;

// Kayıtları kalıcı saklamak için aynı veri işlemlerini PostgreSQL’de yürütür.
// Aynı sözleşme ve modeller: Controller / Service / DTO katmanları değişmez.
public class PostgresStudioRepository(NpgsqlDataSource dataSource) : IStudioRepository
{
    public void CheckConnection()
    {
        using var command = dataSource.CreateCommand("""
            SELECT id, name FROM studio.rooms LIMIT 0;
            SELECT id, name, hourly_fee FROM studio.trainers LIMIT 0;
            SELECT id, name FROM studio.lesson_types LIMIT 0;
            SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id FROM studio.sessions LIMIT 0;
            SELECT id, name, monthly_fee FROM studio.members LIMIT 0;
            SELECT member_id, lesson_type_id FROM studio.enrollments LIMIT 0;
            SELECT session_id, member_id FROM studio.session_registrations LIMIT 0;
            SELECT member_id, period, amount, is_paid, paid_at FROM studio.membership_dues LIMIT 0;
            """);
        command.ExecuteNonQuery();
    }

    // Salon, eğitmen ve ders türü
    public IReadOnlyList<Room> GetRooms() => Query("SELECT id, name FROM studio.rooms ORDER BY id",
        row => new Room(row.GetInt32(0), row.GetString(1)));
    public IReadOnlyList<Trainer> GetTrainers() => Query("SELECT id, name, hourly_fee FROM studio.trainers ORDER BY id", ReadTrainer);
    public Trainer? GetTrainer(int id) => Query("SELECT id, name, hourly_fee FROM studio.trainers WHERE id = @id",
        ReadTrainer, ("id", id)).SingleOrDefault();
    public void UpdateTrainer(Trainer trainer) => Update("UPDATE studio.trainers SET hourly_fee = @fee WHERE id = @id",
        ("fee", trainer.HourlyFee), ("id", trainer.Id));
    public IReadOnlyList<LessonType> GetLessonTypes() => Query("SELECT id, name FROM studio.lesson_types ORDER BY id",
        row => new LessonType(row.GetInt32(0), row.GetString(1)));

    public Room AddRoom(string name) => Query("INSERT INTO studio.rooms (name) VALUES (@name) RETURNING id, name",
        row => new Room(row.GetInt32(0), row.GetString(1)), ("name", name)).Single();
    public void UpdateRoomName(int id, string name) => Update("UPDATE studio.rooms SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void DeleteRoom(int id) => DeleteInUse("DELETE FROM studio.rooms WHERE id = @id", id,
        "Bu salona bağlı oturumlar var. Önce oturumları başka salona taşıyın veya silin.");

    public Trainer AddTrainer(string name, decimal hourlyFee) => Query("""
        INSERT INTO studio.trainers (name, hourly_fee) VALUES (@name, @fee) RETURNING id, name, hourly_fee
        """, ReadTrainer, ("name", name), ("fee", hourlyFee)).Single();
    public void UpdateTrainerName(int id, string name) => Update("UPDATE studio.trainers SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void DeleteTrainer(int id) => DeleteInUse("DELETE FROM studio.trainers WHERE id = @id", id,
        "Bu eğitmene bağlı oturumlar var. Önce oturumları başka eğitmene verin veya silin.");

    public LessonType AddLessonType(string name) => Query("INSERT INTO studio.lesson_types (name) VALUES (@name) RETURNING id, name",
        row => new LessonType(row.GetInt32(0), row.GetString(1)), ("name", name)).Single();
    public void UpdateLessonTypeName(int id, string name) => Update("UPDATE studio.lesson_types SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void DeleteLessonType(int id) => DeleteInUse("DELETE FROM studio.lesson_types WHERE id = @id", id,
        "Bu ders türü oturumlarda veya üye ders kayıtlarında kullanılıyor. Önce onları değiştirin.");

    public int CountSessionsInRoom(int roomId) => Count("SELECT count(*) FROM studio.sessions WHERE room_id = @id", roomId);
    public int CountSessionsOfTrainer(int trainerId) => Count("SELECT count(*) FROM studio.sessions WHERE trainer_id = @id", trainerId);
    public int CountLessonTypeUsage(int lessonTypeId) => Count("""
        SELECT (SELECT count(*) FROM studio.sessions WHERE lesson_type_id = @id)
             + (SELECT count(*) FROM studio.enrollments WHERE lesson_type_id = @id)
        """, lessonTypeId);

    // Ders programı
    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null)
    {
        var sql = "SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id FROM studio.sessions WHERE true";
        var parameters = new List<(string, object)>();
        if (date.HasValue) { sql += " AND session_date = @date"; parameters.Add(("date", date.Value)); }
        if (roomId.HasValue) { sql += " AND room_id = @room"; parameters.Add(("room", roomId.Value)); }
        return Query(sql + " ORDER BY session_date, start_time, id", ReadSession, parameters.ToArray());
    }
    public Session? GetSession(int id) => Query("""
        SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id
        FROM studio.sessions WHERE id = @id
        """, ReadSession, ("id", id)).SingleOrDefault();
    public Session AddSession(Session session) => SaveInFreeSlot(() => Query("""
        INSERT INTO studio.sessions (session_date, start_time, lesson_type_id, room_id, trainer_id)
        VALUES (@date, @time, @lesson, @room, @trainer)
        RETURNING id, session_date, start_time, lesson_type_id, room_id, trainer_id
        """, ReadSession, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId)).Single());
    public void UpdateSession(Session session) => SaveInFreeSlot(() => { Update("""
        UPDATE studio.sessions SET session_date = @date, start_time = @time,
        lesson_type_id = @lesson, room_id = @room, trainer_id = @trainer WHERE id = @id
        """, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId), ("id", session.Id)); return session; });

    // Service önceden bakar; iki istek aynı anda gelirse veritabanının UNIQUE kuralı ikinciyi durdurur.
    private static Session SaveInFreeSlot(Func<Session> save)
    {
        try { return save(); }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Bu tarih ve saatte seçilen salon veya eğitmen dolu.");
        }
    }

    public void DeleteSession(int id)
    {
        // İki silme tek transaction içinde: oturum silinemezse üye kayıtları da geri gelir.
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var sessionLock = new NpgsqlCommand("SELECT id FROM studio.sessions WHERE id = @id FOR UPDATE", connection, transaction);
        sessionLock.Parameters.AddWithValue("id", id);
        if (sessionLock.ExecuteScalar() is null) throw new KeyNotFoundException("Oturum bulunamadı.");
        foreach (var sql in new[] {
            "DELETE FROM studio.session_registrations WHERE session_id = @id",
            "DELETE FROM studio.sessions WHERE id = @id" })
        {
            using var delete = new NpgsqlCommand(sql, connection, transaction);
            delete.Parameters.AddWithValue("id", id);
            delete.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    // Üye–oturum kayıtları
    public IReadOnlyList<Member> GetSessionMembers(int sessionId) => Query("""
        SELECT m.id, m.name, m.monthly_fee
        FROM studio.session_registrations r JOIN studio.members m ON m.id = r.member_id
        WHERE r.session_id = @id ORDER BY m.id
        """, ReadMember, ("id", sessionId));
    public void AddSessionRegistration(int sessionId, int memberId)
    {
        try
        {
            Update("INSERT INTO studio.session_registrations (session_id, member_id) VALUES (@session, @member)",
                ("session", sessionId), ("member", memberId));
        }
        // Birincil anahtar aynı kaydı iki kez kabul etmez.
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Üye bu oturuma zaten kayıtlı.");
        }
        // Bu sırada üye veya oturum silindiyse yabancı anahtar kuralı eklemeyi durdurur.
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new KeyNotFoundException("Üye veya oturum bulunamadı.");
        }
    }
    // WHERE iki alanla daralır: sadece bu üyenin bu oturumdaki kaydı silinir.
    public void DeleteSessionRegistration(int sessionId, int memberId) => Update(
        "DELETE FROM studio.session_registrations WHERE session_id = @session AND member_id = @member",
        ("session", sessionId), ("member", memberId));

    // Üye ve aylık aidat tutarı
    public IReadOnlyList<Member> GetMembers() => Query("SELECT id, name, monthly_fee FROM studio.members ORDER BY id", ReadMember);
    public Member? GetMember(int id) => Query("SELECT id, name, monthly_fee FROM studio.members WHERE id = @id",
        ReadMember, ("id", id)).SingleOrDefault();
    public Member AddMember(string name) => Query("""
        INSERT INTO studio.members (name, monthly_fee) VALUES (@name, 0)
        RETURNING id, name, monthly_fee
        """, ReadMember, ("name", name)).Single();
    public void UpdateMemberName(int id, string name) => Update("UPDATE studio.members SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void UpdateMonthlyFee(int id, decimal amount) => Update("UPDATE studio.members SET monthly_fee = @amount WHERE id = @id",
        ("amount", amount), ("id", id));

    public void DeleteMember(int id)
    {
        // Bütün silme işlemleri tek transaction içinde: biri hata verirse hiçbiri kalıcı olmaz.
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var memberLock = new NpgsqlCommand("SELECT id FROM studio.members WHERE id = @id FOR UPDATE", connection, transaction);
        memberLock.Parameters.AddWithValue("id", id);
        if (memberLock.ExecuteScalar() is null) throw new KeyNotFoundException("Üye bulunamadı.");
        // Önce üyeye bağlı kayıtlar silinir; aksi hâlde yabancı anahtar (REFERENCES) silmeyi engeller.
        foreach (var sql in new[] {
            "DELETE FROM studio.enrollments WHERE member_id = @id",
            "DELETE FROM studio.session_registrations WHERE member_id = @id",
            "DELETE FROM studio.membership_dues WHERE member_id = @id",
            "DELETE FROM studio.members WHERE id = @id" })
        {
            using var delete = new NpgsqlCommand(sql, connection, transaction);
            delete.Parameters.AddWithValue("id", id);
            delete.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    // Üye ders kayıtları
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId) => Query("""
        SELECT member_id, lesson_type_id FROM studio.enrollments WHERE member_id = @id ORDER BY lesson_type_id
        """, row => new Enrollment(row.GetInt32(0), row.GetInt32(1)), ("id", memberId));

    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        // Aynı üyenin iki eşzamanlı değişikliği birbirinin derslerini karıştırmaz.
        using var memberLock = new NpgsqlCommand("SELECT id FROM studio.members WHERE id = @id FOR UPDATE", connection, transaction);
        memberLock.Parameters.AddWithValue("id", memberId);
        if (memberLock.ExecuteScalar() is null) throw new KeyNotFoundException("Üye bulunamadı.");
        using var delete = new NpgsqlCommand("DELETE FROM studio.enrollments WHERE member_id = @id", connection, transaction);
        delete.Parameters.AddWithValue("id", memberId);
        delete.ExecuteNonQuery();
        foreach (var lessonId in lessonTypeIds)
        {
            using var insert = new NpgsqlCommand("INSERT INTO studio.enrollments (member_id, lesson_type_id) VALUES (@member, @lesson)", connection, transaction);
            insert.Parameters.AddWithValue("member", memberId);
            insert.Parameters.AddWithValue("lesson", lessonId);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    // WHERE iki alanla daralır: sadece bu üyenin bu ders türü kaydı silinir.
    public void DeleteEnrollment(int memberId, int lessonTypeId) => Update(
        "DELETE FROM studio.enrollments WHERE member_id = @member AND lesson_type_id = @lesson",
        ("member", memberId), ("lesson", lessonTypeId));

    // Aylık ödeme kayıtları
    public MembershipDue? GetDue(int memberId, string period) => Query("""
        SELECT member_id, period, amount, is_paid, paid_at FROM studio.membership_dues
        WHERE member_id = @id AND period = @period
        """, ReadDue, ("id", memberId), ("period", period)).SingleOrDefault();
    public void SaveDue(MembershipDue due) => Update("""
        INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_at)
        VALUES (@id, @period, @amount, @paid, @paidAt)
        ON CONFLICT (member_id, period) DO UPDATE
        SET amount = EXCLUDED.amount, is_paid = EXCLUDED.is_paid, paid_at = EXCLUDED.paid_at
        """, ("id", due.MemberId), ("period", due.Period), ("amount", due.Amount), ("paid", due.IsPaid),
        ("paidAt", due.PaidAt.HasValue ? due.PaidAt.Value : DBNull.Value));

    public IReadOnlyList<MembershipDue> GetDues(string? period, bool? isPaid)
    {
        var sql = "SELECT member_id, period, amount, is_paid, paid_at FROM studio.membership_dues WHERE true";
        var parameters = new List<(string, object)>();
        if (period is not null) { sql += " AND period = @period"; parameters.Add(("period", period)); }
        if (isPaid is not null) { sql += " AND is_paid = @paid"; parameters.Add(("paid", isPaid.Value)); }
        return Query(sql + " ORDER BY period DESC, member_id", ReadDue, parameters.ToArray());
    }
    public void DeleteDue(int memberId, string period) => Update(
        "DELETE FROM studio.membership_dues WHERE member_id = @id AND period = @period",
        ("id", memberId), ("period", period));

    private List<T> Query<T>(string sql, Func<NpgsqlDataReader, T> map, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        using var reader = command.ExecuteReader();
        var results = new List<T>();
        while (reader.Read()) results.Add(map(reader));
        return results;
    }
    private void Update(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        if (command.ExecuteNonQuery() == 0) throw new KeyNotFoundException("Kayıt bulunamadı.");
    }
    private int Count(string sql, int id)
    {
        using var command = CreateCommand(sql, [("id", id)]);
        return Convert.ToInt32(command.ExecuteScalar());
    }
    // Service önceden sayar; yine de iki istek aynı anda gelirse veritabanının yabancı anahtar
    // kuralı (REFERENCES) silmeyi engeller. O hatayı da kullanıcıya anlaşılır 409 olarak döndürürüz.
    private void DeleteInUse(string sql, int id, string inUseMessage)
    {
        try { Update(sql, ("id", id)); }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ConflictException(inUseMessage);
        }
    }
    private NpgsqlCommand CreateCommand(string sql, (string Name, object Value)[] parameters)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        return command;
    }
    private static Trainer ReadTrainer(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    // Performans kararı: satırları API'ye çekip C#'ta toplamak yerine veritabanı toplar.
    // FILTER ile tek taramada 8 değer hesaplanır; paid_at index'i ödenmiş satırları hızlı bulur.
    public CollectionTotals GetCollectionTotals(DateOnly weekStart, DateOnly weekEnd, DateOnly monthStart, DateOnly monthEnd, string period) => Query("""
        SELECT
            coalesce(sum(amount) FILTER (WHERE is_paid AND paid_at BETWEEN @ws AND @we), 0),
            count(*)             FILTER (WHERE is_paid AND paid_at BETWEEN @ws AND @we),
            coalesce(sum(amount) FILTER (WHERE is_paid AND paid_at BETWEEN @ms AND @me), 0),
            count(*)             FILTER (WHERE is_paid AND paid_at BETWEEN @ms AND @me),
            coalesce(sum(amount) FILTER (WHERE NOT is_paid AND period = @period), 0),
            count(*)             FILTER (WHERE NOT is_paid AND period = @period),
            coalesce(sum(amount) FILTER (WHERE NOT is_paid), 0),
            count(*)             FILTER (WHERE NOT is_paid)
        FROM studio.membership_dues
        WHERE NOT is_paid OR paid_at BETWEEN least(@ws::date, @ms::date) AND greatest(@we::date, @me::date)
        """, row => new CollectionTotals(row.GetDecimal(0), (int)row.GetInt64(1), row.GetDecimal(2), (int)row.GetInt64(3),
            row.GetDecimal(4), (int)row.GetInt64(5), row.GetDecimal(6), (int)row.GetInt64(7)),
        ("ws", weekStart), ("we", weekEnd), ("ms", monthStart), ("me", monthEnd), ("period", period)).Single();

    private static MembershipDue ReadDue(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1),
        row.GetDecimal(2), row.GetBoolean(3), row.IsDBNull(4) ? null : row.GetFieldValue<DateOnly>(4));
    private static Member ReadMember(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Session ReadSession(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetFieldValue<DateOnly>(1),
        row.GetFieldValue<TimeOnly>(2), row.GetInt32(3), row.GetInt32(4), row.GetInt32(5));
}
