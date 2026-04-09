using System;
using System.IO;
using System.Windows;
using System.Linq;
using MultiBrowser.Services;
using Microsoft.Web.WebView2.Core;
using MessageBox = System.Windows.MessageBox;

namespace MultiBrowser.Views;

public partial class WebWindow : Window
{
    private readonly DatabaseService _database;
    private readonly BrowserService _browser;
    private readonly FingerprintService _fingerprint;
    private WebBridge _bridge;

    public WebWindow(DatabaseService database, BrowserService browser, FingerprintService fingerprint)
    {
        _database = database;
        _browser = browser;
        _fingerprint = fingerprint;
        
        InitializeComponent();
        InitializeWebView();
    }

    private async void InitializeWebView()
    {
        try
        {
            await webView.EnsureCoreWebView2Async();
            
            _bridge = new WebBridge(_database, _browser, _fingerprint);
            webView.CoreWebView2.AddHostObjectToScript("bridge", _bridge);
            
            // Try to find the WebModel/dist/public/index.html
            string[] possiblePaths = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WebModel", "dist", "public", "index.html"),
                Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName, "WebModel", "dist", "public", "index.html"),
                Path.Combine(Environment.CurrentDirectory, "WebModel", "dist", "public", "index.html")
            };

            string webRoot = "";
            foreach (var p in possiblePaths)
            {
                if (File.Exists(p))
                {
                    webRoot = p;
                    break;
                }
            }
            
            if (!string.IsNullOrEmpty(webRoot))
            {
                webView.CoreWebView2.Navigate("file:///" + webRoot.Replace("\\", "/"));
            }
            else
            {
                webView.CoreWebView2.NavigateToString("<html><body><h1>WebModel not built</h1><p>Please build the project in 'WebModel' directory to see the dashboard.</p></body></html>");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"WebView2 Error: {ex.Message}");
        }
    }
}
