using OxipngGui.Controls;

namespace OxipngGui.Views;

public sealed partial class CommandLineHelpWindow : FluentWindow
{
    public CommandLineHelpWindow(string helpText)
    {
        InitializeComponent();
        HelpTextBox.Text = helpText ?? throw new ArgumentNullException(nameof(helpText));
    }
}
