using System.Net;
using System.Net.Http;
using System.Text.Json;
using MultiBrowser.Models;
using MultiBrowser.Services;

namespace MultiBrowser.Forms;

public class ProxyManagerForm : Form
{
    private readonly DatabaseService _database;
    private List<SavedProxy> _proxies;
    private DataGridView _proxyGrid = null!;

    // Colors
    private readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
    private readonly Color TextPrimary = Color.FromArgb(30, 41, 59);
    private readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    private readonly Color BorderColor = Color.FromArgb(226, 232, 240);

    public ProxyManagerForm(DatabaseService database)
    {
        _database = database;
        _proxies = _database.GetAllProxies();
        SetupUI();
        LoadProxies();
    }

    private void SetupUI()
    {
        this.Text = "Proxy Manager";
        this.Size = new Size(750, 500);
        this.StartPosition = FormStartPosition.CenterParent;
        this.BackColor = Color.White;
        this.Font = new Font("Segoe UI", 10);

        // Header
        var header = new Label
        {
            Text = "🔌 Manage Proxies",
            Font = new Font("Segoe UI Semibold", 16),
            ForeColor = TextPrimary,
            Location = new Point(25, 20),
            AutoSize = true
        };
        this.Controls.Add(header);

        // Add Proxy Button
        var addBtn = new Button
        {
            Text = "+ Add Proxy",
            Location = new Point(25, 60),
            Size = new Size(110, 36),
            BackColor = AccentBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        addBtn.FlatAppearance.BorderSize = 0;
        addBtn.Click += AddBtn_Click;
        this.Controls.Add(addBtn);

        // Import Proxies Button
        var importBtn = new Button
        {
            Text = "📥 Import",
            Location = new Point(145, 60),
            Size = new Size(100, 36),
            BackColor = Color.FromArgb(34, 197, 94),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        importBtn.FlatAppearance.BorderSize = 0;
        importBtn.Click += ImportBtn_Click;
        this.Controls.Add(importBtn);

        // Test All Button
        var testAllBtn = new Button
        {
            Text = "🧪 Test All",
            Location = new Point(255, 60),
            Size = new Size(100, 36),
            BackColor = Color.FromArgb(168, 85, 247), // Purple
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        testAllBtn.FlatAppearance.BorderSize = 0;
        testAllBtn.Click += TestAllBtn_Click;
        this.Controls.Add(testAllBtn);

        // Delete Inactive Button
        var deleteInactiveBtn = new Button
        {
            Text = "🗑️ Delete Inactive",
            Location = new Point(365, 60),
            Size = new Size(130, 36),
            BackColor = Color.FromArgb(239, 68, 68),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        deleteInactiveBtn.FlatAppearance.BorderSize = 0;
        deleteInactiveBtn.Click += DeleteInactiveBtn_Click;
        this.Controls.Add(deleteInactiveBtn);

        // Proxy Grid
        _proxyGrid = new DataGridView
        {
            Location = new Point(25, 110),
            Size = new Size(680, 300),
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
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
            RowTemplate = { Height = 40 },
            Font = new Font("Segoe UI", 10)
        };

        _proxyGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
        _proxyGrid.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
        _proxyGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9);
        _proxyGrid.ColumnHeadersHeight = 35;
        _proxyGrid.EnableHeadersVisualStyles = false;

        _proxyGrid.DefaultCellStyle.BackColor = Color.White;
        _proxyGrid.DefaultCellStyle.ForeColor = TextPrimary;
        _proxyGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(241, 245, 249);
        _proxyGrid.DefaultCellStyle.SelectionForeColor = TextPrimary;

        _proxyGrid.Columns.Add("Status", "Status");
        _proxyGrid.Columns.Add("Name", "Name");
        _proxyGrid.Columns.Add("Host", "Host");
        _proxyGrid.Columns.Add("Port", "Port");

        var editCol = new DataGridViewButtonColumn
        {
            Name = "Edit",
            HeaderText = "",
            Text = "✏️",
            UseColumnTextForButtonValue = true,
            Width = 45
        };
        _proxyGrid.Columns.Add(editCol);

        var duplicateCol = new DataGridViewButtonColumn
        {
            Name = "Duplicate",
            HeaderText = "",
            Text = "📋",
            UseColumnTextForButtonValue = true,
            Width = 45
        };
        _proxyGrid.Columns.Add(duplicateCol);

        var deleteCol = new DataGridViewButtonColumn
        {
            Name = "Delete",
            HeaderText = "",
            Text = "🗑️",
            UseColumnTextForButtonValue = true,
            Width = 45
        };
        _proxyGrid.Columns.Add(deleteCol);

        _proxyGrid.Columns["Status"].FillWeight = 60;
        _proxyGrid.Columns["Name"].FillWeight = 100;
        _proxyGrid.Columns["Host"].FillWeight = 140;
        _proxyGrid.Columns["Port"].FillWeight = 45;
        _proxyGrid.Columns["Edit"].FillWeight = 30;
        _proxyGrid.Columns["Duplicate"].FillWeight = 30;
        _proxyGrid.Columns["Delete"].FillWeight = 30;

        _proxyGrid.CellClick += ProxyGrid_CellClick;

        this.Controls.Add(_proxyGrid);

        // Close Button
        var closeBtn = new Button
        {
            Text = "Close",
            Location = new Point(605, 420),
            Size = new Size(100, 36),
            BackColor = Color.White,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10),
            DialogResult = DialogResult.OK,
            Cursor = Cursors.Hand
        };
        closeBtn.FlatAppearance.BorderColor = BorderColor;
        this.Controls.Add(closeBtn);
    }

    private void LoadProxies()
    {
        _proxyGrid.Rows.Clear();
        _proxies = _database.GetAllProxies();

        foreach (var proxy in _proxies)
        {
            var rowIndex = _proxyGrid.Rows.Add(
                "⏳",  // Status - untested
                proxy.Name,
                proxy.Host,
                proxy.Port
            );
            _proxyGrid.Rows[rowIndex].Tag = proxy.Id;
        }
    }

    private void AddBtn_Click(object? sender, EventArgs e)
    {
        using var form = new EditProxyForm();
        if (form.ShowDialog() == DialogResult.OK && form.Proxy != null)
        {
            _database.SaveProxy(form.Proxy);
            LoadProxies();
        }
    }

    private void ProxyGrid_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;

        var row = _proxyGrid.Rows[e.RowIndex];
        var proxyId = row.Tag?.ToString();
        if (proxyId == null) return;

        var proxy = _proxies.FirstOrDefault(p => p.Id == proxyId);
        if (proxy == null) return;

        if (e.ColumnIndex == _proxyGrid.Columns["Edit"].Index)
        {
            // Edit proxy - preserve status
            var currentStatus = row.Cells["Status"].Value?.ToString() ?? "⏳";
            var currentColor = row.Cells["Status"].Style.ForeColor;
            
            using var form = new EditProxyForm(proxy);
            if (form.ShowDialog() == DialogResult.OK && form.Proxy != null)
            {
                form.Proxy.Id = proxyId;
                _database.SaveProxy(form.Proxy);
                
                // Update row directly
                row.Cells["Name"].Value = form.Proxy.Name;
                row.Cells["Host"].Value = form.Proxy.Host;
                row.Cells["Port"].Value = form.Proxy.Port;
                row.Cells["Status"].Value = "⏳"; // Reset status since proxy changed
                row.Cells["Status"].Style.ForeColor = TextSecondary;
                
                // Update local proxy object
                proxy.Name = form.Proxy.Name;
                proxy.Host = form.Proxy.Host;
                proxy.Port = form.Proxy.Port;
                proxy.Username = form.Proxy.Username;
                proxy.Password = form.Proxy.Password;
            }
        }
        else if (e.ColumnIndex == _proxyGrid.Columns["Duplicate"].Index)
        {
            // Duplicate proxy - add new row
            var newProxy = new SavedProxy
            {
                Name = $"{proxy.Name} (copy)",
                Host = proxy.Host,
                Port = proxy.Port,
                Username = proxy.Username,
                Password = proxy.Password
            };
            _database.SaveProxy(newProxy);
            _proxies.Add(newProxy);
            
            var newRowIndex = _proxyGrid.Rows.Add(
                "⏳",
                newProxy.Name,
                newProxy.Host,
                newProxy.Port
            );
            _proxyGrid.Rows[newRowIndex].Tag = newProxy.Id;
        }
        else if (e.ColumnIndex == _proxyGrid.Columns["Delete"].Index)
        {
            // Delete proxy - remove row directly without resetting all statuses
            if (MessageBox.Show($"Delete proxy '{proxy.Name}'?", "Confirm", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                _database.DeleteProxy(proxyId);
                _proxies.Remove(proxy);
                _proxyGrid.Rows.RemoveAt(e.RowIndex);
            }
        }
    }

    private void ImportBtn_Click(object? sender, EventArgs e)
    {
        using var form = new ImportProxiesForm();
        if (form.ShowDialog() == DialogResult.OK && form.ImportedProxies.Count > 0)
        {
            foreach (var proxy in form.ImportedProxies)
            {
                _database.SaveProxy(proxy);
            }
            LoadProxies();
            MessageBox.Show($"Imported {form.ImportedProxies.Count} proxy(ies)!", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async void TestAllBtn_Click(object? sender, EventArgs e)
    {
        if (_proxies.Count == 0)
        {
            MessageBox.Show("No proxies to test.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var btn = (Button)sender!;
        btn.Enabled = false;
        btn.Text = "Testing...";

        var activeCount = 0;
        var failedCount = 0;

        for (int i = 0; i < _proxyGrid.Rows.Count; i++)
        {
            var row = _proxyGrid.Rows[i];
            var proxyId = row.Tag?.ToString();
            var proxy = _proxies.FirstOrDefault(p => p.Id == proxyId);
            if (proxy == null) continue;

            row.Cells["Status"].Value = "🔄";
            _proxyGrid.Refresh();

            try
            {
                var webProxy = new System.Net.WebProxy($"http://{proxy.Host}:{proxy.Port}");
                if (!string.IsNullOrEmpty(proxy.Username))
                {
                    webProxy.Credentials = new System.Net.NetworkCredential(proxy.Username, proxy.Password);
                }

                var handler = new HttpClientHandler
                {
                    Proxy = webProxy,
                    UseProxy = true
                };

                using var client = new HttpClient(handler);
                client.Timeout = TimeSpan.FromSeconds(10);

                var response = await client.GetStringAsync("http://ip-api.com/json/?fields=status,query,countryCode");
                var json = System.Text.Json.JsonDocument.Parse(response);
                
                if (json.RootElement.GetProperty("status").GetString() == "success")
                {
                    var ip = json.RootElement.GetProperty("query").GetString();
                    var country = json.RootElement.GetProperty("countryCode").GetString();
                    row.Cells["Status"].Value = $"✅ {country}";
                    row.Cells["Status"].Style.ForeColor = Color.FromArgb(34, 197, 94);
                    activeCount++;
                }
                else
                {
                    row.Cells["Status"].Value = "❌ Fail";
                    row.Cells["Status"].Style.ForeColor = Color.FromArgb(239, 68, 68);
                    failedCount++;
                }
            }
            catch
            {
                row.Cells["Status"].Value = "❌ Fail";
                row.Cells["Status"].Style.ForeColor = Color.FromArgb(239, 68, 68);
                failedCount++;
            }

            _proxyGrid.Refresh();
            await Task.Delay(100); // Small delay between tests
        }

        btn.Enabled = true;
        btn.Text = "🧪 Test All";

        MessageBox.Show($"Testing complete!\n\n✅ Active: {activeCount}\n❌ Failed: {failedCount}", 
            "Test Results", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void DeleteInactiveBtn_Click(object? sender, EventArgs e)
    {
        var inactiveIds = new List<string>();

        foreach (DataGridViewRow row in _proxyGrid.Rows)
        {
            var status = row.Cells["Status"].Value?.ToString() ?? "";
            if (status.StartsWith("❌"))
            {
                var proxyId = row.Tag?.ToString();
                if (proxyId != null)
                    inactiveIds.Add(proxyId);
            }
        }

        if (inactiveIds.Count == 0)
        {
            MessageBox.Show("No inactive proxies to delete.\n\nRun 'Test All' first to check proxy status.", 
                "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (MessageBox.Show($"Delete {inactiveIds.Count} inactive proxy(ies)?", "Confirm", 
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            foreach (var id in inactiveIds)
            {
                _database.DeleteProxy(id);
            }
            LoadProxies();
            MessageBox.Show($"Deleted {inactiveIds.Count} inactive proxy(ies).", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}

public class ImportProxiesForm : Form
{
    public List<SavedProxy> ImportedProxies { get; } = new();

    private TextBox _inputBox = null!;
    private Label _previewLabel = null!;

    private readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
    private readonly Color TextPrimary = Color.FromArgb(30, 41, 59);
    private readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
    private readonly Color InputBg = Color.FromArgb(248, 250, 252);
    private readonly Color GreenStatus = Color.FromArgb(34, 197, 94);

    public ImportProxiesForm()
    {
        SetupUI();
    }

    private void SetupUI()
    {
        this.Text = "Import Proxies";
        this.Size = new Size(550, 450);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.BackColor = Color.White;
        this.Font = new Font("Segoe UI", 10);

        var y = 20;

        var header = new Label
        {
            Text = "📥 Import Proxies",
            Font = new Font("Segoe UI Semibold", 14),
            ForeColor = TextPrimary,
            Location = new Point(25, y),
            AutoSize = true
        };
        this.Controls.Add(header);
        y += 35;

        var formatInfo = new Label
        {
            Text = "Supported formats (one proxy per line):\n" +
                   "• login:password@host:port\n" +
                   "• host:port:login:password\n" +
                   "• host:port@login:password\n" +
                   "• host:port (no auth)",
            ForeColor = TextSecondary,
            Location = new Point(25, y),
            Size = new Size(480, 80),
            Font = new Font("Segoe UI", 9)
        };
        this.Controls.Add(formatInfo);
        y += 90;

        var inputLabel = new Label
        {
            Text = "Paste proxies:",
            ForeColor = TextSecondary,
            Location = new Point(25, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 9)
        };
        this.Controls.Add(inputLabel);
        y += 22;

        _inputBox = new TextBox
        {
            Location = new Point(25, y),
            Size = new Size(480, 150),
            BackColor = InputBg,
            ForeColor = TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 9),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            PlaceholderText = "user:pass@proxy.example.com:8080\nproxy2.example.com:3128:user2:pass2"
        };
        _inputBox.TextChanged += InputBox_TextChanged;
        this.Controls.Add(_inputBox);
        y += 160;

        _previewLabel = new Label
        {
            Location = new Point(25, y),
            Size = new Size(480, 25),
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 9),
            Text = "Enter proxies above to preview"
        };
        this.Controls.Add(_previewLabel);
        y += 35;

        var cancelBtn = new Button
        {
            Text = "Cancel",
            Location = new Point(320, y),
            Size = new Size(90, 36),
            BackColor = Color.White,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        cancelBtn.FlatAppearance.BorderColor = BorderColor;

        var importBtn = new Button
        {
            Text = "Import",
            Location = new Point(420, y),
            Size = new Size(90, 36),
            BackColor = GreenStatus,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 10),
            Cursor = Cursors.Hand
        };
        importBtn.FlatAppearance.BorderSize = 0;
        importBtn.Click += ImportBtn_Click;

        this.Controls.AddRange(new Control[] { cancelBtn, importBtn });
        this.CancelButton = cancelBtn;
    }

    private void InputBox_TextChanged(object? sender, EventArgs e)
    {
        var lines = _inputBox.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var validCount = 0;

        foreach (var line in lines)
        {
            if (ParseProxyLine(line.Trim()) != null)
                validCount++;
        }

        _previewLabel.Text = validCount > 0 
            ? $"✅ Found {validCount} valid proxy(ies)" 
            : "No valid proxies detected";
        _previewLabel.ForeColor = validCount > 0 ? GreenStatus : TextSecondary;
    }

    private void ImportBtn_Click(object? sender, EventArgs e)
    {
        ImportedProxies.Clear();

        var lines = _inputBox.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var counter = 1;

        foreach (var line in lines)
        {
            var proxy = ParseProxyLine(line.Trim());
            if (proxy != null)
            {
                proxy.Name = $"Imported Proxy {counter++}";
                ImportedProxies.Add(proxy);
            }
        }

        if (ImportedProxies.Count > 0)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        else
        {
            MessageBox.Show("No valid proxies found to import.", "Import Error",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private SavedProxy? ParseProxyLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;

        try
        {
            string host;
            int port;
            string? username = null;
            string? password = null;

            // Format: login:password@host:port
            if (line.Contains('@'))
            {
                var atIndex = line.LastIndexOf('@');
                var authPart = line[..atIndex];
                var hostPart = line[(atIndex + 1)..];

                // Parse host:port
                var hostPortParts = hostPart.Split(':');
                if (hostPortParts.Length < 2) return null;
                
                host = string.Join(":", hostPortParts[..^1]); // Everything except last is host
                if (!int.TryParse(hostPortParts[^1], out port)) return null;

                // Parse login:password (handle complex passwords with colons)
                var colonIndex = authPart.IndexOf(':');
                if (colonIndex > 0)
                {
                    username = authPart[..colonIndex];
                    password = authPart[(colonIndex + 1)..];
                }
                else
                {
                    username = authPart;
                }
            }
            // Format: host:port:login:password or host:port
            else
            {
                var parts = line.Split(':');
                if (parts.Length < 2) return null;

                host = parts[0];
                if (!int.TryParse(parts[1], out port)) return null;

                if (parts.Length >= 4)
                {
                    username = parts[2];
                    password = string.Join(":", parts[3..]); // Rest is password (may contain colons)
                }
                else if (parts.Length == 3)
                {
                    username = parts[2];
                }
            }

            return new SavedProxy
            {
                Host = host,
                Port = port,
                Username = string.IsNullOrEmpty(username) ? null : username,
                Password = string.IsNullOrEmpty(password) ? null : password
            };
        }
        catch
        {
            return null;
        }
    }
}

public class EditProxyForm : Form
{
    public SavedProxy? Proxy { get; private set; }

    private TextBox _nameInput = null!;
    private TextBox _hostInput = null!;
    private TextBox _portInput = null!;
    private TextBox _userInput = null!;
    private TextBox _passInput = null!;
    private Label _testResultLabel = null!;
    private Button _testBtn = null!;

    private readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
    private readonly Color TextPrimary = Color.FromArgb(30, 41, 59);
    private readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
    private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
    private readonly Color InputBg = Color.FromArgb(248, 250, 252);
    private readonly Color GreenStatus = Color.FromArgb(34, 197, 94);

    private readonly SavedProxy? _existingProxy;

    public EditProxyForm(SavedProxy? existingProxy = null)
    {
        _existingProxy = existingProxy;
        SetupUI();
    }

    private void SetupUI()
    {
        var isEdit = _existingProxy != null;
        this.Text = isEdit ? "Edit Proxy" : "Add Proxy";
        this.Size = new Size(450, 480);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.BackColor = Color.White;
        this.Font = new Font("Segoe UI", 10);

        var y = 25;

        var header = new Label
        {
            Text = isEdit ? "✏️ Edit Proxy" : "➕ Add New Proxy",
            Font = new Font("Segoe UI Semibold", 14),
            ForeColor = TextPrimary,
            Location = new Point(25, y),
            AutoSize = true
        };
        this.Controls.Add(header);
        y += 45;

        AddLabel("Name *", 25, y);
        y += 22;
        _nameInput = AddTextBox(25, y, 380);
        _nameInput.PlaceholderText = "My Proxy";
        _nameInput.Text = _existingProxy?.Name ?? "";
        y += 45;

        AddLabel("Host *", 25, y);
        AddLabel("Port *", 280, y);
        y += 22;
        _hostInput = AddTextBox(25, y, 240);
        _hostInput.PlaceholderText = "192.168.1.1";
        _hostInput.Text = _existingProxy?.Host ?? "";
        _portInput = AddTextBox(280, y, 125);
        _portInput.PlaceholderText = "8080";
        _portInput.Text = _existingProxy?.Port.ToString() ?? "";
        y += 45;

        AddLabel("Username", 25, y);
        AddLabel("Password", 215, y);
        y += 22;
        _userInput = AddTextBox(25, y, 175);
        _userInput.PlaceholderText = "Optional";
        _userInput.Text = _existingProxy?.Username ?? "";
        _passInput = AddTextBox(215, y, 190);
        _passInput.PlaceholderText = "Optional";
        _passInput.Text = _existingProxy?.Password ?? "";
        _passInput.UseSystemPasswordChar = true;
        y += 50;

        // Test Proxy Section
        var testPanel = new Panel
        {
            Location = new Point(25, y),
            Size = new Size(380, 80),
            BackColor = Color.FromArgb(241, 245, 249),
            BorderStyle = BorderStyle.FixedSingle
        };
        
        var testTitle = new Label
        {
            Text = "🧪 Test Proxy",
            Location = new Point(10, 8),
            AutoSize = true,
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI Semibold", 9)
        };
        testPanel.Controls.Add(testTitle);

        _testBtn = new Button
        {
            Text = "Test Connection",
            Location = new Point(10, 35),
            Size = new Size(120, 32),
            BackColor = AccentBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9),
            Cursor = Cursors.Hand
        };
        _testBtn.FlatAppearance.BorderSize = 0;
        _testBtn.Click += TestProxy_Click;
        testPanel.Controls.Add(_testBtn);

        _testResultLabel = new Label
        {
            Location = new Point(140, 35),
            Size = new Size(230, 35),
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 9),
            Text = "Click to test proxy IP & location"
        };
        testPanel.Controls.Add(_testResultLabel);

        this.Controls.Add(testPanel);
        y += 95;

        var cancelBtn = new Button
        {
            Text = "Cancel",
            Location = new Point(200, y),
            Size = new Size(90, 36),
            BackColor = Color.White,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        cancelBtn.FlatAppearance.BorderColor = BorderColor;

        var saveBtn = new Button
        {
            Text = isEdit ? "Save" : "Add Proxy",
            Location = new Point(300, y),
            Size = new Size(105, 36),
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

    private async void TestProxy_Click(object? sender, EventArgs e)
    {
        _testBtn.Enabled = false;
        _testBtn.Text = "Testing...";
        _testResultLabel.Text = "Connecting...";
        _testResultLabel.ForeColor = TextSecondary;

        try
        {
            var host = _hostInput.Text.Trim();
            var port = int.TryParse(_portInput.Text, out var p) ? p : 8080;
            var user = _userInput.Text.Trim();
            var pass = _passInput.Text;

            var proxy = new WebProxy($"http://{host}:{port}");
            if (!string.IsNullOrEmpty(user))
            {
                proxy.Credentials = new NetworkCredential(user, pass);
            }

            var handler = new HttpClientHandler
            {
                Proxy = proxy,
                UseProxy = true
            };

            using var client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(15);

            // Use ip-api.com for IP lookup (free, no API key needed)
            var response = await client.GetStringAsync("http://ip-api.com/json/?fields=status,query,country,city");
            var json = JsonDocument.Parse(response);
            var root = json.RootElement;

            if (root.GetProperty("status").GetString() == "success")
            {
                var ip = root.GetProperty("query").GetString();
                var country = root.GetProperty("country").GetString();
                var city = root.GetProperty("city").GetString();

                _testResultLabel.Text = $"✅ IP: {ip}\n📍 {city}, {country}";
                _testResultLabel.ForeColor = GreenStatus;
            }
            else
            {
                _testResultLabel.Text = "❌ Failed to get IP info";
                _testResultLabel.ForeColor = Color.FromArgb(239, 68, 68);
            }
        }
        catch (Exception ex)
        {
            _testResultLabel.Text = $"❌ {ex.Message}";
            _testResultLabel.ForeColor = Color.FromArgb(239, 68, 68);
        }
        finally
        {
            _testBtn.Enabled = true;
            _testBtn.Text = "Test Connection";
        }
    }

    private Label AddLabel(string text, int x, int y)
    {
        var label = new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 9)
        };
        this.Controls.Add(label);
        return label;
    }

    private TextBox AddTextBox(int x, int y, int width)
    {
        var textBox = new TextBox
        {
            Location = new Point(x, y),
            Size = new Size(width, 30),
            BackColor = InputBg,
            ForeColor = TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10)
        };
        this.Controls.Add(textBox);
        return textBox;
    }

    private void SaveBtn_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_nameInput.Text) || 
            string.IsNullOrWhiteSpace(_hostInput.Text))
        {
            MessageBox.Show("Please enter name and host.", "Validation", 
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!int.TryParse(_portInput.Text, out var port))
        {
            port = 8080;
        }

        Proxy = new SavedProxy
        {
            Name = _nameInput.Text,
            Host = _hostInput.Text,
            Port = port,
            Username = string.IsNullOrWhiteSpace(_userInput.Text) ? null : _userInput.Text,
            Password = string.IsNullOrWhiteSpace(_passInput.Text) ? null : _passInput.Text
        };

        this.DialogResult = DialogResult.OK;
        this.Close();
    }
}
