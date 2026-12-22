using System.Windows;
using System.Windows.Media;

using OxipngGui.Controls;
using OxipngGui.Models;
using OxipngGui.Theming;
using OxipngGui.Utils;

namespace OxipngGui.Views;

public sealed partial class AboutWindow : FluentWindow
{
    private const string OxipngUrl = "https://github.com/oxipng/oxipng";

    public AboutWindow(AboutInfo aboutInfo)
    {
        InitializeComponent();
        DataContext = aboutInfo ?? throw new ArgumentNullException(nameof(aboutInfo));
        AppImage.Source = AppIcon.Load((int)Math.Round(AppImage.Width * VisualTreeHelper.GetDpi(this).DpiScaleX));
    }

    private void OxipngLink_Click(object sender, RoutedEventArgs e) => IOHelper.OpenUrl(OxipngUrl);
}
