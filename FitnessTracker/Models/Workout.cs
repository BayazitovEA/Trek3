namespace FitnessTracker.Models;

public enum WorkoutType { Strength, Run, Yoga, Cycling, Other }

public sealed class Workout
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public WorkoutType Type { get; set; }
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public int Duration { get; set; } = 45;
    public int Calories { get; set; }
    public string Notes { get; set; } = "";
    public List<WorkoutExercise> Exercises { get; set; } = [];

    public void Validate(IReadOnlyCollection<Exercise> catalog)
    {
        Name = Name.Trim();
        Notes = Notes.Trim();
        if (Name.Length is < 1 or > 80)
            throw new ValidationError("Введите название тренировки длиной до 80 символов.");
        if (!Enum.IsDefined(Type))
            throw new ValidationError("Выберите тип тренировки.");
        if (Date < new DateOnly(1900, 1, 1) || Date > DateOnly.FromDateTime(DateTime.Today))
            throw new ValidationError("Укажите дату с 1900 года по сегодняшний день.");
        if (Duration is < 1 or > 1440)
            throw new ValidationError("Укажите длительность от 1 до 1440 минут.");
        if (Calories is < 0 or > 30000)
            throw new ValidationError("Количество калорий должно быть от 0 до 30 000.");
        if (Notes.Length > 500)
            throw new ValidationError("Сократите заметку до 500 символов.");

        foreach (var item in Exercises)
        {
            var exercise = catalog.FirstOrDefault(e => e.Id == item.ExerciseId)
                ?? throw new ValidationError("Упражнение недоступно. Выберите его заново.");
            item.Validate(exercise.Kind);
            if (exercise.Kind != ExerciseKind.Strength && item.Minutes > Duration)
                throw new ValidationError("Упражнение не может длиться дольше тренировки.");
        }
    }

    public Workout Copy()
    {
        var copy = (Workout)MemberwiseClone();
        copy.Exercises = Exercises.Select(e => e.Copy()).ToList();
        return copy;
    }
}
