namespace StudioManagement.DTOs;

// Tahsilat raporu: tahsil edilen (ödenmiş) ve bekleyen tutarlar ayrı alanlardadır.
public record CollectionReportDto(
    DateOnly ReferenceDate,
    DateOnly WeekStart,
    DateOnly WeekEnd,
    decimal WeekCollected,
    int WeekPaidCount,
    string MonthPeriod,
    decimal MonthCollected,
    int MonthPaidCount,
    decimal MonthPending,
    int MonthPendingCount,
    decimal TotalPending,
    int TotalPendingCount,
    string Currency);
