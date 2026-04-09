using MultiBrowser.Models;
using MultiBrowser.Services;

namespace MultiBrowser.Forms;

public partial class MainForm : Form
{
    private readonly DatabaseService _database;
    private readonly FingerprintService _fingerprintService;
    private readonly BrowserService _browserService;
    private List<Profile> _profiles = new();
    private List<SavedProxy> _savedProxies = new();
    
    private Panel _sidebar = null!;
    private Panel _mainPanel = null!;
    private Panel _toolbar = null!;
    private DataGridView _profileGrid = null!;
    private Label _statusLabel = null!;
    private TreeView _folderTree = null!;
    private TreeNode _allProfilesNode = null!;
    private TreeNode _runningProfilesNode = null!;
    private TreeNode _trashBinNode = null!;
    private TreeNode _tagsRootNode = null!;
    private TextBox _searchBox = null!;
    private ContextMenuStrip _profileContextMenu = null!;

    // Colors matching Multilogin
    private readonly Color BgDark = Color.FromArgb(248, 249, 251);
    private readonly Color SidebarBg = Color.FromArgb(255, 255, 255);
    private readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
    private readonly Color TextPrimary = Color.FromArgb(30, 41, 59);
    private readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
    private readonly Color RowHover = Color.FromArgb(241, 245, 249);
    private readonly Color GreenStatus = Color.FromArgb(34, 197, 94);
    private readonly Color RedDelete = Color.FromArgb(239, 68, 68);

    public MainForm()
    {
        _database = new DatabaseService();
        _fingerprintService = new FingerprintService();
        _browserService = new BrowserService(_fingerprintService, _database);
        
        _database.Initialize();
        
        InitializeComponent();
        SetupUI();
        LoadData();
        
        _browserService.BrowsersChanged += () => 
        {
            if (this.InvokeRequired)
                this.Invoke(RefreshProfileGrid);
            else
                RefreshProfileGrid();
        };
        
        _browserService.StatusChanged += (status) =>
        {
            if (this.InvokeRequired)
                this.Invoke(() => _statusLabel.Text = status);
            else
                _statusLabel.Text = status;
        };
    }

    private void SetupUI()
    {
        // Form settings - Light theme like Multilogin
        this.Text = "MultiBrowser";
        this.Size = new Size(1400, 900);
        this.MinimumSize = new Size(1000, 600);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = BgDark;
        this.ForeColor = TextPrimary;

        // Left Sidebar with folders
        _sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 200,
            BackColor = SidebarBg,
            Padding = new Padding(0)
        };

