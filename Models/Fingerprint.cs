namespace MultiBrowser.Models;

public class Fingerprint
{
    // Meta
    public string Os { get; set; } = "windows";
    public string BrowserType { get; set; } = "chrome";
    
    // Navigator
    public string UserAgent { get; set; } = "";
    public string Platform { get; set; } = "Win32";
    public string Language { get; set; } = "en-US";
    public string[] Languages { get; set; } = ["en-US", "en"];
    public int HardwareConcurrency { get; set; } = 8;
    public int DeviceMemory { get; set; } = 8;
    public int MaxTouchPoints { get; set; } = 0;
    
    // Screen
    public int ScreenWidth { get; set; } = 1920;
    public int ScreenHeight { get; set; } = 1080;
    public int AvailWidth { get; set; } = 1920;
    public int AvailHeight { get; set; } = 1040;
    public int ColorDepth { get; set; } = 24;
    public int PixelDepth { get; set; } = 24;
    
    // WebGL
    public string WebglVendor { get; set; } = "Google Inc. (NVIDIA)";
    public string WebglRenderer { get; set; } = "ANGLE (NVIDIA, NVIDIA GeForce GTX 1660 SUPER Direct3D11 vs_5_0 ps_5_0, D3D11)";
    
    // Noise seeds
    public double CanvasNoiseSeed { get; set; } = 0.5;
    public double AudioNoiseSeed { get; set; } = 0.5;
    
    // Timezone
    public string Timezone { get; set; } = "Europe/Copenhagen";
    public int TimezoneOffset { get; set; } = -60;
    
    // WebRTC
    public bool WebrtcEnabled { get; set; } = false;
}
