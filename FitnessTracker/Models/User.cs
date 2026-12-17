namespace FitnessTracker.Models;

public sealed class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int WeeklyGoal { get; set; } = 4;
    public bool IsDemo { get; set; }

    public void Validate()
    {
        Name = Name.Trim();
        if (Name.Length is < 1 or > 40)
            throw new ValidationError("Введите имя длиной до 40 символов.");
        if (WeeklyGoal is < 1 or > 30)
            throw new ValidationError("Цель должна быть от 1 до 30 тренировок в неделю.");
    }
}
