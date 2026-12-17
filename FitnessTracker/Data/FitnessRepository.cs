using System.Globalization;
using FitnessTracker.Models;
using Microsoft.Data.Sqlite;

namespace FitnessTracker.Data;

public sealed class FitnessRepository(string path)
{
    private readonly string _connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = Path.GetFullPath(path),
        ForeignKeys = true
    }.ToString();

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static SqliteCommand Command(SqliteConnection db, string sql, params object[] args)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        for (var i = 0; i < args.Length; i++)
            cmd.Parameters.AddWithValue($"@p{i}", args[i]);
        return cmd;
    }

    private static void Execute(SqliteConnection db, string sql, params object[] args)
    {
        using var cmd = Command(db, sql, args);
        cmd.ExecuteNonQuery();
    }

    private static int Scalar(SqliteConnection db, string sql, params object[] args)
    {
        using var cmd = Command(db, sql, args);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private static List<T> Query<T>(SqliteConnection db, string sql, Func<SqliteDataReader, T> read, params object[] args)
    {
        using var cmd = Command(db, sql, args);
        using var rows = cmd.ExecuteReader();
        var result = new List<T>();
        while (rows.Read()) result.Add(read(rows));
        return result;
    }

    private static DateOnly Date(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var db = Open();
        using var transaction = db.BeginTransaction();
        Execute(db, """
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, WeeklyGoal INTEGER NOT NULL,
                IsDemo INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE IF NOT EXISTS Exercises (
                Id INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL REFERENCES Users(Id),
                Name TEXT NOT NULL, Kind INTEGER NOT NULL, UNIQUE(UserId, Name));
            CREATE TABLE IF NOT EXISTS Workouts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL REFERENCES Users(Id),
                Name TEXT NOT NULL, Type INTEGER NOT NULL, Day TEXT NOT NULL, Duration INTEGER NOT NULL,
                Calories INTEGER NOT NULL, Notes TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS WorkoutExercises (
                Id INTEGER PRIMARY KEY, WorkoutId INTEGER NOT NULL REFERENCES Workouts(Id) ON DELETE CASCADE,
                ExerciseId INTEGER NOT NULL REFERENCES Exercises(Id), Sets INTEGER NOT NULL,
                Reps INTEGER NOT NULL, WeightKg TEXT NOT NULL, DistanceKm TEXT NOT NULL, Minutes INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS Measurements (
                Id INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL REFERENCES Users(Id),
                Day TEXT NOT NULL, WeightKg TEXT NOT NULL, UNIQUE(UserId, Day));
            CREATE INDEX IF NOT EXISTS IX_Workouts ON Workouts(UserId, Day);
            CREATE INDEX IF NOT EXISTS IX_Items ON WorkoutExercises(WorkoutId);
            """);
        if (Scalar(db, "SELECT COUNT(*) FROM Users") == 0)
        {
            var id = InsertUser(db, new User { Name = "Алексей Смирнов", IsDemo = true });
            var catalog = ReadExercises(db, id);
            var today = DateOnly.FromDateTime(DateTime.Today);
            foreach (var workout in DemoData.Workouts(catalog, today))
            {
                workout.Validate(catalog);
                WriteWorkout(db, id, workout);
            }
            foreach (var point in DemoData.Measurements(today))
                Execute(db, "INSERT INTO Measurements(UserId, Day, WeightKg) VALUES(@p0,@p1,@p2)",
                    id, Iso(point.Date), point.WeightKg);
        }
        transaction.Commit();
    }

    private static int InsertUser(SqliteConnection db, User user)
    {
        var id = Scalar(db, """
            INSERT INTO Users(Name,WeeklyGoal,IsDemo) VALUES(@p0,@p1,@p2) RETURNING Id
            """, user.Name, user.WeeklyGoal, user.IsDemo);
        foreach (var (name, kind) in DemoData.DefaultExercises)
            Execute(db, "INSERT INTO Exercises(UserId,Name,Kind) VALUES(@p0,@p1,@p2)", id, name, (int)kind);
        return id;
    }

    public List<User> Users()
    {
        using var db = Open();
        return Query(db, "SELECT Id,Name,WeeklyGoal,IsDemo FROM Users ORDER BY Id", r => new User
        {
            Id = r.GetInt32(0), Name = r.GetString(1), WeeklyGoal = r.GetInt32(2), IsDemo = r.GetBoolean(3)
        });
    }

    public int Save(User user)
    {
        user.Validate();
        using var db = Open();
        using var transaction = db.BeginTransaction();
        if (Query(db, "SELECT Name FROM Users WHERE Id<>@p0", r => r.GetString(0), user.Id)
            .Contains(user.Name, StringComparer.OrdinalIgnoreCase))
            throw new ValidationError("Профиль с таким именем уже существует.");
        var id = user.Id;
        if (id == 0) id = InsertUser(db, user);
        else Execute(db, "UPDATE Users SET Name=@p0, WeeklyGoal=@p1 WHERE Id=@p2", user.Name, user.WeeklyGoal, id);
        transaction.Commit();
        return id;
    }

    private static List<Exercise> ReadExercises(SqliteConnection db, int userId)
        => Query(db, "SELECT Id,Name,Kind FROM Exercises WHERE UserId=@p0 ORDER BY Id", r => new Exercise
        {
            Id = r.GetInt32(0), Name = r.GetString(1), Kind = (ExerciseKind)r.GetInt32(2)
        }, userId);

    public List<Exercise> Exercises(int userId)
    {
        using var db = Open();
        return ReadExercises(db, userId);
    }

    private static bool InUse(SqliteConnection db, int id)
        => Scalar(db, "SELECT EXISTS(SELECT 1 FROM WorkoutExercises WHERE ExerciseId=@p0)", id) == 1;

    public int Save(int userId, Exercise exercise)
    {
        exercise.Validate();
        using var db = Open();
        using var transaction = db.BeginTransaction();
        var catalog = ReadExercises(db, userId);
        if (catalog.Any(e => e.Id != exercise.Id && e.Name.Equals(exercise.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationError("Упражнение с таким названием уже есть.");
        var id = exercise.Id;
        if (id == 0)
            id = Scalar(db, "INSERT INTO Exercises(UserId,Name,Kind) VALUES(@p0,@p1,@p2) RETURNING Id",
                userId, exercise.Name, (int)exercise.Kind);
        else
        {
            var original = catalog.FirstOrDefault(e => e.Id == id)
                ?? throw new ValidationError("Упражнение не найдено.");
            if (original.Kind != exercise.Kind && InUse(db, id))
                throw new ValidationError("Формат упражнения нельзя изменить, пока оно есть в журнале.");
            Execute(db, "UPDATE Exercises SET Name=@p0,Kind=@p1 WHERE Id=@p2 AND UserId=@p3",
                exercise.Name, (int)exercise.Kind, id, userId);
        }
        transaction.Commit();
        return id;
    }

    public void DeleteExercise(int userId, int id)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction();
        if (InUse(db, id)) throw new ValidationError("Упражнение используется в журнале. Сначала уберите его из тренировок.");
        Execute(db, "DELETE FROM Exercises WHERE Id=@p0 AND UserId=@p1", id, userId);
        transaction.Commit();
    }

    public List<Workout> Workouts(int userId)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction(deferred: true);
        var workouts = Query(db, """
            SELECT Id,Name,Type,Day,Duration,Calories,Notes FROM Workouts
            WHERE UserId=@p0 ORDER BY Day DESC,Id DESC
            """, r => new Workout
        {
            Id = r.GetInt32(0), Name = r.GetString(1), Type = (WorkoutType)r.GetInt32(2),
            Date = Date(r.GetString(3)), Duration = r.GetInt32(4),
            Calories = r.GetInt32(5), Notes = r.GetString(6)
        }, userId);
        var byId = workouts.ToDictionary(w => w.Id);
        using var cmd = Command(db, """
            SELECT WorkoutId,ExerciseId,Sets,Reps,WeightKg,DistanceKm,Minutes FROM WorkoutExercises we
            JOIN Workouts w ON w.Id=we.WorkoutId WHERE w.UserId=@p0 ORDER BY we.Id
            """, userId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            byId[reader.GetInt32(0)].Exercises.Add(new WorkoutExercise
            {
                ExerciseId = reader.GetInt32(1), Sets = reader.GetInt32(2), Reps = reader.GetInt32(3),
                WeightKg = reader.GetDecimal(4), DistanceKm = reader.GetDecimal(5), Minutes = reader.GetInt32(6)
            });
        return workouts;
    }

    public int Save(int userId, Workout workout)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction();
        workout.Validate(ReadExercises(db, userId));
        var id = WriteWorkout(db, userId, workout);
        transaction.Commit();
        return id;
    }

    private static int WriteWorkout(SqliteConnection db, int userId, Workout w)
    {
        var sql = w.Id == 0
            ? "INSERT INTO Workouts(UserId,Name,Type,Day,Duration,Calories,Notes) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6)"
            : "UPDATE Workouts SET Name=@p1,Type=@p2,Day=@p3,Duration=@p4,Calories=@p5,Notes=@p6 WHERE UserId=@p0 AND Id=@p7";
        var id = Scalar(db, sql + " RETURNING Id", userId, w.Name, (int)w.Type, Iso(w.Date),
            w.Duration, w.Calories, w.Notes, w.Id);
        if (id == 0) throw new ValidationError("Тренировка больше недоступна.");
        Execute(db, "DELETE FROM WorkoutExercises WHERE WorkoutId=@p0", id);
        foreach (var item in w.Exercises)
            Execute(db, """
                INSERT INTO WorkoutExercises(WorkoutId,ExerciseId,Sets,Reps,WeightKg,DistanceKm,Minutes)
                VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6)
                """, id, item.ExerciseId, item.Sets, item.Reps, item.WeightKg, item.DistanceKm, item.Minutes);
        return id;
    }

    public void DeleteWorkout(int userId, int id)
    {
        using var db = Open();
        Execute(db, "DELETE FROM Workouts WHERE UserId=@p0 AND Id=@p1", userId, id);
    }

    public List<Measurement> Measurements(int userId)
    {
        using var db = Open();
        return Query(db, "SELECT Id,Day,WeightKg FROM Measurements WHERE UserId=@p0 ORDER BY Day DESC",
            r => new Measurement { Id = r.GetInt32(0), Date = Date(r.GetString(1)), WeightKg = r.GetDecimal(2) }, userId);
    }

    public void Save(int userId, Measurement point)
    {
        point.Validate();
        using var db = Open();
        try
        {
            var sql = point.Id == 0
                ? "INSERT INTO Measurements(UserId,Day,WeightKg) VALUES(@p0,@p1,@p2)"
                : "UPDATE Measurements SET Day=@p1,WeightKg=@p2 WHERE UserId=@p0 AND Id=@p3";
            Execute(db, sql, userId, Iso(point.Date), point.WeightKg, point.Id);
        }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == 2067)
        {
            throw new ValidationError("За этот день уже есть замер. Откройте его в истории, чтобы изменить вес.");
        }
    }

    public void DeleteMeasurement(int userId, int id)
    {
        using var db = Open();
        Execute(db, "DELETE FROM Measurements WHERE UserId=@p0 AND Id=@p1", userId, id);
    }
}
