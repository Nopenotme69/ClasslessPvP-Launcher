using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.IO;
using Microsoft.Win32;

namespace CrashedCraftLauncher;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private enum LauncherState
    {
        Install,
        Update,
        Play
    }

    private LauncherConfig _config;
    private Updater? _updater;
    private LauncherState _currentState = LauncherState.Install;
    private List<PatchFile> _filesToDownload = new List<PatchFile>();

    public MainWindow()
    {
        InitializeComponent();
        _config = ConfigManager.LoadConfig();
        DetermineState();
    }

    private async void DetermineState()
    {
        MainActionButton.IsEnabled = false;

        if (string.IsNullOrEmpty(_config.WowPath) || !Directory.Exists(_config.WowPath))
        {
            _currentState = LauncherState.Install;
            MainActionButton.Content = "INSTALL";
            StatusText.Text = "Please Select your WoW Folder";
            MainActionButton.IsEnabled = true;
            return;
        }

        StatusText.Text = "Checking for updates...";
        _updater = new Updater(_config.WowPath);
        
        var patchlist = await _updater.GetPatchlistAsync();

        if (patchlist == null)
        {
            StatusText.Text = "Error: Could not reach patch server (Check GitHub URL)";
            _currentState = LauncherState.Play;
            MainActionButton.Content = "PLAY OFFLINE";
            MainActionButton.IsEnabled = true;
            return;
        }

        _filesToDownload = _updater.CheckFiles(patchlist);

        if (_filesToDownload.Count > 0)
        {
            _currentState = LauncherState.Update;
            MainActionButton.Content = "UPDATE";
            StatusText.Text = $"Updates Found: {_filesToDownload.Count} file(s)";
        }
        else
        {
            _currentState = LauncherState.Play;
            MainActionButton.Content = "PLAY";
            StatusText.Text = "Ready to Play";
        }

        MainActionButton.IsEnabled = true;
    }

    private async void MainActionButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentState == LauncherState.Install)
        {
            PromptForWowPath();
        }
        else if (_currentState == LauncherState.Update)
        {
            if (_updater != null && _filesToDownload.Count > 0)
            {
                MainActionButton.IsEnabled = false;
                var progress = new Progress<int>(percent => DownloadProgressBar.Value = percent);
                
                try
                {
                    await _updater.DownloadFilesAsync(_filesToDownload, progress, status => StatusText.Text = status);
                    DetermineState(); // Reverifiy files have been installed
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ein Fehler ist beim Herunterladen aufgetreten:\n{ex.Message}", "Download Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
                    StatusText.Text = "Download fehlgeschlagen.";
                    MainActionButton.IsEnabled = true;
                }
            }
        }
        else if (_currentState == LauncherState.Play)
        {
            PlayGame();
        }
    }

    private void PlayGame()
    {
        UpdateRealmlist();
        
        var exePath = Path.Combine(_config.WowPath, "Classless PVP.exe");
        if (File.Exists(exePath))
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = exePath,
                WorkingDirectory = _config.WowPath,
                UseShellExecute = true
            });
            Application.Current.Shutdown();
        }
        else
        {
            MessageBox.Show($"Classless PVP.exe not found in {_config.WowPath}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void PromptForWowPath()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Please select your World of Warcraft 3.3.5a Folder",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
        };

        if (dialog.ShowDialog() == true)
        {
            _config.WowPath = dialog.FolderName;
            ConfigManager.SaveConfig(_config);
            DetermineState();
        }
    }

    private void UpdateRealmlist()
    {
        try
        {
            var deDEPath = Path.Combine(_config.WowPath, "Data", "deDE", "realmlist.wtf");
            var enUSPath = Path.Combine(_config.WowPath, "Data", "enUS", "realmlist.wtf");
            var realmlistContent = "set realmlist 10.8.0.1";

            if (File.Exists(deDEPath)) File.WriteAllText(deDEPath, realmlistContent);
            if (File.Exists(enUSPath)) File.WriteAllText(enUSPath, realmlistContent);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to update realmlist: {ex.Message}");
        }
    }

    private void ClearCacheButton_Click(object sender, RoutedEventArgs e)
    {
        var cachePath = Path.Combine(_config.WowPath, "Cache");
        if (Directory.Exists(cachePath))
        {
            try
            {
                Directory.Delete(cachePath, true);
                MessageBox.Show("Cache successfully cleared!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not clear cache: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        else
        {
             MessageBox.Show("Cache folder does not exist or is already empty.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        PromptForWowPath();
    }
}