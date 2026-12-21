using System.Globalization;
using System.Text;
using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Haftalık/aylık tahsilatı bekleyen aidatlardan ayrı hesaplar.
// Toplamlar gerçek kayıtlardan, tek SQL sorgusuyla veritabanında hesaplanır (repository).
public class ReportService(IStudioRepository repository, StudioClock clock)
{
    public CollectionReportDto GetCollectionReport(DateOnly? date)
    {
        var day = date ?? clock.Today;
        // Hafta pazartesi başlar, pazar biter (Türkiye'deki kullanım).
        var weekStart = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        var weekEnd = weekStart.AddDays(6);
        var monthStart = new DateOnly(day.Year, day.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var period = monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture);

        var t = repository.GetCollectionTotals(weekStart, weekEnd, monthStart, monthEnd, period);
        return new CollectionReportDto(day, weekStart, weekEnd,
            t.WeekCollected, t.WeekPaidCount, period, t.MonthCollected, t.MonthPaidCount,
            t.PeriodPending, t.PeriodPendingCount, t.TotalPending, t.TotalPendingCount, "TRY");
    }

    // Ek özellik: raporu Excel'de açılan CSV olarak verir.
    // Türkçe Excel ';' ayırıcı ve virgüllü ondalık bekler; UTF-8 BOM Türkçe harflerin bozulmamasını sağlar.
    public byte[] ExportCollectionCsv(DateOnly? date)
    {
        var report = GetCollectionReport(date);
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        string Money(decimal value) => value.ToString("0.00", tr);
        string Day(DateOnly value) => value.ToString("dd.MM.yyyy", tr);
        static string Cell(string value) => value.Contains(';') || value.Contains('"') ? $"\"{value.Replace("\"", "\"\"")}\"" : value;

        var csv = new StringBuilder();
        csv.AppendLine("Pulse Studio - Tahsilat raporu");
        csv.AppendLine($"Rapor tarihi;{Day(report.ReferenceDate)}");
        csv.AppendLine();
        csv.AppendLine("Kalem;Tarih aralığı;Kayıt sayısı;Tutar (TL)");
        csv.AppendLine($"Haftalık tahsilat;{Day(report.WeekStart)} - {Day(report.WeekEnd)};{report.WeekPaidCount};{Money(report.WeekCollected)}");
        csv.AppendLine($"Aylık tahsilat;{report.MonthPeriod};{report.MonthPaidCount};{Money(report.MonthCollected)}");
        csv.AppendLine($"Bekleyen aidat ({report.MonthPeriod} dönemi);{report.MonthPeriod};{report.MonthPendingCount};{Money(report.MonthPending)}");
        csv.AppendLine($"Bekleyen aidat (tüm dönemler);-;{report.TotalPendingCount};{Money(report.TotalPending)}");
        csv.AppendLine();
        csv.AppendLine("Üye no;Üye;Dönem;Tutar (TL);Durum;Ödeme tarihi");

        var names = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        var monthStart = new DateOnly(report.ReferenceDate.Year, report.ReferenceDate.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        // Detay: bu ay tahsil edilenler + bekleyen tüm aidatlar.
        var rows = repository.GetDues(null, null)
            .Where(d => d.IsPaid ? d.PaidAt >= monthStart && d.PaidAt <= monthEnd : true)
            .OrderBy(d => d.IsPaid).ThenBy(d => d.Period).ThenBy(d => d.MemberId);
        foreach (var due in rows)
            csv.AppendLine(string.Join(';', due.MemberId, Cell(names.GetValueOrDefault(due.MemberId, "")), due.Period,
                Money(due.Amount), due.IsPaid ? "Ödendi" : "Bekliyor", due.PaidAt is { } paid ? Day(paid) : ""));

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }
}
