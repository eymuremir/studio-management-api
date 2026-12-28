namespace StudioManagement.Models;

// Rapor için veritabanında hesaplanan toplamlar (tutar + kayıt sayısı).
// Tahsilat: ödenmiş ve ödeme tarihi aralıkta olan aidatlar. Bekleyen: ödenmemiş aidatlar.
public record CollectionTotals(
    decimal WeekCollected, int WeekPaidCount,
    decimal MonthCollected, int MonthPaidCount,
    decimal PeriodPending, int PeriodPendingCount,
    decimal TotalPending, int TotalPendingCount);
