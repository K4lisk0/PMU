using Microsoft.Maui.ApplicationModel;

namespace CalendarApp.Services;

public static class MapService
{
    public static async Task OpenLocationAsync(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
            throw new ArgumentException("Address is empty", nameof(address));

        var encoded = Uri.EscapeDataString(address);
        var uri = new Uri($"geo:0,0?q={encoded}");

        await Launcher.OpenAsync(uri);
    }
}
