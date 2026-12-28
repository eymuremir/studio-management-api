using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Programı listeler; oturum ve üye–oturum kaydı isteklerini ilgili servise iletir.
[ApiController]
[Route("api/sessions")]
public class SessionsController(SessionService service, SessionRegistrationService registrations) : ControllerBase
{
    [HttpGet("getTodaySessions")]
    public ActionResult<IReadOnlyList<TodaySessionDto>> GetToday()
    {
        return Ok(service.GetToday());
    }

    [HttpGet("getSessions")]
    public ActionResult<IReadOnlyList<SessionDto>> GetSessions([FromQuery] DateOnly? date, [FromQuery] int? roomId)
        => Ok(service.GetSessions(date, roomId));

    [HttpGet("getSessionById/{id:int}")]
    public ActionResult<SessionDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    [HttpPost("createSession")]
    public ActionResult<SessionDto> Create(SessionRequest request)
    {
        var session = service.Create(request);
        // 201 yanıtının Location başlığı, yeni oturumun okunabileceği adresi gösterir.
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    [HttpPut("updateSession/{id:int}")]
    public ActionResult<SessionDto> Update(int id, SessionRequest request)
    {
        return Ok(service.Update(id, request));
    }

    [HttpDelete("deleteSession/{id:int}")]
    public ActionResult<SessionDto> Delete(int id)
    {
        return Ok(service.Delete(id));
    }

    [HttpGet("getSessionMembers/{id:int}")]
    public ActionResult<SessionMembersDto> GetMembers(int id)
    {
        return Ok(registrations.GetMembers(id));
    }

    [HttpPost("addSessionMember/{id:int}")]
    public ActionResult<SessionMembersDto> AddMember(int id, SessionMemberRequest request)
    {
        return Ok(registrations.AddMember(id, request));
    }

    // İki kimlik birlikte gelir: hangi oturumdan hangi üyenin kaydı kaldırılacak.
    [HttpDelete("deleteSessionMember/{id:int}/{memberId:int}")]
    public ActionResult<SessionMembersDto> DeleteMember(int id, int memberId)
    {
        return Ok(registrations.RemoveMember(id, memberId));
    }
}
