using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using RandomizerX3D.Services;
using RandomizerX3D.ViewModels;

namespace RandomizerX3D;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        RequestedThemeVariant = ThemeVariant.Light;
    }

    public override async void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var appState = new AppStateService();
            var viewModel = new MainWindowViewModel(appState);

            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel
            };

            base.OnFrameworkInitializationCompleted();

            var loadError = await appState.LoadAllAsync();
            if (!string.IsNullOrEmpty(loadError))
            {
                viewModel.WinnerAnnouncement = $"Внимание: {loadError}";
            }
            viewModel.RefreshAll();
            return;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
