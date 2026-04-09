using MultiBrowser.Models;
using MultiBrowser.Services;
using System.Net.Http;

namespace MultiBrowser.Forms;

public partial class ProfileForm : Form
{
    private readonly FingerprintService _fingerprintService;
    private readonly List<SavedProxy> _savedProxies;
    public Profile? Profile { get; private set; }
    
    private TextBox _nameInput = null!;
    private ComboBox _tagInput = null!;
    private TextBox _notesInput = null!;
    private ComboBox _osSelect = null!;
    private ComboBox _proxySelect = null!;
    private TabControl _tabControl = null!;
    
    // Fingerprint inputs
    private Label _gpuLabel = null!;
    private Label _resolutionLabel = null!;
    private Label _cpuLabel = null!;
    private Label _ramLabel = null!;
    private Label _timezoneLabel = null!;
    private Label _userAgentLabel = null!;

    // Multilogin-style colors
    private readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
    private readonly Color TextPrimary = Color.FromArgb(30, 41, 59);
    private readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
    private readonly Color InputBg = Color.FromArgb(248, 250, 252);
    private readonly Color GreenStatus = Color.FromArgb(34, 197, 94);
    private readonly Color SectionBg = Color.FromArgb(241, 245, 249);
    private readonly List<string> _existingTags;

    public ProfileForm(FingerprintService fingerprintService, List<SavedProxy> savedProxies, List<string> existingTags, Profile? existingProfile = null)
    {
        _fingerprintService = fingerprintService;
        _savedProxies = savedProxies;
        _existingTags = existingTags;
        Profile = existingProfile;
        
        InitializeComponent();
        SetupUI();
        
        if (existingProfile != null)
        {
            LoadProfile(existingProfile);
        }
        else
        {
            GenerateNewFingerprint();
        }
    }

    private void SetupUI()
    {
        this.Text = Profile == null ? "Create Profile" : "Edit Profile";
        this.Size = new Size(650, 600);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.BackColor = Color.White;
        this.ForeColor = TextPrimary;
        this.Font = new Font("Segoe UI", 10);

        // Tab control for organized sections
        _tabControl = new TabControl
        {
            Location = new Point(20, 20),
            Size = new Size(595, 470),
            Font = new Font("Segoe UI", 10)
        };

        // Tab 1: General
        var generalTab = new TabPage("📋 General") { BackColor = Color.White, Padding = new Padding(15) };
        SetupGeneralTab(generalTab);
        _tabControl.TabPages.Add(generalTab);

        // Tab 2: Fingerprint
        var fpTab = new TabPage("🔒 Fingerprint") { BackColor = Color.White, Padding = new Padding(15) };
        SetupFingerprintTab(fpTab);
        _tabControl.TabPages.Add(fpTab);

        // Tab 3: Proxy
        var proxyTab = new TabPage("🔌 Proxy") { BackColor = Color.White, Padding = new Padding(15) };
        SetupProxyTab(proxyTab);
        _tabControl.TabPages.Add(proxyTab);

        this.Controls.Add(_tabControl);

        // Buttons at bottom
        var cancelBtn = new Button
        {
            Text = "Cancel",
            Location = new Point(400, 510),
            Size = new Size(100, 40),
            BackColor = Color.White,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10),
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        cancelBtn.FlatAppearance.BorderColor = BorderColor;

        var saveBtn = new Button
        {
            Text = Profile == null ? "✓ Create" : "✓ Save",
            Location = new Point(510, 510),
            Size = new Size(105, 40),
            BackColor = AccentBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        saveBtn.FlatAppearance.BorderSize = 0;
        saveBtn.Click += SaveBtn_Click;

        this.Controls.AddRange(new Control[] { cancelBtn, saveBtn });
        this.AcceptButton = saveBtn;
        this.CancelButton = cancelBtn;
    }

    private void SetupGeneralTab(TabPage tab)
    {
        var y = 10;

        // Profile Name
        tab.Controls.Add(CreateLabel("Profile Name *", 10, y));
        y += 25;
        _nameInput = CreateTextBox(10, y, 540);
        _nameInput.Text = Profile?.Name ?? "";
        tab.Controls.Add(_nameInput);
        y += 45;

        // Tag
        tab.Controls.Add(CreateLabel("Tag (e.g. Trustpilot)", 10, y));
        y += 25;
        _tagInput = new ComboBox
        {
            Location = new Point(10, y),
            Size = new Size(540, 32),
            BackColor = InputBg,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10),
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems
        };
        _tagInput.Items.AddRange(_existingTags.Cast<object>().ToArray());
        _tagInput.Text = Profile?.Tag ?? "";
        tab.Controls.Add(_tagInput);
        y += 45;

        // Operating System
        tab.Controls.Add(CreateLabel("Operating System", 10, y));
        y += 25;
        _osSelect = new ComboBox
        {
            Location = new Point(10, y),
            Size = new Size(200, 32),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = InputBg,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10)
        };
        _osSelect.Items.AddRange(new object[] { "🪟 Windows", "🍎 macOS", "🐧 Linux" });
        _osSelect.SelectedIndex = Profile?.Fingerprint.Os switch
        {
            "macos" => 1,
            "linux" => 2,
            _ => 0
        };
        _osSelect.SelectedIndexChanged += (s, e) => GenerateNewFingerprint();
        tab.Controls.Add(_osSelect);
        y += 45;

