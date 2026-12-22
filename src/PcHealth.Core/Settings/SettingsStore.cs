using System.Text.Json;

namespace PcHealth.Core.Settings;

/// <summary>Loads and saves <see cref="AppSettings"/> as a JSON file.</summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public SettingsStore(string path)
    {
        FilePath = path;
    }

    public static string DefaultDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PcHealth");

    public static string DefaultPath { get; } = Path.Combine(DefaultDirectory, "settings.json");

    public string FilePath { get; }

    /// <summary>Set when the last <see cref="Load"/> had to fall back to the defaults.</summary>
    public string? LoadError { get; private set; }

    public AppSettings Load()
    {
        LoadError = null;
        try
        {
            if (!File.Exists(FilePath))
                return new AppSettings();

            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options) ?? new AppSettings();
            settings.Normalize();
            return settings;
        }
        catch (JsonException)
        {
            // Keep the broken file around so its owner can see what was wrong with it.
            LoadError = "The settings file couldn't be read, so the defaults are used.";
            try
            {
                File.Copy(FilePath, FilePath + ".bad", overwrite: true);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // No copy, then. The defaults still work.
            }
            return new AppSettings();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            LoadError = "The settings file couldn't be opened, so the defaults are used.";
            return new AppSettings();
        }
    }

    /// <summary>Saves the settings. False when the file couldn't be written.</summary>
    public bool Save(AppSettings settings)
    {
        try
        {
            string? folder = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            // Write to a temp file first so a crash halfway through cannot leave a truncated file.
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
            File.Move(temp, FilePath, overwrite: true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
