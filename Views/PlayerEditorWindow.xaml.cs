using System.Windows;

namespace WeakestLink.Views;

public partial class PlayerEditorWindow : Window
{
    public PlayerEditorWindow(PlayerCardModel? existingCard = null)
    {
        InitializeComponent();
        ExistingCard = existingCard;
        BtnDelete.Visibility = existingCard is null ? Visibility.Collapsed : Visibility.Visible;

        if (existingCard is not null)
        {
            TxtName.Text = existingCard.Name;
            TxtCity.Text = existingCard.City;
            TxtOccupation.Text = existingCard.Occupation;
        }
    }

    public PlayerCardModel? ExistingCard { get; }

    public string PlayerName => TxtName.Text.Trim();

    public string PlayerCity => TxtCity.Text.Trim();

    public string PlayerOccupation => TxtOccupation.Text.Trim();

    public bool DeleteRequested { get; private set; }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(PlayerName))
        {
            MessageBox.Show(this, "Введите имя игрока.", "Карточка игрока", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        DialogResult = true;
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        DeleteRequested = true;
        DialogResult = true;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
