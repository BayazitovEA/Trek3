using FitnessTracker.Data;
using FitnessTracker.Models;
using FitnessTracker.Services;
using Microsoft.Data.Sqlite;

namespace FitnessTracker.Tests;

public sealed class TrackerTests : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
    private readonly FitnessRepository _repository;
    private readonly int _userId;
    public TrackerTests()
    {
        _repository = new FitnessRepository(_file);
        _repository.Initialize();
        _userId = _repository.Save(new User { Name = "Спортсмен" });
    }

    [Fact]
    public void DemoIsCreatedOnlyOnceAndNewProfilesAreEmpty()
    {
        _repository.Initialize();
        var demo = Assert.Single(_repository.Users().Where(u => u.IsDemo));
        Assert.NotEmpty(_repository.Workouts(demo.Id));
        Assert.Empty(_repository.Workouts(_userId));
        Assert.Empty(_repository.Measurements(_userId));
        Assert.NotEmpty(_repository.Exercises(_userId));
    }

    [Fact]
    public void JournalPersistsAcrossConnectionsAndSupportsEdits()
    {
        var exerciseId = _repository.Save(_userId, new Exercise { Name = "Тест" });
        var id = _repository.Save(_userId, new Workout
        {
            Name = "Силовая", Notes = "Заметка о тренировке", Exercises = [new WorkoutExercise { ExerciseId = exerciseId, WeightKg = 32.5m }]
        });
        var workout = Assert.Single(new FitnessRepository(_file).Workouts(_userId));
        Assert.Equal(id, workout.Id);
        Assert.Equal("Заметка о тренировке", workout.Notes);
        Assert.Equal(32.5m, Assert.Single(workout.Exercises).WeightKg);
        Assert.Throws<ValidationError>(() => _repository.DeleteExercise(_userId, exerciseId));
        workout.Duration = 75;
        workout.Exercises[0].Reps = 15;
        _repository.Save(_userId, workout);
        var saved = Assert.Single(_repository.Workouts(_userId));
        Assert.Equal(75, saved.Duration);
        Assert.Equal(15, Assert.Single(saved.Exercises).Reps);
        _repository.DeleteWorkout(_userId, id);
        Assert.Empty(_repository.Workouts(_userId));
        _repository.DeleteExercise(_userId, exerciseId);
    }

    [Fact]
    public void InvalidEditDoesNotChangeHistory()
    {
        var id = _repository.Save(_userId, new Workout { Name = "Ходьба" });
        var invalid = new Workout { Id = id, Name = "Бег", Duration = 0 };
        Assert.Throws<ValidationError>(() => _repository.Save(_userId, invalid));
        invalid.Duration = 60;
        invalid.Date = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        Assert.Throws<ValidationError>(() => _repository.Save(_userId, invalid));
        Assert.Equal("Ходьба", Assert.Single(_repository.Workouts(_userId)).Name);
    }

    [Fact]
    public void OtherProfilesCannotModifyWorkoutsOrUseForeignExercises()
    {
        var demo = _repository.Users().Single(u => u.IsDemo);
        var foreign = _repository.Workouts(demo.Id).First();
        Assert.Throws<ValidationError>(() => _repository.Save(_userId, foreign));
        foreign.Exercises.Clear();
        Assert.Throws<ValidationError>(() => _repository.Save(_userId, foreign));
        _repository.DeleteWorkout(_userId, foreign.Id);
        Assert.Contains(_repository.Workouts(demo.Id), w => w.Id == foreign.Id);
    }

    [Fact]
    public void OneMeasurementPerDayCanBeEditedAndRemoved()
    {
        var m = new Measurement { WeightKg = 72.35m };
        _repository.Save(_userId, m);
        Assert.Throws<ValidationError>(() => _repository.Save(_userId, m));
        var stored = Assert.Single(_repository.Measurements(_userId));
        Assert.Equal(72.35m, stored.WeightKg);
        stored.WeightKg = 72.1m;
        _repository.Save(_userId, stored);
        Assert.Equal(72.1m, Assert.Single(_repository.Measurements(_userId)).WeightKg);
        _repository.DeleteMeasurement(_userId, stored.Id);
        Assert.Empty(_repository.Measurements(_userId));
    }

    [Fact]
    public void ProfileGoalPersistsAndExerciseNamesAreUniqueWithinOneProfile()
    {
        var user = _repository.Users().Single(u => u.Id == _userId);
        user.WeeklyGoal = 6;
        _repository.Save(user);
        Assert.Equal(6, _repository.Users().Single(u => u.Id == _userId).WeeklyGoal);
        Assert.Throws<ValidationError>(() => _repository.Save(_userId, new Exercise { Name = "  бЕг " }));
        var id = _repository.Save(_userId, new Exercise { Name = "Гребля", Kind = ExerciseKind.Distance });
        var demo = _repository.Users().Single(u => u.IsDemo);
        Assert.DoesNotContain(_repository.Exercises(demo.Id), e => e.Id == id);
    }

    [Fact]
    public void DistanceAndTimeAreTrackedSeparately()
    {
        var run = _repository.Exercises(_userId).First(e => e.Kind == ExerciseKind.Distance);
        var stretch = _repository.Exercises(_userId).First(e => e.Kind == ExerciseKind.Timed);
        var session = new Workout
        {
            Name = "Пробежка и заминка", Duration = 40, Type = WorkoutType.Run,
            Exercises = [new WorkoutExercise { ExerciseId = run.Id, DistanceKm = 4.25m, Minutes = 30 },
                         new WorkoutExercise { ExerciseId = stretch.Id, Minutes = 10 }]
        };
        _repository.Save(_userId, session);
        _repository.Save(_userId, session);
        var all = _repository.Workouts(_userId);
        Assert.Equal(8.5m, Assert.Single(Statistics.ExerciseHistory(all, run, false)).Value);
        Assert.Equal(20m, Assert.Single(Statistics.ExerciseHistory(all, stretch, false)).Value);
    }

    [Fact]
    public void BadExerciseDoesNotOverwriteExistingWorkout()
    {
        var id = _repository.Save(_userId, new Workout { Name = "Тренировка" });
        var run = _repository.Exercises(_userId).First(e => e.Kind == ExerciseKind.Distance);
        var draft = new Workout
        {
            Id = id, Name = "Бег", Duration = 15,
            Exercises = [new WorkoutExercise { ExerciseId = run.Id, Minutes = 16, DistanceKm = 3 }]
        };
        Assert.Throws<ValidationError>(() => _repository.Save(_userId, draft));
        draft.Exercises[0].Minutes = 15;
        draft.Exercises[0].DistanceKm = 0;
        Assert.Throws<ValidationError>(() => _repository.Save(_userId, draft));
        Assert.Equal("Тренировка", Assert.Single(_repository.Workouts(_userId)).Name);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_file);
    }
}

