using System.Text.Json;
using System.Text.RegularExpressions;
using System.IO;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MimeKit;
using MultiBrowser.Models;
using MultiBrowser.Services;

namespace MultiBrowser.Forms;

// Record to store link with email timestamp and unique ID for deduplication
public record TrustpilotLink(string Url, DateTime EmailDate, string UniqueId, string BrandName = "")
{
    // Extract unique ID from upn parameter (first 80 chars for deduplication)
    public static string ExtractUniqueId(string url)
    {
        var match = Regex.Match(url, @"upn=([^\s&""<>]{1,80})");
        return match.Success ? match.Groups[1].Value : url;
    }
}

public class TrustpilotForm : Form
{
    private readonly DatabaseService _database;
    private readonly FingerprintService _fingerprintService;
    private readonly BrowserService _browserService;
    private readonly List<SavedProxy> _savedProxies;
    
    // Colors
    private readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
    private readonly Color TextPrimary = Color.FromArgb(30, 41, 59);
    private readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
    private readonly Color InputBg = Color.FromArgb(248, 250, 252);
    private readonly Color GreenStatus = Color.FromArgb(34, 197, 94);
    private readonly Color SectionBg = Color.FromArgb(241, 245, 249);
    private readonly Color TrustpilotGreen = Color.FromArgb(0, 182, 122);

    // IMAP Settings
    private TextBox _imapHost = null!;
    private TextBox _imapPort = null!;
    private TextBox _imapUser = null!;
    private TextBox _imapPass = null!;
    
    // Links
    private ListBox _linksListBox = null!;
    private Label _statusLabel = null!;
    private Label _usedCountLabel = null!;
    private ComboBox _proxySelect = null!;
    private TextBox _proxyInput = null!;
    private ComboBox _profileSelect = null!;
    
    private List<TrustpilotLink> _trustpilotLinks = new();
    private HashSet<string> _usedLinks = new(); // Store unique IDs of used links
    private List<Profile> _existingProfiles = new();

    private readonly CampaignService _campaignService;

    public TrustpilotForm(DatabaseService database, FingerprintService fingerprintService, 
        BrowserService browserService, List<SavedProxy> savedProxies)
    {
        _campaignService = new CampaignService();
        _database = database;
        _fingerprintService = fingerprintService;
        _browserService = browserService;
        _savedProxies = savedProxies;
        
        SetupUI();
        LoadSettings();
        LoadSavedLinks();
        LoadUsedLinks();
    }

    private void SetupUI()
    {
        this.Text = "⭐ Trustpilot Review Links";
        this.Size = new Size(750, 750);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.BackColor = Color.White;
        this.ForeColor = TextPrimary;
        this.Font = new Font("Segoe UI", 10);

        var y = 20;

        // Header
        var header = new Label
        {
            Text = "⭐ Trustpilot Review Manager",
            Font = new Font("Segoe UI Semibold", 16),
            ForeColor = TrustpilotGreen,
            Location = new Point(25, y),
            AutoSize = true
        };
        this.Controls.Add(header);
        y += 40;

        var desc = new Label
        {
            Text = "Fetch review invitation links from email and open in browser profiles",
            ForeColor = TextSecondary,
            Location = new Point(25, y),
            AutoSize = true
        };
        this.Controls.Add(desc);
        y += 35;

        // IMAP Settings Section
        var imapPanel = CreateSection("📧 Email Settings (IMAP)", 25, y, 685, 130);
        var imapY = 35;
        
        imapPanel.Controls.Add(CreateLabel("Host:", 15, imapY));
        _imapHost = CreateTextBox(60, imapY - 3, 150);
        _imapHost.Text = "imap.purelymail.com";
        imapPanel.Controls.Add(_imapHost);

        imapPanel.Controls.Add(CreateLabel("Port:", 220, imapY));
        _imapPort = CreateTextBox(260, imapY - 3, 50);
        _imapPort.Text = "993";
        imapPanel.Controls.Add(_imapPort);
        
        imapPanel.Controls.Add(CreateLabel("Email:", 330, imapY));
        _imapUser = CreateTextBox(380, imapY - 3, 200);
        imapPanel.Controls.Add(_imapUser);
        imapY += 35;

        imapPanel.Controls.Add(CreateLabel("Password:", 15, imapY));
        _imapPass = CreateTextBox(90, imapY - 3, 180);
        _imapPass.PasswordChar = '*';
        imapPanel.Controls.Add(_imapPass);

        var saveSettingsBtn = new Button
        {
            Text = "💾 Save",
            Location = new Point(280, imapY - 5),
            Size = new Size(70, 32),
            BackColor = AccentBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9),
            Cursor = Cursors.Hand
        };
        saveSettingsBtn.FlatAppearance.BorderSize = 0;
        saveSettingsBtn.Click += SaveSettings_Click;
        imapPanel.Controls.Add(saveSettingsBtn);

