using MultiBrowser.Models;
using PuppeteerSharp;
using System.IO;

namespace MultiBrowser.Services;

public class BrowserService
{
    private readonly FingerprintService _fingerprintService;
    private readonly DatabaseService _databaseService;
    private readonly Dictionary<string, IBrowser> _runningBrowsers = new();
    private bool _browserDownloaded = false;

    public event Action? BrowsersChanged;
    public event Action<string>? StatusChanged;

    public void TriggerBrowsersChanged() => BrowsersChanged?.Invoke();

    public BrowserService(FingerprintService fingerprintService, DatabaseService databaseService)
    {
        _fingerprintService = fingerprintService;
        _databaseService = databaseService;
    }

    public async Task InitializeAsync()
    {
        // On startup, reset all profile statuses to "stopped" in the database
        // since no browser from a previous run can be actively managed by this service instance.
        _databaseService.ResetAllStatuses();
        TriggerBrowsersChanged();
    }

    public async Task EnsureBrowserDownloadedAsync()
    {
        if (_browserDownloaded) return;
        
        StatusChanged?.Invoke("Downloading Chromium browser...");
        try
        {
            var browserFetcher = new BrowserFetcher();
            await browserFetcher.DownloadAsync();
            _browserDownloaded = true;
            StatusChanged?.Invoke("Chromium downloaded");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke($"Download failed: {ex.Message}");
            throw;
        }
    }

