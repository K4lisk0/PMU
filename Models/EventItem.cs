namespace CalendarApp.Models;

public class EventItem
{
    public int Id { get; set; }

    /// <summary>Дата события (день).</summary>
    public DateTime Date { get; set; }

    /// <summary>Время начала (может быть null, если "весь день").</summary>
    public TimeSpan? StartTime { get; set; }

    /// <summary>Время окончания (может быть null).</summary>
    public TimeSpan? EndTime { get; set; }

    /// <summary>Краткое название/тема события.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Дополнительное описание.</summary>
    public string? Description { get; set; }

    /// <summary>Флаг "весь день".</summary>
    public bool IsAllDay { get; set; }

    /// <summary>Удобная строка для вывода времени в списке.</summary>
    public string TimeRangeDisplay
    {
        get
        {
            if (IsAllDay)
                return "Весь день";

            if (StartTime.HasValue && EndTime.HasValue)
                return $"{StartTime.Value:hh\\:mm} – {EndTime.Value:hh\\:mm}";

            if (StartTime.HasValue)
                return $"{StartTime.Value:hh\\:mm}";

            return string.Empty;
        }
    }
    public string? Location { get; set; }  // адрес места встречи

}
