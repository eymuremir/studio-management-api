using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Eğitmen seçim listesi ve saatlik ücret isteklerini karşılar.
[ApiController]
[Route("api/trainers")]
public class TrainersController(TrainerService service) : ControllerBase
{
    [HttpGet("getTrainers")]
    public ActionResult<IReadOnlyList<LookupDto>> GetTrainers()
    {
        return Ok(service.GetTrainers());
    }

    [HttpGet("getTrainerFee/{id:int}")]
    public ActionResult<TrainerFeeDto> GetFee(int id)
    {
        return Ok(service.GetTrainerFee(id));
    }

    [HttpPut("updateTrainerFee/{id:int}")]
    public ActionResult<TrainerFeeDto> UpdateFee(int id, TrainerFeeRequest request)
    {
        return Ok(service.UpdateTrainerFee(id, request));
    }

    // 201: yeni kayıt oluştu. Location başlığı kaydın okunabileceği listeyi gösterir.
    [HttpPost("createTrainer")]
    public ActionResult<LookupDto> Create(TrainerCreateRequest request) => Created("/api/trainers/getTrainers", service.Create(request));

    [HttpPut("updateTrainer/{id:int}")]
    public ActionResult<LookupDto> Update(int id, NameRequest request) => Ok(service.Update(id, request));

    [HttpDelete("deleteTrainer/{id:int}")]
    public ActionResult<LookupDto> Delete(int id) => Ok(service.Delete(id));
}
