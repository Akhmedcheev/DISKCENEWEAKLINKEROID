using System.Windows;

namespace WeakestLink.Views;

public partial class ObsidianMessageBox : Window
{
    private bool _result;

    private ObsidianMessageBox()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        WindowBoundsHelper.FitToAvailableBounds(this, margin: 18, owner: Owner);
    }

    /// <summary>Show an info/warning message with OK button.</summary>
    public static void Show(Window? owner, string message, string title = "")
    {
        var box = new ObsidianMessageBox();
        box.TxtTitle.Text = title;
        box.TxtTitle.Visibility = string.IsNullOrWhiteSpace(title)
            ? Visibility.Collapsed
            : Visibility.Visible;
        box.TxtMessage.Text = message;
        box.BtnCancel.Visibility = Visibility.Collapsed;

        TryAssignOwner(box, owner);

        box.ShowDialog();
    }

    /// <summary>Show a confirmation dialog with OK/Cancel. Returns true if OK clicked.</summary>
    public static bool Confirm(Window? owner, string message, string title = "")
    {
        return Confirm(owner, message, title, "Да", "Отмена");
    }

    /// <summary>Show a confirmation dialog with custom button text. Returns true if OK clicked.</summary>
    public static bool Confirm(Window? owner, string message, string title, string okText, string cancelText)
    {
        var box = new ObsidianMessageBox();
        box.TxtTitle.Text = title;
        box.TxtTitle.Visibility = string.IsNullOrWhiteSpace(title)
            ? Visibility.Collapsed
            : Visibility.Visible;
        box.TxtMessage.Text = message;
        box.BtnCancel.Visibility = Visibility.Visible;
        box.BtnOk.Content = string.IsNullOrWhiteSpace(okText) ? "Да" : okText;
        box.BtnCancel.Content = string.IsNullOrWhiteSpace(cancelText) ? "Отмена" : cancelText;

        TryAssignOwner(box, owner);

        box.ShowDialog();
        return box._result;
    }

    /// <summary>Show a warning with custom button text.</summary>
    public static void Warn(Window? owner, string message, string title = "")
    {
        var box = new ObsidianMessageBox();
        box.TxtTitle.Text = title;
        box.TxtTitle.Visibility = string.IsNullOrWhiteSpace(title)
            ? Visibility.Collapsed
            : Visibility.Visible;
        box.TxtMessage.Text = message;
        box.BtnCancel.Visibility = Visibility.Collapsed;
        box.BtnOk.Content = "Понятно";

        TryAssignOwner(box, owner);

        box.ShowDialog();
    }

    private static void TryAssignOwner(Window dialog, Window? owner)
    {
        if (owner is null)
        {
            return;
        }

        // WPF throws if Owner is assigned before the parent window is actually shown.
        if (!owner.IsLoaded || !owner.IsVisible)
        {
            return;
        }

        try
        {
            dialog.Owner = owner;
        }
        catch (InvalidOperationException)
        {
            // Fall back to a standalone dialog if the owner is not ready yet.
        }
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        _result = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        _result = false;
        Close();
    }
}
