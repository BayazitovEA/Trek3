namespace FitnessTracker.Models;

// Одна строка соответствует группе одинаковых подходов или одной кардионагрузке.
public sealed class WorkoutExercise
{
    public int ExerciseId { get; set; }
    public int Sets { get; set; } = 1;
    public int Reps { get; set; } = 10;
    public decimal WeightKg { get; set; }
    public decimal DistanceKm { get; set; }
    public int Minutes { get; set; } = 10;

    public void Validate(ExerciseKind kind)
    {
        if (kind == ExerciseKind.Strength)
        {
            if (Sets is < 1 or > 100 || Reps is < 1 or > 1000)
                throw new ValidationError("Укажите от 1 до 100 подходов и от 1 до 1000 повторений.");
            if (WeightKg is < 0 or > 1000)
                throw new ValidationError("Вес должен быть от 0 до 1000 кг.");
        }
        else
        {
            if (Minutes is < 1 or > 1440)
                throw new ValidationError("Укажите продолжительность упражнения в минутах.");
            if (kind == ExerciseKind.Distance && DistanceKm is <= 0 or > 1000)
                throw new ValidationError("Укажите дистанцию больше 0 и до 1000 км.");
        }
    }

    public WorkoutExercise Copy() => (WorkoutExercise)MemberwiseClone();
}
