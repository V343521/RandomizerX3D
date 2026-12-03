using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace RandomizerX3D.Views;

public partial class ConfirmDialog : Window
{
    public ConfirmDialog()
    {
        AvaloniaXamlLoader.Load(this);

        var cancelBtn = this.FindControl<Button>("CancelBtn");
        if (cancelBtn != null)
            cancelBtn.Click += (_, _) => Close(false);

        var confirmBtn = this.FindControl<Button>("ConfirmBtn");
        if (confirmBtn != null)
            confirmBtn.Click += (_, _) => Close(true);
    }

    public ConfirmDialog(string message) : this()
    {
        var textBlock = this.FindControl<TextBlock>("MessageText");
        if (textBlock != null)
            textBlock.Text = message;
    }
}
