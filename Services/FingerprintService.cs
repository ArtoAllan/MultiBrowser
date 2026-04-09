using MultiBrowser.Models;
using System.Text.Json;

namespace MultiBrowser.Services;

public class FingerprintService
{
    private static readonly Random _random = new();
    
    private static readonly (int width, int height)[] WindowsResolutions = 
    [
        (1920, 1080), (2560, 1440), (1366, 768), (1536, 864), (1440, 900)
    ];
    
    private static readonly (int width, int height)[] MacResolutions = 
    [
        (2560, 1600), (1920, 1080), (2880, 1800), (1440, 900)
    ];
    
    private static readonly (string vendor, string renderer)[] WindowsGpus = 
    [
        ("Google Inc. (NVIDIA)", "ANGLE (NVIDIA, NVIDIA GeForce GTX 1660 SUPER Direct3D11 vs_5_0 ps_5_0, D3D11)"),
        ("Google Inc. (NVIDIA)", "ANGLE (NVIDIA, NVIDIA GeForce RTX 3060 Direct3D11 vs_5_0 ps_5_0, D3D11)"),
        ("Google Inc. (NVIDIA)", "ANGLE (NVIDIA, NVIDIA GeForce RTX 3070 Direct3D11 vs_5_0 ps_5_0, D3D11)"),
        ("Google Inc. (AMD)", "ANGLE (AMD, AMD Radeon RX 580 Series Direct3D11 vs_5_0 ps_5_0, D3D11)"),
        ("Google Inc. (Intel)", "ANGLE (Intel, Intel(R) UHD Graphics 630 Direct3D11 vs_5_0 ps_5_0, D3D11)")
    ];
    
    private static readonly (string vendor, string renderer)[] MacGpus = 
    [
        ("Google Inc. (Apple)", "ANGLE (Apple, Apple M1 Pro, OpenGL 4.1)"),
        ("Google Inc. (Apple)", "ANGLE (Apple, Apple M2, OpenGL 4.1)"),
        ("Google Inc. (Intel)", "ANGLE (Intel Inc., Intel(R) Iris(TM) Plus Graphics 655, OpenGL 4.1)")
    ];
    
    private static (string name, int offset) GetSystemTimezone()
    {
        var tz = TimeZoneInfo.Local;
        var offset = (int)-tz.BaseUtcOffset.TotalMinutes;
        
        var tzName = tz.Id switch
        {
            "Romance Standard Time" => "Europe/Copenhagen",
            "Central European Standard Time" => "Europe/Berlin",
            "W. Europe Standard Time" => "Europe/Berlin",
            "GMT Standard Time" => "Europe/London",
            "Eastern Standard Time" => "America/New_York",
            "Pacific Standard Time" => "America/Los_Angeles",
            "Tokyo Standard Time" => "Asia/Tokyo",
            _ => "Europe/Copenhagen"
        };
        
        return (tzName, offset);
    }
    
    private static readonly string[] ChromeVersions = ["120", "121", "122", "123", "124"];
    private static readonly int[] CpuCores = [4, 6, 8, 12, 16];
    private static readonly int[] MemoryGb = [4, 8, 16, 32];

    public Fingerprint Generate(string os = "windows")
    {
        var screen = os == "macos" 
            ? MacResolutions[_random.Next(MacResolutions.Length)]
            : WindowsResolutions[_random.Next(WindowsResolutions.Length)];
            
        var gpu = os == "macos"
            ? MacGpus[_random.Next(MacGpus.Length)]
            : WindowsGpus[_random.Next(WindowsGpus.Length)];
            
        var tz = GetSystemTimezone();
        var chromeVersion = ChromeVersions[_random.Next(ChromeVersions.Length)];
        var taskbarHeight = os == "windows" ? 40 : 25;

        return new Fingerprint
        {
            Os = os,
            BrowserType = "chrome",
            UserAgent = GetUserAgent(os, chromeVersion),
            Platform = GetPlatform(os),
            Language = "en-US",
            Languages = ["en-US", "en"],
            HardwareConcurrency = CpuCores[_random.Next(CpuCores.Length)],
            DeviceMemory = MemoryGb[_random.Next(MemoryGb.Length)],
            MaxTouchPoints = 0,
            ScreenWidth = screen.width,
            ScreenHeight = screen.height,
            AvailWidth = screen.width,
            AvailHeight = screen.height - taskbarHeight,
            ColorDepth = 24,
            PixelDepth = 24,
            WebglVendor = gpu.vendor,
            WebglRenderer = gpu.renderer,
            CanvasNoiseSeed = _random.NextDouble(),
            AudioNoiseSeed = _random.NextDouble(),
            Timezone = tz.name,
            TimezoneOffset = tz.offset,
            WebrtcEnabled = false
        };
    }

    private static string GetUserAgent(string os, string version)
    {
        return os switch
        {
            "macos" => $"Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{version}.0.0.0 Safari/537.36",
            "linux" => $"Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{version}.0.0.0 Safari/537.36",
            _ => $"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{version}.0.0.0 Safari/537.36"
        };
    }

