using FitnessTracker.Models;

namespace FitnessTracker.Data;

internal static class DemoData
{
    internal static readonly (string Name, ExerciseKind Kind)[] DefaultExercises =
    [
        ("Приседания со штангой", ExerciseKind.Strength),
        ("Жим лёжа", ExerciseKind.Strength),
        ("Становая тяга", ExerciseKind.Strength),
        ("Выпады с гантелями", ExerciseKind.Strength),
        ("Тяга верхнего блока", ExerciseKind.Strength),
        ("Жим гантелей сидя", ExerciseKind.Strength),
        ("Отжимания", ExerciseKind.Strength),
        ("Подтягивания", ExerciseKind.Strength),
        ("Бег", ExerciseKind.Distance),
        ("Велосипед", ExerciseKind.Distance),
        ("Ходьба", ExerciseKind.Distance),
        ("Плавание", ExerciseKind.Distance),
        ("Йога", ExerciseKind.Timed),
        ("Растяжка", ExerciseKind.Timed),
        ("Планка", ExerciseKind.Timed)
    ];

    internal static IEnumerable<Workout> Workouts(List<Exercise> catalog, DateOnly today)
    {
        WorkoutExercise Lift(string name, int sets, int reps, decimal kg) => new()
        {
            ExerciseId = catalog.Single(e => e.Name == name).Id, Sets = sets, Reps = reps, WeightKg = kg
        };
        WorkoutExercise Move(string name, int minutes, decimal km = 0) => new()
        {
            ExerciseId = catalog.Single(e => e.Name == name).Id, Minutes = minutes, DistanceKm = km
        };

        for (var i = 0; i < 6; i++)
        {
            var date = today.AddDays(-7 * i);
            var legs = 60 - i * 5;
            yield return new Workout
            {
                Name = "Силовая на ноги", Date = date, Type = WorkoutType.Strength, Duration = legs,
                Calories = 420 - i * 35, Exercises = [Lift("Приседания со штангой", 4, 10, 70 - i * 5),
                    Lift("Выпады с гантелями", 3, 12, 14 - i), Lift("Становая тяга", 3, 8, 80 - i * 5)]
            };
            yield return new Workout
            {
                Name = "Утренний бег", Date = date.AddDays(-1), Type = WorkoutType.Run, Duration = 35 + i,
                Calories = 315 - i * 15, Exercises = [Move("Бег", 35 + i, 5.5m - i * 0.3m)]
            };
            yield return new Workout
            {
                Name = "Йога и растяжка", Date = date.AddDays(-3), Type = WorkoutType.Yoga, Duration = 45,
                Calories = 155, Exercises = [Move("Йога", 35), Move("Растяжка", 10)]
            };
            yield return new Workout
            {
                Name = "Велопрогулка", Date = date.AddDays(-4), Type = WorkoutType.Cycling,
                Duration = 75 - i * 5, Calories = 540 - i * 30, Exercises = [Move("Велосипед", 75 - i * 5, 23.2m - i)]
            };
            if (i % 2 == 0)
                yield return new Workout
                {
                    Name = "Спина и плечи", Date = date.AddDays(-6), Type = WorkoutType.Strength, Duration = 50,
                    Calories = 350, Exercises = [Lift("Тяга верхнего блока", 4, 12, 45 - i * 2),
                        Lift("Жим гантелей сидя", 3, 10, 16 - i), Lift("Подтягивания", 3, 8, 0)]
                };
        }
    }

    internal static IEnumerable<Measurement> Measurements(DateOnly today)
    {
        decimal[] weights = [76.3m, 76.6m, 76.4m, 76.9m, 77.3m, 77.2m, 77.4m, 77.7m,
            77.3m, 77.8m, 78.1m, 78.4m, 78.2m, 78.6m, 78.5m];
        return weights.Select((value, i) => new Measurement { Date = today.AddDays(-1 - i * 3), WeightKg = value });
    }
}
