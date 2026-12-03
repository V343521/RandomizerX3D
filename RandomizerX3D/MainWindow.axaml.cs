using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using RandomizerX3D.ViewModels;

namespace RandomizerX3D;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }
    // Если добавите SelectionChanged на TabControl:
    private void OnTabSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
            vm.RefreshWheelCandidates();
    }

}
