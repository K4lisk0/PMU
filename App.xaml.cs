using Microsoft.Maui.Controls;

namespace CalendarApp;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        // Без Shell, сразу главная страница
        MainPage = new NavigationPage(new MainPage());
    }
}
