using FitnessTracker.Data;
using FitnessTracker.Models;

namespace FitnessTracker.Services;

// Экземпляр принадлежит одному подключению Blazor. У вкладок нет общего текущего пользователя.
public sealed class Tracker(FitnessRepository repository)
{
    public User Current { get; private set; } = null!;
    public List<User> Users { get; private set; } = [];
    public List<Workout> Workouts { get; private set; } = [];
    public List<Exercise> Exercises { get; private set; } = [];
    public List<Measurement> Measurements { get; private set; } = [];

    public void Load(int userId)
    {
        Users = repository.Users();
        Current = Users.FirstOrDefault(u => u.Id == userId) ?? Users.First();
        Workouts = repository.Workouts(Current.Id);
        Exercises = repository.Exercises(Current.Id);
        Measurements = repository.Measurements(Current.Id);
    }

    public void Save(User user) => Load(repository.Save(user));
    public void Save(Workout workout)
    {
        repository.Save(Current.Id, workout);
        Workouts = repository.Workouts(Current.Id);
    }

    public void Delete(Workout workout)
    {
        repository.DeleteWorkout(Current.Id, workout.Id);
        Workouts = repository.Workouts(Current.Id);
    }

    public int Save(Exercise exercise)
    {
        var id = repository.Save(Current.Id, exercise);
        Exercises = repository.Exercises(Current.Id);
        return id;
    }

    public void Delete(Exercise exercise)
    {
        repository.DeleteExercise(Current.Id, exercise.Id);
        Exercises = repository.Exercises(Current.Id);
    }

    public void Save(Measurement point)
    {
        repository.Save(Current.Id, point);
        Measurements = repository.Measurements(Current.Id);
    }

    public void Delete(Measurement point)
    {
        repository.DeleteMeasurement(Current.Id, point.Id);
        Measurements = repository.Measurements(Current.Id);
    }
}
