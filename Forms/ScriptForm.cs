using System.Net;
using System.Net.Mail;
using System.Text.Json;
using System.IO;

namespace MultiBrowser.Forms;

public class ScriptForm : Form
{
    // === Colors ===
    private readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
    private readonly Color TextPrimary = Color.FromArgb(30, 41, 59);
    private readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
    private readonly Color InputBg = Color.FromArgb(248, 250, 252);
    private readonly Color GreenStatus = Color.FromArgb(34, 197, 94);
    private readonly Color SectionBg = Color.FromArgb(241, 245, 249);
    private readonly Color DangerRed = Color.FromArgb(239, 68, 68);

    // === UI Controls ===
    private ListBox _profileList = null!;
    private Button _addProfileBtn = null!;
    private Button _deleteProfileBtn = null!;
    
    // Settings Tabs
    private TabControl _tabControl = null!;
    
    // General Tab
    private TextBox _profileName = null!;
    private TextBox _smtpHost = null!;
    private TextBox _smtpPort = null!;
    private TextBox _smtpUser = null!;
    private TextBox _smtpPass = null!;
    private TextBox _fromName = null!;
    private TextBox _bccEmail = null!;
    
    // Content Tab
    private TextBox _htmlTemplate = null!;

    // Recipients
    private TextBox _toEmails = null!;
    private Label _statusLabel = null!;

    // === Data ===
    private List<SendingProfile> _profiles = new();
    private SendingProfile? _currentProfile;
    private string _settingsPath => Path.Combine(GetDataDir(), "sending_profiles.json");
    private bool _isLoaded = false;

    public ScriptForm()
    {
        InitializeComponent();
        SetupUI();
        LoadProfiles();
    }
    
    // ... existing code ...

