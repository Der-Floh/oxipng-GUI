using System.Windows;
using System.Windows.Media;

using OxipngGui.Controls;
using OxipngGui.Theming;
using OxipngGui.Utils;
using OxipngGui.ViewModels;

namespace OxipngGui.Views;

public sealed partial class AboutWindow : FluentWindow
{
    private const string OxipngUrl = "https://github.com/oxipng/oxipng";

    public AboutWindow(AboutViewModel about)
    {
        InitializeComponent();
        DataContext = about ?? throw new ArgumentNullException(nameof(about));
        AppImage.Source = AppIcon.Load((int)Math.Round(AppImage.Width * VisualTreeHelper.GetDpi(this).DpiScaleX));
    }

    private void OxipngLink_Click(object sender, RoutedEventArgs e) => IOHelper.OpenUrl(OxipngUrl);
}
