using System.Net.Http.Json;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://0.0.0.0:8080");

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
});

var habitApiUrl = builder.Configuration["HABIT_API_URL"] ?? "http://localhost:8081";
builder.Services.AddHttpClient("habit", client => client.BaseAddress = new Uri(habitApiUrl));

var app = builder.Build();

var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    PropertyNameCaseInsensitive = true
};

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "stats-api" }));

app.MapGet("/stats/summary", async (IHttpClientFactory factory) =>
{
    var habits = await GetHabits(factory, jsonOptions);
    if (habits is null)
    {
        return Results.Problem("habit-api is unavailable", statusCode: 502);
    }

    var total = habits.Count;
    var totalCheckins = habits.Sum(h => h.CheckinsCount);
    var averageStreak = total == 0
        ? 0
        : Math.Round(habits.Average(h => h.StreakDays), 1);

    var top = habits
        .OrderByDescending(h => h.StreakDays)
        .ThenBy(h => h.Name)
        .FirstOrDefault();

    return Results.Ok(new
    {
        total_habits = total,
        total_checkins = totalCheckins,
        average_streak = averageStreak,
        top_habit = top?.Name
    });
});

app.MapGet("/stats/top", async (int? limit, IHttpClientFactory factory) =>
{
    var habits = await GetHabits(factory, jsonOptions);
    if (habits is null)
    {
        return Results.Problem("habit-api is unavailable", statusCode: 502);
    }

    var take = Math.Clamp(limit ?? 3, 1, 20);
    var result = habits
        .OrderByDescending(h => h.StreakDays)
        .ThenBy(h => h.Name)
        .Take(take)
        .Select(h => new
        {
            h.Id,
            h.Name,
            h.StreakDays,
            h.CheckinsCount
        });

    return Results.Ok(result);
});

app.Run();

static async Task<List<HabitDto>?> GetHabits(IHttpClientFactory factory, JsonSerializerOptions options)
{
    var client = factory.CreateClient("habit");

    try
    {
        return await client.GetFromJsonAsync<List<HabitDto>>("/habits", options);
    }
    catch (HttpRequestException)
    {
        return null;
    }
}

public record HabitDto(
    int Id,
    string Name,
    string Period,
    DateTime CreatedAt,
    int CheckinsCount,
    bool CheckedToday,
    int StreakDays);
