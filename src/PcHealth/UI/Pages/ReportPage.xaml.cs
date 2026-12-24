using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PcHealth.UI.ViewModels;

namespace PcHealth.UI.Pages;

public partial class ReportPage : UserControl
{
    public ReportPage()
    {
        InitializeComponent();
    }

    /// <summary>Raised when the user asks to go back and run the checks.</summary>
    public event EventHandler? ChecksRequested;

    private MainViewModel? Model => DataContext as MainViewModel;

    private void OnGoToChecks(object sender, RoutedEventArgs e) => ChecksRequested?.Invoke(this, EventArgs.Empty);

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (Model is not { HasReport: true } model)
            return;

        var dialog = new SaveFileDialog
        {
            Title = "Save report",
            Filter = "Web page (*.html)|*.html",
            DefaultExt = ".html",
            AddExtension = true,
            FileName = model.SuggestedReportFileName,
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            model.SaveReport(dialog.FileName);
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        if (Model is not { HasReport: true } model)
            return;

        try
        {
            Clipboard.SetText(model.ReportText);
            model.ReportCopied();
        }
        catch (ExternalException)
        {
            // Another program is holding the clipboard open.
            model.ReportCopyFailed();
        }
    }

    private void OnOpenSaved(object sender, RoutedEventArgs e) => UseSavedReport(Shell.Open);

    private void OnShowSaved(object sender, RoutedEventArgs e) => UseSavedReport(Shell.ShowInFolder);

    /// <summary>
    /// Opens or shows the saved file, and says so when that didn't work.
    /// The file is looked for first: Explorer opens some other folder
    /// without complaint when the file it was asked to show is gone.
    /// </summary>
    private void UseSavedReport(Func<string, bool> use)
    {
        if (Model is not { SavedReportPath: { } path } model)
            return;
        if (!File.Exists(path) || !use(path))
            model.SavedReportGone();
    }
}
