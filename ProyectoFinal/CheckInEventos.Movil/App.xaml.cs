namespace CheckInEventos.Movil;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
        => new(new AppShell()) { Title = "Check-in Eventos" };
}
