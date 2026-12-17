using FitnessTracker.Models;

namespace FitnessTracker.Services;

public enum Metric { Minutes, Calories, Count }
public record DayStats(DateOnly Date, int Count, int Minutes, int Calories)
{
    public int Value(Metric metric) => metric switch
    {
        Metric.Minutes => Minutes,
        Metric.Calories => Calories,
        _ => Count
    };
}

public record ProgressPoint(DateOnly Date, decimal Value);

public static class Statistics
{
    public static DateOnly Monday(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public static int ThisWeek(IEnumerable<Workout> workouts, DateOnly today)
    {
        var start = Monday(today);
        return workouts.Count(w => w.Date >= start && w.Date <= today);
    }

    // Пустые дни тоже входят в шкалу времени.
    public static DayStats[] Days(IEnumerable<Workout> workouts, DateOnly end, int length)
    {
        var byDate = workouts.ToLookup(w => w.Date);
        return Enumerable.Range(1 - length, length).Select(offset =>
        {
            var date = end.AddDays(offset);
            var day = byDate[date];
            return new DayStats(date, day.Count(), day.Sum(w => w.Duration), day.Sum(w => w.Calories));
        }).ToArray();
    }

    public static ProgressPoint[] ExerciseHistory(IEnumerable<Workout> workouts, Exercise exercise, bool repetitions)
    {
        return workouts.SelectMany(w => w.Exercises.Where(e => e.ExerciseId == exercise.Id)
                .Select(e => (w.Date, Item: e)))
            .GroupBy(row => row.Date).OrderBy(g => g.Key)
            .Select(g => new ProgressPoint(g.Key, exercise.Kind switch
            {
                ExerciseKind.Distance => g.Sum(r => r.Item.DistanceKm),
                ExerciseKind.Timed => g.Sum(r => r.Item.Minutes),
                _ when repetitions => g.Sum(r => r.Item.Reps * r.Item.Sets),
                _ => g.Max(r => r.Item.WeightKg)
            })).ToArray();
    }
}
