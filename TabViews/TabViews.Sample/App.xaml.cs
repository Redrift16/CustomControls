using Microsoft.UI.Xaml;

namespace TabViews.Sample;

public partial class App : Application
{
    public App() => InitializeComponent();

    // The first argument is the number of tabs to start with.
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var window = new MainWindow();
        int count = Environment.GetCommandLineArgs() is [_, var first, ..] && int.TryParse(first, out int number) ? number : 3;
        for (int i = 0; i < count; i++) window.AddTab();
        window.Activate();
    }
}
