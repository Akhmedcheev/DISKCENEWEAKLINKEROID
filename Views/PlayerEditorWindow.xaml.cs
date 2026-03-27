using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace WeakestLink.Views;

public partial class PlayerEditorWindow : Window
{
    private string _photoPath = string.Empty;

    public PlayerEditorWindow(PlayerCardModel? existingCard = null)
    {
        InitializeComponent();
        ExistingCard = existingCard;
        BtnDelete.Visibility = existingCard is null ? Visibility.Collapsed : Visibility.Visible;

        if (existingCard is not null)
        {
            TxtName.Text = existingCard.Name;
            TxtFullName.Text = existingCard.FullName;
            TxtAge.Text = existingCard.Age > 0 ? existingCard.Age.ToString() : string.Empty;
            TxtRemoteNumber.Text = existingCard.RemoteNumber > 0
                ? existingCard.RemoteNumber.ToString()
                : existingCard.SlotNumber.ToString();
            TxtBio.Text = existingCard.Bio;

            // Combine city and occupation for display
            var parts = new[] { existingCard.Occupation, existingCard.City }
                .Where(s => !string.IsNullOrWhiteSpace(s));
            TxtCityOccupation.Text = string.Join(", ", parts);

            _photoPath = existingCard.PhotoPath;
            LoadPhoto(_photoPath);
        }
        else
        {
            // Default remote number = slot number (passed via tag or set after)
            TxtRemoteNumber.Text = string.Empty;
        }

        TxtName.Focus();
        TxtName.TextChanged += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(TxtName.Text))
                TxtNameError.Visibility = Visibility.Collapsed;
        };
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        WindowBoundsHelper.FitToAvailableBounds(this, margin: 20, owner: Owner);
    }

    public PlayerCardModel? ExistingCard { get; }
    public string PlayerName => TxtName.Text.Trim();
    public string PlayerFullName => TxtFullName.Text.Trim();
    public string PlayerCity { get; private set; } = string.Empty;
    public string PlayerOccupation { get; private set; } = string.Empty;
    public int PlayerAge => int.TryParse(TxtAge.Text.Trim(), out var a) ? a : 0;
    public int PlayerRemoteNumber => int.TryParse(TxtRemoteNumber.Text.Trim(), out var r) ? r : 0;
    public string PlayerBio => TxtBio.Text.Trim();
    public string PlayerPhotoPath => _photoPath;
    public bool DeleteRequested { get; private set; }

    private void ParseCityOccupation()
    {
        var raw = TxtCityOccupation.Text.Trim();
        if (string.IsNullOrEmpty(raw))
        {
            PlayerCity = string.Empty;
            PlayerOccupation = string.Empty;
            return;
        }

        // Try to split by comma: "профессия, город" or just one value
        var parts = raw.Split(',', 2);
        if (parts.Length == 2)
        {
            PlayerOccupation = parts[0].Trim();
            PlayerCity = parts[1].Trim();
        }
        else
        {
            // Single value — treat as occupation
            PlayerOccupation = raw;
            PlayerCity = string.Empty;
        }
    }

    private void LoadPhoto(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            ImgPhoto.Source = null;
            PhotoPlaceholder.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 230;
            bitmap.EndInit();
            ImgPhoto.Source = bitmap;
            PhotoPlaceholder.Visibility = Visibility.Collapsed;
        }
        catch
        {
            ImgPhoto.Source = null;
            PhotoPlaceholder.Visibility = Visibility.Visible;
        }
    }

    private void ChoosePhoto()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Выберите фото участника",
            Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.webp;*.gif;*.tif;*.tiff|Все файлы|*.*"
        };

        if (dlg.ShowDialog(this) == true)
        {
            _photoPath = dlg.FileName;
            LoadPhoto(_photoPath);
        }
    }

    private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            DragMove();
    }

    private void PhotoArea_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        e.Handled = true;
        ChoosePhoto();
    }

    private void BtnChangePhoto_Click(object sender, RoutedEventArgs e) => ChoosePhoto();
    private void BtnChangePhoto_MouseClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        e.Handled = true;
        ChoosePhoto();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(PlayerName))
        {
            TxtNameError.Visibility = Visibility.Visible;
            TxtName.Focus();
            return;
        }

        ParseCityOccupation();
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
