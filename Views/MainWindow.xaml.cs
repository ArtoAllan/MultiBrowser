using System.Windows;
using System.Windows.Controls;
using MultiBrowser.Models;
using MultiBrowser.Services;
using MultiBrowser.Forms;

namespace MultiBrowser.Views;

public partial class MainWindow : Window
{
    private readonly DatabaseService _database;
    private readonly FingerprintService _fingerprintService;
    private readonly BrowserService _browserService;
    private List<Profile> _profiles = new();
    private List<SavedProxy> _savedProxies = new();

    public MainWindow()
    {
        _database = new DatabaseService();
        _fingerprintService = new FingerprintService();
        _browserService = new BrowserService(_fingerprintService, _database);
        
        _database.Initialize();
        
        InitializeComponent();
        _ = _browserService.InitializeAsync();
        LoadData();

        _browserService.BrowsersChanged += () => 
        {
            Dispatcher.Invoke(RefreshProfiles);
        };
    }

    private void LoadData()
    {
        _profiles = _database.GetAllProfiles();
        _savedProxies = _database.GetAllProxies();
        RefreshProfiles();
    }

    private void RefreshProfiles()
    {
        _profiles = _database.GetAllProfiles();
        var filter = SearchBox.Text.ToLower().Trim();
        
        var filtered = _profiles.Where(p => 
            string.IsNullOrEmpty(filter) || 
            p.Name.ToLower().Contains(filter) || 
            (p.Tag != null && p.Tag.ToLower().Contains(filter))
        ).ToList();

        ProfilesGrid.ItemsSource = filtered;
        CountText.Text = filtered.Count.ToString();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        RefreshProfiles();
    }

    private void ProfilesGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction == DataGridEditAction.Commit && e.Row.Item is Profile profile)
        {
            // The binding will update the profile object automatically due to TwoWay binding
            // but we need to wait for the binding to push the value to the object
            // or manually extract it from the editing element.
            if (e.EditingElement is System.Windows.Controls.TextBox textBox)
            {
                profile.Tag = textBox.Text;
                _database.SaveProfile(profile);
            }
        }
    }

    private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
    {
        SearchPlaceholder.Visibility = Visibility.Collapsed;
    }

    private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(SearchBox.Text))
            SearchPlaceholder.Visibility = Visibility.Visible;
    }


    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is Profile profile)
        {
            if (profile.Status == "running")
            {
                btn.Content = "Stopping...";
                await _browserService.CloseBrowserAsync(profile.Id);
            }
            else
            {
                btn.Content = "Starting...";
                var (success, message) = await _browserService.LaunchBrowserAsync(profile);
                if (!success)
                {
                    System.Windows.MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            RefreshProfiles();
        }
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is Profile profile)
        {
            OpenEditForm(profile);
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is Profile profile)
        {
            if (System.Windows.MessageBox.Show($"Are you sure you want to delete profile '{profile.Name}'?", "Confirm Delete", 
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                if (profile.Status == "running")
                {
                    await _browserService.CloseBrowserAsync(profile.Id);
                }
                
                _database.DeleteProfile(profile.Id);
                LoadData();
            }
        }
    }

    private void OpenEditForm(Profile profile)
    {
        var tags = _profiles.Select(p => p.Tag).Where(t => !string.IsNullOrEmpty(t)).Distinct().ToList()!;
        var form = new ProfileForm(_fingerprintService, _savedProxies, tags!, profile);
        if (form.ShowDialog() == System.Windows.Forms.DialogResult.OK && form.Profile != null)
        {
            _database.SaveProfile(form.Profile);
            LoadData();
        }
    }

    private void NewProfile_Click(object sender, RoutedEventArgs e)
    {
        var tags = _profiles.Select(p => p.Tag).Where(t => !string.IsNullOrEmpty(t)).Distinct().ToList()!;
        var form = new ProfileForm(_fingerprintService, _savedProxies, tags!);
        if (form.ShowDialog() == System.Windows.Forms.DialogResult.OK && form.Profile != null)
        {
            _database.SaveProfile(form.Profile);
            LoadData();
        }
    }

    private void QuickCreate_Click(object sender, RoutedEventArgs e)
    {
        var fingerprint = _fingerprintService.Generate("windows");
        var profile = new Profile
        {
            Name = $"Quick Profile {DateTime.Now:HH:mm:ss}",
            Fingerprint = fingerprint,
            Tag = "QuickTest",
            Status = "stopped",
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        // Assign random proxy if available
        if (_savedProxies.Count > 0)
        {
            var randomProxy = _savedProxies[new Random().Next(_savedProxies.Count)];
            profile.Proxy = randomProxy.ToProxySettings();
        }

        _database.SaveProfile(profile);
        LoadData();
    }

    private void ScriptsBtn_Click(object sender, RoutedEventArgs e)
    {
        new ScriptForm().ShowDialog();
    }

    private void TrustpilotBtn_Click(object sender, RoutedEventArgs e)
    {
        new TrustpilotForm(_database, _fingerprintService, _browserService, _savedProxies).ShowDialog();
        LoadData();
    }

    private void ProxiesBtn_Click(object sender, RoutedEventArgs e)
    {
        new ProxyManagerForm(_database).ShowDialog();
        LoadData();
    }

    private void BrandsBtn_Click(object sender, RoutedEventArgs e)
    {
        ProfilesPanel.Visibility = Visibility.Collapsed;
        BrandsPanel.Visibility = Visibility.Visible;
    }

    private void ProfilesBtn_Click(object sender, RoutedEventArgs e)
    {
        BrandsPanel.Visibility = Visibility.Collapsed;
        ProfilesPanel.Visibility = Visibility.Visible;
        RefreshProfiles();
    }
    private void WebDashboardBtn_Click(object sender, RoutedEventArgs e)
    {
        var webWindow = new WebWindow(_database, _browserService, _fingerprintService);
        webWindow.Owner = this;
        webWindow.Show();
        ProfilesBtn.IsChecked = true; // Stay on profiles in the C# app
    }
}