public class StatisticsTests
{
    [Fact]
    public void EditingACopyKeepsOriginalSetsIntact()
    {
        var original = new Workout { Exercises = [new WorkoutExercise { Sets = 3 }] };
        var copy = original.Copy();
        copy.Exercises[0].Sets = 5;
        copy.Exercises.Clear();
        Assert.Equal(3, Assert.Single(original.Exercises).Sets);
    }

    [Fact]
    public void WeekStartsOnMondayEvenAtYearBoundary()
    {
        var today = new DateOnly(2026, 1, 4);
        Assert.Equal(new DateOnly(2025, 12, 29), Statistics.Monday(today));
        var workouts = new[] { new Workout { Date = today.AddDays(-7) }, new Workout { Date = today },
            new Workout { Date = today.AddDays(-6) }, new Workout { Date = today.AddDays(1) } };
        Assert.Equal(2, Statistics.ThisWeek(workouts, today));
    }

    [Fact]
    public void DailyStatisticsIncludeRestAndSumMultipleWorkouts()
    {
        var today = new DateOnly(2026, 10, 10);
        var data = Statistics.Days([new Workout { Date = today, Duration = 12, Calories = 90 },
            new Workout { Date = today, Duration = 18, Calories = 130 }], today, 7);
        Assert.Equal(7, data.Length);
        Assert.Equal(0, data[0].Count);
        Assert.Equal(new DayStats(today, 2, 30, 220), data[^1]);
    }

    [Fact]
    public void StrengthProgressUsesMaximumWeightAndTotalRepetitions()
    {
        var exercise = new Exercise { Id = 15 };
        var workout = new Workout { Exercises = [
            new WorkoutExercise { ExerciseId = 15, WeightKg = 30, Sets = 2, Reps = 8 },
            new WorkoutExercise { ExerciseId = 15, WeightKg = 32.5m, Sets = 1, Reps = 6 },
            new WorkoutExercise { ExerciseId = 3, WeightKg = 90 }] };
        Assert.Equal(32.5m, Assert.Single(Statistics.ExerciseHistory([workout], exercise, false)).Value);
        Assert.Equal(22, Assert.Single(Statistics.ExerciseHistory([workout], exercise, true)).Value);
    }
}
