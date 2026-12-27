namespace FastAlarm;

public partial class App : Application
{
    private readonly MainPage _mainPage;

    public App(MainPage mainPage)
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Dark;
        _mainPage = mainPage;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var nav = new NavigationPage(_mainPage)
        {
            BarBackgroundColor = Color.FromArgb("#111318"),
            BarTextColor = Colors.White
        };
        return new Window(nav);
    }
}
