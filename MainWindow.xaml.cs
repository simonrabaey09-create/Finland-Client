using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Version;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;

namespace Finland_Client
{
    public partial class MainWindow : Window
    {
        // ============================================
        // SERVICES
        // ============================================

        private readonly DispatcherTimer _snowTimer;
        private readonly DispatcherTimer _playTimer;

        private readonly MinecraftAuthService _authService;
        private readonly HttpClient _httpClient;
        private readonly ModrinthService _modrinthService;

        private readonly ProfileManager _profileManager;
        private string _selectedProfile = "Default";

        private MinecraftLauncher? _minecraftLauncher;

        // ============================================
        // MINECRAFT SESSION
        // ============================================

        private MSession? _minecraftSession;

        // ============================================
        // MINECRAFT PROCESS
        // ============================================

        private Process? _minecraftProcess;

        private DateTime _minecraftStartTime;

        // ============================================
        // STATE
        // ============================================

        private DateTime _lastSnowUpdate;

        private bool _snowEnabled = true;
        private bool _backgroundEnabled = true;

        private bool _isLoggingIn = false;
        private bool _isLaunchingMinecraft = false;
        private bool _isRefreshingMods = false;

        // ============================================
        // MINECRAFT
        // ============================================

        private const string MinecraftVersion = "1.21.11";

        // ============================================
        // PERFORMANCE MODS
        // ============================================

        private readonly string[] _optimizationProjects =
        {
            "sodium",
            "lithium",
            "ferrite-core",
            "immediatelyfast",
            "entityculling",
            "moreculling",
            "modernfix-mvus",
            "c2me-fabric",
            "noisiumforked",
            "krypton",
            "badoptimizations",
            "dynamic-fps",
            "fabric-api"
        };

        // ============================================
        // CONSTRUCTOR
        // ============================================

        public MainWindow()
        {
            InitializeComponent();

            // ========================================
            // PROFILE MANAGER
            // ========================================

            _profileManager = new ProfileManager();

            _profileManager.CreateProfileIfMissing(
                _selectedProfile);

            // ========================================
            // AUTHENTICATION
            // ========================================

            _authService = new MinecraftAuthService();

            // ========================================
            // HTTP CLIENT
            // ========================================

            _httpClient = new HttpClient();

            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
                "FinlandClient/1.0");

            // ========================================
            // MODRINTH SERVICE
            // ========================================

            _modrinthService =
                new ModrinthService(
                    _httpClient);

            // ========================================
            // MINECRAFT LAUNCHER
            // ========================================

            UpdateMinecraftLauncher();

            // ========================================
            // SNOW TIMER
            // ========================================

            _snowTimer = new DispatcherTimer
            {
                Interval =
                    TimeSpan.FromMilliseconds(16)
            };

            _snowTimer.Tick +=
                SnowTimer_Tick;

            // ========================================
            // MINECRAFT PLAY TIMER
            // ========================================

            _playTimer = new DispatcherTimer
            {
                Interval =
                    TimeSpan.FromSeconds(1)
            };

            _playTimer.Tick +=
                PlayTimer_Tick;

            // ========================================
            // WINDOW EVENTS
            // ========================================

            Loaded +=
                MainWindow_Loaded;

            SizeChanged +=
                MainWindow_SizeChanged;

            Closed +=
                MainWindow_Closed;

            // ========================================
            // SETTINGS EVENTS
            // ========================================

            SnowToggle.Checked +=
                SnowToggle_Changed;

            SnowToggle.Unchecked +=
                SnowToggle_Changed;

            BackgroundToggle.Checked +=
                BackgroundToggle_Changed;

            BackgroundToggle.Unchecked +=
                BackgroundToggle_Changed;
        }

        // ============================================
        // UPDATE MINECRAFT LAUNCHER
        // ============================================

        private void UpdateMinecraftLauncher()
        {
            string gameFolder =
                _profileManager.GetGameFolder(
                    _selectedProfile);

            Directory.CreateDirectory(
                gameFolder);

            _minecraftLauncher =
                new MinecraftLauncher(
                    new MinecraftPath(
                        gameFolder));
        }

        // ============================================
        // WINDOW LOADED
        // ============================================

        private async void MainWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                List<string> profiles =
                    _profileManager.GetProfiles();

                if (!profiles.Contains(
                        "Default",
                        StringComparer.OrdinalIgnoreCase))
                {
                    _profileManager.CreateProfile(
                        "Default");
                }

                _selectedProfile =
                    "Default";

                UpdateMinecraftLauncher();

                _lastSnowUpdate =
                    DateTime.UtcNow;

                UpdateCross();

                StartFinlandAnimations();

                if (SnowCanvas != null)
                {
                    SnowCanvas.StartSnow();
                }

                if (_snowEnabled)
                {
                    _snowTimer.Start();
                }

                // ========================================
                // RESTORE SIGN-IN
                // ========================================

                try
                {
                    MSession? cachedSession =
                        await _authService.LoginAsync();

                    if (cachedSession != null)
                    {
                        _minecraftSession =
                            cachedSession;

                        string username =
                            cachedSession.Username;

                        if (string.IsNullOrWhiteSpace(
                            username))
                        {
                            username =
                                "Minecraft Player";
                        }

                        SetSignedInUI(username);

                        await LoadMinecraftHeadAsync(
                            cachedSession);

                        PlayButton.IsEnabled =
                            true;

                        return;
                    }
                }
                catch
                {
                    // Cached authentication unavailable.
                }

