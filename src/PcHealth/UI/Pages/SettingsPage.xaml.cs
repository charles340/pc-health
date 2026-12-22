using System.Windows;
using System.Windows.Controls;

namespace PcHealth.UI.Pages;

public partial class SettingsPage : UserControl
{
    private const string GitHubPage = "https://github.com/charles340/pc-health";

    public SettingsPage()
    {
        InitializeComponent();
    }

    private void OnOpenGitHub(object sender, RoutedEventArgs e) => Shell.Open(GitHubPage);
}