    private static string GetDataDir()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "MultiBrowser", "Data");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private void InitializeComponent() 
    {
        this.Text = "📧 Email Scripts Manager";
        this.Size = new Size(950, 700);
        this.StartPosition = FormStartPosition.CenterParent;
        this.BackColor = Color.White;
        this.ForeColor = TextPrimary;
        this.Font = new Font("Segoe UI", 10);
    }

    private void SetupUI()
    {
        // === Main Layout ===
        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            IsSplitterFixed = true,
            SplitterWidth = 1,
            BackColor = BorderColor
        };
        splitContainer.Panel1.BackColor = SectionBg;
        splitContainer.Panel2.BackColor = Color.White;
        splitContainer.SplitterDistance = 250;
        this.Controls.Add(splitContainer);

        // === LEFT PANEL (Profiles) ===
        var leftPanel = splitContainer.Panel1;
        var pTitle = new Label { Text = "Email Scripts", Font = new Font("Segoe UI Semibold", 12), Location = new Point(15, 15), AutoSize = true };
        leftPanel.Controls.Add(pTitle);

        _profileList = new ListBox
        {
            Location = new Point(15, 50),
            Size = new Size(220, 550),
            BorderStyle = BorderStyle.FixedSingle,
            ItemHeight = 25,
            FormattingEnabled = true
        };
        _profileList.SelectedIndexChanged += ProfileList_SelectionChanged;
        leftPanel.Controls.Add(_profileList);

        _addProfileBtn = CreateButton("➕ New Script", 15, 615, 105, 35, AccentBlue);
        _addProfileBtn.Click += (s, e) => AddProfile();
        leftPanel.Controls.Add(_addProfileBtn);

        _deleteProfileBtn = CreateButton("🗑️ Delete", 130, 615, 105, 35, DangerRed);
        _deleteProfileBtn.Click += (s, e) => DeleteProfile();
        leftPanel.Controls.Add(_deleteProfileBtn);


        // === RIGHT PANEL (Settings) ===
        var rightPanel = splitContainer.Panel2;
        
        // Header
        var header = new Label { Text = "Script Configuration", Font = new Font("Segoe UI Semibold", 16), Location = new Point(20, 15), AutoSize = true };
        rightPanel.Controls.Add(header);

        // Tab Control
        _tabControl = new TabControl
        {
            Location = new Point(20, 60),
            Size = new Size(640, 420),
        };
        rightPanel.Controls.Add(_tabControl);

        // --- TAB 1: Settings ---
        var tabSettings = new TabPage("Settings & SMTP");
        tabSettings.BackColor = Color.White;
        _tabControl.TabPages.Add(tabSettings);

        int y = 20;
        tabSettings.Controls.Add(CreateLabel("Profile Name:", 15, y));
        _profileName = CreateTextBox(15, y + 25, 300);
        _profileName.TextChanged += (s, e) => { if(_currentProfile != null) { _currentProfile.Name = _profileName.Text; RefreshList(false); } };
        tabSettings.Controls.Add(_profileName);

        tabSettings.Controls.Add(CreateLabel("From Name:", 350, y));
        _fromName = CreateTextBox(350, y + 25, 250);
        tabSettings.Controls.Add(_fromName);
        y += 70;

        // SMTP Box
        var grpSmtp = new GroupBox { Text = "SMTP Server", Location = new Point(15, y), Size = new Size(600, 150) };
        tabSettings.Controls.Add(grpSmtp);

        grpSmtp.Controls.Add(CreateLabel("Host:", 20, 30));
        _smtpHost = CreateTextBox(20, 55, 200);
        grpSmtp.Controls.Add(_smtpHost);

        grpSmtp.Controls.Add(CreateLabel("Port:", 240, 30));
        _smtpPort = CreateTextBox(240, 55, 60);
        grpSmtp.Controls.Add(_smtpPort);

        grpSmtp.Controls.Add(CreateLabel("Username:", 20, 90));
        _smtpUser = CreateTextBox(20, 115, 250);
        grpSmtp.Controls.Add(_smtpUser);

        grpSmtp.Controls.Add(CreateLabel("Password:", 290, 90));
        _smtpPass = CreateTextBox(290, 115, 250);
        _smtpPass.PasswordChar = '*';
        grpSmtp.Controls.Add(_smtpPass);
        y += 170;

        tabSettings.Controls.Add(CreateLabel("BCC Email (Trustpilot Invite):", 15, y));
        _bccEmail = CreateTextBox(15, y + 25, 600);
        tabSettings.Controls.Add(_bccEmail);


        // --- TAB 2: Template ---
        var tabTemplate = new TabPage("HTML Template");
        tabTemplate.BackColor = Color.White;
        _tabControl.TabPages.Add(tabTemplate);
        
        tabTemplate.Controls.Add(new Label { Text = "Email HTML Body. Use {{FullName}}, {{FirstName}}, {{OrderNumber}} as placeholders.", Location = new Point(15, 15), AutoSize = true, ForeColor = TextSecondary });
        
        _htmlTemplate = new TextBox
        {
            Location = new Point(15, 45),
            Size = new Size(600, 340),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 9),
            BorderStyle = BorderStyle.FixedSingle
        };
        tabTemplate.Controls.Add(_htmlTemplate);


        // --- Send Area (Bottom of Right Panel) ---
        y = 500;
        rightPanel.Controls.Add(CreateLabel("Generic Recipients (one per line):", 20, y));
        _toEmails = new TextBox
        {
            Location = new Point(20, y + 25),
            Size = new Size(400, 80),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle 
        };
        rightPanel.Controls.Add(_toEmails);

        var sendBtn = CreateButton("📤 Send Now", 450, y + 25, 150, 40, GreenStatus);
        sendBtn.Click += SendEmails_Click;
        rightPanel.Controls.Add(sendBtn);

        var saveBtn = CreateButton("💾 Save Changes", 450, y + 75, 150, 30, AccentBlue);
        saveBtn.Click += (s, e) => SaveProfiles();
        rightPanel.Controls.Add(saveBtn);

        _statusLabel = new Label { Location = new Point(20, y + 115), AutoSize = true, ForeColor = TextSecondary, Text = "Ready..." };
        rightPanel.Controls.Add(_statusLabel);
    }

    // === Logic ===

    private void LoadProfiles()
    {
        if (File.Exists(_settingsPath))
        {
            try 
            {
                var json = File.ReadAllText(_settingsPath);
                _profiles = JsonSerializer.Deserialize<List<SendingProfile>>(json) ?? new List<SendingProfile>();
            }
            catch { _profiles = new List<SendingProfile>(); }
        }

        if (_profiles.Count == 0)
        {
            // Create default with original hardcoded settings
            var def = new SendingProfile 
            { 
                Name = "Nordic Nature (Default)", 
                Username = "kontakt@nordicnature.dk",
                Password = "ViErEcom123!",
                FromName = "Nordic Nature",
                BccEmail = "www.nordicnature.dk+14eca9fc5b@invite.trustpilot.com",
                HtmlTemplate = GetDefaultTemplate() 
            };
            _profiles.Add(def);
        }

        RefreshList();
        _isLoaded = true;
    }

    private void RefreshList(bool rebind = true)
    {
        if (rebind)
        {
            _profileList.Items.Clear();
            foreach (var p in _profiles) _profileList.Items.Add(p);
        }
        else
        {
            // Just refresh text
            int index = _profileList.SelectedIndex;
            _profileList.Items.Clear();
            foreach (var p in _profiles) _profileList.Items.Add(p);
            _profileList.SelectedIndex = index;
        }

        if (_profileList.SelectedIndex == -1 && _profileList.Items.Count > 0)
            _profileList.SelectedIndex = 0;
    }

    private void ProfileList_SelectionChanged(object? sender, EventArgs e)
    {
        if (!_isLoaded) return;
        
        // Save current changes to memory object before switching?
        // Actually, let's just push values to current object IF it exists
        if (_currentProfile != null)
        {
           UpdateProfileFromUI(_currentProfile);
        }

        if (_profileList.SelectedItem is SendingProfile profile)
        {
            _currentProfile = profile;
            LoadProfileToUI(profile);
        }
    }

    private void LoadProfileToUI(SendingProfile p)
    {
        _profileName.Text = p.Name;
        _smtpHost.Text = p.Host;
        _smtpPort.Text = p.Port.ToString();
        _smtpUser.Text = p.Username;
        _smtpPass.Text = p.Password;
        _fromName.Text = p.FromName;
        _bccEmail.Text = p.BccEmail;
        _htmlTemplate.Text = string.IsNullOrEmpty(p.HtmlTemplate) ? GetDefaultTemplate() : p.HtmlTemplate;
    }

    private void UpdateProfileFromUI(SendingProfile p)
    {
        p.Name = _profileName.Text;
        p.Host = _smtpHost.Text;
        int.TryParse(_smtpPort.Text, out int port);
        p.Port = port;
        p.Username = _smtpUser.Text;
        p.Password = _smtpPass.Text;
        p.FromName = _fromName.Text;
        p.BccEmail = _bccEmail.Text;
        p.HtmlTemplate = _htmlTemplate.Text;
    }

    private void AddProfile()
    {
        var newP = new SendingProfile { Name = "New Script", HtmlTemplate = GetDefaultTemplate() };
        _profiles.Add(newP);
        RefreshList();
        _profileList.SelectedItem = newP;
    }

    private void DeleteProfile()
    {
        if (_profileList.SelectedItem is SendingProfile p)
        {
            if (MessageBox.Show($"Delete '{p.Name}'?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                _profiles.Remove(p);
                _currentProfile = null;
                RefreshList();
                SaveProfiles();
            }
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (_currentProfile != null) UpdateProfileFromUI(_currentProfile);
        SaveProfiles(false); // Silent save
    }

    private void SaveProfiles(bool showMessage = true)
    {
        if (_currentProfile != null) UpdateProfileFromUI(_currentProfile);
        
        try
        {
            var json = JsonSerializer.Serialize(_profiles, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_settingsPath, json);
            if (showMessage) MessageBox.Show("Profiles saved to disk!", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            if (showMessage) MessageBox.Show($"Error saving profiles: {ex.Message}", "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void SendEmails_Click(object? sender, EventArgs e)
    {
        if (_currentProfile == null) return;
        UpdateProfileFromUI(_currentProfile);
        
        // Auto-save on send
        SaveProfiles(false);

        // Port Check
        if (_currentProfile.Port == 143 || _currentProfile.Port == 993)
        {
            if (MessageBox.Show($"Port {_currentProfile.Port} is usually for receiving email (IMAP), not sending (SMTP).\n\nSMTP usually uses 587 or 465.\n\nType 'Yes' to try anyway, or 'No' to cancel and change port.", "Suspicious Port", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.No)
            {
                return;
            }
        }

        var recipients = _toEmails.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim()).Where(x => x.Contains('@')).ToList();

        if (recipients.Count == 0)
        {
            MessageBox.Show("Please enter recipients.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var btn = (Button)sender!;
        btn.Enabled = false;
        
        int success = 0, failed = 0;

        foreach (var email in recipients)
        {
            _statusLabel.Text = $"Sending to {email}...";
            try
            {
                await SendEmail(_currentProfile, email);
                success++;
            }
            catch (Exception ex)
            {
                failed++;
                MessageBox.Show($"Error sending to {email}: {ex.Message}");
            }
        }

        _statusLabel.Text = $"Result: {success} sent, {failed} failed.";
        btn.Enabled = true;
    }

    private async Task SendEmail(SendingProfile profile, string toEmail)
    {
        // Random data generation
        var random = new Random();
        var firstNames = new[] { "Marie", "Sofie", "Anne", "Mette", "Louise", "Camilla", "Ida" };
        var lastNames = new[] { "Jensen", "Nielsen", "Hansen", "Pedersen", "Andersen" };
        var firstName = firstNames[random.Next(firstNames.Length)];
        var fullName = $"{firstName} {lastNames[random.Next(lastNames.Length)]}";
        var orderNumber = $"{random.Next(10000, 99999)}";

        var body = profile.HtmlTemplate
            .Replace("{{FirstName}}", firstName)
            .Replace("{{FullName}}", fullName)
            .Replace("{{OrderNumber}}", orderNumber)
            .Replace("{{Date}}", DateTime.Now.ToString("dd/MM/yyyy"));

        using var client = new SmtpClient(profile.Host, profile.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(profile.Username, profile.Password)
        };

        var msg = new MailMessage
        {
            From = new MailAddress(profile.Username, profile.FromName),
            Subject = $"Order #{orderNumber} Confirmation",
            Body = body,
            IsBodyHtml = true
        };
        msg.To.Add(toEmail);
        if (!string.IsNullOrWhiteSpace(profile.BccEmail)) msg.Bcc.Add(profile.BccEmail);

        await client.SendMailAsync(msg);
    }

    // === Helpers ===

    private Button CreateButton(string text, int x, int y, int w, int h, Color bg)
    {
        var btn = new Button
        {
            Text = text, Location = new Point(x, y), Size = new Size(w, h),
            BackColor = bg, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10), Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    private Label CreateLabel(string text, int x, int y)
    {
        return new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = TextSecondary };
    }

    private TextBox CreateTextBox(int x, int y, int w)
    {
        return new TextBox { Location = new Point(x, y), Size = new Size(w, 25), BackColor = InputBg, BorderStyle = BorderStyle.FixedSingle };
    }

    private string GetDefaultTemplate()
    {
        return @"<html>
<body style='font-family: sans-serif; padding: 20px;'>
  <h2>Tak for din ordre, {{FirstName}}!</h2>
  <p>Ordrenummer: <b>#{{OrderNumber}}</b></p>
  <p>Dato: {{Date}}</p>
  <p>Vi har modtaget din bestilling.</p>
</body>
</html>";
    }

    public class SendingProfile
    {
        public string Name { get; set; } = "New Profile";
        public string Host { get; set; } = "smtp.purelymail.com";
        public int Port { get; set; } = 587;
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string FromName { get; set; } = "My Brand";
        public string BccEmail { get; set; } = "";
        public string HtmlTemplate { get; set; } = "";
        
        public override string ToString() => Name;
    }
}