    public async Task<(bool Success, string Message)> LaunchBrowserAsync(Profile profile, string? startUrl = null)
    {
        if (_runningBrowsers.TryGetValue(profile.Id, out var existingBrowser))
        {
            if (existingBrowser.IsClosed || !existingBrowser.IsConnected)
            {
                // Stale reference, clean it up
                _runningBrowsers.Remove(profile.Id);
                _databaseService.UpdateProfileStatus(profile.Id, "stopped");
            }
            else
            {
                return (false, "Browser already running");
            }
        }

        // Trigger UI refresh so the profile shows up in the grid if it was just created
        TriggerBrowsersChanged();

        try
        {
            // Ensure browser is downloaded
            await EnsureBrowserDownloadedAsync();
            
            StatusChanged?.Invoke("Starting browser...");
            
            var userDataDir = DatabaseService.GetBrowserDataPath(profile.Id);
            var fp = profile.Fingerprint;

            var args = new List<string>
            {
                "--no-sandbox",
                "--disable-setuid-sandbox",
                "--disable-infobars",
                "--disable-blink-features=AutomationControlled",
                $"--window-size={fp.ScreenWidth},{fp.ScreenHeight}",
                $"--lang={fp.Language}",
                
                // Session persistence - restore tabs on launch
                "--restore-last-session",
                "--enable-features=RestoreSessionWithSaveActiveTab",
                
                // Stealth - don't disable APIs, just control them
                "--disable-features=IsolateOrigins,site-per-process,TranslateUI",
                "--disable-site-isolation-trials",
                
                // WebRTC IP masking (not blocking)
                "--force-webrtc-ip-handling-policy=disable_non_proxied_udp",
                "--webrtc-ip-handling-policy=disable_non_proxied_udp",
                
                // Additional stealth
                "--disable-background-networking",
                "--disable-default-apps",
                "--no-first-run",
                "--no-default-browser-check",
                "--ignore-certificate-errors",
                "--disable-http2" // Improve compatibility with some proxies
            };

            string? proxyExtensionPath = null;
            if (profile.Proxy?.IsConfigured == true)
            {
                var proxyHost = profile.Proxy.Host.Trim();
                if (proxyHost.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) proxyHost = proxyHost.Substring(7);
                if (proxyHost.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) proxyHost = proxyHost.Substring(8);
                if (proxyHost.StartsWith("socks5://", StringComparison.OrdinalIgnoreCase)) proxyHost = proxyHost.Substring(9);
                
                var proxyPort = profile.Proxy.Port;
                var proxyUsername = profile.Proxy.Username;
                var proxyPassword = profile.Proxy.Password;

                if (!string.IsNullOrEmpty(proxyUsername))
                {
                    // Model A: Extension Injection for stable proxy auth with credentials
                    proxyExtensionPath = CreateProxyExtension(profile.Id, proxyHost, proxyPort, proxyUsername, proxyPassword ?? "");
                    args.Add($"--load-extension={proxyExtensionPath}");
                    args.Add($"--disable-extensions-except={proxyExtensionPath}");
                    System.Diagnostics.Debug.WriteLine($"[PROXY] Using Extension-based Auth (Model A)");
                }
                else
                {
                    // No credentials, use standard CLI flag
                    args.Add($"--proxy-server=http://{proxyHost}:{proxyPort}");
                    args.Add("--proxy-bypass-list=<-loopback>");
                    System.Diagnostics.Debug.WriteLine($"[PROXY] Using CLI Flag Auth (No Credentials)");
                }
                
                StatusChanged?.Invoke($"Proxy: {proxyHost}:{proxyPort}");
            }

            // WebRTC handling (prevent IP leak)
            args.Add("--force-webrtc-ip-handling-policy=disable_non_proxied_udp");

            var launchOptions = new LaunchOptions
            {
                Headless = false,
                UserDataDir = userDataDir,
                Args = args.ToArray(),
                DefaultViewport = null
            };

            var browser = await Puppeteer.LaunchAsync(launchOptions);

            // Get the fingerprint injection script
            var script = _fingerprintService.GetInjectionScript(fp);
            
            // Track initialized pages to avoid double-setup and race conditions
            var pageSetupTasks = new System.Collections.Concurrent.ConcurrentDictionary<string, Task>();

            // Helper to apply fingerprinting and auth to a page
            async Task SetupPage(IPage p, string source)
            {
                if (p == null) return;

                string targetId;
                try { targetId = p.Target.TargetId; }
                catch { return; }

                if (pageSetupTasks.TryAdd(targetId, Task.CompletedTask))
                {
                    System.Diagnostics.Debug.WriteLine($"[SETUP] Setting up page {targetId} (from {source})");
                    try
                    {
                        // Apply fingerprinting
                        await p.SetUserAgentAsync(fp.UserAgent);
                        await p.EvaluateExpressionOnNewDocumentAsync(script);
                        System.Diagnostics.Debug.WriteLine($"[SETUP] ✓ Page {targetId} configured");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[ERROR] Failed to setup page {targetId} (from {source}): {ex.Message}");
                    }
                }
            }


            // 1. Setup TargetCreated event handler FIRST
            browser.TargetCreated += async (sender, e) =>
            {
                try
                {
                    if (e.Target.Type == TargetType.Page)
                    {
                        var newPage = await e.Target.PageAsync();
                        if (newPage != null)
                        {
                            await SetupPage(newPage, "TargetCreated");
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[ERROR] TargetCreated handler failed: {ex.Message}");
                }
            };

            // 2. Setup ALL existing pages
            System.Diagnostics.Debug.WriteLine($"[INIT] Setting up existing pages...");
            var pages = await browser.PagesAsync();
            foreach (var p in pages)
            {
                await SetupPage(p, "Initial");
            }
            
            var mainPage = pages.FirstOrDefault();
            if (mainPage == null)
            {
                mainPage = await browser.NewPageAsync();
                await SetupPage(mainPage, "NewPage");
            }


            // Navigate to start URL if provided
            if (!string.IsNullOrEmpty(startUrl))
            {
                StatusChanged?.Invoke($"Navigating to target...");
                System.Diagnostics.Debug.WriteLine($"[NAV] Starting navigation to: {startUrl}");
                
                // Small delay to ensure handlers are ready
                await Task.Delay(1000);
                
                try 
                {
                    await mainPage.GoToAsync(startUrl, new NavigationOptions 
                    { 
                        WaitUntil = new[] { WaitUntilNavigation.DOMContentLoaded },
                        Timeout = 90000 // Increased timeout for slow proxies
                    });
                    System.Diagnostics.Debug.WriteLine($"[NAV] ✓ Navigation completed");
                }
                catch (Exception navEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[NAV] ❌ Navigation failed: {navEx.Message}");
                    StatusChanged?.Invoke($"Navigation failed: {navEx.Message}");
                    // Don't throw here, the browser is still open and maybe the user can retry manually
                }
            }

            // Store browser reference
            _runningBrowsers[profile.Id] = browser;

            // Update profile status
            _databaseService.UpdateProfileStatus(profile.Id, "running");

            // Handle browser close robustly
            void HandleBrowserClosed(object? sender, EventArgs e)
            {
                if (_runningBrowsers.ContainsKey(profile.Id))
                {
                    _runningBrowsers.Remove(profile.Id);
                    _databaseService.UpdateProfileStatus(profile.Id, "stopped");
                    StatusChanged?.Invoke("Browser closed");
                    BrowsersChanged?.Invoke();
                }
            }

            browser.Disconnected += HandleBrowserClosed;
            browser.Closed += HandleBrowserClosed;

            try 
            {
                // Try hooking into the actual process if available
                if (browser is Browser implBrowser && implBrowser.Process != null)
                {
                    implBrowser.Process.EnableRaisingEvents = true;
                    implBrowser.Process.Exited += HandleBrowserClosed;
                }
            }
            catch { /* Ignore process hook failure */ }

            BrowsersChanged?.Invoke();
            StatusChanged?.Invoke("Browser running");
            return (true, "Browser launched successfully");
        }
        catch (Exception ex)
        {
            var errorMsg = $"Launch failed: {ex.Message}";
            StatusChanged?.Invoke(errorMsg);
            System.Diagnostics.Debug.WriteLine(ex.ToString());
            return (false, errorMsg);
        }
    }

    private string CreateProxyExtension(string profileId, string host, int port, string username, string password)
    {
        var userDataDir = DatabaseService.GetBrowserDataPath(profileId);
        var extensionPath = Path.Combine(userDataDir, "proxy_extension");
        Directory.CreateDirectory(extensionPath);

        var manifestJson = $$"""
        {
            "version": "1.0.0",
            "manifest_version": 2,
            "name": "Puppeteer Proxy",
            "permissions": [
                "proxy",
                "tabs",
                "unlimitedStorage",
                "storage",
                "<all_urls>",
                "webRequest",
                "webRequestBlocking"
            ],
            "background": {
                "scripts": ["background.js"]
            },
            "minimum_chrome_version": "22.0.0"
        }
        """;

        var backgroundJs = $$"""
        var config = {
            mode: "fixed_servers",
            rules: {
                singleProxy: {
                    scheme: "http",
                    host: "{{host}}",
                    port: parseInt({{port}})
                },
                bypassList: ["<-loopback>"]
            }
        };

        chrome.proxy.settings.set({value: config, scope: "regular"}, function() {});

        function callbackFn(details) {
            return {
                authCredentials: {
                    username: "{{username}}",
                    password: "{{password}}"
                }
            };
        }

        chrome.webRequest.onAuthRequired.addListener(
            callbackFn,
            {urls: ["<all_urls>"]},
            ['blocking']
        );
        """;

        File.WriteAllText(Path.Combine(extensionPath, "manifest.json"), manifestJson);
        File.WriteAllText(Path.Combine(extensionPath, "background.js"), backgroundJs);

        return extensionPath;
    }

    public async Task CloseBrowserAsync(string profileId)
    {
        if (_runningBrowsers.TryGetValue(profileId, out var browser))
        {
            try
            {
                await browser.CloseAsync();
            }
            catch { }
            
            _runningBrowsers.Remove(profileId);
        }

        // Forcefully update database to 'stopped' even if it wasn't in _runningBrowsers
        // This allows users to "un-stick" profiles stuck in the "running" state
        _databaseService.UpdateProfileStatus(profileId, "stopped");
        StatusChanged?.Invoke("Browser stopped");
        BrowsersChanged?.Invoke();
    }

    public bool IsBrowserRunning(string profileId)
    {
        return _runningBrowsers.ContainsKey(profileId);
    }

    public async Task CloseAllBrowsersAsync()
    {
        foreach (var profileId in _runningBrowsers.Keys.ToList())
        {
            await CloseBrowserAsync(profileId);
        }
    }

    public async Task<IPage[]> GetPagesAsync()
    {
        var browser = _runningBrowsers.Values.FirstOrDefault();
        if (browser == null) return Array.Empty<IPage>();
        return await browser.PagesAsync();
    }
}
