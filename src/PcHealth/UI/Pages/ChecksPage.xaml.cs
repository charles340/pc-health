using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using PcHealth.UI.ViewModels;

namespace PcHealth.UI.Pages;

public partial class ChecksPage : UserControl
{
    /// <summary>
    /// Under this page width the two buttons beside the headline would leave
    /// it a column only a few letters wide, so they move below it.
    /// </summary>
    private const double ButtonsBesideTextFrom = 720;

    public ChecksPage()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    /// <summary>Raised when the user asks for the report of the results on screen.</summary>
    public event EventHandler? ReportRequested;

    private async void OnCheck(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
            await model.CheckAsync();
    }

    private void OnReport(object sender, RoutedEventArgs e) => ReportRequested?.Invoke(this, EventArgs.Empty);

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is MainViewModel before)
            before.PropertyChanged -= OnModelChanged;
        if (e.NewValue is MainViewModel model)
            model.PropertyChanged += OnModelChanged;
    }

    /// <summary>
    /// Tells a screen reader that a run started and how it ended. The text
    /// changes on screen without the focus moving to it, so without this a
    /// person who can't see the window hears nothing after pressing the button.
    /// </summary>
    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not MainViewModel model || !IsVisible)
            return;

        // The headline changes when a run starts and again when it ends. The
        // line under it then holds the counts, and it is final once the run is over.
        if (e.PropertyName == nameof(MainViewModel.Headline))
            Announce(HeadlineText);
        else if (e.PropertyName == nameof(MainViewModel.IsChecking) && !model.IsChecking)
            Announce(SublineText);
    }

    private static void Announce(TextBlock text)
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
            UIElementAutomationPeer.CreatePeerForElement(text)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    /// <summary>
    /// The button is disabled during a run, and WPF takes the keyboard focus
    /// away from a disabled button and leaves it on the window. Hand it back
    /// when the run ends, unless the user has moved on to something else, so
    /// the results are one press of Tab away.
    /// </summary>
    private void OnCheckButtonEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && IsVisible && (Keyboard.FocusedElement is null or Window))
            CheckButton.Focus();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        bool beside = e.NewSize.Width >= ButtonsBesideTextFrom;
        Grid.SetRow(Actions, beside ? 0 : 1);
        Grid.SetColumn(Actions, beside ? 2 : 1);
        Actions.Margin = beside ? default : new Thickness(0, 14, 0, 0);
    }
}
