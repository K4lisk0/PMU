using CalendarApp.Models;
using CalendarApp.Services;
using Microsoft.Maui.Controls;

namespace CalendarApp;

public partial class MainPage : ContentPage
{
    private readonly DatabaseService _database;
    private DateTime _selectedDate;
    private EventItem? _editingItem;

    public MainPage()
    {
        InitializeComponent();

        _database = new DatabaseService();

        _selectedDate = DateTime.Today;
        DatePickerControl.Date = _selectedDate;

        UpdateEditStatus();
        UpdateTimePickersEnabled();

        _ = LoadEventsAsync();
    }

    private async Task LoadEventsAsync()
    {
        var eventsForDay = await _database.GetEventsByDateAsync(_selectedDate);
        EventsCollection.ItemsSource = eventsForDay;
    }

    private void OnDateSelected(object? sender, DateChangedEventArgs e)
    {
        _selectedDate = e.NewDate;
        _ = LoadEventsAsync();
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var title = TitleEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            await DisplayAlert("Ошибка", "Введите название события.", "OK");
            return;
        }

        var item = _editingItem ?? new EventItem();

        item.Title = title;
        item.Description = DescriptionEditor.Text?.Trim();
        item.Date = _selectedDate;
        item.IsAllDay = AllDaySwitch.IsToggled;

        item.Location = LocationEntry.Text?.Trim();

        if (item.IsAllDay)
        {
            item.StartTime = null;
            item.EndTime = null;
        }
        else
        {
            item.StartTime = StartTimePicker.Time;
            item.EndTime = EndTimePicker.Time;
        }

        await _database.SaveEventAsync(item);
        _editingItem = null;
        ClearFormFields();
        UpdateEditStatus();
        await LoadEventsAsync();
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        _editingItem = null;
        ClearFormFields();
        UpdateEditStatus();
    }

    private void ClearFormFields()
    {
        TitleEntry.Text = string.Empty;
        DescriptionEditor.Text = string.Empty;
        AllDaySwitch.IsToggled = false;
        StartTimePicker.Time = new TimeSpan(9, 0, 0);
        EndTimePicker.Time = new TimeSpan(10, 0, 0);
    }

    private void OnAllDayToggled(object? sender, ToggledEventArgs e)
    {
        UpdateTimePickersEnabled();
    }

    private void UpdateTimePickersEnabled()
    {
        var enabled = !AllDaySwitch.IsToggled;
        StartTimePicker.IsEnabled = enabled;
        EndTimePicker.IsEnabled = enabled;
    }

    private void OnEventSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection?.FirstOrDefault() is EventItem item)
        {
            _editingItem = item;

            TitleEntry.Text = item.Title;
            DescriptionEditor.Text = item.Description;
            AllDaySwitch.IsToggled = item.IsAllDay;

            if (!item.IsAllDay)
            {
                StartTimePicker.Time = item.StartTime ?? new TimeSpan(9, 0, 0);
                EndTimePicker.Time = item.EndTime ?? new TimeSpan(10, 0, 0);
            }

            UpdateTimePickersEnabled();
            UpdateEditStatus();
        }
    }

    private async void OnDeleteSwipeItemInvoked(object? sender, EventArgs e)
    {
        if (sender is not SwipeItem swipe || swipe.BindingContext is not EventItem item)
            return;

        var confirm = await DisplayAlert(
            "Удалить",
            $"Удалить событие \"{item.Title}\"?",
            "Да", "Нет");

        if (!confirm)
            return;

        await _database.DeleteEventAsync(item.Id);

        if (_editingItem?.Id == item.Id)
        {
            _editingItem = null;
            ClearFormFields();
            UpdateEditStatus();
        }

        await LoadEventsAsync();
    }

    private void UpdateEditStatus()
    {
        if (_editingItem is null)
            EditStatusLabel.Text = "Режим: создание нового события";
        else
            EditStatusLabel.Text = $"Режим: редактирование (Id={_editingItem.Id})";
    }
    private async void OnOpenMapClicked(object? sender, EventArgs e)
    {
        var location = LocationEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(location))
        {
            await DisplayAlert("Место не указано",
                "Введите адрес места встречи, чтобы открыть его на карте.",
                "OK");
            return;
        }

        try
        {
            await MapService.OpenLocationAsync(location);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка",
                $"Не удалось открыть карту.\n\n{ex.Message}",
                "OK");
        }
    }

}
