using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

// Seçim listeleriyle eğitmen ücreti için API’nin aldığı ve gönderdiği alanları tanımlar.
public record LookupDto(int Id, string Name);

// Salon, ders türü ekleme/güncelleme ve eğitmen adı güncelleme için tek alan: ad.
public class NameRequest
{
    public string? Name { get; set; }
}

// Yeni eğitmen eklerken ad ve saatlik ücret birlikte alınır.
public class TrainerCreateRequest
{
    public string? Name { get; set; }
    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    public decimal? HourlyFee { get; set; }
}
public record TrainerFeeDto(int TrainerId, decimal HourlyFee, string Currency);

public class TrainerFeeRequest
{
    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}