                PlayButton.IsEnabled =
                    _minecraftSession != null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "MainWindow_Loaded error: "
                    + ex);

                try
                {
                    PlayButton.IsEnabled =
                        _minecraftSession != null;
                }
                catch
                {
                }
            }
        }

        // ============================================
        // FINLAND ANIMATIONS
        // ============================================

        private void StartFinlandAnimations()
        {
            try
            {
                if (FinlandFloatTransform != null)
                {
                    DoubleAnimation floatAnimation =
                        new DoubleAnimation
                        {
                            From = 0,
                            To = -7,
                            Duration =
                                TimeSpan.FromSeconds(2.4),
                            AutoReverse = true,
                            RepeatBehavior =
                                RepeatBehavior.Forever
                        };

                    floatAnimation.EasingFunction =
                        new SineEase
                        {
                            EasingMode =
                                EasingMode.EaseInOut
                        };

                    FinlandFloatTransform.BeginAnimation(
                        TranslateTransform.YProperty,
                        floatAnimation);
                }

                if (FinlandGlow != null)
                {
                    DoubleAnimation glowOpacityAnimation =
                        new DoubleAnimation
                        {
                            From = 0.25,
                            To = 0.75,
                            Duration =
                                TimeSpan.FromSeconds(1.8),
                            AutoReverse = true,
                            RepeatBehavior =
                                RepeatBehavior.Forever
                        };

                    FinlandGlow.BeginAnimation(
                        UIElement.OpacityProperty,
                        glowOpacityAnimation);

                    if (FinlandGlow.Effect is BlurEffect blur)
                    {
                        DoubleAnimation blurAnimation =
                            new DoubleAnimation
                            {
                                From = 18,
                                To = 32,
                                Duration =
                                    TimeSpan.FromSeconds(1.8),
                                AutoReverse = true,
                                RepeatBehavior =
                                    RepeatBehavior.Forever
                            };

                        blur.BeginAnimation(
                            BlurEffect.RadiusProperty,
                            blurAnimation);
                    }
                }

                if (FinlandShimmer != null)
                {
                    DoubleAnimation shimmerAnimation =
                        new DoubleAnimation
                        {
                            From = 0.05,
                            To = 0.55,
                            Duration =
                                TimeSpan.FromSeconds(1.5),
                            AutoReverse = true,
                            RepeatBehavior =
                                RepeatBehavior.Forever
                        };

                    FinlandShimmer.BeginAnimation(
                        UIElement.OpacityProperty,
                        shimmerAnimation);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Finland animation error: "
                    + ex);
            }
        }

        // ============================================
        // SET SIGNED-IN UI
        // ============================================

        private void SetSignedInUI(
            string username)
        {
            AccountName.Text =
                username;

            if (!string.IsNullOrWhiteSpace(
                username))
            {
                AccountAvatar.Text =
                    username.Substring(
                        0,
                        1)
                    .ToUpper();
            }
            else
            {
                AccountAvatar.Text =
                    "?";
            }

            AccountStatusTop.Text =
                "Signed in";

            AccountStatusTitle.Text =
                "Signed in as "
                + username;

            AccountDescription.Text =
                "Your Minecraft account is ready to play.";

            LoginStatusTitle.Text =
                "Signed in successfully";

            LoginStatusDescription.Text =
                "Your saved Microsoft account was restored.";
        }

        // ============================================
        // LOAD MINECRAFT PLAYER HEAD
        // ============================================

        private async Task LoadMinecraftHeadAsync(
            MSession session)
        {
            try
            {
                string uuid =
                    session.UUID
                        .ToString()
                        .Replace("-", "");

                if (string.IsNullOrWhiteSpace(uuid))
                {
                    return;
                }

                string profileUrl =
                    "https://sessionserver.mojang.com/session/minecraft/profile/"
                    + uuid;

                string json =
                    await _httpClient.GetStringAsync(
                        profileUrl);

                using JsonDocument document =
                    JsonDocument.Parse(json);

                JsonElement root =
                    document.RootElement;

                if (!root.TryGetProperty(
                        "properties",
                        out JsonElement properties))
                {
                    return;
                }

                foreach (JsonElement property
                    in properties.EnumerateArray())
                {
                    if (!property.TryGetProperty(
                            "name",
                            out JsonElement nameElement))
                    {
                        continue;
                    }

                    if (nameElement.GetString() !=
                        "textures")
                    {
                        continue;
                    }

                    if (!property.TryGetProperty(
                            "value",
                            out JsonElement valueElement))
                    {
                        continue;
                    }

                    string? encodedTextures =
                        valueElement.GetString();

                    if (string.IsNullOrWhiteSpace(
                        encodedTextures))
                    {
                        continue;
                    }

                    byte[] textureBytes =
                        Convert.FromBase64String(
                            encodedTextures);

                    string textureJson =
                        Encoding.UTF8.GetString(
                            textureBytes);

                    using JsonDocument textureDocument =
                        JsonDocument.Parse(
                            textureJson);

                    JsonElement textureRoot =
                        textureDocument.RootElement;

                    if (!textureRoot.TryGetProperty(
                            "textures",
                            out JsonElement textures))
                    {
                        continue;
                    }

                    if (!textures.TryGetProperty(
                            "SKIN",
                            out JsonElement skin))
                    {
                        continue;
                    }

                    if (!skin.TryGetProperty(
                            "url",
                            out JsonElement skinUrlElement))
                    {
                        continue;
                    }

                    string? skinUrl =
                        skinUrlElement.GetString();

                    if (string.IsNullOrWhiteSpace(
                        skinUrl))
                    {
                        continue;
                    }

                    await DownloadAndDisplayHeadAsync(
                        skinUrl);

                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Minecraft head error: "
                    + ex);

                AccountAvatarImage.Visibility =
                    Visibility.Collapsed;

                AccountAvatar.Visibility =
                    Visibility.Visible;
            }
        }

        // ============================================
        // DOWNLOAD SKIN + CREATE HEAD
        // ============================================

        private async Task DownloadAndDisplayHeadAsync(
            string skinUrl)
        {
            try
            {
                byte[] skinBytes =
                    await _httpClient.GetByteArrayAsync(
                        skinUrl);

                using MemoryStream stream =
                    new MemoryStream(
                        skinBytes);

                BitmapImage fullSkin =
                    new BitmapImage();

                fullSkin.BeginInit();

                fullSkin.CacheOption =
                    BitmapCacheOption.OnLoad;

                fullSkin.StreamSource =
                    stream;

                fullSkin.EndInit();

                fullSkin.Freeze();

                CroppedBitmap face =
                    new CroppedBitmap(
                        fullSkin,
                        new Int32Rect(
                            8,
                            8,
                            8,
                            8));

                face.Freeze();

                AccountAvatarImage.Source =
                    face;

                AccountAvatarImage.Visibility =
                    Visibility.Visible;

                AccountAvatar.Visibility =
                    Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Skin download error: "
                    + ex);

                AccountAvatarImage.Visibility =
                    Visibility.Collapsed;

                AccountAvatar.Visibility =
                    Visibility.Visible;
            }
        }

        // ============================================
        // WINDOW SIZE
        // ============================================

        private void MainWindow_SizeChanged(
            object sender,
            SizeChangedEventArgs e)
        {
            UpdateCross();

            if (SnowCanvas != null)
            {
                SnowCanvas.UpdateSize();
            }
        }

        // ============================================
        // FINLAND CROSS
        // ============================================

        private void UpdateCross()
        {
            if (CrossCanvas == null)
                return;

            double width =
                ActualWidth;

            double height =
                ActualHeight;

            if (width <= 0 ||
                height <= 0)
            {
                return;
            }

            double verticalX =
                width * 0.27;

            double horizontalY =
                height * 0.50;

            Canvas.SetLeft(
                CrossVertical,
                verticalX - 30);

            Canvas.SetTop(
                CrossVertical,
                0);

            CrossVertical.Width =
                60;

            CrossVertical.Height =
                height;

            Canvas.SetLeft(
                CrossHorizontal,
                0);

            Canvas.SetTop(
                CrossHorizontal,
                horizontalY - 30);

            CrossHorizontal.Width =
                width;

            CrossHorizontal.Height =
                60;

            Canvas.SetLeft(
                CrossVerticalGlow,
                verticalX - 90);

            Canvas.SetTop(
                CrossVerticalGlow,
                0);

            CrossVerticalGlow.Width =
                180;

            CrossVerticalGlow.Height =
                height;

            Canvas.SetLeft(
                CrossHorizontalGlow,
                0);

            Canvas.SetTop(
                CrossHorizontalGlow,
                horizontalY - 90);

            CrossHorizontalGlow.Width =
                width;

            CrossHorizontalGlow.Height =
                180;
        }

        // ============================================
        // SNOW
        // ============================================

        private void SnowTimer_Tick(
            object? sender,
            EventArgs e)
        {
            if (!_snowEnabled ||
                SnowCanvas == null)
            {
                return;
            }

            DateTime now =
                DateTime.UtcNow;

            double deltaTime =
                (now - _lastSnowUpdate)
                    .TotalSeconds;

            _lastSnowUpdate =
                now;

            deltaTime =
                Math.Clamp(
                    deltaTime,
                    0.001,
                    0.035);

            SnowCanvas.UpdateSnow(
                deltaTime);
        }

        // ============================================
        // SNOW TOGGLE
        // ============================================

        private void SnowToggle_Changed(
            object sender,
            RoutedEventArgs e)
        {
            _snowEnabled =
                SnowToggle.IsChecked == true;

            if (SnowCanvas == null)
                return;

            if (_snowEnabled)
            {
                SnowCanvas.StartSnow();

                _lastSnowUpdate =
                    DateTime.UtcNow;

                _snowTimer.Start();
            }
            else
            {
                _snowTimer.Stop();

                SnowCanvas.StopSnow();
            }
        }

        // ============================================
        // BACKGROUND TOGGLE
        // ============================================

        private void BackgroundToggle_Changed(
            object sender,
            RoutedEventArgs e)
        {
            _backgroundEnabled =
                BackgroundToggle.IsChecked == true;

            if (CrossCanvas != null)
            {
                CrossCanvas.Visibility =
                    _backgroundEnabled
                        ? Visibility.Visible
                        : Visibility.Collapsed;
            }
        }

        // ============================================
        // SHOW ONLY HOME
        // ============================================

        private void ShowHomePage()
        {
            HomePage.Visibility =
                Visibility.Visible;

            ProfilesPage.Visibility =
                Visibility.Collapsed;

            SettingsPage.Visibility =
                Visibility.Collapsed;

            LoginPage.Visibility =
                Visibility.Collapsed;

            ModsPage.Visibility =
                Visibility.Collapsed;
        }

        // ============================================
        // HOME
        // ============================================

        private void HomeButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ShowHomePage();
        }

        // ============================================
        // PROFILES
        // ============================================

        private void ProfilesButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            HomePage.Visibility =
                Visibility.Collapsed;

            ProfilesPage.Visibility =
                Visibility.Visible;

            SettingsPage.Visibility =
                Visibility.Collapsed;

            LoginPage.Visibility =
                Visibility.Collapsed;

            ModsPage.Visibility =
                Visibility.Collapsed;

            RefreshProfiles();
        }

        // ============================================
        // MODS BUTTON
        // ============================================

        private async void ModsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            HomePage.Visibility =
                Visibility.Collapsed;

            ProfilesPage.Visibility =
                Visibility.Collapsed;

            SettingsPage.Visibility =
                Visibility.Collapsed;

            LoginPage.Visibility =
                Visibility.Collapsed;

            ModsPage.Visibility =
                Visibility.Visible;

            await RefreshModsPageAsync();
        }

        // ============================================
        // MODS PAGE
        // ============================================

        private async Task RefreshModsPageAsync()
        {
            if (_isRefreshingMods)
                return;

            _isRefreshingMods = true;

            try
            {
                if (ModsList == null)
                    return;

                ModsList.Children.Clear();

                string modsFolder =
    _profileManager.GetModsFolder(
        _selectedProfile);

                Debug.WriteLine("=== MODS FOLDER ===");
                Debug.WriteLine("Selected profile: " + _selectedProfile);
                Debug.WriteLine("Mods folder: " + modsFolder);

                Directory.CreateDirectory(
                    modsFolder);

                // ========================================
                // AUTOMATIC PERFORMANCE MODS
                // ========================================

                foreach (string project
                    in _optimizationProjects)
                {
                    string installedJar =
                        FindAutomaticModJar(
                            project,
                            modsFolder);

                    string disabledJar =
                        FindAutomaticModDisabledJar(
                            project,
                            modsFolder);

                    string? filePath =
                        installedJar
                        ?? disabledJar;

                    bool installed =
                        filePath != null;

                    bool enabled =
                        installedJar != null;

                    AddModCard(
                        displayName:
                            project,
                        filePath:
                            filePath,
                        automatic:
                            true,
                        enabled:
                            enabled,
                        installed:
                            installed,
                        projectSlug:
                            project);
                }

                // ========================================
                // USER INSTALLED MODS
                // ========================================

                string[] allFiles =
                    Directory.GetFiles(
                        modsFolder,
                        "*",
                        SearchOption.TopDirectoryOnly);

                List<string> modFiles =
                    allFiles
                    .Where(IsJarOrDisabledJar)
                    .OrderBy(
                        Path.GetFileName,
                        StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (string filePath
                    in modFiles)
                {
                    string fileName =
                        Path.GetFileName(
                            filePath);

                    if (IsAutomaticModFile(
                        fileName))
                    {
                        continue;
                    }

                    bool enabled =
                        fileName.EndsWith(
                            ".jar",
                            StringComparison.OrdinalIgnoreCase);

                    string displayName =
                        Path.GetFileNameWithoutExtension(
                            enabled
                                ? fileName
                                : fileName.Substring(
                                    0,
                                    fileName.Length -
                                    ".disabled".Length));

                    AddModCard(
                        displayName:
                            displayName,
                        filePath:
                            filePath,
                        automatic:
                            false,
                        enabled:
                            enabled,
                        installed:
                            true,
                        projectSlug:
                            null);
                }

                if (modFiles.Count == 0 &&
                    _optimizationProjects.Length == 0)
                {
                    TextBlock emptyText =
                        new TextBlock
                        {
                            Text =
                                "No mods installed.",

                            Foreground =
                                new SolidColorBrush(
                                    Color.FromRgb(
                                        115,
                                        180,
                                        213)),

                            FontSize = 12,

                            HorizontalAlignment =
                                HorizontalAlignment.Center,

                            Margin =
                                new Thickness(
                                    0,
                                    30,
                                    0,
                                    30)
                        };

                    ModsList.Children.Add(
                        emptyText);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Mods page error: "
                    + ex);
            }
            finally
            {
                _isRefreshingMods = false;
            }
        }

        // ============================================
        // OLD COMPATIBILITY METHOD
        // ============================================

        private void RefreshModsPage()
        {
            _ = RefreshModsPageAsync();
        }

        // ============================================
        // CHECK JAR
        // ============================================

        private bool IsJarOrDisabledJar(
            string filePath)
        {
            string fileName =
                Path.GetFileName(
                    filePath);

            return fileName.EndsWith(
                       ".jar",
                       StringComparison.OrdinalIgnoreCase)
                   ||
                   fileName.EndsWith(
                       ".jar.disabled",
                       StringComparison.OrdinalIgnoreCase);
        }

        // ============================================
        // FIND AUTOMATIC MOD
        // ============================================

        private string? FindAutomaticModJar(
            string projectSlug,
            string modsFolder)
        {
            return Directory.GetFiles(
                    modsFolder,
                    "*.jar",
                    SearchOption.TopDirectoryOnly)
                .FirstOrDefault(
                    file =>
                        IsProjectFileMatch(
                            projectSlug,
                            file));
        }

        // ============================================
        // FIND DISABLED AUTOMATIC MOD
        // ============================================

        private string? FindAutomaticModDisabledJar(
            string projectSlug,
            string modsFolder)
        {
            return Directory.GetFiles(
                    modsFolder,
                    "*.jar.disabled",
                    SearchOption.TopDirectoryOnly)
                .FirstOrDefault(
                    file =>
                        IsProjectFileMatch(
                            projectSlug,
                            file));
        }

        // ============================================
        // CHECK PROJECT FILE MATCH
        // ============================================

        private bool IsProjectFileMatch(
            string projectSlug,
            string filePath)
        {
            string fileName =
                Path.GetFileNameWithoutExtension(
                    filePath);

            if (filePath.EndsWith(
                    ".jar.disabled",
                    StringComparison.OrdinalIgnoreCase))
            {
                fileName =
                    fileName.Replace(
                        ".jar",
                        "",
                        StringComparison.OrdinalIgnoreCase);
            }

            string normalizedFile =
                NormalizeModName(
                    fileName);

            string normalizedProject =
                NormalizeModName(
                    projectSlug);

            if (string.IsNullOrWhiteSpace(
                normalizedFile) ||
                string.IsNullOrWhiteSpace(
                normalizedProject))
            {
                return false;
            }

            return normalizedFile.Contains(
                       normalizedProject,
                       StringComparison.OrdinalIgnoreCase)
                   ||
                   normalizedProject.Contains(
                       normalizedFile,
                       StringComparison.OrdinalIgnoreCase);
        }

        // ============================================
        // CREATE MOD CARD
        // ============================================

        private void AddModCard(
            string displayName,
            string? filePath,
            bool automatic,
            bool enabled,
            bool installed,
            string? projectSlug)
        {
            Border card =
                new Border
                {
                    Margin =
                        new Thickness(
                            0,
                            0,
                            0,
                            10),

                    Padding =
                        new Thickness(15),

                    CornerRadius =
                        new CornerRadius(14),

                    Background =
                        new SolidColorBrush(
                            Color.FromArgb(
                                100,
                                11,
                                48,
                                74)),

                    BorderBrush =
                        new SolidColorBrush(
                            Color.FromRgb(
                                20,
                                130,
                                200)),

                    BorderThickness =
                        new Thickness(1)
                };

            Grid grid =
                new Grid();

            grid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        new GridLength(
                            1,
                            GridUnitType.Star)
                });

            grid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        new GridLength(
                            220)
                });

            StackPanel info =
                new StackPanel();

            TextBlock name =
                new TextBlock
                {
                    Text =
                        displayName,

                    FontSize = 14,

                    FontWeight =
                        FontWeights.Bold,

                    TextTrimming =
                        TextTrimming.CharacterEllipsis
                };

            string statusDescription;

            if (!installed)
            {
                statusDescription =
                    automatic
                        ? "Automatic performance mod • not installed"
                        : "Not installed";
            }
            else if (enabled)
            {
                statusDescription =
                    automatic
                        ? "Automatic performance mod • enabled"
                        : "Installed • enabled";
            }
            else
            {
                statusDescription =
                    automatic
                        ? "Automatic performance mod • disabled"
                        : "Installed • disabled";
            }

            TextBlock description =
                new TextBlock
                {
                    Text =
                        statusDescription,

                    Margin =
                        new Thickness(
                            0,
                            4,
                            0,
                            0),

                    FontSize = 11,

                    Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                110,
                                174,
                                208)),

                    TextTrimming =
                        TextTrimming.CharacterEllipsis
                };

            info.Children.Add(
                name);

            info.Children.Add(
                description);

            Grid.SetColumn(
                info,
                0);

            grid.Children.Add(
                info);

            // ========================================
            // AUTOMATIC MOD
            // ========================================

            if (automatic)
            {
                StackPanel buttons =
                    new StackPanel
                    {
                        Orientation =
                            Orientation.Horizontal,

                        HorizontalAlignment =
                            HorizontalAlignment.Right,

                        VerticalAlignment =
                            VerticalAlignment.Center
                    };

                if (installed)
                {
                    Button toggleButton =
                        new Button
                        {
                            Content =
                                enabled
                                    ? "DISABLE"
                                    : "ENABLE",

                            Width = 78,

                            Height = 32,

                            Margin =
                                new Thickness(
                                    0,
                                    0,
                                    6,
                                    0),

                            Style =
                                (Style)FindResource(
                                    "SecondaryButton"),

                            Tag =
                                filePath
                        };

                    toggleButton.Click +=
                        ToggleModButton_Click;
                    buttons.Children.Add(
                        toggleButton);
                }

                Border status =
                    new Border
                    {
                        Width = 70,
                        Height = 28,

                        CornerRadius =
                            new CornerRadius(10),

                        Background =
                            new SolidColorBrush(
                                Color.FromRgb(
                                    20,
                                    116,
                                    173)),

                        VerticalAlignment =
                            VerticalAlignment.Center
                    };

                TextBlock statusText =
                    new TextBlock
                    {
                        Text =
                            installed
                                ? enabled
                                    ? "ON"
                                    : "OFF"
                                : "AUTO",

                        HorizontalAlignment =
                            HorizontalAlignment.Center,

                        VerticalAlignment =
                            VerticalAlignment.Center,

                        FontSize = 10,

                        FontWeight =
                            FontWeights.Bold
                    };

                status.Child =
                    statusText;

                buttons.Children.Add(
                    status);

                Grid.SetColumn(
                    buttons,
                    1);

                grid.Children.Add(
                    buttons);
            }
            else
            {
                StackPanel buttons =
                    new StackPanel
                    {
                        Orientation =
                            Orientation.Horizontal,

                        HorizontalAlignment =
                            HorizontalAlignment.Right,

                        VerticalAlignment =
                            VerticalAlignment.Center
                    };

                if (installed)
                {
                    Button toggleButton =
                        new Button
                        {
                            Content =
                                enabled
                                    ? "DISABLE"
                                    : "ENABLE",

                            Width = 78,

                            Height = 32,

                            Margin =
                                new Thickness(
                                    0,
                                    0,
                                    6,
                                    0),

                            Style =
                                (Style)FindResource(
                                    "SecondaryButton"),

                            Tag =
                                filePath
                        };

                    toggleButton.Click +=
                        ToggleModButton_Click;

                    buttons.Children.Add(
                        toggleButton);

                    Button removeButton =
                        new Button
                        {
                            Content =
                                "REMOVE",

                            Width = 78,

                            Height = 32,

                            Style =
                                (Style)FindResource(
                                    "SecondaryButton"),

                            Tag =
                                filePath
                        };

                    removeButton.Click +=
                        RemoveModButton_Click;

                    buttons.Children.Add(
                        removeButton);
                }

                Grid.SetColumn(
                    buttons,
                    1);

                grid.Children.Add(
                    buttons);
            }

            card.Child =
                grid;

            ModsList.Children.Add(
                card);
        }

        // ============================================
        // ENABLE / DISABLE MOD
        // ============================================

        private async void ToggleModButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            if (button.Tag is not string filePath)
                return;

            try
            {
                if (!File.Exists(filePath))
                {
                    await RefreshModsPageAsync();
                    return;
                }

                string newPath;

                if (filePath.EndsWith(
                        ".jar.disabled",
                        StringComparison.OrdinalIgnoreCase))
                {
                    newPath =
                        filePath.Substring(
                            0,
                            filePath.Length -
                            ".disabled".Length);
                }
                else if (filePath.EndsWith(
                             ".jar",
                             StringComparison.OrdinalIgnoreCase))
                {
                    newPath =
                        filePath
                        + ".disabled";
                }
                else
                {
                    return;
                }

                if (File.Exists(newPath))
                {
                    File.Delete(newPath);
                }

                File.Move(
                    filePath,
                    newPath);

                string action =
                    newPath.EndsWith(
                        ".disabled",
                        StringComparison.OrdinalIgnoreCase)
                        ? "disabled"
                        : "enabled";

                AccountStatusTitle.Text =
                    "Mod "
                    + action;

                AccountDescription.Text =
                    $"{Path.GetFileName(filePath)} was {action}.";

                await RefreshModsPageAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not change the mod state.\n\n"
                    + ex.Message,
                    "Finland Client",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ============================================
        // ADD MOD BUTTON
        // ============================================

        private async void AddModButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                string modsFolder =
    _profileManager.GetModsFolder(
        _selectedProfile);

                Directory.CreateDirectory(
                    modsFolder);

                OpenFileDialog dialog =
                    new OpenFileDialog
                    {
                        Title =
                            "Select Minecraft Mod",

                        Filter =
                            "Minecraft Mod (*.jar)|*.jar",

                        Multiselect = true,

                        CheckFileExists = true,

                        CheckPathExists = true
                    };

                bool? result =
                    dialog.ShowDialog();

                if (result != true)
                    return;

                int addedCount = 0;
                int skippedCount = 0;

                foreach (string selectedFile
                    in dialog.FileNames)
                {
                    try
                    {
                        if (!File.Exists(
                            selectedFile))
                        {
                            skippedCount++;
                            continue;
                        }

                        string fileName =
                            Path.GetFileName(
                                selectedFile);

                        if (!fileName.EndsWith(
                                ".jar",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            skippedCount++;
                            continue;
                        }

                        string destination =
                            Path.Combine(
                                modsFolder,
                                fileName);

                        if (string.Equals(
                                Path.GetFullPath(
                                    selectedFile),
                                Path.GetFullPath(
                                    destination),
                                StringComparison.OrdinalIgnoreCase))
                        {
                            skippedCount++;
                            continue;
                        }

                        File.Copy(
                            selectedFile,
                            destination,
                            true);

                        addedCount++;
                    }
                    catch (Exception ex)
                    {
                        skippedCount++;

                        Debug.WriteLine(
                            "Could not add mod: "
                            + selectedFile
                            + " - "
                            + ex);
                    }
                }

                await RefreshModsPageAsync();

                if (addedCount > 0)
                {
                    AccountStatusTitle.Text =
                        "Mods added";

                    AccountDescription.Text =
                        addedCount == 1
                            ? "1 mod was added to the selected profile."
                            : $"{addedCount} mods were added to the selected profile.";
                }

                if (skippedCount > 0)
                {
                    MessageBox.Show(
                        $"{addedCount} mod(s) added.\n"
                        + $"{skippedCount} mod(s) skipped.",
                        "Finland Client",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not add the selected mod(s).\n\n"
                    + ex.Message,
                    "Add Mod",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ============================================
        // REMOVE MOD BUTTON
        // ============================================

        private async void RemoveModButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            if (button.Tag is not string filePath)
                return;

            try
            {
                if (!File.Exists(filePath))
                {
                    await RefreshModsPageAsync();
                    return;
                }

                string modName =
                    Path.GetFileName(
                        filePath);

                MessageBoxResult result =
                    MessageBox.Show(
                        $"Are you sure you want to remove \"{modName}\" from this profile?",
                        "Remove Mod",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                if (result !=
                    MessageBoxResult.Yes)
                {
                    return;
                }

                File.Delete(
                    filePath);

                await RefreshModsPageAsync();

                AccountStatusTitle.Text =
                    "Mod removed";

                AccountDescription.Text =
                    $"Removed {modName} from the selected profile.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not remove this mod.\n\n"
                    + ex.Message,
                    "Remove Mod",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ============================================
        // MODRINTH SEARCH
        //
        // This can be called by your XAML search
        // button once the search controls are added.
        // ============================================

        private async Task<List<ModrinthSearchResult>>
            SearchModrinthAsync(
                string query)
        {
            try
            {
                return await _modrinthService
                    .SearchModsAsync(
                        query,
                        MinecraftVersion);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Modrinth search failed: "
                    + ex);

                return new List<ModrinthSearchResult>();
            }
        }

        // ============================================
        // MODRINTH SEARCH BUTTON
        // ============================================

        private async void SearchModrinthButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            await PerformModrinthSearchAsync();
        }

        // ============================================
        // MODRINTH SEARCH ENTER KEY
        // ============================================

        private async void ModrinthSearchBox_KeyDown(
            object sender,
            KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
            {
                return;
            }

            e.Handled = true;

            await PerformModrinthSearchAsync();
        }

        // ============================================
        // PERFORM MODRINTH SEARCH
        // ============================================

        private async Task PerformModrinthSearchAsync()
        {
            if (ModrinthSearchBox == null ||
                ModrinthSearchList == null)
            {
                return;
            }

            string query =
                ModrinthSearchBox.Text?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(query))
            {
                ModrinthSearchList.Children.Clear();

                if (ModrinthSearchStatus != null)
                {
                    ModrinthSearchStatus.Text =
                        "Enter a mod name to search Modrinth.";
                }

                return;
            }

            if (ModrinthSearchButton != null)
            {
                ModrinthSearchButton.IsEnabled = false;
            }

            ModrinthSearchList.Children.Clear();

            if (ModrinthSearchStatus != null)
            {
                ModrinthSearchStatus.Text =
                    "Searching Modrinth...";
            }

            try
            {
                string minecraftVersion =
                    MinecraftVersion;

                string loader =
                    "Fabric";

                if (ModrinthLoaderFilter?.SelectedItem
                    is ComboBoxItem loaderItem)
                {
                    string? selectedLoader =
                        loaderItem.Content?.ToString();

                    if (!string.IsNullOrWhiteSpace(
                        selectedLoader))
                    {
                        loader = selectedLoader;
                    }
                }

                // The existing ModrinthService already applies
                // the Fabric + Minecraft version compatibility
                // filtering. Keep the UI filter visible while
                // preserving the existing service behavior.
                if (!string.Equals(
                        loader,
                        "Fabric",
                        StringComparison.OrdinalIgnoreCase))
                {
                    ModrinthSearchStatus.Text =
                        "Only Fabric mods are supported by Finland Client.";

                    return;
                }

                if (ModrinthMinecraftFilter?.SelectedItem
                    is ComboBoxItem versionItem)
                {
                    string? selectedVersion =
                        versionItem.Content?.ToString();

                    if (!string.IsNullOrWhiteSpace(
                        selectedVersion))
                    {
                        minecraftVersion =
                            selectedVersion;
                    }
                }

                List<ModrinthSearchResult> results =
                    await _modrinthService
                        .SearchModsAsync(
                            query,
                            minecraftVersion);

                if (results == null ||
                    results.Count == 0)
                {
                    ModrinthSearchStatus.Text =
                        $"No Fabric mods found for Minecraft {minecraftVersion}.";

                    return;
                }

                foreach (ModrinthSearchResult result
                    in results)
                {
                    AddModrinthSearchCard(
                        result);
                }

                ModrinthSearchStatus.Text =
                    $"Found {results.Count} compatible mod"
                    + (results.Count == 1 ? "" : "s")
                    + ".";
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Modrinth UI search failed: "
                    + ex);

                ModrinthSearchStatus.Text =
                    "Modrinth search failed.";

                MessageBox.Show(
                    "Could not search Modrinth.\n\n"
                    + ex.Message,
                    "Modrinth Search",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                if (ModrinthSearchButton != null)
                {
                    ModrinthSearchButton.IsEnabled = true;
                }
            }
        }

        // ============================================
        // CREATE MODRINTH SEARCH CARD
        // ============================================

        private void AddModrinthSearchCard(
            ModrinthSearchResult result)
        {
            if (ModrinthSearchList == null)
            {
                return;
            }

            Border card =
                new Border
                {
                    Margin =
                        new Thickness(
                            0,
                            0,
                            0,
                            10),

                    Padding =
                        new Thickness(16),

                    CornerRadius =
                        new CornerRadius(14),

                    Background =
                        new SolidColorBrush(
                            Color.FromArgb(
                                100,
                                11,
                                48,
                                74)),

                    BorderBrush =
                        new SolidColorBrush(
                            Color.FromRgb(
                                20,
                                130,
                                200)),

                    BorderThickness =
                        new Thickness(1)
                };

            Grid grid =
                new Grid();

            grid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        new GridLength(
                            1,
                            GridUnitType.Star)
                });

            grid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        new GridLength(105)
                });

            StackPanel info =
                new StackPanel();

            TextBlock name =
                new TextBlock
                {
                    Text =
                        string.IsNullOrWhiteSpace(
                            result.Title)
                            ? result.Slug
                            : result.Title,

                    FontSize = 14,

                    FontWeight =
                        FontWeights.Bold,

                    TextTrimming =
                        TextTrimming.CharacterEllipsis
                };

            TextBlock description =
                new TextBlock
                {
                    Text =
                        string.IsNullOrWhiteSpace(
                            result.Description)
                            ? "No description available."
                            : result.Description,

                    Margin =
                        new Thickness(
                            0,
                            5,
                            8,
                            0),

                    Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                110,
                                174,
                                208)),

                    FontSize = 10,

                    TextWrapping =
                        TextWrapping.Wrap,

                    MaxHeight = 38
                };

            TextBlock meta =
                new TextBlock
                {
                    Text =
                        $"Fabric • Minecraft {MinecraftVersion}"
                        + (result.Downloads > 0
                            ? $" • {result.Downloads:N0} downloads"
                            : ""),

                    Margin =
                        new Thickness(
                            0,
                            7,
                            8,
                            0),

                    Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                115,
                                180,
                                213)),

                    FontSize = 9
                };

            info.Children.Add(name);
            info.Children.Add(description);
            info.Children.Add(meta);

            Grid.SetColumn(
                info,
                0);

            grid.Children.Add(info);

            Button installButton =
                new Button
                {
                    Content = "INSTALL",

                    Width = 90,

                    Height = 34,

                    HorizontalAlignment =
                        HorizontalAlignment.Right,

                    VerticalAlignment =
                        VerticalAlignment.Center,

                    Style =
                        (Style)FindResource(
                            "SecondaryButton"),

                    Tag =
                        string.IsNullOrWhiteSpace(
                            result.ProjectId)
                            ? result.Slug
                            : result.ProjectId
                };

            installButton.Click +=
                InstallSearchModButton_Click;

            Grid.SetColumn(
                installButton,
                1);

            grid.Children.Add(
                installButton);

            card.Child =
                grid;

            ModrinthSearchList.Children.Add(
                card);
        }

        // ============================================
        // INSTALL SEARCH RESULT
        // ============================================

        private async void InstallSearchModButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button)
            {
                return;
            }

            if (button.Tag is not string projectIdOrSlug ||
                string.IsNullOrWhiteSpace(projectIdOrSlug))
            {
                return;
            }

            try
            {
                button.IsEnabled = false;
                button.Content = "INSTALLING";

                await InstallModrinthModAsync(
                    projectIdOrSlug);

                button.Content = "INSTALLED";

                if (ModrinthSearchStatus != null)
                {
                    ModrinthSearchStatus.Text =
                        $"{projectIdOrSlug} installed successfully.";
                }
            }
            catch (Exception ex)
            {
                button.IsEnabled = true;
                button.Content = "INSTALL";

                Debug.WriteLine(
                    "Modrinth search-result install failed: "
                    + ex);

                MessageBox.Show(
                    "Could not install this mod.\n\n"
                    + ex.Message,
                    "Modrinth Install",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ============================================
        // INSTALL MODRINTH MOD
        // ============================================

        private async Task<string>
            InstallModrinthModAsync(
                string projectIdOrSlug)
        {
            string modsFolder =
    _profileManager.GetModsFolder(
        _selectedProfile);

            Directory.CreateDirectory(
                modsFolder);

            AccountStatusTitle.Text =
                "Installing mod";

            AccountDescription.Text =
                $"Installing {projectIdOrSlug} from Modrinth...";

            HashSet<string> installedProjects =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            HashSet<string> installingProjects =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            string output =
                await InstallModrinthProjectWithDependenciesAsync(
                    projectIdOrSlug,
                    modsFolder,
                    installedProjects,
                    installingProjects);

            AccountStatusTitle.Text =
                "Mod installed";

            AccountDescription.Text =
                $"{projectIdOrSlug} was installed successfully.";

            await RefreshModsPageAsync();

            return output;
        }

        // ============================================
        // INSTALL MODRINTH PROJECT + DEPENDENCIES
        // ============================================

        private async Task<string>
            InstallModrinthProjectWithDependenciesAsync(
                string projectIdOrSlug,
                string modsFolder,
                HashSet<string> installedProjects,
                HashSet<string> installingProjects)
        {
            if (installedProjects.Contains(
                projectIdOrSlug))
            {
                return "";
            }

            if (installingProjects.Contains(
                projectIdOrSlug))
            {
                return "";
            }

            installingProjects.Add(
                projectIdOrSlug);

            try
            {
                ModrinthVersion? version =
                    await _modrinthService
                        .GetLatestVersionAsync(
                            projectIdOrSlug,
                            MinecraftVersion);

                if (version == null)
                {
                    throw new InvalidOperationException(
                        "No compatible Fabric version was found for "
                        + projectIdOrSlug
                        + " on Minecraft "
                        + MinecraftVersion
                        + ".");
                }

                // ========================================
                // REQUIRED DEPENDENCIES
                // ========================================

                foreach (ModrinthDependency dependency
                    in version.Dependencies)
                {
                    if (!string.Equals(
                            dependency.DependencyType,
                            "required",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(
                        dependency.VersionId))
                    {
                        await InstallModrinthVersionWithDependenciesAsync(
                            dependency.VersionId,
                            modsFolder,
                            installedProjects,
                            installingProjects);
                    }
                    else if (!string.IsNullOrWhiteSpace(
                        dependency.ProjectId))
                    {
                        await InstallModrinthProjectWithDependenciesAsync(
                            dependency.ProjectId,
                            modsFolder,
                            installedProjects,
                            installingProjects);
                    }
                }

                // ========================================
                // CHECK IF ALREADY INSTALLED
                // ========================================

                ModrinthFile? primaryFile =
                    version.GetPrimaryFile();

                if (primaryFile == null)
                {
                    throw new InvalidOperationException(
                        "No downloadable JAR was found for "
                        + projectIdOrSlug
                        + ".");
                }

                string destination =
                    Path.Combine(
                        modsFolder,
                        primaryFile.FileName);

                string disabledDestination =
                    destination
                    + ".disabled";

                if (File.Exists(destination) ||
                    File.Exists(disabledDestination))
                {
                    installedProjects.Add(
                        projectIdOrSlug);

                    return File.Exists(
                        destination)
                        ? destination
                        : disabledDestination;
                }

                string installedPath =
                    await _modrinthService
                        .InstallVersionAsync(
                            version.Id,
                            modsFolder);

                installedProjects.Add(
                    projectIdOrSlug);

                return installedPath;
            }
            finally
            {
                installingProjects.Remove(
                    projectIdOrSlug);
            }
        }

        // ============================================
        // INSTALL SPECIFIC MODRINTH VERSION
        // ============================================

        private async Task<string>
            InstallModrinthVersionWithDependenciesAsync(
                string versionId,
                string modsFolder,
                HashSet<string> installedProjects,
                HashSet<string> installingProjects)
        {
            string key =
                "version:"
                + versionId;

            if (installedProjects.Contains(key))
                return "";

            if (installingProjects.Contains(key))
                return "";

            installingProjects.Add(key);

            try
            {
                ModrinthVersion? version =
                    await GetModrinthVersionAsync(
                        versionId);

                if (version == null)
                {
                    throw new InvalidOperationException(
                        "Could not find required Modrinth dependency "
                        + versionId
                        + ".");
                }

                foreach (ModrinthDependency dependency
                    in version.Dependencies)
                {
                    if (!string.Equals(
                            dependency.DependencyType,
                            "required",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(
                        dependency.VersionId))
                    {
                        await InstallModrinthVersionWithDependenciesAsync(
                            dependency.VersionId,
                            modsFolder,
                            installedProjects,
                            installingProjects);
                    }
                    else if (!string.IsNullOrWhiteSpace(
                        dependency.ProjectId))
                    {
                        await InstallModrinthProjectWithDependenciesAsync(
                            dependency.ProjectId,
                            modsFolder,
                            installedProjects,
                            installingProjects);
                    }
                }

                ModrinthFile? file =
                    version.GetPrimaryFile();

                if (file == null)
                {
                    return "";
                }

                string destination =
                    Path.Combine(
                        modsFolder,
                        file.FileName);

                if (!File.Exists(destination) &&
                    !File.Exists(
                        destination + ".disabled"))
                {
                    await _modrinthService
                        .InstallVersionAsync(
                            version.Id,
                            modsFolder);
                }

                installedProjects.Add(key);

                if (!string.IsNullOrWhiteSpace(
                    version.ProjectId))
                {
                    installedProjects.Add(
                        version.ProjectId);
                }

                return destination;
            }
            finally
            {
                installingProjects.Remove(key);
            }
        }

        // ============================================
        // GET SPECIFIC MODRINTH VERSION
        // ============================================

        private async Task<ModrinthVersion?>
            GetModrinthVersionAsync(
                string versionId)
        {
            try
            {
                string url =
                    "https://api.modrinth.com/v2/version/"
                    + Uri.EscapeDataString(
                        versionId);

                string json =
                    await _httpClient.GetStringAsync(
                        url);

                using JsonDocument document =
                    JsonDocument.Parse(
                        json);

                JsonElement root =
                    document.RootElement;

                // Recreate the model using the public
                // ModrinthService methods where possible.
                string? projectId =
                    root.TryGetProperty(
                        "project_id",
                        out JsonElement projectElement)
                        ? projectElement.GetString()
                        : null;

                if (string.IsNullOrWhiteSpace(
                    projectId))
                {
                    return null;
                }

                List<ModrinthVersion> versions =
                    await _modrinthService
                        .GetCompatibleVersionsAsync(
                            projectId,
                            MinecraftVersion);

                return versions.FirstOrDefault(
                    version =>
                        string.Equals(
                            version.Id,
                            versionId,
                            StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Could not read Modrinth version: "
                    + ex);

                return null;
            }
        }

        // ============================================
        // CHECK MOD UPDATE
        // ============================================

        private async Task<ModUpdateInfo?>
            CheckModUpdateAsync(
                string projectIdOrSlug,
                string installedVersion)
        {
            try
            {
                return await _modrinthService
                    .CheckForUpdateAsync(
                        projectIdOrSlug,
                        installedVersion,
                        MinecraftVersion);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Mod update check failed: "
                    + ex);

                return null;
            }
        }

        // ============================================
        // UPDATE MOD
        // ============================================

        private async Task<bool>
            UpdateModAsync(
                string projectIdOrSlug,
                string installedVersion)
        {
            try
            {
                ModUpdateInfo? update =
                    await CheckModUpdateAsync(
                        projectIdOrSlug,
                        installedVersion);

                if (update == null ||
                    !update.UpdateAvailable)
                {
                    return false;
                }

                string modsFolder =
    _profileManager.GetModsFolder(
        _selectedProfile);

                Directory.CreateDirectory(
                    modsFolder);

                List<string> existingFiles =
                    FindProjectFiles(
                        projectIdOrSlug,
                        modsFolder);

                string? disabledFile =
                    existingFiles.FirstOrDefault(
                        file =>
                            file.EndsWith(
                                ".jar.disabled",
                                StringComparison.OrdinalIgnoreCase));

                bool wasDisabled =
                    disabledFile != null;

                AccountStatusTitle.Text =
                    "Updating mod";

                AccountDescription.Text =
                    $"Updating {projectIdOrSlug}...";

                string newFile =
                    await _modrinthService
                        .InstallVersionAsync(
                            update.LatestVersionId,
                            modsFolder);

                foreach (string oldFile
                    in existingFiles)
                {
                    if (!string.Equals(
                            oldFile,
                            newFile,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        TryDeleteFile(oldFile);
                    }
                }

                if (wasDisabled &&
                    File.Exists(newFile))
                {
                    string disabledPath =
                        newFile
                        + ".disabled";

                    if (File.Exists(
                        disabledPath))
                    {
                        File.Delete(
                            disabledPath);
                    }

                    File.Move(
                        newFile,
                        disabledPath);
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Mod update failed: "
                    + ex);

                return false;
            }
        }

        // ============================================
        // FIND PROJECT FILES
        // ============================================

        private List<string>
            FindProjectFiles(
                string projectSlug,
                string modsFolder)
        {
            List<string> result =
                new List<string>();

            if (!Directory.Exists(
                modsFolder))
            {
                return result;
            }

            foreach (string file
                in Directory.GetFiles(
                    modsFolder,
                    "*",
                    SearchOption.TopDirectoryOnly))
            {
                if (!IsJarOrDisabledJar(
                    file))
                {
                    continue;
                }

                if (IsProjectFileMatch(
                    projectSlug,
                    file))
                {
                    result.Add(file);
                }
            }

            return result;
        }

        // ============================================
        // CHECK AUTOMATIC MOD
        // ============================================

        private bool IsAutomaticModFile(
            string fileName)
        {
            string cleanName =
                fileName;

            if (cleanName.EndsWith(
                ".jar.disabled",
                StringComparison.OrdinalIgnoreCase))
            {
                cleanName =
                    cleanName.Substring(
                        0,
                        cleanName.Length -
                        ".disabled".Length);
            }

            string normalizedFile =
                NormalizeModName(
                    Path.GetFileNameWithoutExtension(
                        cleanName));

            foreach (string project
                in _optimizationProjects)
            {
                string normalizedProject =
                    NormalizeModName(
                        project);

                if (string.IsNullOrWhiteSpace(
                    normalizedProject))
                {
                    continue;
                }

                if (normalizedFile.Contains(
                        normalizedProject,
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    normalizedProject.Contains(
                        normalizedFile,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // ============================================
        // REFRESH PROFILES
        // ============================================

        private void RefreshProfiles()
        {
            if (ProfilesList == null)
                return;

            ProfilesList.Children.Clear();

            List<string> profiles =
                _profileManager.GetProfiles();

            if (profiles.Count == 0)
            {
                TextBlock emptyText =
                    new TextBlock
                    {
                        Text =
                            "No profiles found.",

                        Foreground =
                            new SolidColorBrush(
                                Color.FromRgb(
                                    115,
                                    180,
                                    213)),

                        FontSize = 12,

                        HorizontalAlignment =
                            HorizontalAlignment.Center,

                        Margin =
                            new Thickness(
                                0,
                                30,
                                0,
                                30)
                    };

                ProfilesList.Children.Add(
                    emptyText);

                return;
            }

            foreach (string profile
                in profiles)
            {
                ProfilesList.Children.Add(
                    CreateProfileCard(
                        profile));
            }
        }

        // ============================================
        // CREATE PROFILE CARD
        // ============================================

        private Border CreateProfileCard(
            string profileName)
        {
            bool isSelected =
                string.Equals(
                    profileName,
                    _selectedProfile,
                    StringComparison.OrdinalIgnoreCase);

            Border card =
                new Border
                {
                    Margin =
                        new Thickness(
                            0,
                            0,
                            0,
                            12),

                    Padding =
                        new Thickness(20),

                    CornerRadius =
                        new CornerRadius(18),

                    Background =
                        new SolidColorBrush(
                            Color.FromArgb(
                                isSelected
                                    ? (byte)130
                                    : (byte)97,
                                11,
                                48,
                                74)),

                    BorderBrush =
                        new SolidColorBrush(
                            isSelected
                                ? Color.FromRgb(
                                    23,
                                    130,
                                    205)
                                : Color.FromRgb(
                                    20,
                                    130,
                                    200)),

                    BorderThickness =
                        new Thickness(1)
                };

            Grid grid =
                new Grid();

            grid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        new GridLength(65)
                });

            grid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        new GridLength(
                            1,
                            GridUnitType.Star)
                });

            grid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width =
                        new GridLength(130)
                });

            Border icon =
                new Border
                {
                    Width = 56,
                    Height = 56,

                    CornerRadius =
                        new CornerRadius(16),

                    Background =
                        new SolidColorBrush(
                            Color.FromRgb(
                                20,
                                116,
                                173))
                };

            TextBlock iconText =
                new TextBlock
                {
                    Text =
                        string.IsNullOrWhiteSpace(
                            profileName)
                            ? "?"
                            : profileName
                                .Substring(
                                    0,
                                    1)
                                .ToUpper(),

                    HorizontalAlignment =
                        HorizontalAlignment.Center,

                    VerticalAlignment =
                        VerticalAlignment.Center,

                    FontSize = 20,

                    FontWeight =
                        FontWeights.Bold
                };

            icon.Child =
                iconText;

            Grid.SetColumn(
                icon,
                0);

            grid.Children.Add(
                icon);

            StackPanel info =
                new StackPanel
                {
                    VerticalAlignment =
                        VerticalAlignment.Center
                };

            TextBlock name =
                new TextBlock
                {
                    Text =
                        profileName,

                    FontSize = 14,

                    FontWeight =
                        FontWeights.Bold
                };

            TextBlock description =
                new TextBlock
                {
                    Text =
                        isSelected
                            ? "Currently selected profile"
                            : "Minecraft profile",

                    Margin =
                        new Thickness(
                            0,
                            5,
                            0,
                            0),

                    Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(
                                110,
                                174,
                                208)),

                    FontSize = 11
                };

            info.Children.Add(
                name);

            info.Children.Add(
                description);

            Grid.SetColumn(
                info,
                1);

            grid.Children.Add(
                info);

            StackPanel buttons =
                new StackPanel
                {
                    VerticalAlignment =
                        VerticalAlignment.Center
                };

            Button selectButton =
                new Button
                {
                    Content =
                        isSelected
                            ? "SELECTED"
                            : "SELECT",

                    Height = 38,

                    Style =
                        (Style)FindResource(
                            "SecondaryButton"),

                    Tag =
                        profileName
                };

            selectButton.Click +=
                SelectProfileButton_Click;

            Button openFolderButton =
                new Button
                {
                    Content =
                        "OPEN FOLDER",

                    Height = 30,

                    Margin =
                        new Thickness(
                            0,
                            7,
                            0,
                            0),

                    Style =
                        (Style)FindResource(
                            "SecondaryButton"),

                    Tag =
                        profileName
                };

            openFolderButton.Click +=
                OpenProfileFolderButton_Click;

            Button deleteButton =
                new Button
                {
                    Content =
                        "DELETE",

                    Height = 30,

                    Margin =
                        new Thickness(
                            0,
                            7,
                            0,
                            0),

                    Style =
                        (Style)FindResource(
                            "SecondaryButton"),

                    Tag =
                        profileName
                };

            deleteButton.Click +=
                DeleteProfileButton_Click;

            buttons.Children.Add(
                selectButton);

            buttons.Children.Add(
                openFolderButton);

            buttons.Children.Add(
                deleteButton);

            Grid.SetColumn(
                buttons,
                2);

            grid.Children.Add(
                buttons);

            card.Child =
                grid;

            return card;
        }

        // ============================================
        // OPEN PROFILE FOLDER
        // ============================================

        private void OpenProfileFolderButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            if (button.Tag is not string profileName)
                return;

            try
            {
                _profileManager.CreateProfileIfMissing(
                    profileName);

                string profileFolder =
                    _profileManager.GetProfileFolder(
                        profileName);

                if (!Directory.Exists(
                    profileFolder))
                {
                    MessageBox.Show(
                        "The profile folder could not be found.",
                        "Finland Client",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                Process.Start(
                    new ProcessStartInfo
                    {
                        FileName =
                            "explorer.exe",

                        Arguments =
                            $"\"{profileFolder}\"",

                        UseShellExecute =
                            true
                    });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not open the profile folder.\n\n"
                    + ex.Message,
                    "Finland Client",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ============================================
        // SELECT PROFILE
        // ============================================

        private async void SelectProfileButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            if (button.Tag is not string profileName)
                return;

            _selectedProfile =
                profileName;

            _profileManager.CreateProfileIfMissing(
                _selectedProfile);

            UpdateMinecraftLauncher();

            RefreshProfiles();

            AccountStatusTitle.Text =
                "Profile selected";

            AccountDescription.Text =
                $"Using profile: {_selectedProfile}";

            if (ModsPage.Visibility ==
                Visibility.Visible)
            {
                await RefreshModsPageAsync();
            }
        }

        private void InstalledModsTab_Checked(object sender, RoutedEventArgs e)
        {
            if (InstalledModsPanel != null)
                InstalledModsPanel.Visibility = Visibility.Visible;

            if (SearchModsPanel != null)
                SearchModsPanel.Visibility = Visibility.Collapsed;
        }

        private void SearchModsTab_Checked(object sender, RoutedEventArgs e)
        {
            if (InstalledModsPanel != null)
                InstalledModsPanel.Visibility = Visibility.Collapsed;

            if (SearchModsPanel != null)
                SearchModsPanel.Visibility = Visibility.Visible;
        }

        // ============================================
        // DELETE PROFILE
        // ============================================

        private void DeleteProfileButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            if (button.Tag is not string profileName)
                return;

            if (string.Equals(
                    profileName,
                    "Default",
                    StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "The Default profile cannot be deleted.",
                    "Finland Client",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            MessageBoxResult result =
                MessageBox.Show(
                    $"Are you sure you want to delete the profile \"{profileName}\"?\n\nAll files inside this profile will be deleted.",
                    "Delete Profile",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

            if (result !=
                MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                _profileManager.DeleteProfile(
                    profileName);

                if (string.Equals(
                        _selectedProfile,
                        profileName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    _selectedProfile =
                        "Default";

                    _profileManager.CreateProfileIfMissing(
                        _selectedProfile);

                    UpdateMinecraftLauncher();
                }

                RefreshProfiles();

                AccountStatusTitle.Text =
                    "Profile deleted";

                AccountDescription.Text =
                    $"Profile \"{profileName}\" was deleted.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Finland Client",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ============================================
        // CREATE PROFILE
        // ============================================

        private async void CreateProfileButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ProfileNameWindow window =
                new ProfileNameWindow();

            window.Owner =
                this;

            bool? result =
                window.ShowDialog();

            if (result != true)
                return;

            string profileName =
                window.ProfileName;

            try
            {
                _profileManager.CreateProfile(
                    profileName);

                _selectedProfile =
                    profileName;

                UpdateMinecraftLauncher();

                RefreshProfiles();

                AccountStatusTitle.Text =
                    "Profile created";

                AccountDescription.Text =
                    $"Profile \"{profileName}\" is now selected.";

                if (ModsPage.Visibility ==
                    Visibility.Visible)
                {
                    await RefreshModsPageAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Create Profile",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // ============================================
        // SETTINGS
        // ============================================

        private void SettingsButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            HomePage.Visibility =
                Visibility.Collapsed;

            ProfilesPage.Visibility =
                Visibility.Collapsed;

            SettingsPage.Visibility =
                Visibility.Visible;

            LoginPage.Visibility =
                Visibility.Collapsed;

            ModsPage.Visibility =
                Visibility.Collapsed;
        }

        // ============================================
        // LOGIN PAGE
        // ============================================

        private void ShowLoginPage()
        {
            HomePage.Visibility =
                Visibility.Collapsed;

            ProfilesPage.Visibility =
                Visibility.Collapsed;

            SettingsPage.Visibility =
                Visibility.Collapsed;

            LoginPage.Visibility =
                Visibility.Visible;

            ModsPage.Visibility =
                Visibility.Collapsed;
        }

        // ============================================
        // BACK TO HOME
        // ============================================

        private void BackToHomeButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ShowHomePage();
        }

        // ============================================
        // SIGN IN BUTTON
        // ============================================

        private void SignInButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ShowLoginPage();
        }

        // ============================================
        // MICROSOFT LOGIN
        // ============================================

        private async void LoginButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isLoggingIn)
                return;

            _isLoggingIn =
                true;

            LoginButton.IsEnabled =
                false;

            LoginStatusTitle.Text =
                "Waiting for Microsoft";

            LoginStatusDescription.Text =
                "A Microsoft authentication window will open.";

            try
            {
                MSession? session =
                    await _authService
                        .LoginInteractivelyAsync();

                if (session != null)
                {
                    _minecraftSession =
                        session;

                    string username =
                        session.Username;

                    if (string.IsNullOrWhiteSpace(
                        username))
                    {
                        username =
                            "Minecraft Player";
                    }

                    SetSignedInUI(
                        username);

                    await LoadMinecraftHeadAsync(
                        session);

                    PlayButton.IsEnabled =
                        true;

                    BackToHomeButton_Click(
                        this,
                        new RoutedEventArgs());
                }
                else
                {
                    _minecraftSession =
                        null;

                    LoginStatusTitle.Text =
                        "Sign-in cancelled";

                    LoginStatusDescription.Text =
                        "Microsoft authentication was not completed.";

                    PlayButton.IsEnabled =
                        false;
                }
            }
            catch (Exception ex)
            {
                _minecraftSession =
                    null;

                LoginStatusTitle.Text =
                    "Sign-in failed";

                LoginStatusDescription.Text =
                    ex.Message;

                PlayButton.IsEnabled =
                    false;

                MessageBox.Show(
                    ex.ToString(),
                    "Microsoft Login Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                LoginButton.IsEnabled =
                    true;

                _isLoggingIn =
                    false;
            }
        }

        // ============================================
        // REGISTER BUTTON
        // ============================================

        private void RegisterButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoginButton_Click(
                sender,
                e);
        }

        // ============================================
        // GET SELECTED MINECRAFT VERSION
        // ============================================

        private string GetSelectedVersion()
        {
            if (VersionSelect.SelectedItem
                is ComboBoxItem item)
            {
                string? content =
                    item.Content?.ToString();

                if (!string.IsNullOrWhiteSpace(
                    content))
                {
                    return content;
                }
            }

            return MinecraftVersion;
        }

        // ============================================
        // INSTALL FABRIC
        // ============================================

        private async Task<string>
            InstallFabricAsync(
                string minecraftVersion)
        {
            if (_minecraftLauncher == null)
            {
                throw new InvalidOperationException(
                    "Minecraft launcher has not been initialized.");
            }

            MinecraftPath path =
                new MinecraftPath(
                    _profileManager.GetGameFolder(
                        _selectedProfile));

            Directory.CreateDirectory(
                path.BasePath);

            AccountStatusTitle.Text =
                "Installing Minecraft";

            AccountDescription.Text =
                $"Installing Minecraft {minecraftVersion}...";

            await _minecraftLauncher.InstallAsync(
                minecraftVersion);

            AccountStatusTitle.Text =
                "Finding Fabric";

            AccountDescription.Text =
                $"Finding a Fabric loader for Minecraft {minecraftVersion}...";

            FabricInstaller fabricInstaller =
                new FabricInstaller(
                    _httpClient);

            var versions =
                await fabricInstaller.GetLoaders(
                    minecraftVersion);

            if (versions == null ||
                versions.Count == 0)
            {
                throw new InvalidOperationException(
                    "No Fabric loader was found for Minecraft "
                    + minecraftVersion
                    + ".");
            }

            var latestLoader =
                versions.First();

            AccountStatusTitle.Text =
                "Installing Fabric";

            AccountDescription.Text =
                $"Installing Fabric loader {latestLoader.Version}...";

            string fabricVersion =
                await fabricInstaller.Install(
                    minecraftVersion,
                    path,
                    latestLoader.Version);

            return fabricVersion;
        }

        // ============================================
        // UPDATE PERFORMANCE MODS
        // ============================================

        private async Task InstallPerformanceModsAsync(
            string minecraftVersion,
            string modsFolder)
        {
            HashSet<string> installedProjects =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            HashSet<string> installingProjects =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (string projectSlug
                in _optimizationProjects)
            {
                try
                {
                    AccountStatusTitle.Text =
                        "Checking mod updates";

                    AccountDescription.Text =
                        $"Checking {projectSlug}...";

                    await UpdateModrinthProjectAsync(
                        projectSlug,
                        minecraftVersion,
                        modsFolder,
                        installedProjects,
                        installingProjects);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(
                        $"Mod update failed for {projectSlug}: {ex}");
                }
            }

            AccountStatusTitle.Text =
                "Mods ready";

            AccountDescription.Text =
                "Finland Client mods are up to date.";
        }

        // ============================================
        // UPDATE MODRINTH PROJECT
        // ============================================

        private async Task
            UpdateModrinthProjectAsync(
                string projectSlug,
                string minecraftVersion,
                string modsFolder,
                HashSet<string> installedProjects,
                HashSet<string> installingProjects)
        {
            if (installedProjects.Contains(
                projectSlug))
            {
                return;
            }

            if (installingProjects.Contains(
                projectSlug))
            {
                return;
            }

            installingProjects.Add(
                projectSlug);

            try
            {
                ModrinthVersion? latestVersion =
                    await _modrinthService
                        .GetLatestVersionAsync(
                            projectSlug,
                            minecraftVersion);

                if (latestVersion == null)
                {
                    Debug.WriteLine(
                        $"No compatible Modrinth version found for {projectSlug}.");

                    return;
                }

                // ========================================
                // REQUIRED DEPENDENCIES
                // ========================================

                foreach (ModrinthDependency dependency
                    in latestVersion.Dependencies)
                {
                    if (!string.Equals(
                            dependency.DependencyType,
                            "required",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    try
                    {
                        if (!string.IsNullOrWhiteSpace(
                            dependency.VersionId))
                        {
                            await InstallModrinthVersionWithDependenciesAsync(
                                dependency.VersionId,
                                modsFolder,
                                installedProjects,
                                installingProjects);
                        }
                        else if (!string.IsNullOrWhiteSpace(
                            dependency.ProjectId))
                        {
                            await UpdateModrinthProjectAsync(
                                dependency.ProjectId,
                                minecraftVersion,
                                modsFolder,
                                installedProjects,
                                installingProjects);
                        }
                    }
                    catch (Exception dependencyException)
                    {
                        Debug.WriteLine(
                            $"Dependency failed for {projectSlug}: "
                            + dependencyException);
                    }
                }

                ModrinthFile? selectedFile =
                    latestVersion.GetPrimaryFile();

                if (selectedFile == null)
                {
                    return;
                }

                string latestFileName =
                    selectedFile.FileName;

                string latestPath =
                    Path.Combine(
                        modsFolder,
                        latestFileName);

                List<string> existingFiles =
                    FindProjectFiles(
                        projectSlug,
                        modsFolder);

                bool alreadyInstalled =
                    File.Exists(
                        latestPath);

                bool latestDisabled =
                    File.Exists(
                        latestPath
                        + ".disabled");

                if (alreadyInstalled ||
                    latestDisabled)
                {
                    foreach (string oldFile
                        in existingFiles)
                    {
                        bool isLatest =
                            string.Equals(
                                oldFile,
                                latestPath,
                                StringComparison.OrdinalIgnoreCase)
                            ||
                            string.Equals(
                                oldFile,
                                latestPath + ".disabled",
                                StringComparison.OrdinalIgnoreCase);

                        if (!isLatest)
                        {
                            TryDeleteFile(
                                oldFile);
                        }
                    }

                    installedProjects.Add(
                        projectSlug);

                    return;
                }

                AccountStatusTitle.Text =
                    "Updating mods";

                AccountDescription.Text =
                    $"Updating {projectSlug}...";

                string downloadedPath =
                    await _modrinthService
                        .InstallVersionAsync(
                            latestVersion.Id,
                            modsFolder);

                foreach (string oldFile
                    in existingFiles)
                {
                    if (!string.Equals(
                            oldFile,
                            downloadedPath,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        TryDeleteFile(
                            oldFile);
                    }
                }

                installedProjects.Add(
                    projectSlug);

                Debug.WriteLine(
                    $"FINLAND CLIENT MOD UPDATED: {latestFileName}");
            }
            finally
            {
                installingProjects.Remove(
                    projectSlug);
            }
        }

        // ============================================
        // NORMALIZE MOD NAME
        // ============================================

        private string NormalizeModName(
            string value)
        {
            if (string.IsNullOrWhiteSpace(
                value))
            {
                return "";
            }

            StringBuilder builder =
                new StringBuilder();

            foreach (char character
                in value.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(
                    character))
                {
                    builder.Append(
                        character);
                }
            }

            return builder.ToString();
        }

        // ============================================
        // SAFE FILE DELETE
        // ============================================

        private void TryDeleteFile(
            string filePath)
        {
            try
            {
                if (File.Exists(
                    filePath))
                {
                    File.Delete(
                        filePath);

                    Debug.WriteLine(
                        $"FINLAND CLIENT OLD MOD REMOVED: {filePath}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Could not delete old mod {filePath}: {ex.Message}");
            }
        }

        // ============================================
        // PLAY TIMER
        // ============================================

        private void PlayTimer_Tick(
            object? sender,
            EventArgs e)
        {
            if (_minecraftProcess == null)
            {
                StopMinecraftTimer();

                return;
            }

            try
            {
                if (_minecraftProcess.HasExited)
                {
                    MinecraftProcessExited();

                    return;
                }

                TimeSpan elapsed =
                    DateTime.UtcNow -
                    _minecraftStartTime;

                PlayButtonText.Text =
                    $"PLAYING  •  {FormatElapsedTime(elapsed)}";
            }
            catch
            {
            }
        }

        // ============================================
        // FORMAT PLAY TIME
        // ============================================

        private string FormatElapsedTime(
            TimeSpan elapsed)
        {
            if (elapsed.TotalHours >= 1)
            {
                return elapsed.ToString(
                    @"hh\:mm\:ss");
            }

            return elapsed.ToString(
                @"mm\:ss");
        }

        // ============================================
        // START MINECRAFT TIMER
        // ============================================

        private void StartMinecraftTimer(
            Process process)
        {
            _minecraftProcess =
                process;

            _minecraftStartTime =
                DateTime.UtcNow;

            PlayButtonText.Text =
                "PLAYING  •  00:00";

            PlayButton.IsEnabled =
                false;

            _playTimer.Start();

            process.EnableRaisingEvents =
                true;

            process.Exited +=
                MinecraftProcess_Exited;
        }

        // ============================================
        // MINECRAFT PROCESS EXITED
        // ============================================

        private void MinecraftProcess_Exited(
            object? sender,
            EventArgs e)
        {
            Dispatcher.Invoke(
                MinecraftProcessExited);
        }

        // ============================================
        // MINECRAFT PROCESS EXIT HANDLER
        // ============================================

        private void MinecraftProcessExited()
        {
            Process? process =
                _minecraftProcess;

            if (process != null)
            {
                try
                {
                    process.Exited -=
                        MinecraftProcess_Exited;
                }
                catch
                {
                }
            }

            StopMinecraftTimer();

            _minecraftProcess =
                null;

            if (_snowEnabled &&
                SnowCanvas != null)
            {
                SnowCanvas.StartSnow();

                _lastSnowUpdate =
                    DateTime.UtcNow;

                _snowTimer.Start();
            }

            PlayButtonText.Text =
                "PLAY";

            PlayButton.IsEnabled =
                _minecraftSession != null;

            AccountStatusTitle.Text =
                "Minecraft closed";

            AccountDescription.Text =
                "Minecraft has been closed. You can launch it again.";

            SignInButton.IsEnabled =
                true;
        }

        // ============================================
        // STOP MINECRAFT TIMER
        // ============================================

        private void StopMinecraftTimer()
        {
            _playTimer.Stop();
        }

        // ============================================
        // PLAY MINECRAFT
        // ============================================

        private async void PlayButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isLaunchingMinecraft)
                return;

            if (_minecraftProcess != null)
            {
                try
                {
                    if (!_minecraftProcess.HasExited)
                    {
                        return;
                    }

                    MinecraftProcessExited();
                }
                catch
                {
                    return;
                }
            }

            if (_minecraftLauncher == null)
            {
                MessageBox.Show(
                    "The Minecraft launcher has not been initialized.",
                    "Finland Client",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (_minecraftSession == null)
            {
                MessageBox.Show(
                    "Please sign in with Microsoft first.",
                    "Finland Client",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            string version =
                GetSelectedVersion();

            _isLaunchingMinecraft =
                true;

            PlayButton.IsEnabled =
                false;

            SignInButton.IsEnabled =
                false;

            PlayButtonText.Text =
                "LOADING...";

            AccountStatusTitle.Text =
                "Preparing Minecraft";

            AccountDescription.Text =
                $"Preparing Minecraft {version}...";

            try
            {
                _profileManager.CreateProfileIfMissing(
                    _selectedProfile);

                UpdateMinecraftLauncher();

                if (_minecraftLauncher == null)
                {
                    throw new InvalidOperationException(
                        "Minecraft launcher could not be created.");
                }

                string fabricVersion =
                    await InstallFabricAsync(
                        version);

                AccountStatusTitle.Text =
                    "Fabric ready";

                AccountDescription.Text =
                    $"Fabric is installed for Minecraft {version}.";

                string modsFolder =
    _profileManager.GetModsFolder(
        _selectedProfile);

                string gameFolder =
                    _profileManager.GetGameFolder(
                        _selectedProfile);

                Directory.CreateDirectory(modsFolder);

                Debug.WriteLine("FINLAND CLIENT PROFILE: " + _selectedProfile);
                Debug.WriteLine("FINLAND CLIENT GAME: " + gameFolder);
                Debug.WriteLine("FINLAND CLIENT MODS: " + modsFolder);

                // ========================================
                // MODRINTH PERFORMANCE MODS
                // ========================================

                await InstallPerformanceModsAsync(
                    version,
                    modsFolder);

                if (ModsPage.Visibility ==
                    Visibility.Visible)
                {
                    await RefreshModsPageAsync();
                }

                // ========================================
                // PERFORMANCE SETTINGS
                // ========================================

                AccountStatusTitle.Text =
                    "Optimizing Minecraft";

                AccountDescription.Text =
                    "Applying Finland Client maximum-FPS settings...";

                MinecraftPerformance.ApplySettings(
    gameFolder);

                var memory =
                    MinecraftPerformance
                        .GetOptimalMemory();

                Debug.WriteLine(
                    $"FINLAND CLIENT RAM: {memory.MinimumRamMb} MB - {memory.MaximumRamMb} MB");

                MArgument[] optimizedJvmArguments =
                    MinecraftPerformance
                        .GetOptimizedJvmArguments();

                Debug.WriteLine(
                    "FINLAND CLIENT JVM OPTIMIZATION ENABLED");

                foreach (MArgument argument
                    in optimizedJvmArguments)
                {
                    Debug.WriteLine(
                        "JVM ARGUMENT: "
                        + argument);
                }

                var launchOptions =
                    new MLaunchOption
                    {
                        Session =
                            _minecraftSession,

                        MinimumRamMb =
                            memory.MinimumRamMb,

                        MaximumRamMb =
                            memory.MaximumRamMb,

                        ExtraJvmArguments =
                            optimizedJvmArguments
                    };

                AccountStatusTitle.Text =
                    "Starting Minecraft";

                AccountDescription.Text =
                    $"Launching optimized Fabric {version}...";

                Process process =
                    await _minecraftLauncher
                        .InstallAndBuildProcessAsync(
                            fabricVersion,
                            launchOptions);

                process.Start();

                try
                {
                    MinecraftPerformance
                        .OptimizeProcess(
                            process);

                    Debug.WriteLine(
                        "FINLAND CLIENT: Minecraft High Priority enabled.");
                }
                catch (Exception priorityException)
                {
                    Debug.WriteLine(
                        "FINLAND CLIENT: Process optimization failed: "
                        + priorityException);
                }

                if (_snowTimer.IsEnabled)
                {
                    _snowTimer.Stop();
                }

                if (SnowCanvas != null)
                {
                    SnowCanvas.StopSnow();
                }

                _isLaunchingMinecraft =
                    false;

                StartMinecraftTimer(
                    process);

                AccountStatusTitle.Text =
                    "Minecraft running";

                AccountDescription.Text =
                    $"Maximum-FPS Fabric Minecraft {version} is currently running.";
            }
            catch (Exception ex)
            {
                _isLaunchingMinecraft =
                    false;

                AccountStatusTitle.Text =
                    "Minecraft launch failed";

                AccountDescription.Text =
                    "Minecraft could not be started.";

                PlayButtonText.Text =
                    "PLAY";

                MessageBox.Show(
                    "Minecraft could not be launched.\n\n"
                    + ex,
                    "Finland Client",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                if (_minecraftProcess == null)
                {
                    _isLaunchingMinecraft =
                        false;

                    PlayButton.IsEnabled =
                        _minecraftSession != null;

                    SignInButton.IsEnabled =
                        true;
                }
            }
        }

        // ============================================
        // WINDOW CLOSED
        // ============================================

        private void MainWindow_Closed(
            object? sender,
            EventArgs e)
        {
            try
            {
                _snowTimer.Stop();

                _playTimer.Stop();

                if (_minecraftProcess != null)
                {
                    try
                    {
                        _minecraftProcess.Exited -= MinecraftProcess_Exited;
                    }
                    catch
                    {
                    }
                }

                SnowCanvas?.StopSnow();

                _httpClient.Dispose();
            }
            catch
            {
            }
        }
    }
}