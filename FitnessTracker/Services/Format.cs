using System.Globalization;
using FitnessTracker.Models;

namespace FitnessTracker.Services;

public static class Format
{
    public static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    public static string Iso(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Number(decimal value) => value.ToString("#,0.##", Ru);
    public static string FullDate(DateOnly day) => day.ToString("d MMMM yyyy", Ru);
    public static string ShortDate(DateOnly day) => day == Today ? "Сегодня" : day == Today.AddDays(-1)
        ? "Вчера" : day.ToString(day.Year == Today.Year ? "d MMMM" : "d MMM yyyy", Ru);
    public static string Weekday(DateOnly day, bool full = false)
        => Ru.TextInfo.ToTitleCase(day.ToString(full ? "dddd" : "ddd", Ru));
    public static string Duration(int minutes) => minutes < 60 ? $"{minutes} мин"
        : minutes % 60 == 0 ? $"{minutes / 60} ч" : $"{minutes / 60} ч {minutes % 60} мин";
    public static string Initials(string name) => string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Take(2).Select(s => char.ToUpper(s[0], Ru)));
    public static string Trainings(int n) => n % 100 is 11 or 12 or 13 or 14 ? "тренировок"
        : (n % 10) switch { 1 => "тренировка", 2 or 3 or 4 => "тренировки", _ => "тренировок" };
    public static string Title(this WorkoutType type) => type switch
    {
        WorkoutType.Strength => "Силовая", WorkoutType.Run => "Бег", WorkoutType.Yoga => "Йога",
        WorkoutType.Cycling => "Велосипед", _ => "Другое"
    };
    public static string Title(this ExerciseKind type) => type switch
    {
        ExerciseKind.Strength => "Подходы и повторения",
        ExerciseKind.Distance => "Дистанция и время", _ => "Время"
    };
    public static string IconName(this WorkoutType type) => type switch
    {
        WorkoutType.Strength => "dumbbell", WorkoutType.Run => "run", WorkoutType.Yoga => "lotus",
        WorkoutType.Cycling => "bike", _ => "pulse"
    };
    public static string Details(this WorkoutExercise item, ExerciseKind type) => type switch
    {
        ExerciseKind.Strength => $"{item.Sets} × {item.Reps}" + (item.WeightKg > 0 ? $" · {Number(item.WeightKg)} кг" : ""),
        ExerciseKind.Distance => $"{Number(item.DistanceKm)} км · {item.Minutes} мин",
        _ => $"{item.Minutes} мин"
    };
}
