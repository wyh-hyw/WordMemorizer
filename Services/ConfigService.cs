using System.IO;
using System.Text.Json;

namespace WordMemorizer.Services;

/// <summary>面板配置：窗口几何 + 单词列表。JSON 持久化到 exe 同目录 config.json。</summary>
public sealed class AppConfig
{
    public double Left { get; set; } = double.NaN;
    public double Top { get; set; } = double.NaN;
    public double Width { get; set; } = 420;
    public double Height { get; set; } = 300;
    public double Opacity { get; set; } = 0.92;
    public List<string> Words { get; set; } = new();
}

public static class ConfigService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>配置文件固定放 exe 旁边：便携，拷走即带走配置。</summary>
    public static string ConfigPath =>
        Path.Combine(AppContext.BaseDirectory, "config.json");

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json, Options);
                if (cfg != null) return cfg;
            }
        }
        catch
        {
            // 配置损坏则回退默认，不阻塞启动
        }
        return new AppConfig();
    }

    public static void Save(AppConfig cfg)
    {
        try
        {
            string json = JsonSerializer.Serialize(cfg, Options);
            File.WriteAllText(ConfigPath, json);
        }
        catch
        {
            // 写失败不影响运行
        }
    }
}