        // Notes section
        tab.Controls.Add(CreateLabel("Notes (optional)", 10, y));
        y += 25;
        _notesInput = new TextBox
        {
            Location = new Point(10, y),
            Size = new Size(540, 120),
            BackColor = InputBg,
            ForeColor = TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Text = Profile?.Notes ?? ""
        };
        tab.Controls.Add(_notesInput);
    }

    private void SetupFingerprintTab(TabPage tab)
    {
        var y = 10;

        // Shuffle button
        var shuffleBtn = new Button
        {
            Text = "🔀 Generate New Fingerprint",
            Location = new Point(10, y),
            Size = new Size(200, 35),
            BackColor = AccentBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        shuffleBtn.FlatAppearance.BorderSize = 0;
        shuffleBtn.Click += (s, e) => GenerateNewFingerprint();
        tab.Controls.Add(shuffleBtn);

        var infoLabel = new Label
        {
            Text = "These values are randomized to create a unique browser fingerprint",
            Location = new Point(220, y + 8),
            AutoSize = true,
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 9)
        };
        tab.Controls.Add(infoLabel);
        y += 50;

        // Fingerprint details panel
        var fpPanel = new Panel
        {
            Location = new Point(10, y),
            Size = new Size(540, 340),
            BackColor = SectionBg,
            BorderStyle = BorderStyle.FixedSingle
        };

        var fpY = 15;
        
        // User Agent
        fpPanel.Controls.Add(CreateFpLabel("User Agent:", 15, fpY));
        _userAgentLabel = CreateFpValue("", 15, fpY + 20, 510);
        _userAgentLabel.Height = 40;
        fpPanel.Controls.Add(_userAgentLabel);
        fpY += 70;

        // GPU
        fpPanel.Controls.Add(CreateFpLabel("GPU (WebGL):", 15, fpY));
        _gpuLabel = CreateFpValue("", 15, fpY + 20, 510);
        _gpuLabel.Height = 40;
        fpPanel.Controls.Add(_gpuLabel);
        fpY += 70;

        // Resolution
        fpPanel.Controls.Add(CreateFpLabel("Screen Resolution:", 15, fpY));
        _resolutionLabel = CreateFpValue("", 130, fpY);
        fpPanel.Controls.Add(_resolutionLabel);
        fpY += 30;

        // CPU
        fpPanel.Controls.Add(CreateFpLabel("CPU Cores:", 15, fpY));
        _cpuLabel = CreateFpValue("", 130, fpY);
        fpPanel.Controls.Add(_cpuLabel);

        fpPanel.Controls.Add(CreateFpLabel("RAM:", 250, fpY));
        _ramLabel = CreateFpValue("", 300, fpY);
        fpPanel.Controls.Add(_ramLabel);
        fpY += 30;

        // Timezone
        fpPanel.Controls.Add(CreateFpLabel("Timezone:", 15, fpY));
        _timezoneLabel = CreateFpValue("", 130, fpY);
        fpPanel.Controls.Add(_timezoneLabel);

        tab.Controls.Add(fpPanel);
    }

    private void SetupProxyTab(TabPage tab)
    {
        var y = 10;

        // Proxy selection
        tab.Controls.Add(CreateLabel("Select Saved Proxy", 10, y));
        y += 25;
        
        _proxySelect = new ComboBox
        {
            Location = new Point(10, y),
            Size = new Size(350, 32),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = InputBg,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10)
        };
        _proxySelect.Items.Add("❌ No Proxy");
        foreach (var proxy in _savedProxies)
        {
            _proxySelect.Items.Add(proxy);
        }
        _proxySelect.SelectedIndex = 0;
        
        // Select existing proxy if editing
        if (Profile?.Proxy?.IsConfigured == true)
        {
            var matching = _savedProxies.FindIndex(p => 
                p.Host == Profile.Proxy.Host && p.Port == Profile.Proxy.Port);
            if (matching >= 0)
            {
                _proxySelect.SelectedIndex = matching + 1;
            }
        }
        tab.Controls.Add(_proxySelect);

        // Test button
        var testBtn = new Button
        {
            Text = "🧪 Test Proxy",
            Location = new Point(370, y - 2),
            Size = new Size(120, 35),
            BackColor = GreenStatus,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        testBtn.FlatAppearance.BorderSize = 0;
        testBtn.Click += TestProxy_Click;
        tab.Controls.Add(testBtn);
        y += 50;

        // Info box
        var infoPanel = new Panel
        {
            Location = new Point(10, y),
            Size = new Size(540, 100),
            BackColor = SectionBg,
            BorderStyle = BorderStyle.FixedSingle
        };
        
        var infoText = new Label
        {
            Text = "ℹ️ Proxies are managed in the Proxy Manager.\n\n" +
                   "To add a new proxy, close this form and click\n" +
                   "'🔌 Manage Proxies' in the sidebar.",
            Location = new Point(15, 15),
            Size = new Size(510, 70),
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 10)
        };
        infoPanel.Controls.Add(infoText);
        tab.Controls.Add(infoPanel);
    }

    private Label CreateLabel(string text, int x, int y)
    {
        return new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 10)
        };
    }

    private Label CreateFpLabel(string text, int x, int y)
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

    private Label CreateFpValue(string text, int x, int y, int width = 200)
    {
        return new Label
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(width, 20),
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI Semibold", 10),
            AutoEllipsis = true
        };
    }

    private TextBox CreateTextBox(int x, int y, int width)
    {
        return new TextBox
        {
            Location = new Point(x, y),
            Size = new Size(width, 32),
            BackColor = InputBg,
            ForeColor = TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10)
        };
    }

    private void GenerateNewFingerprint()
    {
        var os = _osSelect.SelectedIndex switch
        {
            1 => "macos",
            2 => "linux",
            _ => "windows"
        };

        var fp = _fingerprintService.Generate(os);
        
        if (Profile != null)
        {
            Profile.Fingerprint = fp;
        }
        else
        {
            Profile = new Profile
            {
                Name = _nameInput.Text,
                Fingerprint = fp
            };
        }

        UpdateFingerprintDisplay(fp);
    }

    private void UpdateFingerprintDisplay(Fingerprint fp)
    {
        _userAgentLabel.Text = fp.UserAgent;
        _gpuLabel.Text = fp.WebglRenderer;
        _resolutionLabel.Text = $"{fp.ScreenWidth} × {fp.ScreenHeight}";
        _cpuLabel.Text = $"{fp.HardwareConcurrency} cores";
        _ramLabel.Text = $"{fp.DeviceMemory} GB";
        _timezoneLabel.Text = fp.Timezone;
    }

    private void LoadProfile(Profile profile)
    {
        _nameInput.Text = profile.Name;
        _tagInput.Text = profile.Tag ?? "";
        _notesInput.Text = profile.Notes ?? "";
        UpdateFingerprintDisplay(profile.Fingerprint);
    }

    private async void TestProxy_Click(object? sender, EventArgs e)
    {
        if (_proxySelect.SelectedIndex <= 0)
        {
            MessageBox.Show("Please select a proxy to test.", "No Proxy Selected", 
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var proxy = _savedProxies[_proxySelect.SelectedIndex - 1];
        var btn = (Button)sender!;
        var originalText = btn.Text;
        btn.Text = "Testing...";
        btn.Enabled = false;

        try
        {
            using var handler = new HttpClientHandler
            {
                Proxy = new System.Net.WebProxy($"http://{proxy.Host}:{proxy.Port}")
            };
            
            if (!string.IsNullOrEmpty(proxy.Username))
            {
                handler.Proxy.Credentials = new System.Net.NetworkCredential(proxy.Username, proxy.Password);
            }

            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
            var response = await client.GetAsync("https://api.ipify.org?format=text");
            
            if (response.IsSuccessStatusCode)
            {
                var ip = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"✅ Proxy is working!\n\nYour IP through proxy: {ip}", 
                    "Proxy Test Successful", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show($"❌ Proxy returned error: {response.StatusCode}", 
                    "Proxy Test Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"❌ Proxy test failed:\n\n{ex.Message}", 
                "Proxy Test Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btn.Text = originalText;
            btn.Enabled = true;
        }
    }

    private void SaveBtn_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_nameInput.Text))
        {
            MessageBox.Show("Please enter a profile name.", "Validation", 
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Profile!.Name = _nameInput.Text;
        Profile.Tag = string.IsNullOrWhiteSpace(_tagInput.Text) ? null : _tagInput.Text;
        Profile.Notes = string.IsNullOrWhiteSpace(_notesInput.Text) ? null : _notesInput.Text;

        // Set proxy if selected
        if (_proxySelect.SelectedIndex > 0 && _proxySelect.SelectedItem is SavedProxy savedProxy)
        {
            Profile.Proxy = savedProxy.ToProxySettings();
        }
        else if (_proxySelect.SelectedIndex == 0)
        {
            Profile.Proxy = null;
        }
        else
        {
            Profile.Proxy = null;
        }

        this.DialogResult = DialogResult.OK;
        this.Close();
    }
}
