using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Salon seçimi için kullanılabilecek salonları listeler.
[ApiController]
[Route("api/rooms")]
public class RoomsController(RoomService service) : ControllerBase
{
    [HttpGet("getRooms")]
    public ActionResult<IReadOnlyList<LookupDto>> GetRooms()
    {
        return Ok(service.GetRooms());
    }

    // 201: yeni kayıt oluştu. Location başlığı kaydın okunabileceği listeyi gösterir.
    [HttpPost("createRoom")]
    public ActionResult<LookupDto> Create(NameRequest request) => Created("/api/rooms/getRooms", service.Create(request));

    [HttpPut("updateRoom/{id:int}")]
    public ActionResult<LookupDto> Update(int id, NameRequest request) => Ok(service.Update(id, request));

    // Salonda oturum varsa servis ConflictException fırlatır; filtre bunu 409'a çevirir.
    [HttpDelete("deleteRoom/{id:int}")]
    public ActionResult<LookupDto> Delete(int id) => Ok(service.Delete(id));
}
