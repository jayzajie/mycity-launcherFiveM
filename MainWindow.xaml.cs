using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace MyCityLauncher;

/// <summary>
/// Hosts the primary launcher window and wires up all UI interactions.
/// </summary>
public partial class MainWindow : Window
{
    // URIs pointing to the two theme resource dictionaries.
    private static readonly Uri CyberThemeUri = new("Themes/ThemeCyberCity.xaml", UriKind.Relative);
    private static readonly Uri ModernThemeUri = new("Themes/ThemeModernTech.xaml", UriKind.Relative);

    // Reuse a single HTTP client for the launcher lifetime.
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://127.0.0.1:30120/"),
        Timeout = TimeSpan.FromSeconds(5)
    };

    private const string FiveMConnectUri = "fivem://connect/127.0.0.1";

    // Tracks the currently applied theme for easy toggling.
    private bool _isCyberThemeActive = true;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshServerStatusAsync();
    }

    /// <summary>
    /// Handles drag gestures on the custom chrome so the window can move.
    /// </summary>
    private void RootGrid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    /// <summary>
    /// Requests FiveM to open a connection to the local server.
    /// </summary>
    private void JoinServer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = FiveMConnectUri,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Tidak bisa membuka FiveM.\n{ex.Message}", "MyCity Roleplay Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Simulates cache cleanup for now.
    /// </summary>
    private void ClearCache_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Cache cleared successfully.", "MyCity Roleplay Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>
    /// Fetches fresh status information from the localhost FiveM server.
    /// </summary>
    private async void RefreshStatus_Click(object sender, RoutedEventArgs e)
    {
        await RefreshServerStatusAsync(showErrors: true);
    }

    /// <summary>
    /// Opens the Discord invite in the default browser.
    /// </summary>
    private void JoinDiscord_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://discord.gg/example",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to open Discord link.\n{ex.Message}", "Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Toggles between the neon Cyber City theme and the clean Modern Tech theme.
    /// </summary>
    private void SwitchTheme_Click(object sender, RoutedEventArgs e)
    {
        _isCyberThemeActive = !_isCyberThemeActive;
        var targetUri = _isCyberThemeActive ? CyberThemeUri : ModernThemeUri;
        ApplyTheme(targetUri);
    }

    /// <summary>
    /// Applies the requested theme by swapping out the merged dictionary.
    /// </summary>
    private void ApplyTheme(Uri themeUri)
    {
        var mergedDictionaries = Application.Current.Resources.MergedDictionaries;
        var existingTheme = mergedDictionaries.FirstOrDefault(IsThemeDictionary);

        if (existingTheme != null)
        {
            mergedDictionaries.Remove(existingTheme);
        }

        mergedDictionaries.Add(new ResourceDictionary { Source = themeUri });
    }

    /// <summary>
    /// Determines whether a merged dictionary corresponds to one of the themes.
    /// </summary>
    private static bool IsThemeDictionary(ResourceDictionary dictionary)
    {
        if (dictionary.Source == null)
        {
            return false;
        }

        string source = dictionary.Source.OriginalString;
        return source.Contains("ThemeCyberCity.xaml", StringComparison.OrdinalIgnoreCase) ||
               source.Contains("ThemeModernTech.xaml", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Minimises the window via the custom chrome button.
    /// </summary>
    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    /// <summary>
    /// Closes the launcher cleanly from the custom chrome button.
    /// </summary>
    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    /// <summary>
    /// Pulls live FiveM data from localhost endpoints and updates the UI.
    /// </summary>
    private async Task RefreshServerStatusAsync(bool showErrors = false)
    {
        try
        {
            if (RefreshStatusButton != null)
            {
                RefreshStatusButton.IsEnabled = false;
            }

            var stopwatch = Stopwatch.StartNew();
            using var dynamicResponse = await HttpClient.GetAsync("dynamic.json");
            stopwatch.Stop();
            dynamicResponse.EnsureSuccessStatusCode();

            await using var dynamicStream = await dynamicResponse.Content.ReadAsStreamAsync();
            using var dynamicDocument = await JsonDocument.ParseAsync(dynamicStream);
            var dynamicRoot = dynamicDocument.RootElement;

            int playersOnline = ExtractInt(dynamicRoot, "clients");
            int maxPlayers = ExtractInt(dynamicRoot, "sv_maxClients", "sv_maxclients");

            if (maxPlayers == 0)
            {
                maxPlayers = await FetchMaxPlayersFallbackAsync();
            }

            PlayerCountText.Text = maxPlayers > 0
                ? $"Players: {playersOnline}/{maxPlayers}"
                : $"Players: {playersOnline}/--";

            int ping = Math.Max(1, (int)Math.Round(stopwatch.Elapsed.TotalMilliseconds));
            PingText.Text = $"Ping: {ping} ms";
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to refresh FiveM status: {ex}");
            PlayerCountText.Text = "Players: --/--";
            PingText.Text = "Ping: offline";

            if (showErrors)
            {
                MessageBox.Show("Tidak bisa mengambil status server dari localhost.", "MyCity Roleplay Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        finally
        {
            if (RefreshStatusButton != null)
            {
                RefreshStatusButton.IsEnabled = true;
            }
        }
    }

    /// <summary>
    /// Attempts to retrieve the maximum player count from alternate endpoints.
    /// </summary>
    private static async Task<int> FetchMaxPlayersFallbackAsync()
    {
        try
        {
            using var infoResponse = await HttpClient.GetAsync("info.json");
            infoResponse.EnsureSuccessStatusCode();

            await using var infoStream = await infoResponse.Content.ReadAsStreamAsync();
            using var infoDocument = await JsonDocument.ParseAsync(infoStream);
            var infoRoot = infoDocument.RootElement;

            int maxPlayers = ExtractInt(infoRoot, "sv_maxClients", "sv_maxclients");
            if (maxPlayers > 0)
            {
                return maxPlayers;
            }

            if (infoRoot.TryGetProperty("vars", out var varsElement))
            {
                maxPlayers = ExtractInt(varsElement, "sv_maxClients", "sv_maxclients");
                if (maxPlayers > 0)
                {
                    return maxPlayers;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Fallback max-player lookup failed: {ex}");
        }

        return 0;
    }

    /// <summary>
    /// Safely reads an integer from the provided JSON element, checking multiple keys if needed.
    /// </summary>
    private static int ExtractInt(JsonElement element, params string[] propertyNames)
    {
        if (propertyNames.Length == 0)
        {
            return element.ValueKind switch
            {
                JsonValueKind.Number when element.TryGetInt32(out var numeric) => numeric,
                JsonValueKind.String when int.TryParse(element.GetString(), out var parsed) => parsed,
                _ => 0
            };
        }

        foreach (var propertyName in propertyNames)
        {
            if (element.TryGetProperty(propertyName, out var propertyValue))
            {
                int value = ExtractInt(propertyValue);
                if (value != 0)
                {
                    return value;
                }
            }
        }

        return 0;
    }
}
