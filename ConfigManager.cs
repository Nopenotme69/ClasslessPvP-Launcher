using System;
using System.IO;
using System.Text.Json;

namespace CrashedCraftLauncher;

public class LauncherConfig
{
    public string WowPath { get; set; } = string.Empty;
}

public static class ConfigManager
{
    private static readonly string ConfigFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");

    public static LauncherConfig LoadConfig()
    {
        if (File.Exists(ConfigFilePath))
        {
            try
            {
                string json = File.ReadAllText(ConfigFilePath);
                var config = JsonSerializer.Deserialize<LauncherConfig>(json);
                return config ?? new LauncherConfig();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading config: {ex.Message}");
            }
        }
        return new LauncherConfig();
    }

    public static void SaveConfig(LauncherConfig config)
    {
        try
        {
            string json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigFilePath, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving config: {ex.Message}");
        }
    }
}
