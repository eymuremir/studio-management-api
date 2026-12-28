using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Eğitmen listesini ve saatlik ücret bilgisini yönetir.
public class TrainerService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetTrainers()
    {
        return repository.GetTrainers()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public TrainerFeeDto GetTrainerFee(int id)
    {
        var trainer = repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
        return new TrainerFeeDto(trainer.Id, trainer.HourlyFee, "TRY");
    }

    public TrainerFeeDto UpdateTrainerFee(int id, TrainerFeeRequest request)
    {
        var trainer = repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
        var amount = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        repository.UpdateTrainer(trainer with { HourlyFee = amount });
        return GetTrainerFee(id);
    }

    public LookupDto Create(TrainerCreateRequest request)
    {
        var name = CatalogRules.Name(request.Name, "Eğitmen adı");
        var fee = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        var trainer = repository.AddTrainer(name, fee);
        return new LookupDto(trainer.Id, trainer.Name);
    }

    public LookupDto Update(int id, NameRequest request)
    {
        var name = CatalogRules.Name(request.Name, "Eğitmen adı");
        _ = repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
        repository.UpdateTrainerName(id, name);
        return new LookupDto(id, name);
    }

    public LookupDto Delete(int id)
    {
        var trainer = repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
        // İş kuralı: oturumu olan eğitmen silinmez.
        var sessionCount = repository.CountSessionsOfTrainer(id);
        if (sessionCount > 0)
            throw new ConflictException($"{trainer.Name} silinemez: {sessionCount} oturumun eğitmeni. Önce oturumları başka eğitmene verin veya silin.");
        repository.DeleteTrainer(id);
        return new LookupDto(trainer.Id, trainer.Name);
    }
}
