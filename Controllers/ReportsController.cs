using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Tahsilat raporunu JSON olarak ve CSV dosyası olarak verir.
[ApiController]
[Route("api/reports")]
public class ReportsController(ReportService reports) : ControllerBase
{
    // Örnek: /api/reports/getCollectionReport?date=2026-12-21 (tarih yoksa bugün)
    [HttpGet("getCollectionReport")]
    public ActionResult<CollectionReportDto> GetCollectionReport([FromQuery] DateOnly? date)
    {
        return Ok(reports.GetCollectionReport(date));
    }

    // Dosya olarak indirilir; Content-Disposition başlığı tarayıcıya "kaydet" dedirtir.
    [HttpGet("exportCollectionCsv")]
    public IActionResult ExportCollectionCsv([FromQuery] DateOnly? date)
    {
        var bytes = reports.ExportCollectionCsv(date);
        var name = $"pulse-tahsilat-{(date ?? DateOnly.FromDateTime(DateTime.Today)):yyyy-MM-dd}.csv";
        return File(bytes, "text/csv; charset=utf-8", name);
    }
}
