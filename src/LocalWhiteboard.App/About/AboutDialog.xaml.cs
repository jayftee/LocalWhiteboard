using System.Globalization;
using LocalWhiteboard.App.Platform;
using LocalWhiteboard.Editor.Startup;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace LocalWhiteboard.App.About;

/// <summary>The About box's content: the icon, the name, who built it, where to find them, this build, and the local-only note.</summary>
public sealed partial class AboutDialog : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="AboutDialog"/> class.</summary>
    public AboutDialog()
    {
        InitializeComponent();
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app-256.png");
        if (File.Exists(iconPath))
        {
            Icon.Source = new BitmapImage(new Uri(iconPath));
        }
        else
        {
            Icon.Visibility = Visibility.Collapsed;
        }

        AppName.Text = AboutText.Name;
        Author.Text = AboutText.Author;
        Link.Content = AboutText.Address;
        Link.NavigateUri = new Uri(AboutText.Address);
        VersionLine.Text = ThisBuild.VersionLine(CultureInfo.CurrentCulture);
        LocalOnlyNote.Text = AboutText.LocalOnlyNote;
    }
}
