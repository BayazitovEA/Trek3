namespace FitnessTracker.Models;

public sealed class Measurement
{
    public int Id { get; set; }
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public decimal WeightKg { get; set; }

    public void Validate()
    {
        if (Date < new DateOnly(1900, 1, 1) || Date > DateOnly.FromDateTime(DateTime.Today))
            throw new ValidationError("Укажите дату с 1900 года по сегодняшний день.");
        if (WeightKg is <= 0 or > 1000)
            throw new ValidationError("Укажите вес больше 0 и до 1000 кг.");
    }
}
