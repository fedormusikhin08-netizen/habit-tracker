using System.Text.Json;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://0.0.0.0:8080");

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=habits;Username=habit;Password=habitpass";

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "habit-api" }));

app.MapGet("/habits", async (NpgsqlDataSource db) =>
{
    await using var conn = await db.OpenConnectionAsync();
    const string sql = """
        SELECT h.id,
               h.name,
               h.period,
               h.created_at,
               COALESCE(c.checkins_count, 0) AS checkins_count,
               COALESCE(c.checked_today, false) AS checked_today,
               COALESCE(s.streak_days, 0) AS streak_days
        FROM habits h
        LEFT JOIN LATERAL (
            SELECT COUNT(*)::int AS checkins_count,
                   BOOL_OR(checkin_date = CURRENT_DATE) AS checked_today
            FROM checkins
            WHERE habit_id = h.id
        ) c ON true
        LEFT JOIN LATERAL (
            SELECT COUNT(*)::int AS streak_days
            FROM (
                SELECT checkin_date,
                       ROW_NUMBER() OVER (ORDER BY checkin_date DESC) AS rn
                FROM checkins
                WHERE habit_id = h.id
            ) x
            WHERE checkin_date = CURRENT_DATE - ((rn - 1)::int)
        ) s ON true
        WHERE h.archived = false
        ORDER BY h.id
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();

    var habits = new List<object>();
    while (await reader.ReadAsync())
    {
        habits.Add(ReadHabit(reader));
    }

    return Results.Ok(habits);
});

app.MapGet("/habits/{id:int}", async (int id, NpgsqlDataSource db) =>
{
    await using var conn = await db.OpenConnectionAsync();
    const string sql = """
        SELECT h.id,
               h.name,
               h.period,
               h.created_at,
               COALESCE(c.checkins_count, 0) AS checkins_count,
               COALESCE(c.checked_today, false) AS checked_today,
               COALESCE(s.streak_days, 0) AS streak_days
        FROM habits h
        LEFT JOIN LATERAL (
            SELECT COUNT(*)::int AS checkins_count,
                   BOOL_OR(checkin_date = CURRENT_DATE) AS checked_today
            FROM checkins
            WHERE habit_id = h.id
        ) c ON true
        LEFT JOIN LATERAL (
            SELECT COUNT(*)::int AS streak_days
            FROM (
                SELECT checkin_date,
                       ROW_NUMBER() OVER (ORDER BY checkin_date DESC) AS rn
                FROM checkins
                WHERE habit_id = h.id
            ) x
            WHERE checkin_date = CURRENT_DATE - ((rn - 1)::int)
        ) s ON true
        WHERE h.id = @id AND h.archived = false
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("id", id);
    await using var reader = await cmd.ExecuteReaderAsync();

    if (!await reader.ReadAsync())
    {
        return Results.NotFound();
    }

    return Results.Ok(ReadHabit(reader));
});

app.MapPost("/habits", async (HabitRequest request, NpgsqlDataSource db) =>
{
    if (string.IsNullOrWhiteSpace(request.Name))
    {
        return Results.BadRequest(new { error = "name is required" });
    }

    await using var conn = await db.OpenConnectionAsync();
    const string sql = """
        INSERT INTO habits (name, period)
        VALUES (@name, @period)
        RETURNING id, name, period, created_at
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("name", request.Name.Trim());
    cmd.Parameters.AddWithValue("period", string.IsNullOrWhiteSpace(request.Period)
        ? "ежедневно"
        : request.Period.Trim());

    await using var reader = await cmd.ExecuteReaderAsync();
    await reader.ReadAsync();

    var habit = new
    {
        id = reader.GetInt32(0),
        name = reader.GetString(1),
        period = reader.GetString(2),
        created_at = reader.GetDateTime(3)
    };

    return Results.Created($"/habits/{habit.id}", habit);
});

app.MapPost("/habits/{id:int}/checkins", async (int id, NpgsqlDataSource db) =>
{
    await using var conn = await db.OpenConnectionAsync();
    const string insertSql = """
        INSERT INTO checkins (habit_id, checkin_date)
        SELECT id, CURRENT_DATE
        FROM habits
        WHERE id = @id AND archived = false
        ON CONFLICT (habit_id, checkin_date) DO NOTHING
        RETURNING id, checkin_date
        """;

    await using var insert = new NpgsqlCommand(insertSql, conn);
    insert.Parameters.AddWithValue("id", id);
    await using var reader = await insert.ExecuteReaderAsync();

    if (await reader.ReadAsync())
    {
        return Results.Ok(new
        {
            status = "checked",
            checkin_id = reader.GetInt32(0),
            date = reader.GetDateTime(1)
        });
    }

    await reader.CloseAsync();

    await using var check = new NpgsqlCommand(
        "SELECT 1 FROM habits WHERE id = @id AND archived = false", conn);
    check.Parameters.AddWithValue("id", id);

    var exists = await check.ExecuteScalarAsync() is not null;
    return exists
        ? Results.Ok(new { status = "already_checked" })
        : Results.NotFound();
});

app.MapGet("/habits/{id:int}/checkins", async (int id, NpgsqlDataSource db) =>
{
    await using var conn = await db.OpenConnectionAsync();
    const string sql = """
        SELECT id, checkin_date
        FROM checkins
        WHERE habit_id = @id
        ORDER BY checkin_date DESC
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("id", id);
    await using var reader = await cmd.ExecuteReaderAsync();

    var checkins = new List<object>();
    while (await reader.ReadAsync())
    {
        checkins.Add(new
        {
            id = reader.GetInt32(0),
            date = reader.GetDateTime(1)
        });
    }

    return Results.Ok(checkins);
});

app.MapDelete("/habits/{id:int}", async (int id, NpgsqlDataSource db) =>
{
    await using var conn = await db.OpenConnectionAsync();
    const string sql = """
        UPDATE habits
        SET archived = true
        WHERE id = @id AND archived = false
        RETURNING id
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("id", id);

    var deleted = await cmd.ExecuteScalarAsync() is not null;
    return deleted ? Results.NoContent() : Results.NotFound();
});

app.Run();

static object ReadHabit(NpgsqlDataReader reader)
{
    return new
    {
        id = reader.GetInt32(0),
        name = reader.GetString(1),
        period = reader.GetString(2),
        created_at = reader.GetDateTime(3),
        checkins_count = reader.GetInt32(4),
        checked_today = reader.GetBoolean(5),
        streak_days = reader.GetInt32(6)
    };
}

public record HabitRequest(string Name, string? Period);
