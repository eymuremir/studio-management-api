namespace StudioManagement.Models;

// Üyenin belirli bir aya ait ödeme tutarını ve ödeme durumunu temsil eder.
// PaidAt: aidatın ödendi yapıldığı gün; bekleyen aidatta boştur. Haftalık tahsilat raporu bunu kullanır.
public record MembershipDue(
    int MemberId,
    string Period,
    decimal Amount,
    bool IsPaid,
    DateOnly? PaidAt = null);
