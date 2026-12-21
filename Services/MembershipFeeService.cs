using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Varsayılan aylık aidatı ve her aya ait gerçek ödeme kaydını ayrı yönetir.
public class MembershipFeeService(IStudioRepository repository, MemberService members, StudioClock clock)
{
    public MonthlyFeeDto GetMonthlyFee(int id) => new(id, members.GetRequiredMember(id).MonthlyFee, "TRY");

    // Aylık aidat tutarını değiştirir; örneğin Aralık ayına ait bir ödeme kaydı oluşturmaz.
    public MonthlyFeeDto UpdateMonthlyFee(int id, MonthlyFeeRequest request)
    {
        members.GetRequiredMember(id);
        repository.UpdateMonthlyFee(id, InputRules.Money(request.MonthlyFee, "Aylık aidat"));
        return GetMonthlyFee(id);
    }

    public MembershipDueDto GetDue(int id, string period)
    {
        var member = members.GetRequiredMember(id);
        ValidatePeriod(period);
        var due = repository.GetDue(id, period);
        // Kayıt yoksa sadece önerilen tutar gösterilir; ödeme yapılmış sayılmaz.
        return new MembershipDueDto(id, period, due?.Amount ?? member.MonthlyFee,
            due?.IsPaid ?? false, due is not null, "TRY", due?.PaidAt);
    }

    public MembershipDueDto UpdateDue(int id, string period, MembershipDueRequest request)
    {
        members.GetRequiredMember(id);
        ValidatePeriod(period);
        var amount = InputRules.Money(request.Amount, "Dönem tutarı");
        if (request.IsPaid is null) throw new ValidationException("isPaid alanı zorunludur.");
        var existing = repository.GetDue(id, period);
        repository.SaveDue(new MembershipDue(id, period, amount, request.IsPaid.Value, PaidAtFor(existing, request.IsPaid.Value)));
        return GetDue(id, period);
    }

    // Ödeme tarihi kullanıcıdan alınmaz, API belirler:
    // bekliyor → boş; yeni ödendi → bugün (İstanbul); zaten ödenmişse → eski tarih korunur.
    private DateOnly? PaidAtFor(MembershipDue? existing, bool isPaid)
    {
        if (!isPaid) return null;
        if (existing is { IsPaid: true, PaidAt: not null }) return existing.PaidAt;
        return clock.Today;
    }

    // Aidat takip listesi. status: "paid" (ödendi), "pending" (bekliyor) veya boş (hepsi).
    public IReadOnlyList<DueListItemDto> GetDues(string? period, string? status)
    {
        if (!string.IsNullOrWhiteSpace(period)) ValidatePeriod(period);
        bool? isPaid = status switch
        {
            null or "" => null,
            "paid" => true,
            "pending" => false,
            _ => throw new ValidationException("Durum 'paid' veya 'pending' olmalıdır.")
        };
        var names = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        return repository.GetDues(string.IsNullOrWhiteSpace(period) ? null : period, isPaid)
            .Select(due => ToListItem(due, names.GetValueOrDefault(due.MemberId, $"Üye #{due.MemberId}")))
            .ToArray();
    }

    public DueListItemDto CreateDue(DueCreateRequest request)
    {
        var member = members.GetRequiredMember(request.MemberId ?? throw new ValidationException("Üye seçimi zorunludur."));
        var period = request.Period ?? "";
        ValidatePeriod(period);
        var amount = InputRules.Money(request.Amount, "Aidat tutarı");
        // Aynı üye + dönem için kayıt varsa üzerine yazmayız; kullanıcı durumu listeden değiştirir.
        if (repository.GetDue(member.Id, period) is not null)
            throw new ConflictException($"{member.Name} için {period} dönemine ait aidat zaten var. Listeden durumunu değiştirin veya silin.");
        var due = new MembershipDue(member.Id, period, amount, request.IsPaid, PaidAtFor(null, request.IsPaid));
        repository.SaveDue(due);
        return ToListItem(due, member.Name);
    }

    public DueListItemDto UpdateDueStatus(int memberId, string period, DueStatusRequest request)
    {
        var member = members.GetRequiredMember(memberId);
        ValidatePeriod(period);
        var existing = repository.GetDue(memberId, period) ?? throw new KeyNotFoundException("Aidat kaydı bulunamadı.");
        var isPaid = request.IsPaid ?? throw new ValidationException("isPaid alanı zorunludur.");
        var updated = existing with { IsPaid = isPaid, PaidAt = PaidAtFor(existing, isPaid) };
        repository.SaveDue(updated);
        return ToListItem(updated, member.Name);
    }

    public DueListItemDto DeleteDue(int memberId, string period)
    {
        var member = members.GetRequiredMember(memberId);
        ValidatePeriod(period);
        var existing = repository.GetDue(memberId, period) ?? throw new KeyNotFoundException("Aidat kaydı bulunamadı.");
        repository.DeleteDue(memberId, period);
        return ToListItem(existing, member.Name);
    }

    private static DueListItemDto ToListItem(MembershipDue due, string memberName) =>
        new(due.MemberId, memberName, due.Period, due.Amount, due.IsPaid, due.PaidAt, "TRY");

    private static void ValidatePeriod(string period)
    {
        if (period.Length != 7 || !DateOnly.TryParseExact(period + "-01", "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new ValidationException("Dönem yyyy-MM biçiminde olmalıdır; örnek: 2026-12.");
    }
}
