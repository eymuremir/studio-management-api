using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Veri okumak veya yazmak için hangi metotların kullanılacağını tanımlar.
// Servis aynı metotları çağırır; verinin bellekten mi veritabanından mı geldiğini bilmez.
public interface IStudioRepository
{
    // Salon, eğitmen ve ders türü
    IReadOnlyList<Room> GetRooms();
    IReadOnlyList<Trainer> GetTrainers();
    Trainer? GetTrainer(int id);
    void UpdateTrainer(Trainer trainer);
    IReadOnlyList<LessonType> GetLessonTypes();
    Room AddRoom(string name);
    void UpdateRoomName(int id, string name);
    void DeleteRoom(int id);
    Trainer AddTrainer(string name, decimal hourlyFee);
    void UpdateTrainerName(int id, string name);
    void DeleteTrainer(int id);
    LessonType AddLessonType(string name);
    void UpdateLessonTypeName(int id, string name);
    void DeleteLessonType(int id);
    // Silmeden önce kaydın kaç yerde kullanıldığını sayar (SQL COUNT).
    int CountSessionsInRoom(int roomId);
    int CountSessionsOfTrainer(int trainerId);
    int CountLessonTypeUsage(int lessonTypeId);

    // Ders programı
    IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null);
    Session? GetSession(int id);
    Session AddSession(Session session);
    void UpdateSession(Session session);
    // Oturumu, üye kayıtlarıyla birlikte siler; üyeler korunur.
    void DeleteSession(int id);

    // Üye–oturum kayıtları
    IReadOnlyList<Member> GetSessionMembers(int sessionId);
    void AddSessionRegistration(int sessionId, int memberId);
    // Tek bir üye–oturum kaydını siler; üye, oturum ve diğer kayıtlar korunur.
    void DeleteSessionRegistration(int sessionId, int memberId);

    // Üye ve aylık aidat tutarı
    IReadOnlyList<Member> GetMembers();
    Member? GetMember(int id);
    Member AddMember(string name);
    void UpdateMemberName(int id, string name);
    void UpdateMonthlyFee(int id, decimal amount);
    // Üyeyi ders ve oturum kayıtları ve aidatlarıyla birlikte kimliğine göre siler.
    void DeleteMember(int id);

    // Üye ders kayıtları
    IReadOnlyList<Enrollment> GetEnrollments(int memberId);
    void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds);
    // Üyenin tek bir ders türü kaydını siler; üye ve diğer kayıtları korunur.
    void DeleteEnrollment(int memberId, int lessonTypeId);

    // Aylık ödeme kayıtları
    MembershipDue? GetDue(int memberId, string period);
    void SaveDue(MembershipDue due);
    // Takip listesi: dönem ve ödeme durumuna göre filtrelenir (boş = hepsi).
    IReadOnlyList<MembershipDue> GetDues(string? period, bool? isPaid);
    void DeleteDue(int memberId, string period);
    // Rapor toplamları: tek sorguda haftalık/aylık tahsilat ve bekleyen aidat.
    CollectionTotals GetCollectionTotals(DateOnly weekStart, DateOnly weekEnd, DateOnly monthStart, DateOnly monthEnd, string period);
}
