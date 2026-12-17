namespace FitnessTracker.Models;

public enum ExerciseKind { Strength, Distance, Timed }

public sealed class Exercise
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public ExerciseKind Kind { get; set; }

    public void Validate()
    {
        Name = Name.Trim();
        if (Name.Length is < 1 or > 60)
            throw new ValidationError("Введите название упражнения длиной до 60 символов.");
        if (!Enum.IsDefined(Kind))
            throw new ValidationError("Выберите формат упражнения.");
    }
}