        // Sidebar header with logo
        var sidebarHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = SidebarBg,
            Padding = new Padding(15, 15, 15, 10)
        };

        var logo = new Label
        {
            Text = "🌐 MultiBrowser",
            Font = new Font("Segoe UI Semibold", 14),
            ForeColor = AccentBlue,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        sidebarHeader.Controls.Add(logo);

        // Folder tree
        var foldersLabel = new Label
        {
            Text = "Folders",
            Dock = DockStyle.Top,
            Height = 30,
            Padding = new Padding(15, 10, 0, 0),
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 9)
        };

        _folderTree = new TreeView
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = SidebarBg,
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI", 10),
            ShowLines = false,
            ItemHeight = 28,
            Indent = 20
        };
        
        _allProfilesNode = _folderTree.Nodes.Add("📁 All profiles");
        _runningProfilesNode = _folderTree.Nodes.Add("▶️ Running profiles");
        _tagsRootNode = _folderTree.Nodes.Add("🏷️ Tags");
        _trashBinNode = _folderTree.Nodes.Add("🗑️ Trash bin");
        
        _folderTree.ExpandAll();
        _folderTree.SelectedNode = _allProfilesNode;
        _folderTree.AfterSelect += (s, e) => RefreshProfileGrid();

        // Scripts button
        var scriptsBtn = new Button
        {
            Text = "📧 Email Scripts",
            Dock = DockStyle.Bottom,
            Height = 40,
            BackColor = SidebarBg,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10),
            Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(15, 0, 0, 0)
        };
        scriptsBtn.FlatAppearance.BorderSize = 0;
        scriptsBtn.Click += (s, e) => ShowScriptForm();

        // Trustpilot button
        var trustpilotBtn = new Button
        {
            Text = "⭐ Trustpilot",
            Dock = DockStyle.Bottom,
            Height = 40,
            BackColor = Color.FromArgb(0, 182, 122), // Trustpilot green
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(15, 0, 0, 0)
        };
        trustpilotBtn.FlatAppearance.BorderSize = 0;
        trustpilotBtn.Click += (s, e) => ShowTrustpilotForm();

        // Proxy Manager button at bottom of sidebar
        var proxyBtn = new Button
        {
            Text = "🔌 Manage Proxies",
            Dock = DockStyle.Bottom,
            Height = 40,
            BackColor = SidebarBg,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10),
            Cursor = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(15, 0, 0, 0)
        };
        proxyBtn.FlatAppearance.BorderSize = 0;
        proxyBtn.Click += (s, e) => ShowProxyManager();

        _sidebar.Controls.Add(_folderTree);
        _sidebar.Controls.Add(foldersLabel);
        _sidebar.Controls.Add(sidebarHeader);
        _sidebar.Controls.Add(scriptsBtn);
        _sidebar.Controls.Add(trustpilotBtn);
        _sidebar.Controls.Add(proxyBtn);

        // Sidebar border
        var sidebarBorder = new Panel
        {
            Dock = DockStyle.Right,
            Width = 1,
            BackColor = BorderColor
        };
        _sidebar.Controls.Add(sidebarBorder);

        // Main content area
        _mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = BgDark,
            Padding = new Padding(0)
        };

        // Toolbar
        _toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = SidebarBg,
            Padding = new Padding(20, 12, 20, 12)
        };

        var createBtn = new Button
        {
            Text = "+ Create",
            BackColor = AccentBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Size = new Size(100, 36),
            Location = new Point(20, 12),
            Cursor = Cursors.Hand
        };
        createBtn.FlatAppearance.BorderSize = 0;
        createBtn.Click += (s, e) => ShowCreateProfileDialog();

        var refreshBtn = new Button
        {
            Text = "🔄 Refresh",
            BackColor = Color.White,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10),
            Size = new Size(90, 36),
            Location = new Point(130, 12),
            Cursor = Cursors.Hand
        };
        refreshBtn.FlatAppearance.BorderColor = BorderColor;
        refreshBtn.Click += (s, e) => LoadData();

        _searchBox = new TextBox
        {
            PlaceholderText = "🔍 Search profiles (name, tag, notes)...",
            Size = new Size(300, 32),
            Location = new Point(400, 12),
            Font = new Font("Segoe UI", 10),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = BgDark
        };
        _searchBox.TextChanged += (s, e) => RefreshProfileGrid();

        _statusLabel = new Label
        {
            Text = "Ready",
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 9),
            AutoSize = true,
            Location = new Point(240, 20)
        };

        _toolbar.Controls.AddRange(new Control[] { createBtn, refreshBtn, _statusLabel, _searchBox });

        // Toolbar bottom border
        var toolbarBorder = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 1,
            BackColor = BorderColor
        };
        _toolbar.Controls.Add(toolbarBorder);

        // Profile DataGridView (table like Multilogin)
        _profileGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            GridColor = BorderColor,
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowTemplate = { Height = 45 },
            Font = new Font("Segoe UI", 10)
        };

        _profileGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
        _profileGrid.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
        _profileGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9);
        _profileGrid.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 0, 0);
        _profileGrid.ColumnHeadersHeight = 40;
        _profileGrid.EnableHeadersVisualStyles = false;

        _profileGrid.DefaultCellStyle.BackColor = Color.White;
        _profileGrid.DefaultCellStyle.ForeColor = TextPrimary;
        _profileGrid.DefaultCellStyle.SelectionBackColor = RowHover;
        _profileGrid.DefaultCellStyle.SelectionForeColor = TextPrimary;
        _profileGrid.DefaultCellStyle.Padding = new Padding(10, 0, 0, 0);

        // Setup columns
        _profileGrid.Columns.Add("Name", "Profile name");
        _profileGrid.Columns.Add("Tag", "Tag");
        _profileGrid.Columns.Add("OS", "OS");
        _profileGrid.Columns.Add("Fingerprint", "Fingerprint");
        _profileGrid.Columns.Add("Proxy", "Proxy");
        _profileGrid.Columns.Add("Notes", "Notes");
        _profileGrid.Columns.Add("Status", "Status");
        
        // Action buttons - Start with styling
        var startCol = new DataGridViewButtonColumn
        {
            Name = "Start",
            HeaderText = "",
            Text = "▶ Start",
            UseColumnTextForButtonValue = true,
            FlatStyle = FlatStyle.Flat,
            Width = 90
        };
        _profileGrid.Columns.Add(startCol);

        var editCol = new DataGridViewButtonColumn
        {
            Name = "Edit",
            HeaderText = "",
            Text = "✏️",
            UseColumnTextForButtonValue = true,
            FlatStyle = FlatStyle.Flat,
            Width = 45
        };
        _profileGrid.Columns.Add(editCol);

        var deleteCol = new DataGridViewButtonColumn
        {
            Name = "Delete",
            HeaderText = "",
            Text = "🗑️",
            UseColumnTextForButtonValue = true,
            FlatStyle = FlatStyle.Flat,
            Width = 45
        };
        _profileGrid.Columns.Add(deleteCol);

        _profileGrid.Columns["Name"].FillWeight = 110;
        _profileGrid.Columns["Tag"].FillWeight = 70;
        _profileGrid.Columns["OS"].FillWeight = 50;
        _profileGrid.Columns["Fingerprint"].FillWeight = 140;
        _profileGrid.Columns["Proxy"].FillWeight = 90;
        _profileGrid.Columns["Notes"].FillWeight = 90;
        _profileGrid.Columns["Status"].FillWeight = 70;
        _profileGrid.Columns["Start"].FillWeight = 60;
        _profileGrid.Columns["Edit"].FillWeight = 30;
        _profileGrid.Columns["Delete"].FillWeight = 30;
        
        // Cell formatting event for button styling
        _profileGrid.CellFormatting += ProfileGrid_CellFormatting;

        _profileGrid.CellClick += ProfileGrid_CellClick;
        _profileGrid.CellDoubleClick += ProfileGrid_CellDoubleClick;
        _profileGrid.MouseDown += ProfileGrid_MouseDown;

        // Context Menu
        _profileContextMenu = new ContextMenuStrip();
        _profileContextMenu.Items.Add("▶ Start / Stop", null, (s, e) => ProfileAction_Start());
        _profileContextMenu.Items.Add(new ToolStripSeparator());
        _profileContextMenu.Items.Add("✏️ Edit Profile", null, (s, e) => ProfileAction_Edit());
        _profileContextMenu.Items.Add("🏷️ Set Tag...", null, (s, e) => ProfileAction_SetTag());
        _profileContextMenu.Items.Add(new ToolStripSeparator());
        _profileContextMenu.Items.Add("🗑️ Delete", null, (s, e) => ProfileAction_Delete());
        _profileGrid.ContextMenuStrip = _profileContextMenu;

        // Container for grid with padding
        var gridContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 10, 20, 20),
            BackColor = BgDark
        };
        
        var gridWrapper = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(0)
        };
        gridWrapper.Controls.Add(_profileGrid);
        gridContainer.Controls.Add(gridWrapper);

        _mainPanel.Controls.Add(gridContainer);
        _mainPanel.Controls.Add(_toolbar);

        this.Controls.Add(_mainPanel);
        this.Controls.Add(_sidebar);
    }

    private void LoadData()
    {
        _profiles = _database.GetAllProfiles();
        _savedProxies = _database.GetAllProxies();
        UpdateSidebarTags();
        RefreshProfileGrid();
    }

    private void UpdateSidebarTags()
    {
        _tagsRootNode.Nodes.Clear();
        var uniqueTags = _profiles
            .Select(p => p.Tag)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct()
            .OrderBy(t => t)
            .ToList();

        foreach (var tag in uniqueTags)
        {
            _tagsRootNode.Nodes.Add(tag);
        }
        _tagsRootNode.Expand();
    }

    private void RefreshProfileGrid()
    {
        _profileGrid.Rows.Clear();
        
        var searchText = _searchBox.Text.ToLower().Trim();
        var selectedNode = _folderTree.SelectedNode;

        var filteredProfiles = _profiles.AsEnumerable();

        // 1. Filter by Sidebar selection
        if (selectedNode == _runningProfilesNode)
        {
            filteredProfiles = filteredProfiles.Where(p => _browserService.IsBrowserRunning(p.Id));
        }
        else if (selectedNode == _trashBinNode)
        {
            // For now, Trash is just empty or we could have a "deleted" status
            filteredProfiles = filteredProfiles.Where(p => p.Status == "trash");
        }
        else if (selectedNode?.Parent == _tagsRootNode)
        {
            var tag = selectedNode.Text;
            filteredProfiles = filteredProfiles.Where(p => p.Tag == tag);
        }
        // "All profiles" or root "Tags" shows everything

        // 2. Filter by Search Box
        if (!string.IsNullOrEmpty(searchText))
        {
            filteredProfiles = filteredProfiles.Where(p => 
                (p.Name?.ToLower().Contains(searchText) == true) || 
                (p.Tag?.ToLower().Contains(searchText) == true) || 
                (p.Notes?.ToLower().Contains(searchText) == true)
            );
        }

        foreach (var profile in filteredProfiles)
        {
            var isRunning = _browserService.IsBrowserRunning(profile.Id);
            var fp = profile.Fingerprint;
            
            // Build fingerprint summary
            var fpSummary = $"{fp.WebglRenderer.Split(',')[0].Replace("ANGLE (", "").Replace(")", "")} | {fp.ScreenWidth}x{fp.ScreenHeight}";
            
            var rowIndex = _profileGrid.Rows.Add(
                profile.Name,
                profile.Tag ?? "—",
                GetOsDisplay(fp.Os),
                fpSummary,
                profile.Proxy?.ToString() ?? "No proxy",
                profile.Notes ?? "—",
                isRunning ? "● Running" : "○ Ready"
            );

            _profileGrid.Rows[rowIndex].Tag = profile.Id;
            
            // Color status
            if (isRunning)
            {
                _profileGrid.Rows[rowIndex].Cells["Status"].Style.ForeColor = GreenStatus;
                _profileGrid.Rows[rowIndex].Cells["Status"].Style.Font = new Font("Segoe UI Semibold", 10);
            }
            else
            {
                _profileGrid.Rows[rowIndex].Cells["Status"].Style.ForeColor = TextSecondary;
            }
            
            // Update button text
            _profileGrid.Rows[rowIndex].Cells["Start"].Value = isRunning ? "■ Stop" : "▶ Start";
        }

        _statusLabel.Text = $"{_profileGrid.Rows.Count} profile(s)";
    }
    
    private void ProfileGrid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0) return;
        
        // Style Start button
        if (_profileGrid.Columns[e.ColumnIndex].Name == "Start")
        {
            var cell = _profileGrid.Rows[e.RowIndex].Cells[e.ColumnIndex];
            var isRunning = cell.Value?.ToString()?.Contains("Stop") ?? false;
            cell.Style.BackColor = isRunning ? RedDelete : GreenStatus;
            cell.Style.ForeColor = Color.White;
            cell.Style.Font = new Font("Segoe UI Semibold", 9);
            cell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }
    }

    private string GetOsDisplay(string os)
    {
        return os switch
        {
            "windows" => "🪟 Windows",
            "macos" => "🍎 macOS",
            "linux" => "🐧 Linux",
            _ => "💻 Unknown"
        };
    }

    private async void ProfileGrid_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;
        
        var profileId = _profileGrid.Rows[e.RowIndex].Tag?.ToString();
        if (profileId == null) return;

        var profile = _profiles.Find(p => p.Id == profileId);
        if (profile == null) return;

        // Start/Stop button
        if (e.ColumnIndex == _profileGrid.Columns["Start"].Index)
        {
            var isRunning = _browserService.IsBrowserRunning(profileId);
            _profileGrid.Rows[e.RowIndex].Cells["Start"].Value = "...";

            try
            {
                if (isRunning)
                {
                    await _browserService.CloseBrowserAsync(profileId);
                }
                else
                {
                    var (success, message) = await _browserService.LaunchBrowserAsync(profile);
                    if (!success)
                    {
                        MessageBox.Show(message, "Launch Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            RefreshProfileGrid();
        }
        // Edit button
        else if (e.ColumnIndex == _profileGrid.Columns["Edit"].Index)
        {
            ShowEditProfileDialog(profile);
        }
        // Delete button
        else if (e.ColumnIndex == _profileGrid.Columns["Delete"].Index)
        {
            if (MessageBox.Show($"Delete profile '{profile.Name}'?", "Confirm Delete", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                // Close browser if running
                if (_browserService.IsBrowserRunning(profileId))
                {
                    await _browserService.CloseBrowserAsync(profileId);
                }
                
                _database.DeleteProfile(profileId);
                _profiles.RemoveAll(p => p.Id == profileId);
                UpdateSidebarTags();
                RefreshProfileGrid();
            }
        }
    }

    private void ProfileGrid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;
        
        // Don't open edit on button columns
        if (e.ColumnIndex == _profileGrid.Columns["Start"].Index ||
            e.ColumnIndex == _profileGrid.Columns["Edit"].Index ||
            e.ColumnIndex == _profileGrid.Columns["Delete"].Index)
            return;

        var profileId = _profileGrid.Rows[e.RowIndex].Tag?.ToString();
        if (profileId == null) return;

        var profile = _profiles.Find(p => p.Id == profileId);
        if (profile != null)
        {
            ShowEditProfileDialog(profile);
        }
    }

    private void ShowCreateProfileDialog()
    {
        using var form = new ProfileForm(_fingerprintService, _savedProxies, GetExistingTags());
        if (form.ShowDialog() == DialogResult.OK && form.Profile != null)
        {
            _database.SaveProfile(form.Profile);
            _profiles.Insert(0, form.Profile);
            UpdateSidebarTags();
            RefreshProfileGrid();
        }
    }

    private void ShowEditProfileDialog(Profile profile)
    {
        using var form = new ProfileForm(_fingerprintService, _savedProxies, GetExistingTags(), profile);
        if (form.ShowDialog() == DialogResult.OK && form.Profile != null)
        {
            _database.SaveProfile(form.Profile);
            var index = _profiles.FindIndex(p => p.Id == profile.Id);
            if (index >= 0) _profiles[index] = form.Profile;
            UpdateSidebarTags();
            RefreshProfileGrid();
        }
    }

    private void ShowProxyManager()
    {
        using var form = new ProxyManagerForm(_database);
        form.ShowDialog();
        _savedProxies = _database.GetAllProxies(); // Refresh proxies after manager closes
    }

    private void ShowScriptForm()
    {
        using var form = new ScriptForm();
        form.ShowDialog();
    }

    private void ShowTrustpilotForm()
    {
        using var form = new TrustpilotForm(_database, _fingerprintService, _browserService, _savedProxies);
        form.ShowDialog();
        LoadData(); // Refresh in case profiles were created
    }

    private List<string> GetExistingTags()
    {
        return _profiles
            .Select(p => p.Tag)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct()
            .OrderBy(t => t!)
            .ToList()!;
    }

    private void ProfileGrid_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            var hit = _profileGrid.HitTest(e.X, e.Y);
            if (hit.RowIndex >= 0)
            {
                _profileGrid.ClearSelection();
                _profileGrid.Rows[hit.RowIndex].Selected = true;
            }
        }
    }

    private void ProfileAction_Start()
    {
        if (_profileGrid.SelectedRows.Count == 0) return;
        var rowIndex = _profileGrid.SelectedRows[0].Index;
        ProfileGrid_CellClick(_profileGrid, new DataGridViewCellEventArgs(_profileGrid.Columns["Start"].Index, rowIndex));
    }

    private void ProfileAction_Edit()
    {
        if (_profileGrid.SelectedRows.Count == 0) return;
        var profileId = _profileGrid.SelectedRows[0].Tag?.ToString();
        var profile = _profiles.Find(p => p.Id == profileId);
        if (profile != null) ShowEditProfileDialog(profile);
    }

    private void ProfileAction_SetTag()
    {
        if (_profileGrid.SelectedRows.Count == 0) return;
        var profileId = _profileGrid.SelectedRows[0].Tag?.ToString();
        var profile = _profiles.Find(p => p.Id == profileId);
        if (profile == null) return;

        using var prompt = new Form()
        {
            Width = 350,
            Height = 160,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            Text = $"Set Tag for {profile.Name}",
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White
        };
        var textLabel = new Label() { Left = 20, Top = 20, Text = "Tag (e.g. Trustpilot):", AutoSize = true };
        var textBox = new TextBox() { Left = 20, Top = 45, Width = 290, Font = new Font("Segoe UI", 10), Text = profile.Tag ?? "" };
        var confirmation = new Button() { Text = "Ok", Left = 220, Width = 90, Top = 85, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = AccentBlue, ForeColor = Color.White };
        confirmation.FlatAppearance.BorderSize = 0;
        
        prompt.Controls.AddRange(new Control[] { textLabel, textBox, confirmation });
        prompt.AcceptButton = confirmation;

        if (prompt.ShowDialog() == DialogResult.OK)
        {
            profile.Tag = string.IsNullOrWhiteSpace(textBox.Text) ? null : textBox.Text;
            _database.SaveProfile(profile);
            UpdateSidebarTags();
            RefreshProfileGrid();
        }
    }

    private void ProfileAction_Delete()
    {
        if (_profileGrid.SelectedRows.Count == 0) return;
        var rowIndex = _profileGrid.SelectedRows[0].Index;
        ProfileGrid_CellClick(_profileGrid, new DataGridViewCellEventArgs(_profileGrid.Columns["Delete"].Index, rowIndex));
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        await _browserService.CloseAllBrowsersAsync();
        base.OnFormClosing(e);
    }
}
