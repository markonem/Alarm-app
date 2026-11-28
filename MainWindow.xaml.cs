using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AsemaWindowsApp.Models;
using AsemaWindowsApp.Services;

namespace AsemaWindowsApp;

public partial class MainWindow : Window
{
    private const string SupabaseUrl = "YOUR_SUPABASE_URL";
    private const string SupabaseAnonKey = "YOUR_SUPABASE_ANON_KEY";

    private readonly AuthService _authService = new();
    private readonly StationSyncService _stationService = new(SupabaseUrl, SupabaseAnonKey);
    private readonly DispatcherTimer _pollingTimer = new();
    private bool _suppressAdminCheckEvent;
    private bool _dbReady;
    private bool _isPollingSyncRunning;

    public MainWindow()
    {
        InitializeComponent();
        ItemsListView.ItemsSource = _stationService.Items;

        var deviceId = _authService.GetOrCreateDeviceId();
        DeviceBadgeText.Text = $"Laite-ID: {deviceId[..12]}";
        UpdateAdminUiState();

        _pollingTimer.Interval = TimeSpan.FromSeconds(5);
        _pollingTimer.Tick += async (_, _) => await PollSharedItemsAsync();
    }

    private async Task EnsureDatabaseAsync()
    {
        if (_dbReady) return;
        await _stationService.InitializeAsync();
        _dbReady = true;
    }

    private async Task PollSharedItemsAsync()
    {
        if (_isPollingSyncRunning) return;
        if (_authService.CurrentSession is not { IsAuthenticated: true } session) return;

        try
        {
            _isPollingSyncRunning = true;
            await EnsureDatabaseAsync();
            await _stationService.LoadItemsAsync(session.PhoneNumber);
        }
        catch
        {
            // Hiljainen taustapäivitys: ei keskeytetä käyttäjän työtä tilapäisissä verkkovirheissä
        }
        finally
        {
            _isPollingSyncRunning = false;
        }
    }