    private static string GetPlatform(string os)
    {
        return os switch
        {
            "macos" => "MacIntel",
            "linux" => "Linux x86_64",
            _ => "Win32"
        };
    }

    public string GetInjectionScript(Fingerprint fp)
    {
        var fpJson = JsonSerializer.Serialize(fp, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });
        
        // Working stealth script - passes Google
        return $$"""
        (function() {
          'use strict';
          const FP = {{fpJson}};
          
          // ========== PUPPETEER STEALTH ==========
          Object.defineProperty(navigator, 'webdriver', {
            get: () => undefined
          });
          
          // Chrome runtime mock
          if (!window.chrome) window.chrome = {};
          window.chrome.runtime = {
            connect: () => {},
            sendMessage: () => {},
            onMessage: { addListener: () => {} }
          };
          
          // Permissions fix
          const origQuery = window.navigator.permissions?.query;
          if (origQuery) {
            window.navigator.permissions.query = (params) => {
              if (params.name === 'notifications') {
                return Promise.resolve({ state: Notification.permission });
              }
              return origQuery(params);
            };
          }
          
          // Plugins
          Object.defineProperty(navigator, 'plugins', {
            get: () => {
              const p = [
                { name: 'Chrome PDF Plugin', filename: 'internal-pdf-viewer', description: 'Portable Document Format' },
                { name: 'Chrome PDF Viewer', filename: 'mhjfbmdgcfjbbpaeojofohoefgiehjai', description: '' },
                { name: 'Native Client', filename: 'internal-nacl-plugin', description: '' }
              ];
              p.item = i => p[i];
              p.namedItem = n => p.find(x => x.name === n);
              p.refresh = () => {};
              return p;
            }
          });
          
          // MimeTypes
          Object.defineProperty(navigator, 'mimeTypes', {
            get: () => {
              const m = [
                { type: 'application/pdf', suffixes: 'pdf', description: 'Portable Document Format' },
                { type: 'application/x-nacl', suffixes: '', description: 'Native Client Executable' }
              ];
              m.item = i => m[i];
              m.namedItem = n => m.find(x => x.type === n);
              return m;
            }
          });
          
          // Iframe fix
          const origCW = Object.getOwnPropertyDescriptor(HTMLIFrameElement.prototype, 'contentWindow');
          Object.defineProperty(HTMLIFrameElement.prototype, 'contentWindow', {
            get: function() {
              const w = origCW.get.call(this);
              try { if (w && !w.chrome) w.chrome = window.chrome; } catch(e) {}
              return w;
            }
          });
          
          // ========== NAVIGATOR ==========
          const nav = {
            hardwareConcurrency: FP.hardwareConcurrency,
            deviceMemory: FP.deviceMemory,
            platform: FP.platform,
            language: FP.language,
            languages: Object.freeze([...FP.languages]),
            maxTouchPoints: FP.maxTouchPoints
          };
          
          for (const k in nav) {
            try { Object.defineProperty(Navigator.prototype, k, {get: () => nav[k]}); } catch(e) {}
          }
          
          // ========== WEBGL ==========
          const VENDOR = 37445, RENDERER = 37446;
          
          function hookGL(proto) {
            if (!proto) return;
            const origGetParam = proto.getParameter;
            proto.getParameter = function(param) {
              if (param === VENDOR) return FP.webglVendor;
              if (param === RENDERER) return FP.webglRenderer;
              return origGetParam.apply(this, arguments);
            };
            const origGetExt = proto.getExtension;
            proto.getExtension = function(name) {
              if (name === 'WEBGL_debug_renderer_info') {
                return { UNMASKED_VENDOR_WEBGL: VENDOR, UNMASKED_RENDERER_WEBGL: RENDERER };
              }
              return origGetExt.apply(this, arguments);
            };
          }
          
          try { hookGL(WebGLRenderingContext.prototype); } catch(e) {}
          try { hookGL(WebGL2RenderingContext.prototype); } catch(e) {}
          
          // ========== CANVAS ==========
          const seed = FP.canvasNoiseSeed * 1e6;
          const rand = s => { const x = Math.sin(s) * 10000; return x - Math.floor(x); };
          
          const origTDU = HTMLCanvasElement.prototype.toDataURL;
          HTMLCanvasElement.prototype.toDataURL = function(...a) {
            try {
              const ctx = this.getContext('2d');
              if (ctx && this.width > 0 && this.height > 0) {
                const d = ctx.getImageData(0, 0, Math.min(this.width, 50), Math.min(this.height, 50));
                for (let i = 0; i < d.data.length; i += 4) d.data[i] += (rand(seed + i) - 0.5) | 0;
                ctx.putImageData(d, 0, 0);
              }
            } catch(e) {}
            return origTDU.apply(this, a);
          };
          
          // ========== TIMEZONE ==========
          Date.prototype.getTimezoneOffset = () => FP.timezoneOffset;
          
          console.log('[MultiBrowser] Stealth active');
        })();
        """;
    }
}