        var fetchBtn = new Button
        {
            Text = "📥 Fetch Links",
            Location = new Point(360, imapY - 5),
            Size = new Size(110, 32),
            BackColor = TrustpilotGreen,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        fetchBtn.FlatAppearance.BorderSize = 0;
        fetchBtn.Click += FetchLinks_Click;
        imapPanel.Controls.Add(fetchBtn);
        imapY += 35;

        // Add test link button
        var addTestBtn = new Button
        {
            Text = "🧪 Add Test Link",
            Location = new Point(15, imapY - 5),
            Size = new Size(120, 28),
            BackColor = Color.White,
            ForeColor = TextSecondary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9),
            Cursor = Cursors.Hand
        };
        addTestBtn.FlatAppearance.BorderColor = BorderColor;
        addTestBtn.Click += AddTestLink_Click;
        imapPanel.Controls.Add(addTestBtn);

        _usedCountLabel = new Label
        {
            Location = new Point(150, imapY),
            Size = new Size(200, 20),
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 9),
            Text = "Used links: 0"
        };
        imapPanel.Controls.Add(_usedCountLabel);

        this.Controls.Add(imapPanel);
        y += 145;

        // Links Section
        var linksPanel = CreateSection("🔗 Available Review Links", 25, y, 685, 345);
        
        _linksListBox = new ListBox
        {
            Location = new Point(15, 35),
            Size = new Size(655, 180),
            BackColor = InputBg,
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI", 9),
            BorderStyle = BorderStyle.FixedSingle,
            HorizontalScrollbar = true
        };
        // Context Menu
        var contextMenu = new ContextMenuStrip();
        var runBotItem = new ToolStripMenuItem("▶️ Run Review Bot (Dry Run)");
        runBotItem.Click += RunBot_Click;
        contextMenu.Items.Add(runBotItem);
        _linksListBox.ContextMenuStrip = contextMenu;

        linksPanel.Controls.Add(_linksListBox);

        // Proxy selection row
        var proxyY = 225;
        
        linksPanel.Controls.Add(CreateLabel("Proxy:", 15, proxyY + 3));
        _proxySelect = new ComboBox
        {
            Location = new Point(60, proxyY),
            Size = new Size(140, 25),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = InputBg,
            Font = new Font("Segoe UI", 9)
        };
        _proxySelect.Items.Add("🎲 Tilfældig");
        _proxySelect.Items.Add("⊘ Ingen proxy");
        foreach (var proxy in _savedProxies)
        {
            _proxySelect.Items.Add($"{proxy.Name}");
        }
        _proxySelect.SelectedIndex = 0;
        _proxySelect.SelectedIndexChanged += ProxySelect_Changed;
        linksPanel.Controls.Add(_proxySelect);

        _proxyInput = new TextBox
        {
            Location = new Point(210, proxyY),
            Size = new Size(350, 25),
            BackColor = InputBg,
            ForeColor = TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9),
            PlaceholderText = "🎲 Tilfældig proxy vælges automatisk"
        };
        linksPanel.Controls.Add(_proxyInput);

        var usedLabel = new Label
        {
            Location = new Point(570, proxyY + 3),
            Size = new Size(90, 20),
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 8),
            Text = $"Used: {_usedLinks.Count}"
        };
        linksPanel.Controls.Add(usedLabel);

        // Profile selection row
        var profileY = 260;
        
        linksPanel.Controls.Add(CreateLabel("Profile:", 15, profileY + 3));
        _profileSelect = new ComboBox
        {
            Location = new Point(70, profileY),
            Size = new Size(200, 25),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = InputBg,
            Font = new Font("Segoe UI", 9)
        };
        _profileSelect.Items.Add("➕ New Profile (auto-create)");
        LoadExistingProfiles();
        _profileSelect.SelectedIndex = 0;
        linksPanel.Controls.Add(_profileSelect);

        var refreshProfilesBtn = new Button
        {
            Text = "🔄",
            Location = new Point(275, profileY),
            Size = new Size(35, 25),
            BackColor = Color.White,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10),
            Cursor = Cursors.Hand
        };
        refreshProfilesBtn.FlatAppearance.BorderColor = BorderColor;
        refreshProfilesBtn.Click += (s, e) => LoadExistingProfiles();
        linksPanel.Controls.Add(refreshProfilesBtn);

        // Action buttons row
        var actionsY = 295;

        var openBtn = new Button
        {
            Text = "🚀 Open Selected",
            Location = new Point(15, actionsY),
            Size = new Size(130, 34),
            BackColor = GreenStatus,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        openBtn.FlatAppearance.BorderSize = 0;
        openBtn.Click += OpenLink_Click;
        linksPanel.Controls.Add(openBtn);

        var copyBtn = new Button
        {
            Text = "📋 Copy",
            Location = new Point(155, actionsY),
            Size = new Size(80, 34),
            BackColor = AccentBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9),
            Cursor = Cursors.Hand
        };
        copyBtn.FlatAppearance.BorderSize = 0;
        copyBtn.Click += CopyLink_Click;
        linksPanel.Controls.Add(copyBtn);

        var copyAllBtn = new Button
        {
            Text = "📋 All",
            Location = new Point(245, actionsY),
            Size = new Size(60, 34),
            BackColor = Color.FromArgb(99, 102, 241), // Indigo
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9),
            Cursor = Cursors.Hand
        };
        copyAllBtn.FlatAppearance.BorderSize = 0;
        copyAllBtn.Click += CopyAllLinks_Click;
        linksPanel.Controls.Add(copyAllBtn);

        var deleteBtn = new Button
        {
            Text = "🗑️",
            Location = new Point(315, actionsY),
            Size = new Size(45, 34),
            BackColor = Color.FromArgb(239, 68, 68),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10),
            Cursor = Cursors.Hand
        };
        deleteBtn.FlatAppearance.BorderSize = 0;
        deleteBtn.Click += DeleteLink_Click;
        linksPanel.Controls.Add(deleteBtn);

        var clearAllBtn = new Button
        {
            Text = "Clear All",
            Location = new Point(500, actionsY),
            Size = new Size(75, 34),
            BackColor = Color.White,
            ForeColor = TextSecondary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9),
            Cursor = Cursors.Hand
        };
        clearAllBtn.FlatAppearance.BorderColor = BorderColor;
        clearAllBtn.Click += ClearAll_Click;
        linksPanel.Controls.Add(clearAllBtn);

        var clearUsedBtn = new Button
        {
            Text = "Reset Used",
            Location = new Point(580, actionsY),
            Size = new Size(85, 34),
            BackColor = Color.White,
            ForeColor = TextSecondary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9),
            Cursor = Cursors.Hand
        };
        clearUsedBtn.FlatAppearance.BorderColor = BorderColor;
        clearUsedBtn.Click += ClearUsed_Click;
        linksPanel.Controls.Add(clearUsedBtn);

        this.Controls.Add(linksPanel);
        y += 320;

        // Status
        _statusLabel = new Label
        {
            Location = new Point(25, y),
            Size = new Size(500, 25),
            ForeColor = TextSecondary,
            Text = "Ready - Click 'Fetch Links' to check for review invitations"
        };
        this.Controls.Add(_statusLabel);

        // Close button
        var closeBtn = new Button
        {
            Text = "Close",
            Location = new Point(635, y - 5),
            Size = new Size(75, 35),
            BackColor = Color.White,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10),
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        closeBtn.FlatAppearance.BorderColor = BorderColor;
        this.Controls.Add(closeBtn);
        this.CancelButton = closeBtn;
    }

    private void LoadExistingProfiles()
    {
        // Keep the first item (New Profile)
        while (_profileSelect.Items.Count > 1)
        {
            _profileSelect.Items.RemoveAt(1);
        }
        
        _existingProfiles = _database.GetAllProfiles()
            .OrderByDescending(p => p.UpdatedAt)
            .Take(20) // Show most recent 20 profiles
            .ToList();
        
        foreach (var profile in _existingProfiles)
        {
            var parts = new List<string> { profile.Name };
            if (!string.IsNullOrEmpty(profile.Tag)) parts.Add($"[{profile.Tag}]");
            if (profile.Proxy?.IsConfigured == true) 
                parts.Add($"({profile.Proxy.ToString()})");
            
            var displayName = string.Join(" ", parts);
            if (displayName.Length > 50) displayName = displayName[..47] + "...";
            _profileSelect.Items.Add($"👤 {displayName}");
        }
    }

    private void AddTestLink_Click(object? sender, EventArgs e)
    {
        var testUrl = $"https://link.trustpilot.com/ls/click?upn=test{Guid.NewGuid():N}";
        var testLink = new TrustpilotLink(testUrl, DateTime.Now, TrustpilotLink.ExtractUniqueId(testUrl));
        _trustpilotLinks.Insert(0, testLink);
        RefreshLinksList();
        SaveLinks();
        _statusLabel.Text = "✅ Test link added - you can now test 'Open Selected'";
        _statusLabel.ForeColor = GreenStatus;
    }

    private void SaveSettings_Click(object? sender, EventArgs e)
    {
        SaveSettings();
        _statusLabel.Text = "✅ Email settings saved!";
        _statusLabel.ForeColor = GreenStatus;
    }

    private void ClearUsed_Click(object? sender, EventArgs e)
    {
        if (MessageBox.Show("Reset used links tracking?\n\nThis allows previously used links to be fetched again.", 
            "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _usedLinks.Clear();
            SaveUsedLinks();
            UpdateUsedCount();
            _statusLabel.Text = "Used links tracking reset";
        }
    }

    private void ProxySelect_Changed(object? sender, EventArgs e)
    {
        if (_proxySelect.SelectedIndex == 0) // Tilfældig
        {
            _proxyInput.Text = "";
            _proxyInput.PlaceholderText = "🎲 Tilfældig proxy vælges automatisk";
        }
        else if (_proxySelect.SelectedIndex == 1) // Ingen
        {
            _proxyInput.Text = "";
            _proxyInput.PlaceholderText = "⊘ Ingen proxy bruges";
        }
        else if (_proxySelect.SelectedIndex >= 2) // Gemt proxy
        {
            var proxy = _savedProxies[_proxySelect.SelectedIndex - 2];
            _proxyInput.Text = string.IsNullOrEmpty(proxy.Username) 
                ? $"{proxy.Host}:{proxy.Port}"
                : $"{proxy.Host}:{proxy.Port}:{proxy.Username}:{proxy.Password}";
            _proxyInput.PlaceholderText = "";
        }
    }

    private Panel CreateSection(string title, int x, int y, int width, int height)
    {
        var panel = new Panel
        {
            Location = new Point(x, y),
            Size = new Size(width, height),
            BackColor = SectionBg,
            BorderStyle = BorderStyle.FixedSingle
        };

        var titleLabel = new Label
        {
            Text = title,
            Location = new Point(10, 8),
            AutoSize = true,
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI Semibold", 10)
        };
        panel.Controls.Add(titleLabel);

        return panel;
    }

    private Label CreateLabel(string text, int x, int y)
    {
        return new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 9)
        };
    }

    private TextBox CreateTextBox(int x, int y, int width)
    {
        return new TextBox
        {
            Location = new Point(x, y),
            Size = new Size(width, 25),
            BackColor = InputBg,
            ForeColor = TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10)
        };
    }

    private async void FetchLinks_Click(object? sender, EventArgs e)
    {
        var btn = (Button)sender!;
        btn.Enabled = false;
        btn.Text = "Fetching...";
        _statusLabel.Text = "Connecting to email server...";
        _statusLabel.ForeColor = TextSecondary;

        try
        {
            var newLinks = await FetchTrustpilotLinks();
            var addedCount = 0;
            
            foreach (var link in newLinks)
            {
                // Check if link was already used (by unique ID)
                if (_usedLinks.Contains(link.UniqueId))
                {
                    continue; // Skip already used links
                }
                
                // Check if already in available list (by unique ID)
                if (!_trustpilotLinks.Any(t => t.UniqueId == link.UniqueId))
                {
                    _trustpilotLinks.Add(link);
                    addedCount++;
                }
            }
            
            RefreshLinksList();
            SaveLinks();
            
            var skipped = newLinks.Count - addedCount;
            var msg = $"✅ Added {addedCount} new link(s). Total: {_trustpilotLinks.Count}";
            if (skipped > 0) msg += $" (skipped {skipped} already used)";
            
            _statusLabel.Text = msg;
            _statusLabel.ForeColor = GreenStatus;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"❌ Error: {ex.Message}";
            _statusLabel.ForeColor = Color.FromArgb(239, 68, 68);
            MessageBox.Show($"Failed to fetch emails:\n\n{ex.Message}", "Error", 
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btn.Enabled = true;
            btn.Text = "📥 Fetch Links";
        }
    }

    private async Task<List<TrustpilotLink>> FetchTrustpilotLinks()
    {
        var links = new List<TrustpilotLink>();
        
        using var client = new ImapClient();
        await client.ConnectAsync(_imapHost.Text, int.Parse(_imapPort.Text), true);
        await client.AuthenticateAsync(_imapUser.Text, _imapPass.Text);
        
        var inbox = client.Inbox;
        await inbox.OpenAsync(FolderAccess.ReadOnly);
        
        _statusLabel.Text = $"Searching {inbox.Count} emails...";
        _statusLabel.Refresh();
        
        // Track which emails we've already extracted links from (by Message-ID)
        var processedEmails = new HashSet<string>();
        // Track unique IDs we've seen (using shorter prefix for deduplication)
        var seenUniqueIds = new HashSet<string>();
        
        // Also add already used and available unique IDs to the set
        foreach (var usedId in _usedLinks)
        {
            seenUniqueIds.Add(usedId);
        }
        foreach (var available in _trustpilotLinks)
        {
            seenUniqueIds.Add(available.UniqueId);
        }
        
        // Search for Trustpilot emails
        var query = SearchQuery.SubjectContains("stjerner vil du give");
        var uids = await inbox.SearchAsync(query);
        
        _statusLabel.Text = $"Found {uids.Count} Trustpilot emails, processing...";
        _statusLabel.Refresh();
        
        foreach (var uid in uids.OrderByDescending(u => u.Id).Take(100)) // Most recent first, check more
        {
            var message = await inbox.GetMessageAsync(uid);
            var emailDate = message.Date.LocalDateTime;
            
            // Use Message-ID to track processed emails
            var messageId = message.MessageId ?? uid.ToString();
            if (processedEmails.Contains(messageId))
            {
                continue;
            }
            processedEmails.Add(messageId);
            
            var body = message.HtmlBody ?? message.TextBody ?? "";
            
            // Extract Trustpilot links
        var matches = Regex.Matches(body, @"https://link\.trustpilot\.com/ls/click\?upn=[^\s""<>]+");
        
        // Only take FIRST link from this email
        foreach (Match match in matches)
        {
            var link = match.Value;
            // Clean up any trailing characters
            link = link.TrimEnd('\\', '"', '\'', '>', '<', ')', ']');
            
            // Extract unique ID (first 80 chars of upn for deduplication)
            var uniqueId = TrustpilotLink.ExtractUniqueId(link);
            
            // Skip if we've already seen this unique ID
            if (seenUniqueIds.Contains(uniqueId))
            {
                break; // Move to next email (this review is already known)
            }
            
            // Extract Brand
            var brandName = ExtractBrand(message.Subject, body);
            if (!string.IsNullOrEmpty(brandName) && brandName != "Unknown (Could not parse)")
            {
                // Auto-create brand if missing
                _campaignService.GetOrCreateBrand(brandName);
            }
            
            seenUniqueIds.Add(uniqueId);
            links.Add(new TrustpilotLink(link, emailDate, uniqueId, brandName));
            break; // Only take first link from each email
        }
    }
    
    await client.DisconnectAsync(true);
    return links;
}

    private string ExtractBrand(string subject, string body)
    {
        // Strategy 1: "Hvor mange stjerner vil du give [Brand]?" (Subject) - High Priority
        var starRegex = new Regex(@"Hvor mange stjerner vil du give (.*?)\?", RegexOptions.IgnoreCase);
        var match = starRegex.Match(subject);
        if (match.Success) return match.Groups[1].Value.Trim();

        // Strategy 2: "del din oplevelse med [Brand]" (Subject)
        var delRegex = new Regex(@"del din oplevelse med (.*?)(?:\.|!|$)", RegexOptions.IgnoreCase);
        match = delRegex.Match(subject);
        if (match.Success) return match.Groups[1].Value.Trim().TrimEnd('.');

        // Strategy 3: Subject "Anmeld [Brand] på Trustpilot"
        var subjectRegex = new Regex(@"Anmeld (.*?) på Trustpilot", RegexOptions.IgnoreCase);
        match = subjectRegex.Match(subject);
        if (match.Success) return match.Groups[1].Value.Trim();

        // Strategy 4: "Rate [Brand]"
        var rateRegex = new Regex(@"Rate (.*?) on Trustpilot", RegexOptions.IgnoreCase);
        match = rateRegex.Match(subject);
        if (match.Success) return match.Groups[1].Value.Trim();

        // Strategy 5: Body "Tak, fordi du har handlet hos [Brand]"
        var bodyRegex = new Regex(@"Tak, fordi du har handlet hos (.*?)[!,\.]", RegexOptions.IgnoreCase);
        match = bodyRegex.Match(body);
        if (match.Success) return match.Groups[1].Value.Trim().Replace("&#39;", "'"); 
        
        return "Unknown (Could not parse)";
    }
    

    private async void OpenLink_Click(object? sender, EventArgs e)
    {
        if (_linksListBox.SelectedIndex < 0)
        {
            MessageBox.Show("Please select a link to open.", "No Link Selected", 
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var selectedLink = _trustpilotLinks[_linksListBox.SelectedIndex];
        var btn = (Button)sender!;
        btn.Enabled = false;
        btn.Text = "Opening...";

        try
        {
            Profile profile;
            bool isNewProfile = _profileSelect.SelectedIndex == 0;
            
            if (isNewProfile)
            {
                // Create new profile with fingerprint
                var fingerprint = _fingerprintService.Generate("windows");
                profile = new Profile
                {
                    Name = $"Trustpilot Review {DateTime.Now:HH:mm:ss}",
                    Fingerprint = fingerprint
                };

                // Determine proxy
                ProxySettings? proxySettings = null;
                string proxyName = "ingen proxy";

                // Check manual input first
                if (!string.IsNullOrWhiteSpace(_proxyInput.Text))
                {
                    var parts = _proxyInput.Text.Split(':');
                    if (parts.Length >= 2)
                    {
                        proxySettings = new ProxySettings
                        {
                            Host = parts[0],
                            Port = int.TryParse(parts[1], out var p) ? p : 0,
                            Username = parts.Length > 2 ? parts[2] : null,
                            Password = parts.Length > 3 ? parts[3] : null
                        };
                        proxyName = $"{parts[0]}:{parts[1]}";
                    }
                }
                else if (_proxySelect.SelectedIndex == 0) // Tilfældig
                {
                    if (_savedProxies.Count > 0)
                    {
                        var randomProxy = _savedProxies[new Random().Next(_savedProxies.Count)];
                        proxySettings = randomProxy.ToProxySettings();
                        proxyName = randomProxy.Name;
                    }
                }
                else if (_proxySelect.SelectedIndex == 1) // Ingen proxy
                {
                    proxySettings = null;
                    proxyName = "ingen proxy";
                }
                else if (_proxySelect.SelectedIndex >= 2) // Valgt proxy
                {
                    var selectedProxy = _savedProxies[_proxySelect.SelectedIndex - 2];
                    proxySettings = selectedProxy.ToProxySettings();
                    proxyName = selectedProxy.Name;
                }

                profile.Proxy = proxySettings;
                profile.Tag = "Trustpilot";
                profile.Name = $"TP {proxyName} {DateTime.Now:HH:mm:ss}";
                
                _statusLabel.Text = $"Created profile with proxy: {proxyName}";
                _statusLabel.Refresh();

                // Save profile to database
                try
                {
                    _database.SaveProfile(profile);
                    _browserService.TriggerBrowsersChanged();
                    _statusLabel.Text = $"✅ Created: {profile.Name}";
                    _statusLabel.ForeColor = GreenStatus;
                }
                catch (Exception dbEx)
                {
                    MessageBox.Show($"Failed to save profile: {dbEx.Message}", "Database Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            else
            {
                // Use existing profile
                var profileIndex = _profileSelect.SelectedIndex - 1;
                if (profileIndex >= 0 && profileIndex < _existingProfiles.Count)
                {
                    profile = _existingProfiles[profileIndex];
                    
                    // IF a proxy is selected in the manual/dropdown, should we override?
                    // For now, let's stick to the profile's saved proxy but LOG it
                    if (profile.Proxy != null)
                    {
                        var hasAuth = !string.IsNullOrEmpty(profile.Proxy.Username);
                        var status = hasAuth ? $"User: {profile.Proxy.Username}" : "No Auth";
                        _statusLabel.Text = $"Using profile proxy: {profile.Proxy.ToString()} ({status})";
                        _statusLabel.ForeColor = AccentBlue;
                    }
                    else
                    {
                        _statusLabel.Text = $"Using profile: {profile.Name} (No Proxy)";
                        _statusLabel.ForeColor = BorderColor;
                    }
                    
                    // Update timestamp so it moves to top of list
                    profile.UpdatedAt = DateTime.Now;
                    _database.SaveProfile(profile);
                }
                else
                {
                    MessageBox.Show("Selected profile not found. Please refresh the list.", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            _statusLabel.Refresh();

            _statusLabel.Text = $"Launching browser for {profile.Name}...";
            _statusLabel.ForeColor = TextSecondary;
            _statusLabel.Refresh();

            var (success, message) = await _browserService.LaunchBrowserAsync(profile, selectedLink.Url);
            
            if (success)
            {
                _statusLabel.Text = $"✅ Opened in {profile.Name}";
                _statusLabel.ForeColor = GreenStatus;
                
                // Mark link as used (by unique ID)
                _usedLinks.Add(selectedLink.UniqueId);
                SaveUsedLinks();
                UpdateUsedCount();
                
                // Remove from available list
                _trustpilotLinks.RemoveAt(_linksListBox.SelectedIndex);
                RefreshLinksList();
                SaveLinks();
            }
            else
            {
                _statusLabel.Text = $"❌ Failed: {message}";
                _statusLabel.ForeColor = Color.FromArgb(239, 68, 68);
                MessageBox.Show(message, "Launch Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"❌ Error: {ex.Message}";
            MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btn.Enabled = true;
            btn.Text = "🚀 Open Selected";
        }
    }

    private void CopyLink_Click(object? sender, EventArgs e)
    {
        if (_linksListBox.SelectedIndex < 0)
        {
            MessageBox.Show("Please select a link to copy.", "No Link Selected", 
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var link = _trustpilotLinks[_linksListBox.SelectedIndex];
        Clipboard.SetText(link.Url);
        _statusLabel.Text = "✅ Link copied to clipboard!";
        _statusLabel.ForeColor = GreenStatus;
    }

    private void DeleteLink_Click(object? sender, EventArgs e)
    {
        if (_linksListBox.SelectedIndex < 0) return;
        
        _trustpilotLinks.RemoveAt(_linksListBox.SelectedIndex);
        RefreshLinksList();
        SaveLinks();
        _statusLabel.Text = "Link deleted";
    }

    private void CopyAllLinks_Click(object? sender, EventArgs e)
    {
        if (_trustpilotLinks.Count == 0)
        {
            MessageBox.Show("No links to copy.", "Empty", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var allLinks = string.Join("\n", _trustpilotLinks.Select(l => $"{l.EmailDate:dd/MM HH:mm} | {l.Url}"));
        Clipboard.SetText(allLinks);
        
        _statusLabel.Text = $"✅ Copied {_trustpilotLinks.Count} links to clipboard!";
        _statusLabel.ForeColor = GreenStatus;
        
        MessageBox.Show($"Copied {_trustpilotLinks.Count} links to clipboard.\n\nPaste in a text editor to review for duplicates.", 
            "Links Copied", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ClearAll_Click(object? sender, EventArgs e)
    {
        if (MessageBox.Show("Delete all available links?", "Confirm", 
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _trustpilotLinks.Clear();
            RefreshLinksList();
            SaveLinks();
            _statusLabel.Text = "All links cleared";
        }
    }

    private void RefreshLinksList()
    {
        _linksListBox.Items.Clear();
        // Sort by email date - oldest first (so oldest reviews get done first)
        var sorted = _trustpilotLinks.OrderBy(l => l.EmailDate).ToList();
        _trustpilotLinks = sorted;
        
        for (int i = 0; i < _trustpilotLinks.Count; i++)
        {
            var link = _trustpilotLinks[i];
            // Show index, date, and shortened unique ID
            var dateStr = link.EmailDate.ToString("dd/MM HH:mm");
            var shortId = link.UniqueId.Length > 20 ? link.UniqueId[..20] + "..." : link.UniqueId;
            var brand = string.IsNullOrEmpty(link.BrandName) ? "Unknown" : link.BrandName;
            var display = $"[{i + 1}] {dateStr} | {brand} | {shortId}";
            _linksListBox.Items.Add(display);
        }
    }

    private void UpdateUsedCount()
    {
        _usedCountLabel.Text = $"Used links: {_usedLinks.Count}";
    }

    #region Settings & Persistence

    private void LoadSettings()
    {
        var path = GetSettingsFilePath();
        if (File.Exists(path))
        {
            try
            {
                var json = File.ReadAllText(path);
                var settings = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (settings != null)
                {
                    _imapHost.Text = settings.GetValueOrDefault("host", "imap.purelymail.com");
                    _imapPort.Text = settings.GetValueOrDefault("port", "993");
                    _imapUser.Text = settings.GetValueOrDefault("user", "");
                    _imapPass.Text = settings.GetValueOrDefault("pass", "");
                }
            }
            catch { }
        }
    }

    private void SaveSettings()
    {
        var settings = new Dictionary<string, string>
        {
            ["host"] = _imapHost.Text,
            ["port"] = _imapPort.Text,
            ["user"] = _imapUser.Text,
            ["pass"] = _imapPass.Text
        };
        var json = JsonSerializer.Serialize(settings);
        File.WriteAllText(GetSettingsFilePath(), json);
    }


    private void LoadSavedLinks()
    {
        var path = GetLinksFilePath();
        if (File.Exists(path))
        {
            try
            {
                var json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<List<TrustpilotLink>>(json);
                if (loaded != null)
                {
                    _trustpilotLinks = loaded;
                }
            }
            catch
            {
                // Old format - migrate from plain text
                var lines = File.ReadAllLines(path).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
                _trustpilotLinks = lines.Select(url => new TrustpilotLink(
                    url, 
                    DateTime.Now, 
                    TrustpilotLink.ExtractUniqueId(url),
                    ""
                )).ToList();
                SaveLinks(); // Save in new format
            }
            RefreshLinksList();
            _statusLabel.Text = $"Loaded {_trustpilotLinks.Count} saved link(s)";
        }
    }

    private void SaveLinks()
    {
        var path = GetLinksFilePath();
        var json = JsonSerializer.Serialize(_trustpilotLinks);
        File.WriteAllText(path, json);
    }

    private void LoadUsedLinks()
    {
        var path = GetUsedLinksFilePath();
        if (File.Exists(path))
        {
            _usedLinks = new HashSet<string>(File.ReadAllLines(path).Where(l => !string.IsNullOrWhiteSpace(l)));
            UpdateUsedCount();
        }
    }

    private void SaveUsedLinks()
    {
        var path = GetUsedLinksFilePath();
        File.WriteAllLines(path, _usedLinks);
    }

    private static string GetDataDir()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "MultiBrowser", "Data");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private async void RunBot_Click(object? sender, EventArgs e)
    {
        try { File.AppendAllText("debug_bot.txt", $"\n[{DateTime.Now}] RunBot_Click triggered.\n"); } catch {}

        if (_linksListBox.SelectedItem == null)
        {
            MessageBox.Show("Please select a link first.");
            return;
        }

        // 1. Get Selected Link (By Index)
        int index = _linksListBox.SelectedIndex;
        if (index < 0 || index >= _trustpilotLinks.Count)
        {
             try { File.AppendAllText("debug_bot.txt", $"[{DateTime.Now}] Invalid index: {index}\n"); } catch {}
             return;
        }

        var link = _trustpilotLinks[index];
        try { File.AppendAllText("debug_bot.txt", $"[{DateTime.Now}] Selected Link [{index}]: {link.Url}\n"); } catch {}
        
        // 2. Refresh Campaigns (in case user added reviews elsewhere)
        _campaignService.Reload();
        var brand = _campaignService.GetOrCreateBrand(link.BrandName ?? "Unknown");
        try { File.AppendAllText("debug_bot.txt", $"[{DateTime.Now}] Matched Brand: {brand.Name} (Original: {link.BrandName})\n"); } catch {}

        // 3. Find Pending Review
        var review = brand.Reviews.FirstOrDefault(r => r.Status == "Pending");
        if (review == null)
        {
            var msg = $"No 'Pending' reviews found for brand: {brand.Name}\n\n" +
                      $"The bot matched this link to the brand '{brand.Name}'.\n" +
                      $"Please ensure this brand has reviews in 'Brands & Reviews'.";
            MessageBox.Show(msg, "Bot Stopped");
            return;
        }

         try { File.AppendAllText("debug_bot.txt", $"[{DateTime.Now}] Found review: {review.Title}\n"); } catch {}

        // 4. Check for active browser, launch if needed
        var pages = await _browserService.GetPagesAsync();
        if (pages == null || !pages.Any())
        {
            Profile profileToLaunch;

            if (_profileSelect.SelectedIndex > 0)
            {
                // User selected a specifically existing profile
                profileToLaunch = _existingProfiles[_profileSelect.SelectedIndex - 1];
                _statusLabel.Text = $"🚀 Launching selected profile: {profileToLaunch.Name}...";
            }
            else
            {
                // Auto-create new profile with random proxy
                _statusLabel.Text = "🚀 Creating auto-profile...";
                
                var proxy = _savedProxies.Any() 
                    ? _savedProxies[new Random().Next(_savedProxies.Count)] 
                    : null;

                profileToLaunch = new Profile
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = $"Bot-{DateTime.Now:HHmm}-{Guid.NewGuid().ToString()[..4]}",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    Status = "stopped",
                    Fingerprint = _fingerprintService.Generate(),
                    Proxy = proxy != null ? new ProxySettings 
                    { 
                        Host = proxy.Host, 
                        Port = proxy.Port, 
                        Username = proxy.Username, 
                        Password = proxy.Password,
                        ProxyName = proxy.Name
                    } : null
                };
                
                _database.SaveProfile(profileToLaunch);
                // Optional: Update list if needed, but not strictly necessary for bot run
            }

            _statusLabel.ForeColor = Color.Orange;
            var (success, msg) = await _browserService.LaunchBrowserAsync(profileToLaunch);
            if (!success)
            {
                MessageBox.Show($"Failed to launch browser: {msg}");
                return;
            }
            
            await Task.Delay(4000); // 4 sec wait for browser init
        }

        // 5. Run Execution
        try
        {
            var executor = new ReviewExecutor(_browserService, dryRun: true);
            await executor.ExecuteReview(link.Url, review);
        }
        catch (Exception ex)
        {
            try { File.AppendAllText("debug_bot.txt", $"[{DateTime.Now}] EXCEPTION in RunBot_Click: {ex.Message}\nStack: {ex.StackTrace}\n"); } catch {}
            MessageBox.Show($"Bot Error: {ex.Message}");
        }
    }


    private static string GetLinksFilePath() => Path.Combine(GetDataDir(), "trustpilot_links.txt");
    private static string GetUsedLinksFilePath() => Path.Combine(GetDataDir(), "trustpilot_used.txt");
    private static string GetSettingsFilePath() => Path.Combine(GetDataDir(), "trustpilot_settings.json");

    #endregion
}
