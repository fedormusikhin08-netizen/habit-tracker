using System.Net;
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

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "reminder-api" }));

app.MapGet("/reminders/today", async (IHttpClientFactory factory) =>
{
    var habits = await GetHabits(factory, jsonOptions);
    if (habits is null)
    {
        return Results.Problem("habit-api is unavailable", statusCode: 502);
    }

    var reminders = habits
        .Where(h => !h.CheckedToday)
        .Select(h => new
        {
            habit_id = h.Id,
            name = h.Name,
            message = $"Пора отметить «{h.Name}»"
        });

    return Results.Ok(reminders);
});

app.MapGet("/reminders/{id:int}", async (int id, IHttpClientFactory factory) =>
{
    var client = factory.CreateClient("habit");

    try
    {
        var habit = await client.GetFromJsonAsync<HabitDto>($"/habits/{id}", jsonOptions);
        if (habit is null)
        {
            return Results.NotFound();
        }

        var message = habit.CheckedToday
            ? $"«{habit.Name}» уже отмечена сегодня"
            : $"Пора отметить «{habit.Name}»";

        return Results.Ok(new
        {
            habit_id = habit.Id,
            name = habit.Name,
            message
        });
    }
    catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
    {
        return Results.NotFound();
    }
    catch (HttpRequestException)
    {
        return Results.Problem("habit-api is unavailable", statusCode: 502);
    }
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