    private void AdminCheckBox_Click(object sender, RoutedEventArgs e)
    {
        if (_suppressAdminCheckEvent) return;

        bool targetState = AdminCheckBox.IsChecked == true;
        string? password = PromptAdminPassword(targetState);

        if (password == null)
        {
            RevertAdminCheckBox(!targetState);
            StatusText.Text = "Pääkäyttäjätilan vaihto peruutettiin.";
            return;
        }

        if (!_authService.TrySetAdminMode(targetState, password))
        {
            RevertAdminCheckBox(!targetState);
            StatusText.Text = "Virheellinen pääkäyttäjän salasana.";
            MessageBox.Show("Virheellinen salasana.", "Pääkäyttäjä", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        UpdateAdminUiState();
        StatusText.Text = targetState
            ? "Pääkäyttäjä kytketty PÄÄLLE."
            : "Pääkäyttäjä kytketty POIS PÄÄLTÄ.";
    }

    private void RevertAdminCheckBox(bool previousState)
    {
        _suppressAdminCheckEvent = true;
        AdminCheckBox.IsChecked = previousState;
        _suppressAdminCheckEvent = false;
    }

    private void UpdateAdminUiState()
    {
        AdminOnlyPanel.IsEnabled = _authService.IsAdminEnabled;
        if (_authService.CurrentSession != null)
        {
            ActiveUserText.Text = _authService.IsAdminEnabled
                ? $"Tili: {_authService.CurrentSession.PhoneNumber} [Pääkäyttäjä PÄÄLLÄ]"
                : $"Tili: {_authService.CurrentSession.PhoneNumber} [Pääkäyttäjä POIS]";
        }
    }

    private static string? PromptAdminPassword(bool enable)
    {
        var dialog = new Window
        {
            Title = enable ? "Ota pääkäyttäjä käyttöön" : "Poista pääkäyttäjä käytöstä",
            Width = 340,
            Height = 160,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current.MainWindow,
            ResizeMode = ResizeMode.NoResize
        };

        var panel = new StackPanel { Margin = new Thickness(14) };
        panel.Children.Add(new TextBlock
        {
            Text = "Syötä pääkäyttäjän salasana:",
            Margin = new Thickness(0, 0, 0, 8)
        });

        var pwdBox = new PasswordBox { Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 12) };
        panel.Children.Add(pwdBox);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var okBtn = new Button { Content = "Vahvista", Padding = new Thickness(12, 5), Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
        var cancelBtn = new Button { Content = "Peruuta", Padding = new Thickness(12, 5), IsCancel = true };

        string? result = null;
        okBtn.Click += (_, _) => { result = pwdBox.Password; dialog.DialogResult = true; };
        cancelBtn.Click += (_, _) => { dialog.DialogResult = false; };

        buttons.Children.Add(okBtn);
        buttons.Children.Add(cancelBtn);
        panel.Children.Add(buttons);

        dialog.Content = panel;
        pwdBox.Focus();

        return dialog.ShowDialog() == true ? result : null;
    }

    private async void SendCode_Click(object sender, RoutedEventArgs e)
    {
        var (ok, msg) = await _authService.RequestVerificationCodeAsync(PhoneInput.Text);
        StatusText.Text = msg;
        if (ok)
        {
            MessageBox.Show(msg, "Vahvistuskoodi", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        var (ok, msg, session) = await _authService.VerifyCodeAndLoginAsync(CodeInput.Text);
        StatusText.Text = msg;

        if (ok && session != null)
        {
            SetAuthenticatedUi(session);
            await EnsureDatabaseAsync();
            await _stationService.LoadItemsAsync(session.PhoneNumber);
            _pollingTimer.Start();
            StatusText.Text = $"Synkronoitu tilille {session.PhoneNumber} ({_stationService.Items.Count} kohdetta). Taustapäivitys käynnissä.";
        }
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        _pollingTimer.Stop();
        _authService.Logout();
        RevertAdminCheckBox(false);
        UpdateAdminUiState();

        _stationService.Items.Clear();
        CodeInput.Text = string.Empty;

        LoginPanel.Visibility = Visibility.Visible;
        LoggedInPanel.Visibility = Visibility.Collapsed;
        StationWorkspace.IsEnabled = false;
        StatusText.Text = "Kirjauduttu ulos. Pääkäyttäjä on poissa päältä.";
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        _pollingTimer.Stop();
        _authService.TrySetAdminMode(false, "efbk1871");
        RevertAdminCheckBox(false);
        UpdateAdminUiState();
    }

    private void SetAuthenticatedUi(UserSession session)
    {
        LoginPanel.Visibility = Visibility.Collapsed;
        LoggedInPanel.Visibility = Visibility.Visible;
        UpdateAdminUiState();
        StationWorkspace.IsEnabled = true;
    }

    private async void RefreshNow_Click(object sender, RoutedEventArgs e)
    {
        await PollSharedItemsAsync();
        StatusText.Text = "Kohteet päivitetty manuaalisesti.";
    }

    private async void AddItem_Click(object sender, RoutedEventArgs e)
    {
        if (_authService.CurrentSession == null) return;

        if (string.IsNullOrWhiteSpace(TitleInput.Text))
        {
            StatusText.Text = "Syötä aseman tai kohteen nimi.";
            return;
        }

        await EnsureDatabaseAsync();
        var prefix = _authService.IsAdminEnabled ? "Pääkäyttäjä" : "Käyttäjä";
        var actor = $"{prefix} ({_authService.CurrentSession.DeviceId[..8]})";
        await _stationService.AddItemAsync(_authService.CurrentSession.PhoneNumber, TitleInput.Text, DetailsInput.Text, actor);

        StatusText.Text = $"Tallennettu tietokantaan tilille {_authService.CurrentSession.PhoneNumber}.";
        TitleInput.Clear();
        DetailsInput.Clear();
    }

    private async void MarkCompleted_Click(object sender, RoutedEventArgs e) => await UpdateSelectedStatusAsync("Valmis");

    private async void MarkPending_Click(object sender, RoutedEventArgs e) => await UpdateSelectedStatusAsync("Odottaa");

    private async Task UpdateSelectedStatusAsync(string status)
    {
        if (_authService.CurrentSession == null) return;

        if (ItemsListView.SelectedItem is not StationItem selected)
        {
            StatusText.Text = "Valitse ensin kohde listasta.";
            return;
        }

        await EnsureDatabaseAsync();
        var prefix = _authService.IsAdminEnabled ? "Pääkäyttäjä" : "Käyttäjä";
        var actor = $"{prefix} ({_authService.CurrentSession.DeviceId[..8]})";
        await _stationService.UpdateStatusAsync(selected, status, actor);

        ItemsListView.Items.Refresh();
        StatusText.Text = $"Kohteen '{selected.Title}' tilaksi päivitettiin '{status}'.";
    }

    private async void DeleteSelected_Click(object sender, RoutedEventArgs e)
    {
        if (_authService.CurrentSession == null || !_authService.IsAdminEnabled)
        {
            StatusText.Text = "Poistaminen vaatii pääkäyttäjän päällä olon.";
            return;
        }

        if (ItemsListView.SelectedItem is not StationItem selected)
        {
            StatusText.Text = "Valitse ensin poistettava kohde listasta.";
            return;
        }

        await EnsureDatabaseAsync();
        var title = selected.Title;
        await _stationService.RemoveItemAsync(selected);
        StatusText.Text = $"Poistettiin kohde '{title}' tietokannasta.";
    }
}
