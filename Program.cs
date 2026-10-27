using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// слушаем на всех интерфейсах, порт тот же что пробрасываем в docker run
builder.WebHost.UseUrls("http://0.0.0.0:8080");

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
});

var app = builder.Build();

var habits = new List<Habit>
{
    new(1, "Чтение", "каждый день", new DateTime(2026, 10, 15), 7),
    new(2, "Зарядка", "каждый день", new DateTime(2026, 10, 20), 4),
    new(3, "Изучение английского", "3 раза в неделю", new DateTime(2026, 10, 25), 2)
};

app.MapGet("/health", () => "OK");

app.MapGet("/habits", () => habits);

app.MapGet("/habits/{id}", (int id) =>
{
    var habit = habits.FirstOrDefault(h => h.Id == id);
    return habit is null ? Results.NotFound() : Results.Ok(habit);
});

app.MapGet("/habits/{id}/streak", (int id) =>
{
    var habit = habits.FirstOrDefault(h => h.Id == id);
    return habit is null
        ? Results.NotFound()
        : Results.Ok(new { habit.Id, habit.Name, Streak = habit.StreakDays });
});

app.Run();

public record Habit(int Id, string Name, string Period, DateTime CreatedAt, int StreakDays);
