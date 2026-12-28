using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Üyelerin oturum kayıtlarını yönetir: oturuma üye ekler, listeler ve yanlış kaydı kaldırır.
public class SessionRegistrationService(IStudioRepository repository, MemberService members)
{
    public SessionMembersDto GetMembers(int sessionId)
    {
        RequireSession(sessionId);
        var list = repository.GetSessionMembers(sessionId).Select(x => new MemberDto(x.Id, x.Name)).ToArray();
        return new SessionMembersDto(sessionId, list);
    }

    public SessionMembersDto AddMember(int sessionId, SessionMemberRequest request)
    {
        RequireSession(sessionId);
        var member = members.GetRequiredMember(request.MemberId);
        if (IsRegistered(sessionId, member.Id))
            throw new ConflictException($"{member.Name} bu oturuma zaten kayıtlı.");
        repository.AddSessionRegistration(sessionId, member.Id);
        return GetMembers(sessionId);
    }

    // Yalnızca üye ile oturum arasındaki bağ silinir. Üye, oturum ve diğer kayıtlar
    // korunur; sonuçta oturumda kalan üyeler döndürülür.
    public SessionMembersDto RemoveMember(int sessionId, int memberId)
    {
        RequireSession(sessionId);
        members.GetRequiredMember(memberId);
        if (!IsRegistered(sessionId, memberId))
            throw new KeyNotFoundException("Bu üyenin bu oturumda kaydı yok.");
        repository.DeleteSessionRegistration(sessionId, memberId);
        return GetMembers(sessionId);
    }

    private bool IsRegistered(int sessionId, int memberId) =>
        repository.GetSessionMembers(sessionId).Any(x => x.Id == memberId);

    private void RequireSession(int id)
    {
        if (repository.GetSession(id) is null) throw new KeyNotFoundException("Oturum bulunamadı.");
    }
}
