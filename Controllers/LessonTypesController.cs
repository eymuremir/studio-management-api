using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Ders türü seçim kutusuna gerekli kimlik ve ad listesini döndürür.
[ApiController]
[Route("api/lesson-types")]
public class LessonTypesController(LessonTypeService service) : ControllerBase
{
    [HttpGet("getLessonTypes")]
    public ActionResult<IReadOnlyList<LookupDto>> GetLessonTypes()
    {
        return Ok(service.GetLessonTypes());
    }

    // 201: yeni kayıt oluştu. Location başlığı kaydın okunabileceği listeyi gösterir.
    [HttpPost("createLessonType")]
    public ActionResult<LookupDto> Create(NameRequest request) => Created("/api/lesson-types/getLessonTypes", service.Create(request));

    [HttpPut("updateLessonType/{id:int}")]
    public ActionResult<LookupDto> Update(int id, NameRequest request) => Ok(service.Update(id, request));

    [HttpDelete("deleteLessonType/{id:int}")]
    public ActionResult<LookupDto> Delete(int id) => Ok(service.Delete(id));
}
