namespace StudioManagement.Models;

// Bir üyenin belirli bir oturuma (tarih, saat, salon) kaydını taşır.
public record SessionRegistration(int SessionId, int MemberId);
