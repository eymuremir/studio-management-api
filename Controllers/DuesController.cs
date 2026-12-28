using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Aidat takibi: listeleme, ekleme, ödendi/bekliyor değiştirme ve hatalı kaydı silme.
// İş kuralları (ödeme tarihi, aynı dönem kontrolü) MembershipFeeService içindedir.
[ApiController]
[Route("api/dues")]
public class DuesController(MembershipFeeService fees) : ControllerBase
{
    // Örnek: /api/dues/getDues?period=2026-12&status=pending
    [HttpGet("getDues")]
    public ActionResult<IReadOnlyList<DueListItemDto>> GetDues([FromQuery] string? period, [FromQuery] string? status)
    {
        return Ok(fees.GetDues(period, status));
    }

    [HttpPost("createDue")]
    public ActionResult<DueListItemDto> Create(DueCreateRequest request)
    {
        // 201: yeni kayıt oluştu. Location başlığı bu aidatın okunabileceği adresi gösterir.
        var due = fees.CreateDue(request);
        return Created($"/api/members/getMemberDue/{due.MemberId}/{due.Period}", due);
    }

    [HttpPut("updateDueStatus/{memberId:int}/{period}")]
    public ActionResult<DueListItemDto> UpdateStatus(int memberId, string period, DueStatusRequest request)
    {
        return Ok(fees.UpdateDueStatus(memberId, period, request));
    }

    [HttpDelete("deleteDue/{memberId:int}/{period}")]
    public ActionResult<DueListItemDto> Delete(int memberId, string period)
    {
        return Ok(fees.DeleteDue(memberId, period));
    }
}
