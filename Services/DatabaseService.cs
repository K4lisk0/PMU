using System.Data;
using Microsoft.Data.Sqlite;
using CalendarApp.Models;
using Microsoft.Maui.Storage;

namespace CalendarApp.Services;

public sealed class DatabaseService
{
    private readonly string _dbPath;
    private readonly string _connectionString;

    public DatabaseService()
    {
        // путь к файлу БД в локальной папке приложения
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "events.db");
        _connectionString = $"Data Source={_dbPath}";

        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
            CREATE TABLE IF NOT EXISTS Events (
                Id         INTEGER PRIMARY KEY AUTOINCREMENT,
                Date       TEXT    NOT NULL,
                Title      TEXT    NOT NULL,
                Description TEXT,
                StartTime  TEXT,
                EndTime    TEXT,
                IsAllDay   INTEGER NOT NULL
            );
            """;
            command.ExecuteNonQuery();
        }

        // аккуратное добавление Location, если её нет
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "ALTER TABLE Events ADD COLUMN Location TEXT;";
            try { command.ExecuteNonQuery(); }
            catch { /* колонка уже есть – молча игнорируем */ }
        }
    }


    // Преобразование DateTime -> строка "yyyy-MM-dd"
    private static string DateToDb(DateTime date) => date.ToString("yyyy-MM-dd");

    // Преобразование TimeSpan? -> строка "HH:mm" или null
    private static object? TimeToDb(TimeSpan? time)
        => time.HasValue ? time.Value.ToString(@"hh\:mm") : null;

    // Обратное преобразование TimeSpan
    private static TimeSpan? TimeFromDb(object? value)
    {
        if (value is null || value is DBNull) return null;
        var s = Convert.ToString(value);
        return string.IsNullOrWhiteSpace(s) ? null : TimeSpan.Parse(s);
    }

    public async Task<List<EventItem>> GetEventsByDateAsync(DateTime date)
    {
        var result = new List<EventItem>();

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, Date, Title, Description, StartTime, EndTime, IsAllDay
            FROM Events
            WHERE Date = $date
            ORDER BY 
                CASE WHEN StartTime IS NULL THEN 1 ELSE 0 END,
                StartTime;
            """;
        command.Parameters.AddWithValue("$date", DateToDb(date));

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var item = new EventItem
            {
                Id = reader.GetInt32(0),
                Date = DateTime.Parse(reader.GetString(1)),
                Title = reader.GetString(2),
                Description = reader.IsDBNull(3) ? null : reader.GetString(3),
                StartTime = TimeFromDb(reader.IsDBNull(4) ? null : reader.GetValue(4)),
                EndTime = TimeFromDb(reader.IsDBNull(5) ? null : reader.GetValue(5)),
                IsAllDay = reader.GetInt32(6) != 0
            };

            result.Add(item);
        }

        return result;
    }

    public async Task SaveEventAsync(EventItem item)
    {
        if (item.Id == 0)
            await InsertEventAsync(item);
        else
            await UpdateEventAsync(item);
    }

    private async Task InsertEventAsync(EventItem item)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Events (Date, Title, Description, StartTime, EndTime, IsAllDay)
            VALUES ($date, $title, $description, $start, $end, $allDay);
            SELECT last_insert_rowid();
            """;

        command.Parameters.AddWithValue("$date", DateToDb(item.Date));
        command.Parameters.AddWithValue("$title", item.Title);
        command.Parameters.AddWithValue("$description", (object?)item.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("$start", (object?)TimeToDb(item.StartTime) ?? DBNull.Value);
        command.Parameters.AddWithValue("$end", (object?)TimeToDb(item.EndTime) ?? DBNull.Value);
        command.Parameters.AddWithValue("$allDay", item.IsAllDay ? 1 : 0);

        var idObj = await command.ExecuteScalarAsync();
        item.Id = Convert.ToInt32(idObj);
    }

    private async Task UpdateEventAsync(EventItem item)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE Events
            SET Date = $date,
                Title = $title,
                Description = $description,
                StartTime = $start,
                EndTime = $end,
                IsAllDay = $allDay
            WHERE Id = $id;
            """;

        command.Parameters.AddWithValue("$id", item.Id);
        command.Parameters.AddWithValue("$date", DateToDb(item.Date));
        command.Parameters.AddWithValue("$title", item.Title);
        command.Parameters.AddWithValue("$description", (object?)item.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("$start", (object?)TimeToDb(item.StartTime) ?? DBNull.Value);
        command.Parameters.AddWithValue("$end", (object?)TimeToDb(item.EndTime) ?? DBNull.Value);
        command.Parameters.AddWithValue("$allDay", item.IsAllDay ? 1 : 0);

        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteEventAsync(int id)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText =
            "DELETE FROM Events WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);

        await command.ExecuteNonQueryAsync();
    }
}
